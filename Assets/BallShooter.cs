using UnityEngine;
using System.Collections;

/// <summary>
/// Penalty-kick ball shooter.
/// Arc physics: calculates initial velocity so ball follows parabola to target.
/// Triggers NpcFootballer kick animation before launching.
/// Difficulty ramps up every 20 seconds.
/// </summary>
public class BallShooter : MonoBehaviour
{
    const float MinGoalHalfWidth = 1.2f;
    const float MaxGoalHalfWidth = 3.2f;
    const float MinGoalHeight = 0.2f;
    const float MaxGoalHeight = 3.4f;
    const float MinFlightTime = 0.9f;
    const float MaxFlightTime = 2.5f;
    const float MinInterval = 1.2f;
    const float MaxInterval = 5.0f;
    const float MaxOriginSpreadX = 6.0f;   // 解除舊 1.8 上限，允許真側射
    const float MaxOriginSpreadZ = 1.0f;

    [Header("References")]
    public GameObject ballPrefab;
    public Transform  spawnPoint;    // NPC foot position (or SpawnPoint GO)
    public Transform  goalCenter;    // Center of goal opening (Target)

    [Header("Goal target zone (relative to goalCenter)")]
    [Tooltip("Half-width of goal in world units — ball targets within ±this")]
    public float goalHalfW  = 3.0f;
    [Tooltip("Goal height range: min (low ball) to max (top corner)")]
    public float goalMinH   = 0.35f;
    public float goalMaxH   = 3.0f;

    [Header("Difficulty — Tutorial (flow Part 4, play 0-5s)")]
    [Tooltip("Single slow ball straight down the middle so the player learns the mechanic.")]
    public float tutorialFlightTime = 2.0f;
    public float tutorialInterval   = 3.5f;

    [Header("Difficulty — Basic Rally (flow Part 5, play 5-19s)")]
    public float basicFlightTime = 1.7f;
    public float basicInterval   = 3.0f;

    [Header("Difficulty — Advanced (flow Part 6, play 19-31s)")]
    public float advancedFlightTime = 1.3f;
    public float advancedInterval   = 2.2f;

    [Header("Difficulty — Special Balls (flow Part 7, play 31-39s)")]
    public float specialFlightTime = 1.15f;
    public float specialInterval   = 2.0f;

    [Header("Difficulty — Final Rush (flow Part 8, play 39-49s)")]
    public float finalFlightTime = 1.0f;
    public float finalInterval   = 1.5f;
    [Tooltip("Final Rush: shoot 2 balls in quick succession")]
    public bool  finalDoubleFire = true;

    [Header("Shot variety")]
    [Tooltip("Lateral range (± meters) the NPC foot shifts. Increase for wider angle shots.")]
    public float originSpreadX = 1.8f;
    [Tooltip("Depth jitter (± meters) on origin so distance-to-goal varies shot-to-shot.")]
    public float originSpreadZ = 0.6f;
    [Tooltip("Chance (0..1) to target a goal CORNER instead of uniform random.")]
    [Range(0f, 1f)] public float cornerShotChance = 0.40f;
    [Tooltip("How close to corners the 'corner shot' targets (0 = centre, 1 = exact corner).")]
    [Range(0.5f, 1f)] public float cornerBias = 0.85f;
    [Tooltip("Chance to fire a 'chip' high lob (slow rainbow arc).")]
    [Range(0f, 1f)] public float chipShotChance = 0.12f;
    [Tooltip("Chance to fire a 'driver' low hard shot (flatter trajectory).")]
    [Range(0f, 1f)] public float driverShotChance = 0.15f;

    [Header("Cross-shot (側面斜插角度)")]
    [Tooltip("Chance (0..1) that the ball origin shifts far LEFT/RIGHT for a cross-shot angle. " +
             "Gives visually obvious diagonal shots. 0.5 = half the shots are cross-shots.")]
    [Range(0f, 1f)] public float crossShotChance = 0.50f;
    [Tooltip("How far the origin shifts sideways for a cross-shot (meters). " +
             "Larger = steeper diagonal angle.")]
    [Range(1f, 5f)] public float crossShotOffsetX = 3.0f;
    [Tooltip("When a cross-shot fires from the LEFT, target biases to the RIGHT side of goal, and vice versa. " +
             "Makes the cross angle visually obvious to the goalkeeper.")]
    public bool crossShotTargetOpposite = true;
    [Tooltip("Cross shots get a slightly shorter flight time to emphasise the side-angle speed.")]
    [Range(0.6f, 1f)] public float crossShotFlightMul = 0.85f;

