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

    [Header("Difficulty — Phase 1 (0–20s)")]
    public float phase1FlightTime = 1.7f;   // was 1.4 — longer air time for easier blocking
    public float phase1Interval   = 3.0f;

    [Header("Difficulty — Phase 2 (20–40s)")]
    public float phase2FlightTime = 1.3f;   // was 1.1
    public float phase2Interval   = 2.2f;

    [Header("Difficulty — Phase 3 Frenzy (40–60s)")]
    public float phase3FlightTime = 1.0f;   // was 0.85
    public float phase3Interval   = 1.5f;
    [Tooltip("Phase 3: shoot 2 balls in quick succession")]
    public bool  phase3DoubleFire = true;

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
            float elapsed = GameManager.Instance.roundDuration - GameManager.Instance.timeRemaining;
            GetPhaseSettings(elapsed, out float flightT, out float interval);
            _nextFire = interval;

            StartCoroutine(KickAndFire(flightT));

            // Phase 3 double fire
            if (elapsed >= 40f && phase3DoubleFire)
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

        // 2. Spawn ball at NPC foot — with lateral + depth spread so shots come from varied angles
        Vector3 baseOrigin = (_npc != null) ? _npc.FootWorldPos
                           : (spawnPoint != null ? spawnPoint.position : transform.position);
        Vector3 origin = baseOrigin + new Vector3(
            Random.Range(-originSpreadX, originSpreadX),
            0f,
            Random.Range(-originSpreadZ, originSpreadZ));

        // 3. Pick shot type (chip / driver / normal) — modifies flight time & height bias
        float roll = Random.value;
        ShotType shot = ShotType.Normal;
        if (roll < chipShotChance) shot = ShotType.Chip;
        else if (roll < chipShotChance + driverShotChance) shot = ShotType.Driver;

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
        if (Random.value < cornerShotChance)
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

        // 5. Choose ball kind
        BallKind kind = ChooseKind(GameManager.Instance.timeRemaining);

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

    void GetPhaseSettings(float elapsed, out float flightT, out float interval)
    {
        if (elapsed < 20f) { flightT = phase1FlightTime; interval = phase1Interval; }
        else if (elapsed < 40f) { flightT = phase2FlightTime; interval = phase2Interval; }
        else { flightT = phase3FlightTime; interval = phase3Interval; }
    }

    static BallKind ChooseKind(float timeLeft)
    {
        float r = Random.value;
        // More gold balls in final 15 seconds
        float goldChance = timeLeft <= 15f ? 0.18f : 0.08f;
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

        phase1FlightTime = Mathf.Clamp(phase1FlightTime, 1.4f, MaxFlightTime);
        phase2FlightTime = Mathf.Clamp(phase2FlightTime, 1.1f, phase1FlightTime);
        phase3FlightTime = Mathf.Clamp(phase3FlightTime, MinFlightTime, phase2FlightTime);

        phase1Interval = Mathf.Clamp(phase1Interval, 2.5f, MaxInterval);
        phase2Interval = Mathf.Clamp(phase2Interval, 1.8f, phase1Interval);
        phase3Interval = Mathf.Clamp(phase3Interval, MinInterval, phase2Interval);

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
