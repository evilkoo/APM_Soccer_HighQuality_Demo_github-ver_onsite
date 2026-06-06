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
    const float MaxOriginSpreadX = 1.8f;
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
    [Tooltip("Lateral range (± meters) the NPC foot shifts. Low default so most balls still come from centre.")]
    public float originSpreadX = 1.2f;
    [Tooltip("Depth jitter (± meters) on origin so distance-to-goal varies shot-to-shot.")]
    public float originSpreadZ = 0.6f;
    [Tooltip("Chance (0..1) to target a goal CORNER instead of uniform random.")]
    [Range(0f, 1f)] public float cornerShotChance = 0.25f;
    [Tooltip("How close to corners the 'corner shot' targets (0 = centre, 1 = exact corner).")]
    [Range(0.5f, 1f)] public float cornerBias = 0.75f;
    [Tooltip("Chance to fire a 'chip' high lob (slow rainbow arc).")]
    [Range(0f, 1f)] public float chipShotChance = 0.12f;
    [Tooltip("Chance to fire a 'driver' low hard shot (flatter trajectory).")]
    [Range(0f, 1f)] public float driverShotChance = 0.15f;

    [Header("Camera alignment")]
    [Tooltip("Force goal center to align with CAMERA forward axis (X at camera.x). Turn ON if your GOAL_HERE is offset from the camera centre, causing all shots to feel skewed.")]
    public bool alignTargetToCamera = true;
    [Tooltip("Visualize origin, goal, and target in Scene view.")]
    public bool debugGizmos = true;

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
        // 1. NPC wind-up animation
        if (_npc != null) _npc.TriggerKick(flightTime * 0.7f);

        // Wait for wind-up phase (about 30% of anim)
        yield return new WaitForSeconds(flightTime * 0.21f);

        // 2. Spawn ball at NPC foot — with lateral + depth spread so shots come from varied angles.
        //    Tutorial ball comes straight from the centre (flow Part 4) so it reads clearly.
        Vector3 baseOrigin = (_npc != null) ? _npc.FootWorldPos
                           : (spawnPoint != null ? spawnPoint.position : transform.position);
        float spreadXNow = (GameManager.Instance != null && GameManager.Instance.CurrentPhase() == GameManager.PlayPhase.Tutorial)
                         ? 0f : originSpreadX;
        Vector3 origin = baseOrigin + new Vector3(
            Random.Range(-spreadXNow, spreadXNow),
            0f,
            Random.Range(-originSpreadZ, originSpreadZ));

        var phase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase()
                                                  : GameManager.PlayPhase.BasicRally;
        bool isTutorial = phase == GameManager.PlayPhase.Tutorial;
        // Advanced phase onward unlocks high/low/diagonal variation shots.
        bool allowVariationShots = phase != GameManager.PlayPhase.Tutorial
                                 && phase != GameManager.PlayPhase.BasicRally;

        // 3. Pick shot type (chip / driver / normal) — modifies flight time & height bias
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
            case ShotType.Chip:   shotFlightTime *= 1.35f; yMin = goalMaxH * 0.6f; yMax = goalMaxH;        break;
            case ShotType.Driver: shotFlightTime *= 0.75f; yMin = goalMinH;        yMax = goalMaxH * 0.55f; break;
        }

        // 4. Randomise target — weighted toward corners for dramatic saves
        Vector3 baseTarget = (goalCenter != null)
            ? goalCenter.position
            : transform.position + Vector3.forward * 12f;

        // Align lateral centre to camera so visual "middle of screen" = target centre.
        // Fixes cases where GOAL_HERE is sitting off the camera's X axis.
        if (alignTargetToCamera && Camera.main != null)
            baseTarget.x = Camera.main.transform.position.x;

        float tx, ty;
        if (isTutorial)
        {
            // Flow Part 4: slow ball, straight middle, easy first save.
            tx = Random.Range(-0.4f, 0.4f);
            ty = Mathf.Lerp(yMin, yMax, 0.45f);
        }
        else if (phase == GameManager.PlayPhase.BasicRally)
        {
            // Flow Part 5: ball comes from left / centre / right at medium height.
            int lane = Random.Range(0, 3); // 0=left, 1=centre, 2=right
            float laneX = lane == 0 ? -goalHalfW * 0.7f : lane == 2 ? goalHalfW * 0.7f : 0f;
            tx = laneX + Random.Range(-0.4f, 0.4f);
            ty = Mathf.Lerp(yMin, yMax, Random.Range(0.3f, 0.7f));
        }
        else if (allowVariationShots && Random.value < cornerShotChance)
        {
            // Pick a corner, then fuzz slightly so it isn't the exact same pixel
            float cornerX = (Random.value < 0.5f ? -1f : 1f) * goalHalfW * cornerBias;
            float cornerY = (Random.value < 0.5f ? yMin : yMax);
            tx = cornerX + Random.Range(-0.3f, 0.3f);
            ty = cornerY + Random.Range(-0.2f, 0.2f);
        }
        else
        {
            tx = Random.Range(-goalHalfW, goalHalfW);
            ty = Random.Range(yMin, yMax);
        }
        Vector3 target = new Vector3(baseTarget.x + tx, baseTarget.y + ty, baseTarget.z);

        // 5. Calculate arc velocity
        Vector3 vel = CalcArcVelocity(origin, target, shotFlightTime);

        // 5. Choose ball kind (driven by current play phase)
        BallKind kind = ChooseKind(phase);

        // 6. Instantiate
        if (ballPrefab == null) yield break;
        GameObject go = Instantiate(ballPrefab, origin, Quaternion.identity);
        go.transform.localScale = Vector3.one * 0.45f; // normalise size

        // Tint by kind
        Color tint = kind == BallKind.Gold  ? new Color(1f,  0.82f, 0.2f) :
                     kind == BallKind.Spin  ? new Color(0.3f, 0.7f, 1.0f) :
                                              Color.white;
        foreach (var mr in go.GetComponentsInChildren<MeshRenderer>())
            if (mr.material != null) mr.material.color = tint;

        // Ensure Ball.cs
        var ball = go.GetComponent<Ball>() ?? go.AddComponent<Ball>();
        ball.kind = kind;

        // Physics
        var rb = go.GetComponent<Rigidbody>() ?? go.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity  = true;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        rb.velocity = vel;

        if (kind == BallKind.Spin)
        {
            float side = Random.value < 0.5f ? 1f : -1f;
            // Vary curve strength so some spin balls bend hard, others gently
            float strength = Random.Range(5f, 11f);
            go.AddComponent<SpinCurver>().sideForce = side * strength;
        }

        // Ensure collider: strip any non-convex MeshCollider (incompatible with non-kinematic
        // Rigidbody since Unity 5) and force a clean SphereCollider for stable ball physics.
        foreach (var col in go.GetComponentsInChildren<Collider>())
        {
            if (col is MeshCollider mc)
            {
                // Either fix it (convex) or destroy. Destroy is safer for arbitrary ball meshes.
                Object.Destroy(mc);
            }
        }
        var ballCol = go.GetComponent<SphereCollider>();
        if (ballCol == null) ballCol = go.AddComponent<SphereCollider>();
        ballCol.radius    = 0.5f;
        ballCol.isTrigger = false;

        // Anti-Tunneling: Force Continuous Dynamic collision detection
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        // Ground shadow
        go.AddComponent<BallShadow>();

        Destroy(go, 6f);
    }

    // ─── Physics helpers ──────────────────────

    /// <summary>
    /// Given start, target and desired flight time,
    /// compute initial velocity for a ballistic trajectory under gravity.
    /// </summary>
    static Vector3 CalcArcVelocity(Vector3 from, Vector3 to, float T)
    {
        float g = -Physics.gravity.y;   // positive magnitude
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
        // Tutorial: always a plain ball so the first touch is easy and clear.
        if (phase == GameManager.PlayPhase.Tutorial) return BallKind.Normal;

        float r = Random.value;
        // Special Balls phase (flow Part 7) heavily features gold / special balls.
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

        cornerShotChance = Mathf.Clamp(cornerShotChance, 0f, 0.45f);
        cornerBias = Mathf.Clamp(cornerBias, 0.65f, 0.9f);
        chipShotChance = Mathf.Clamp(chipShotChance, 0f, 0.25f);
        driverShotChance = Mathf.Clamp(driverShotChance, 0f, 0.3f);
    }

    // ─── Scene gizmos: see where the game targets balls ─────
    void OnDrawGizmos()
    {
        if (!debugGizmos) return;

        // Goal rectangle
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

        // Origin spread box
        Vector3 o = (_npc != null) ? _npc.FootWorldPos
                  : (spawnPoint != null ? spawnPoint.position : transform.position);
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
        Gizmos.DrawWireCube(o, new Vector3(originSpreadX * 2f, 0.1f, originSpreadZ * 2f));

        // Camera centre line to goal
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