    [Header("Edge Bias (邊位優先分佈)")]
    [Tooltip("0 = uniform random target X (equal chance centre and edge). " +
             "1 = all shots aim at edges. 0.5 = moderate edge preference. " +
             "Reduces the 'always middle' perception.")]
    [Range(0f, 1f)] public float edgeBias = 0.55f;

    [Header("Camera alignment")]
    [Tooltip("Force goal center to align with CAMERA forward axis (X at camera.x). Turn ON if your GOAL_HERE is offset from the camera centre, causing all shots to feel skewed.")]
    public bool alignTargetToCamera = false;
    [Tooltip("Visualize origin, goal, and target in Scene view.")]
    public bool debugGizmos = true;

    [Header("2D Sprite Kicker (optional)")]
    [Tooltip("Assign NPC_Kicker GameObject. If set, ball spawns on impactFrame instead of timed delay.")]
    public NpcKickerSprite spriteKicker;

    NpcFootballer _npc;
    float _nextFire = 2.5f;

    void Awake()
    {
        SanitizeSerializedTuning();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        SanitizeSerializedTuning();
    }
#endif

    void Start()
    {
        SanitizeSerializedTuning();
        _npc = GetComponentInChildren<NpcFootballer>();
        if (_npc == null) _npc = FindObjectOfType<NpcFootballer>();
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.state != GameManager.State.Playing) return;

        _nextFire -= Time.deltaTime;
        if (_nextFire <= 0f)
        {
            var phase = GameManager.Instance.CurrentPhase();
            GetPhaseSettings(phase, out float flightT, out float interval);
            _nextFire = interval;

            StartCoroutine(KickAndFire(flightT));

            // Final Rush double fire (flow Part 8 "Final 10 Seconds")
            if (phase == GameManager.PlayPhase.FinalRush && finalDoubleFire)
                StartCoroutine(DelayedKickAndFire(0.6f, flightT));
        }
    }

    IEnumerator DelayedKickAndFire(float delay, float flightT)
    {
        yield return new WaitForSeconds(delay);
        StartCoroutine(KickAndFire(flightT));
    }

    IEnumerator KickAndFire(float flightTime)
    {
        // ── Pre-calculate all shot parameters ────────────────────────────
        Vector3 baseOrigin = (_npc != null) ? _npc.FootWorldPos
                           : (spawnPoint != null ? spawnPoint.position : transform.position);

        float spreadXNow = (GameManager.Instance != null && GameManager.Instance.CurrentPhase() == GameManager.PlayPhase.Tutorial)
                         ? 0f : originSpreadX;

        var phase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase()
                                                  : GameManager.PlayPhase.BasicRally;
        bool isTutorial = phase == GameManager.PlayPhase.Tutorial;
        bool allowVariationShots = phase != GameManager.PlayPhase.Tutorial
                                 && phase != GameManager.PlayPhase.BasicRally;

        // ── Cross-shot: origin shifts far to one side ────────────────────
        bool doCross = !isTutorial && (Random.value < crossShotChance);
        float crossSide = 0f;   // -1 = left, +1 = right
        if (doCross)
        {
            crossSide = Random.value < 0.5f ? -1f : 1f;
            flightTime *= crossShotFlightMul;
        }

        // Cross-shot: origin stays at NPC feet — angle achieved via target bias only
        Vector3 origin = baseOrigin + new Vector3(
            Random.Range(-spreadXNow, spreadXNow),
            0f,
            Random.Range(-originSpreadZ, originSpreadZ));

        // ── Shot type (chip / driver / normal) ───────────────────────────
        float roll = Random.value;
        ShotType shot = ShotType.Normal;
        if (allowVariationShots)
        {
            if (roll < chipShotChance) shot = ShotType.Chip;
            else if (roll < chipShotChance + driverShotChance) shot = ShotType.Driver;
        }

        float shotFlightTime = flightTime;
        float yMin = goalMinH, yMax = goalMaxH;
        switch (shot)
        {
            case ShotType.Chip:   shotFlightTime *= 1.35f; yMin = goalMaxH * 0.6f; yMax = goalMaxH;         break;
            case ShotType.Driver: shotFlightTime *= 0.75f; yMin = goalMinH;        yMax = goalMaxH * 0.55f; break;
        }

        Vector3 baseTarget = (goalCenter != null)
            ? goalCenter.position
            : transform.position + Vector3.forward * 12f;
        if (alignTargetToCamera && Camera.main != null)
            baseTarget.x = Camera.main.transform.position.x;

        // ── Target X: edge-bias + cross-shot opposite-side bias ──────────
        float tx, ty;
        if (isTutorial)
        {
            tx = Random.Range(-0.4f, 0.4f);
            ty = Mathf.Lerp(yMin, yMax, 0.45f);
        }
        else if (phase == GameManager.PlayPhase.BasicRally)
        {
            int lane = Random.Range(0, 3);
            float laneX = lane == 0 ? -goalHalfW * 0.7f : lane == 2 ? goalHalfW * 0.7f : 0f;
            tx = laneX + Random.Range(-0.4f, 0.4f);
            ty = Mathf.Lerp(yMin, yMax, Random.Range(0.3f, 0.7f));
        }
        else if (allowVariationShots && Random.value < cornerShotChance)
        {
            float cornerX = (Random.value < 0.5f ? -1f : 1f) * goalHalfW * cornerBias;
            // Cross-shot: force corner to opposite side of origin
            if (doCross && crossShotTargetOpposite)
                cornerX = -crossSide * goalHalfW * cornerBias;
            float cornerY = (Random.value < 0.5f ? yMin : yMax);
            tx = cornerX + Random.Range(-0.3f, 0.3f);
            ty = cornerY + Random.Range(-0.2f, 0.2f);
        }
        else
        {
            // Edge-bias: map uniform [0,1] through a U-curve so edges are more likely
            float u = Random.value;
            float edged = ApplyEdgeBias(u, edgeBias);          // 0..1 biased toward 0 and 1
            tx = Mathf.Lerp(-goalHalfW, goalHalfW, edged);

            // Cross-shot: bias target toward opposite side
            if (doCross && crossShotTargetOpposite)
                tx = Mathf.Lerp(tx, -crossSide * goalHalfW * 0.85f, 0.65f);

            ty = Random.Range(yMin, yMax);
        }
        Vector3 target = new Vector3(baseTarget.x + tx, baseTarget.y + ty, baseTarget.z);
        Vector3 vel  = CalcArcVelocity(origin, target, shotFlightTime);
        BallKind kind = ChooseKind(phase);

        // ── Local spawn function ─────────────────────────────────────────
        void DoSpawn()
        {
            if (ballPrefab == null)
            {
                Debug.LogWarning("[BallShooter] ballPrefab 未設定！請將 football_ball.prefab 拖入 BallShooter.ballPrefab。");
                return;
            }
            GameObject go = Instantiate(ballPrefab, origin, Quaternion.identity);
            go.transform.localScale = Vector3.one * 0.06f;  // 更細

            if (kind == BallKind.Gold || kind == BallKind.Spin)
            {
                Color tint = kind == BallKind.Gold ? new Color(1f, 0.82f, 0.2f)
                                                   : new Color(0.3f, 0.7f, 1.0f);
                // 2D Sprite version: tint SpriteRenderer instead of MeshRenderer
                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = tint;
                }
            }

            var ball = go.GetComponent<Ball>() ?? go.AddComponent<Ball>();
            ball.kind = kind;

            var rb = go.GetComponent<Rigidbody>() ?? go.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity  = true;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.velocity = vel;

            if (kind == BallKind.Spin)
            {
                float spinSide = Random.value < 0.5f ? 1f : -1f;
                float strength = Random.Range(5f, 11f);
                go.AddComponent<SpinCurver>().sideForce = spinSide * strength;
            }

            foreach (var col in go.GetComponentsInChildren<Collider>())
                if (col is MeshCollider mc) Object.Destroy(mc);

            var ballCol = go.GetComponent<SphereCollider>();
            if (ballCol == null) ballCol = go.AddComponent<SphereCollider>();
            ballCol.radius    = 0.5f;
            ballCol.isTrigger = false;

            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            go.AddComponent<BallShadow>();
            Destroy(go, 6f);
        }

        // ── Trigger NPC animation and fire ball ──────────────────────────
        if (spriteKicker != null)
        {
            spriteKicker.PlayKick(DoSpawn);
            yield break;
        }
        else
        {
            if (_npc != null) _npc.TriggerKick(flightTime * 0.7f);
            yield return new WaitForSeconds(flightTime * 0.21f);
            DoSpawn();
        }
    }

    // ─── Edge-bias helper ─────────────────────────────────────────────
    /// <summary>
    /// Maps uniform [0,1] to a U-shaped distribution so edges (near 0 and 1)
    /// are more likely than centre. bias=0 → uniform; bias=1 → always edge.
    /// </summary>
    static float ApplyEdgeBias(float u, float bias)
    {
        if (bias <= 0f) return u;
        // Power curve: 2*|u-0.5|^(1-bias) then re-map to [0,1]
        // Simpler: use acos/cos to create U shape
        float angle = u * Mathf.PI;          // 0..π
        float cos   = Mathf.Cos(angle);      // 1..−1..1 (U shape when abs)
        // Blend between uniform and full-edge
        float edged = (1f - cos) * 0.5f;     // 0..1, peaks at 0 and 1
        // edged peaks at u=0 and u=1, dip at u=0.5 → that IS what we want:
        // remap: we want high probability at 0 and 1, low in middle
        // use (u + bias*(edged-u)) which blends toward edge distribution
        // Actually simpler approach: use |2u-1|^(1/(1+bias*2)) shape
        float t = Mathf.Abs(2f * u - 1f);               // 0 at centre, 1 at edge
        float tBiased = Mathf.Pow(t, 1f / (1f + bias * 3f));
        // map back: random sign
        float sign = u < 0.5f ? -1f : 1f;
        return 0.5f + sign * tBiased * 0.5f;
    }

    // ─── Physics helpers ──────────────────────────────────────────────
    static Vector3 CalcArcVelocity(Vector3 from, Vector3 to, float T)
    {
        float g = -Physics.gravity.y;
        Vector3 d = to - from;
        return new Vector3(
            d.x / T,
            (d.y + 0.5f * g * T * T) / T,
            d.z / T);
    }

    void GetPhaseSettings(GameManager.PlayPhase phase, out float flightT, out float interval)
    {
        switch (phase)
        {
            case GameManager.PlayPhase.Tutorial:     flightT = tutorialFlightTime; interval = tutorialInterval; break;
            case GameManager.PlayPhase.BasicRally:   flightT = basicFlightTime;    interval = basicInterval;    break;
            case GameManager.PlayPhase.Advanced:     flightT = advancedFlightTime; interval = advancedInterval; break;
            case GameManager.PlayPhase.SpecialBalls: flightT = specialFlightTime;  interval = specialInterval;  break;
            case GameManager.PlayPhase.FinalRush:    flightT = finalFlightTime;    interval = finalInterval;    break;
            default:                                 flightT = basicFlightTime;    interval = basicInterval;    break;
        }
    }

    static BallKind ChooseKind(GameManager.PlayPhase phase)
    {
        if (phase == GameManager.PlayPhase.Tutorial) return BallKind.Normal;

        float r = Random.value;
        float goldChance = phase == GameManager.PlayPhase.SpecialBalls ? 0.45f
                         : phase == GameManager.PlayPhase.FinalRush ? 0.22f
                         : 0.08f;
        if (r < goldChance) return BallKind.Gold;
        if (r < goldChance + 0.22f) return BallKind.Spin;
        return BallKind.Normal;
    }

    enum ShotType { Normal, Chip, Driver }

    void SanitizeSerializedTuning()
    {
        goalHalfW = Mathf.Clamp(goalHalfW, MinGoalHalfWidth, MaxGoalHalfWidth);

        goalMinH = Mathf.Clamp(goalMinH, MinGoalHeight, MaxGoalHeight);
        goalMaxH = Mathf.Clamp(goalMaxH, goalMinH + 0.15f, MaxGoalHeight);

        tutorialFlightTime = Mathf.Clamp(tutorialFlightTime, 1.6f, MaxFlightTime);
        basicFlightTime    = Mathf.Clamp(basicFlightTime, 1.4f, tutorialFlightTime);
        advancedFlightTime = Mathf.Clamp(advancedFlightTime, 1.1f, basicFlightTime);
        specialFlightTime  = Mathf.Clamp(specialFlightTime, 1.0f, advancedFlightTime);
        finalFlightTime    = Mathf.Clamp(finalFlightTime, MinFlightTime, specialFlightTime);

        tutorialInterval = Mathf.Clamp(tutorialInterval, 3.0f, MaxInterval);
        basicInterval    = Mathf.Clamp(basicInterval, 2.5f, tutorialInterval);
        advancedInterval = Mathf.Clamp(advancedInterval, 1.8f, basicInterval);
        specialInterval  = Mathf.Clamp(specialInterval, 1.6f, advancedInterval);
        finalInterval    = Mathf.Clamp(finalInterval, MinInterval, specialInterval);

        originSpreadX = Mathf.Clamp(originSpreadX, 0f, MaxOriginSpreadX);
        originSpreadZ = Mathf.Clamp(originSpreadZ, 0f, MaxOriginSpreadZ);

        cornerShotChance = Mathf.Clamp(cornerShotChance, 0f, 0.55f);
        cornerBias = Mathf.Clamp(cornerBias, 0.65f, 0.95f);
        chipShotChance = Mathf.Clamp(chipShotChance, 0f, 0.25f);
        driverShotChance = Mathf.Clamp(driverShotChance, 0f, 0.3f);

        crossShotOffsetX = Mathf.Clamp(crossShotOffsetX, 1f, 5f);
        crossShotFlightMul = Mathf.Clamp(crossShotFlightMul, 0.6f, 1f);
        edgeBias = Mathf.Clamp(edgeBias, 0f, 1f);
    }

    // ─── Scene gizmos ─────────────────────────────────────────────────
    void OnDrawGizmos()
    {
        if (!debugGizmos) return;

        if (goalCenter != null)
        {
            Gizmos.color = Color.yellow;
            Vector3 c = goalCenter.position;
            if (alignTargetToCamera && Camera.main != null) c.x = Camera.main.transform.position.x;
            Vector3 bl = c + new Vector3(-goalHalfW, goalMinH, 0);
            Vector3 br = c + new Vector3( goalHalfW, goalMinH, 0);
            Vector3 tl = c + new Vector3(-goalHalfW, goalMaxH, 0);
            Vector3 tr = c + new Vector3( goalHalfW, goalMaxH, 0);
            Gizmos.DrawLine(bl, br);
            Gizmos.DrawLine(tl, tr);
            Gizmos.DrawLine(bl, tl);
            Gizmos.DrawLine(br, tr);
            Gizmos.DrawWireSphere(c, 0.25f);
        }

        Vector3 o = (_npc != null) ? _npc.FootWorldPos
                  : (spawnPoint != null ? spawnPoint.position : transform.position);
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(o, new Vector3(originSpreadX * 2f, 0.1f, originSpreadZ * 2f));

        // Cross-shot zone (cyan)
        if (crossShotChance > 0f)
        {
            Gizmos.color = new Color(0f, 1f, 1f, 0.5f);
            Gizmos.DrawWireCube(o + Vector3.right *  crossShotOffsetX, new Vector3(0.5f, 0.1f, 0.5f));
            Gizmos.DrawWireCube(o + Vector3.right * -crossShotOffsetX, new Vector3(0.5f, 0.1f, 0.5f));
        }

        if (Camera.main != null && goalCenter != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(Camera.main.transform.position, goalCenter.position);
        }
    }
}

/// <summary>Applies constant sideways force to curve a spin ball.</summary>
public class SpinCurver : MonoBehaviour
{
    public float sideForce = 8f;
    Rigidbody _rb;
    void Awake() { _rb = GetComponent<Rigidbody>(); }
    void FixedUpdate() { if (_rb) _rb.AddForce(Vector3.right * sideForce, ForceMode.Acceleration); }
}
