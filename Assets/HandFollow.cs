using UnityEngine;
using System.Collections;

/// <summary>
/// HandFollow v4 — Mesh-based auto-orientation (guaranteed correct)
///
/// How it works:
///   1. Read the glove's mesh.bounds in local space
///   2. Longest axis (largest extent)  = fingers direction
///   3. Shortest axis (smallest extent) = palm normal (palm faces this way)
///   4. Compute rotation that maps:
///        fingers → world +Y  (fingers up)
///        palm    → -camera.forward  (palm toward camera)
///   5. Apply once, save to PlayerPrefs, done.
///
///  • NEVER touches child scale (preserves your 0.2 / -0.2 in scene)
///  • NEVER touches child position (preserves your offsets)
///  • ONLY sets child localRotation once, then applies velocity tilt on top.
///
/// Shift+R  → wipe saved rotation, re-detect next Play.
/// </summary>
public class HandFollow : MonoBehaviour
{
    public enum Side { Left, Right }

    [Header("Which hand?")]
    public Side side = Side.Right;

    [Header("Auto-config lock")]
    [Tooltip("When true, AutoBootstrap will NOT overwrite the tuning values below on Play. " +
             "It is set automatically the first time AutoBootstrap configures this hand, and " +
             "is preserved when you use 'Apply HandFollow Play Mode Values'. Untick to let " +
             "AutoBootstrap re-apply its built-in defaults again.")]
    public bool autoConfigured = false;

    [Header("Playing surface")]
    [Tooltip("Distance from camera to hand plane. Only used when useGoalSpace = false.")]
    public float depthZ = 4.5f;
    [Range(0.5f, 6.0f)] public float horizontalGain = 3.2f;
    [Range(0.5f, 4.0f)] public float verticalGain   = 1.25f;

    [Header("Goal-space mapping (recommended)")]
    [Tooltip("If true, position hand in world-space at the goal plane — decouples reach from sensitivity. Leave on.")]
    public bool useGoalSpace = true;
    [Tooltip("Goal center transform. Auto-finds 'GOAL_HERE' / 'GOAL_CENTER' if empty.")]
    public Transform goalCenter;
    [Tooltip("World-space width of play zone — how far hand travels left↔right. Match goal width (~6m for 6x3.5m LED wall).")]
    public float playWidth  = 6.0f;
    [Tooltip("World-space height of play zone — how far hand travels up↔down. Match goal height (~3.5m).")]
    public float playHeight = 3.5f;
    [Tooltip("Signed offset from the goal plane along the camera-to-goal direction. Use the sign that matches this scene's coordinates; in this project negative values may place the glove in front of the goal line.")]
    public float goalFrontOffset = 0.55f;
    [Tooltip("Vertical centre offset (0 = pivot is at goal centre). Raise if goal centre is below shoulders.")]
    public float verticalCenter = 0.0f;
    [Tooltip("Expand the final left/right world-space reach relative to playWidth. >1 lets the glove reach corners even when input range is conservative.")]
    [Range(0.8f, 2.0f)] public float horizontalReachScale = 1.35f;
    [Tooltip("Expand the final up/down world-space reach relative to playHeight. >1 helps reach top and bottom edges.")]
    [Range(0.8f, 2.0f)] public float verticalReachScale = 1.30f;
    [Tooltip("Clamp the final world-space position to a bounded area around the goal so extra reach does not let the glove drift too far away.")]
    public bool clampToPlayZone = true;
    [Tooltip("If enabled, map normalized input to the camera's visible area on the goal plane instead of only using playWidth/playHeight.")]
    public bool useCameraViewportGoalMapping = true;

    [Header("Two-hand separation")]
    [Range(0f, 0.5f)] public float spreadBoost = 0.0f;

    [Header("Body-relative hand mapping")]
    [Tooltip("Keep the two gloves at a natural body-relative spacing instead of always stretching to the full goal width.")]
    public bool useBodyRelativeXMapping = true;
    [Tooltip("How strongly the average hand centre shifts the on-screen glove pair left/right.")]
    [Range(0f, 2f)] public float bodyCenterFollow = 1.0f;
    [Tooltip("Ignore tiny left/right centre drift so relaxed standing feels stable.")]
    [Range(0f, 0.2f)] public float bodyCenterDeadZone = 0.02f;
    [Tooltip("Minimum half-span kept between the two gloves in normalized space.")]
    [Range(0.05f, 0.4f)] public float minBodyHalfSpan01 = 0.12f;
    [Tooltip("Maximum half-span allowed between the two gloves in normalized space.")]
    [Range(0.1f, 0.5f)] public float maxBodyHalfSpan01 = 0.28f;
    [Tooltip("Scale applied to the observed left/right hand spacing before clamping.")]
    [Range(0.5f, 2f)] public float bodySeparationGain = 1.0f;

    [Header("=== ONSITE KINECT CALIBRATION ===")]
    [Tooltip("總開關：開啟高炒(45°高位)畸變補償系統。只在 Kinect 模式 + 有 raw 關節數據時生效；滑鼠/UDP 測試會自動 bypass。")]
    public bool useOnsiteCalibration = false;
    [Tooltip("左右移動放大倍率")]
    [SerializeField, Range(0.1f, 10f)] float onsiteMultiplierX = 2.0f;
    [Tooltip("上下移動放大倍率（autoRange 關閉時使用）")]
    [SerializeField, Range(0.1f, 10f)] float onsiteMultiplierY = 3.5f;
    [Tooltip("【關鍵】將 Z 軸向前伸的動作，轉換為 Y 軸向上舉的高度。高炒角度下，舉手會被壓成向前伸，呢個掣把佢偷返畀高度。")]
    [SerializeField, Range(0f, 5f)] float zToYCompensation = 1.5f;
    [Tooltip("X 軸中心強制偏移")]
    [SerializeField, Range(-5f, 5f)] float onsiteOffsetX = 0f;
    [Tooltip("Y 軸中心強制偏移 (預設拉高或壓低)")]
    [SerializeField, Range(-5f, 5f)] float onsiteOffsetY = 0f;
    [Tooltip("防手震平滑度 (數值越大越平滑、跟手越快；用 Vector3.Lerp 過濾遠距離噪點)")]
    [SerializeField, Range(1f, 30f)] float trackingSmoothing = 15f;
    [Header("ONSITE — 大人細路自動適配")]
    [Tooltip("動態範圍歸一化：用『手腕相對肩膊高度』而非絕對位置，並把玩家『舉到最高』設為龍門頂(1.0)、膊頭設為龍門中(0.5)。大人細路通用。")]
    public bool autoRange = true;
    [Tooltip("autoRange 量程的最小值（避免玩家未舉手時除以極細數而失控）。單位：相對高度。")]
    [SerializeField, Range(0.05f, 2f)] float autoRangeMinReach = 0.25f;
    [Tooltip("autoRange 量程擴張速度（玩家舉得更高時，最高點更新嘅快慢）。")]
    [SerializeField, Range(0.001f, 1f)] float autoRangeExpandLerp = 0.25f;
    [Tooltip("垂直活動範圍縮放 (數值越大，上下移動越輕鬆)。以肩膊(0.5)為中心同時向更高同更低撐開。")]
    [SerializeField, Range(0.5f, 5f)] float onsiteVerticalReachScale = 1.5f;
    [Tooltip("垂直中心點位移 (正數往上提，負數往下拉)。")]
    [SerializeField, Range(-2f, 2f)] float verticalCenterShift = 0f;

    [Header("ONSITE — 龍門 Bounding Box 直接映射")]
    [Tooltip("開咗就用簡單龍門框直接映射：normalized(0~1) 直接對應龍門闊高，唔再經 viewport / reachScale / trackingRangeMultiplier 嗰堆相乘，解決太高/太低/太左右 + 更穩定。")]
    public bool useGoalBoundingBox = false;
    [Tooltip("龍門框實際闊度 (world units)。手套左右最大移動範圍 = 呢個值。對齊 LED 龍門寬 (~6m)。")]
    [SerializeField, Range(0.5f, 20f)] float goalBoundsWidth = 6f;
    [Tooltip("龍門框實際高度 (world units)。手套上下最大移動範圍 = 呢個值。對齊 LED 龍門高 (~3.5m)。")]
    [SerializeField, Range(0.5f, 12f)] float goalBoundsHeight = 3.5f;
    [Tooltip("是否硬性夾住喺龍門框內 (預設關 = 唔 lock 死，手套可以略為超出框邊；開咗就完全鎖死唔出界)。")]
    public bool clampToGoalBounds = false;
    [Tooltip("左右翻轉 (如果左右手套調轉咗，剔呢個)。")]
    public bool boundingBoxFlipX = true;
    [Tooltip("上下翻轉 (如果上下調轉咗，剔呢個)。")]
    public bool boundingBoxFlipY = false;
    [Tooltip("側邊 Y 補償：當手離開中心越遠，自動補返少少 Y 上去，抵消橫伸時手腕自然下降 (45度高炒軸耦合補償)。")]
    [SerializeField, Range(0f, 1f)] float sideReachYLift = 0f;



    [Header("Mirror")]

    [Tooltip("Flip horizontal axis — turn ON for webcam mirror view (move right hand right, on-screen hand moves right).")]
    public bool mirrorX = true;


    [Header("Velocity tilt")]
    [Range(0f, 45f)] public float maxTiltDeg = 30f;
    [Range(1f, 20f)] public float tiltSpeed  = 8f;

    [Header("Wrist rotation (from elbow→wrist vector)")]
    [Tooltip("Enable forearm-based wrist roll. Needs elbow data from pose_server.py v2+.")]
    public bool useWristRoll = true;
    [Tooltip("How strongly forearm angle drives wrist roll. Use NEGATIVE to invert direction.")]
    [Range(-1.5f, 1.5f)] public float wristRollGain = 1.0f;
    [Tooltip("Clamp max wrist roll in degrees.")]
    [Range(0f, 180f)] public float wristRollMax = 90f;
    [Tooltip("Smoothing for wrist roll (higher = faster, laggier).")]
    [Range(1f, 20f)] public float wristRollSpeed = 10f;

    [Header("Base orientation mode")]
    [Tooltip("RECOMMENDED for new L/R hand models: keep the rotation you set in the scene. Skips mesh auto-orient entirely. Turn OFF only if using the old single-glove model that needed auto-detection.")]
    public bool preserveSceneRotation = true;

    [Header("Debug & Testing")]
    [Tooltip("Use mouse as fallback when no pose detected.")]
    public bool fallbackToMouse = true;
    [Tooltip("FORCE mouse control even if Kinect/Pose is detected. Useful for testing hit detection without standing up.")]
    public bool forceMouseControl = false;

    [Header("Visual Tuning (Mesh Offset)")]
    [Tooltip("手動修正模型 Pivot 偏移（Z 軸 = 深度）。用於對齊新 GLB 模型。")]
    [SerializeField] Vector3 visualPositionOffset = Vector3.zero;
    [Tooltip("手動修正模型轉向（疊加在速度 tilt 之上）。")]
    [SerializeField] Vector3 visualRotationOffset = Vector3.zero;
    [Tooltip("追蹤位移乘數。>1 = 移動範圍放大；<1 = 縮小。新模型 pivot 偏移時用嚟校正。")]
    [SerializeField, Range(0.1f, 5f)] float trackingRangeMultiplier = 1.0f;

    // ── Runtime ──────────────────────────────────────────────────────
    Camera     _cam;
    Vector3    _prevPos;
    Vector3    _currentTilt;
    float      _currentRoll;
    Quaternion _gloveBase = Quaternion.identity;   // child local base
    Quaternion _parentBase = Quaternion.identity;  // parent world base (scene-authored)
    Vector3    _initialWorldScale = Vector3.one;
    Vector3    _childBasePos = Vector3.zero;        // child local position at Start (visual offset base)
    bool       _baseReady;

    // ── ONSITE runtime state ──
    float   _autoRangeMaxReach = 0f;       // largest Z-compensated (wristY - shoulderY) seen so far
    bool    _hasOnsiteSmoothed = false;    // whether _onsiteSmoothedPos holds a valid value
    Vector3 _onsiteSmoothedPos = Vector3.zero;

    // ── Guided two-point vertical calibration state ──
    // Registry so GameManager can feed samples to all active gloves during Calibrating.
    public static readonly System.Collections.Generic.List<HandFollow> ActiveHands =
        new System.Collections.Generic.List<HandFollow>();
    bool  _calibLocked = false;            // true after both anchors captured + locked
    bool  _calibHasLow = false, _calibHasHigh = false;
    float _calibLowAnchor = 0f;            // compensatedY when hands hang down (=> goal bottom 0.0)
    float _calibHighAnchor = 1f;           // compensatedY when reaching highest (=> goal top 1.0)
    float _calibSampleLow = float.MaxValue;
    float _calibSampleHigh = float.MinValue;
    [Tooltip("校準時高/低錨點各自加嘅 buffer（相對量程比例），令玩家舉到盡/垂到盡都有少少空間到頂到底。")]
    [SerializeField, Range(0f, 0.3f)] float calibAnchorMargin = 0.05f;
    [Tooltip("重新校準 hotkey（場地調試用，會即時重置鎖定，下一局重新引導）。")]
    [SerializeField] KeyCode recalibrateKey = KeyCode.C;



    // PlayerPrefs (shared, both hands use the same rotation + per-hand scale)
    const string PREF_X = "GloveRot_X";
    const string PREF_Y = "GloveRot_Y";
    const string PREF_Z = "GloveRot_Z";

    void OnEnable()
    {
        if (!ActiveHands.Contains(this)) ActiveHands.Add(this);
    }

    void OnDisable()
    {
        ActiveHands.Remove(this);
    }

    // Compute the raw Z-compensated, shoulder-relative height for THIS hand.
    // Returns false if no valid Kinect raw joints are available.
    bool TryGetCompensatedY(PoseReceiver rx, out float compensatedY)
    {
        compensatedY = 0f;
        if (rx == null || !rx.hasOnsiteRawJoints) return false;
        bool usePlayerRight = (side == Side.Right) ^ mirrorX;
        float rawWristY = usePlayerRight ? rx.rightWristRawY : rx.leftWristRawY;
        float rawWristZ = usePlayerRight ? rx.rightWristZ    : rx.leftWristZ;
        float shoulderY = rx.shoulderRawY;
        compensatedY = (rawWristY - shoulderY) + (rawWristZ * zToYCompensation);
        return true;
    }

    /// <summary>Called every frame by GameManager during a guided calibration step.
    /// isLowStep = true records the hands-down (goal bottom) anchor; false records the reach-up (goal top) anchor.</summary>
    public void CaptureCalibrationSample(bool isLowStep)
    {
        var rx = PoseReceiver.Instance;
        if (!TryGetCompensatedY(rx, out float c)) return;
        if (isLowStep) { if (c < _calibSampleLow)  _calibSampleLow  = c; _calibHasLow  = true; }
        else           { if (c > _calibSampleHigh) _calibSampleHigh = c; _calibHasHigh = true; }
    }

    /// <summary>Lock the captured low/high anchors so runtime uses InverseLerp(low, high).</summary>
    public void LockCalibration()
    {
        if (_calibHasLow && _calibHasHigh && _calibSampleHigh > _calibSampleLow + 0.001f)
        {
            float span = _calibSampleHigh - _calibSampleLow;
            float margin = span * Mathf.Clamp01(calibAnchorMargin);
            _calibLowAnchor  = _calibSampleLow  - margin;   // give a little room to reach the floor
            _calibHighAnchor = _calibSampleHigh + margin;   // and the goal top
            _calibLocked = true;
            Debug.Log($"[HandFollow {side}] Calibration LOCKED: low={_calibLowAnchor:F3} high={_calibHighAnchor:F3} (raw {_calibSampleLow:F3}..{_calibSampleHigh:F3})");
        }
        else
        {
            _calibLocked = false;
            Debug.LogWarning($"[HandFollow {side}] Calibration lock failed (low={_calibHasLow} high={_calibHasHigh} samples {_calibSampleLow:F3}..{_calibSampleHigh:F3}); falling back to autoRange.");
        }
    }

    /// <summary>Clear locked calibration so the next guided pass re-captures (hotkey C).</summary>
    public void ResetCalibration()
    {
        _calibLocked = false;
        _calibHasLow = _calibHasHigh = false;
        _calibSampleLow = float.MaxValue;
        _calibSampleHigh = float.MinValue;
    }

    // ─────────────────────────────────────────────────────────────────
    void Start()
    {
        _cam     = Camera.main;
        _prevPos = transform.position;


        // Wipe any stale cache from previous buggy versions
        PlayerPrefs.DeleteKey("GloveAutoRot");

        // Capture scene-authored transform so runtime motion preserves authored glove sizing.
        _parentBase = transform.rotation;
        _initialWorldScale = transform.lossyScale;
        if (transform.childCount > 0)
        {
            _gloveBase    = transform.GetChild(0).localRotation;
            _childBasePos = transform.GetChild(0).localPosition;
        }

        HideParentMesh();

        if (preserveSceneRotation)
        {
            _baseReady = true;   // skip auto-orient entirely
        }
        else
        {
            StartCoroutine(AutoOrient());
        }
    }

    // ── Mesh-based auto-orient ───────────────────────────────────────
    IEnumerator AutoOrient()
    {
        if (transform.childCount == 0) { _baseReady = true; yield break; }
        var child = transform.GetChild(0);

        // ── Use cached answer if available ──
        if (PlayerPrefs.HasKey(PREF_X))
        {
            _gloveBase = Quaternion.Euler(
                PlayerPrefs.GetFloat(PREF_X),
                PlayerPrefs.GetFloat(PREF_Y),
                PlayerPrefs.GetFloat(PREF_Z));
            child.localRotation = _gloveBase;
            _baseReady = true;
            Debug.Log($"[HandFollow {side}] Loaded cached rot: {_gloveBase.eulerAngles}");
            yield break;
        }

        // ── Find the mesh (works with both SkinnedMeshRenderer and MeshFilter) ──
        Mesh mesh = null;
        var smr = child.GetComponentInChildren<SkinnedMeshRenderer>();
        if (smr != null && smr.sharedMesh != null) mesh = smr.sharedMesh;
        else
        {
            var mf = child.GetComponentInChildren<MeshFilter>();
            if (mf != null && mf.sharedMesh != null) mesh = mf.sharedMesh;
        }

        if (mesh == null)
        {
            Debug.LogWarning($"[HandFollow {side}] No mesh found — keeping scene rotation.");
            _gloveBase = child.localRotation;
            _baseReady = true;
            yield break;
        }

        // Wait one frame so Camera.main is definitely available
        yield return null;
        if (_cam == null) _cam = Camera.main;

        // ── 1. Analyze mesh bounds ──
        Bounds b      = mesh.bounds;
        Vector3 size  = b.size;
        Vector3 ctr   = b.center;

        // Find longest axis (fingers) and shortest axis (palm normal)
        int longestIdx  = ArgMax(size);
        int shortestIdx = ArgMin(size);

        // Signed direction: extreme extent is on the side where bounds.center pushes
        Vector3 fingerLocal = SignedAxis(longestIdx,  ctr[longestIdx]  >= 0);
        Vector3 palmLocal   = SignedAxis(shortestIdx, ctr[shortestIdx] >= 0);

        // ── 2. Target directions in world space ──
        Vector3 fingerWorld = Vector3.up;               // fingers point up
        Vector3 palmWorld   = Vector3.back;             // default -Z (toward default camera)

        if (_cam != null)
        {
            // Palm should face the camera (opposite of camera-to-glove direction)
            Vector3 camToGlove = (transform.position - _cam.transform.position);
            if (camToGlove.sqrMagnitude > 0.001f)
            {
                palmWorld = -camToGlove.normalized;
                // Flatten onto horizontal plane so fingers stay vertical
                palmWorld = Vector3.ProjectOnPlane(palmWorld, fingerWorld);
                if (palmWorld.sqrMagnitude < 0.001f) palmWorld = Vector3.back;
                palmWorld = palmWorld.normalized;
            }
        }

        // ── 3. Build rotation: local frame → world frame ──
        // qFrom: rotation whose +Z = palmLocal, +Y = fingerLocal
        // qTo:   rotation whose +Z = palmWorld, +Y = fingerWorld
        Quaternion qFrom = Quaternion.LookRotation(palmLocal,  fingerLocal);
        Quaternion qTo   = Quaternion.LookRotation(palmWorld,  fingerWorld);

        _gloveBase = qTo * Quaternion.Inverse(qFrom);
        child.localRotation = _gloveBase;

        // ── 4. Save to PlayerPrefs ──
        Vector3 e = _gloveBase.eulerAngles;
        PlayerPrefs.SetFloat(PREF_X, e.x);
        PlayerPrefs.SetFloat(PREF_Y, e.y);
        PlayerPrefs.SetFloat(PREF_Z, e.z);
        PlayerPrefs.Save();

        Debug.Log($"[HandFollow {side}] AUTO-ORIENT done:");
        Debug.Log($"  mesh bounds: size={size} center={ctr}");
        Debug.Log($"  fingerLocal={fingerLocal}  palmLocal={palmLocal}");
        Debug.Log($"  fingerWorld={fingerWorld}  palmWorld={palmWorld}");
        Debug.Log($"  rotation euler: {e}");

        _baseReady = true;
    }

    // ── Bounds helpers ───────────────────────────────────────────────
    static int ArgMax(Vector3 v) =>
        v.x >= v.y ? (v.x >= v.z ? 0 : 2) : (v.y >= v.z ? 1 : 2);
    static int ArgMin(Vector3 v) =>
        v.x <= v.y ? (v.x <= v.z ? 0 : 2) : (v.y <= v.z ? 1 : 2);
    static Vector3 SignedAxis(int idx, bool positive)
    {
        Vector3 v = Vector3.zero;
        v[idx] = positive ? 1f : -1f;
        return v;
    }

    static bool IsFinite(Vector3 value)
    {
        return float.IsFinite(value.x)
            && float.IsFinite(value.y)
            && float.IsFinite(value.z);
    }

    Vector2 GetDisplayWristNorm(PoseReceiver receiver, Side targetSide)
    {
        bool usePlayerRight = (targetSide == Side.Right) ^ mirrorX;
        Vector2 wrist = usePlayerRight ? receiver.rightWrist01 : receiver.leftWrist01;
        if (mirrorX) wrist.x = 1f - wrist.x;
        return wrist;
    }

    float ApplyBodyRelativeXMapping(float currentX, Vector2 leftDisplayNorm, Vector2 rightDisplayNorm)
    {
        float pairCenter = (leftDisplayNorm.x + rightDisplayNorm.x) * 0.5f;
        float centerOffset = pairCenter - 0.5f;
        float deadZone = Mathf.Max(0f, bodyCenterDeadZone);
        if (Mathf.Abs(centerOffset) <= deadZone)
            centerOffset = 0f;
        else
            centerOffset -= Mathf.Sign(centerOffset) * deadZone;

        float observedHalfSpan = Mathf.Abs(rightDisplayNorm.x - leftDisplayNorm.x) * 0.5f;
        float targetHalfSpan = Mathf.Clamp(
            observedHalfSpan * Mathf.Max(0.01f, bodySeparationGain),
            Mathf.Max(0.01f, minBodyHalfSpan01),
            Mathf.Max(minBodyHalfSpan01, maxBodyHalfSpan01));

        float spanDenominator = Mathf.Max(observedHalfSpan, 0.0001f);
        float relative = Mathf.Clamp((currentX - pairCenter) / spanDenominator, -1.35f, 1.35f);
        float mappedX = 0.5f + centerOffset * Mathf.Max(0f, bodyCenterFollow) + relative * targetHalfSpan;
        return Mathf.Clamp01(mappedX);
    }

    // ── ONSITE high-mount distortion compensation ────────────────────
    // Replaces the normalized input with a Z->Y compensated, shoulder-relative,
    // auto-ranged value. Designed for a Kinect mounted ~3m high at ~45° looking down,
    // where raising a hand mostly registers as Z (toward camera) instead of Y (up).
    Vector2 ApplyOnsiteCompensation(PoseReceiver rx, Vector2 norm)
    {
        // Pick the player-correct wrist using the same logic as GetDisplayWristNorm.
        bool usePlayerRight = (side == Side.Right) ^ mirrorX;
        float rawWristY = usePlayerRight ? rx.rightWristRawY : rx.leftWristRawY;
        float rawWristZ = usePlayerRight ? rx.rightWristZ    : rx.leftWristZ;
        float shoulderY = rx.shoulderRawY;

        // "Steal" the forward-reach (Z) and give it back to height (Y).
        // Body-relative: only how much higher than the shoulder the wrist is.
        float compensatedY = (rawWristY - shoulderY) + (rawWristZ * zToYCompensation);

        float finalY;
        if (_calibLocked)
        {
            // ★ Two-point calibrated mapping (most accurate):
            // hands-down anchor -> 0.0 (goal bottom), reach-up anchor -> 1.0 (goal top).
            finalY = Mathf.InverseLerp(_calibLowAnchor, _calibHighAnchor, compensatedY);
        }
        else if (autoRange)
        {
            // Dynamic range normalization (adult/child agnostic):
            // shoulder height -> 0.5 (goal middle), highest reach -> 1.0 (goal top).
            if (compensatedY > _autoRangeMaxReach)
                _autoRangeMaxReach = Mathf.Lerp(_autoRangeMaxReach, compensatedY, Mathf.Clamp01(autoRangeExpandLerp));

            float reachSpan = Mathf.Max(autoRangeMinReach, _autoRangeMaxReach);
            // 0 (at shoulder) -> 0.5 ; reachSpan (highest) -> 1.0 ; below shoulder -> toward 0.
            finalY = 0.5f + 0.5f * (compensatedY / reachSpan);
        }
        else
        {
            finalY = 0.5f + compensatedY * onsiteMultiplierY;
        }
        finalY += onsiteOffsetY;


        // ── Vertical range expander ──
        // Scale around 0.5 (shoulder height) so increasing onsiteVerticalReachScale
        // pushes the glove toward BOTH the goal top AND the floor, then shift overall.
        finalY = ((finalY - 0.5f) * onsiteVerticalReachScale) + 0.5f + verticalCenterShift;

        // X: amplify the already body-relative normalized X around centre, plus offset.
        float finalX = 0.5f + (norm.x - 0.5f) * onsiteMultiplierX + onsiteOffsetX;

        return new Vector2(Mathf.Clamp01(finalX), Mathf.Clamp01(finalY));

    }

    void MaintainWorldScale()

    {
        var parent = transform.parent;
        if (parent == null)
        {
            transform.localScale = _initialWorldScale;
            return;
        }

        Vector3 parentScale = parent.lossyScale;
        transform.localScale = new Vector3(
            SafeDivide(_initialWorldScale.x, parentScale.x),
            SafeDivide(_initialWorldScale.y, parentScale.y),
            SafeDivide(_initialWorldScale.z, parentScale.z));
    }

    static float SafeDivide(float value, float divisor)
    {
        if (!float.IsFinite(value))
            return 1f;
        if (!float.IsFinite(divisor) || Mathf.Abs(divisor) < 0.0001f)
            return 1f;
        return value / divisor;
    }

    bool TryMapViewportPointToGoalPlane(Vector2 norm, out Vector3 target)
    {
        target = default;

        if (_cam == null || goalCenter == null)
            return false;

        Vector3 planeNormal = (_cam.transform.position - goalCenter.position).normalized;
        if (planeNormal.sqrMagnitude < 0.0001f)
            planeNormal = -_cam.transform.forward;

        Plane goalPlane = new Plane(planeNormal, goalCenter.position);
        Vector3 viewportPoint = new Vector3(norm.x, 1f - norm.y, 0f);
        Ray ray = _cam.ViewportPointToRay(viewportPoint);
        if (!goalPlane.Raycast(ray, out float enter) || enter <= 0f)
            return false;

        target = ray.GetPoint(enter);
        return IsFinite(target);
    }

    // ── Hide parent cube mesh ────────────────────────────────────────
    void HideParentMesh()
    {
        var mr = GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;
    }

    // ─────────────────────────────────────────────────────────────────
    void Update()
    {
        if (_cam == null) _cam = Camera.main;
        if (_cam == null) return;

        // Lazy-resolve goalCenter reference (scene may load after Start)
        if (useGoalSpace && goalCenter == null)
        {
            var g = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER")
                  ?? GameObject.Find("GoalCenter");
            if (g != null) goalCenter = g.transform;
        }

        // ── Read normalised pose input (0..1 screen-space) ──
        Vector2 norm;
        bool havePose = false;
        var rx = PoseReceiver.Instance;
        
        if (forceMouseControl || (fallbackToMouse && (rx == null || !rx.isVisible)))
        {
            norm = new Vector2(
                Mathf.Clamp01(Input.mousePosition.x / Screen.width),
                Mathf.Clamp01(Input.mousePosition.y / Screen.height));
            // Mouse fallback should match Game View direction directly.
            // Do not apply mirrorX here; mirrorX is for camera/video driven pose input.
            norm.y = 1f - norm.y;
            havePose = true;
        }
        else if (rx != null && rx.isVisible)
        {
            Vector2 leftDisplayNorm = GetDisplayWristNorm(rx, Side.Left);
            Vector2 rightDisplayNorm = GetDisplayWristNorm(rx, Side.Right);
            norm = side == Side.Left ? leftDisplayNorm : rightDisplayNorm;

            if (useBodyRelativeXMapping)
            {
                norm.x = ApplyBodyRelativeXMapping(norm.x, leftDisplayNorm, rightDisplayNorm);
                // Important: once X has been remapped into a natural body-relative spacing,
                // do NOT stretch it again with the legacy horizontalGain or the gloves will
                // snap wide apart at Play start (for example the default 0.3 / 0.7 seed pose).
                norm.x = Mathf.Clamp01(norm.x);
            }
            else
            {
                norm.x = Mathf.Clamp01(0.5f + (norm.x - 0.5f) * horizontalGain);
            }

            norm.y = Mathf.Clamp01(0.5f + (norm.y - 0.5f) * verticalGain);
            if (spreadBoost > 0f)
                norm.x = (side == Side.Left)
                    ? Mathf.Clamp01(norm.x - spreadBoost)
                    : Mathf.Clamp01(norm.x + spreadBoost);

            // ── ONSITE high-mount (45° "高炒") distortion compensation ──
            // Kinect-only: replaces norm.x / norm.y with a Z->Y compensated,
            // shoulder-relative, auto-ranged value so adults & kids both reach the goal top.
            if (useOnsiteCalibration && rx.hasOnsiteRawJoints)
                norm = ApplyOnsiteCompensation(rx, norm);

            havePose = true;
        }
        else return;


        if (!havePose) return;

        // ── Map to world position ──
        // ★ ONSITE Goal Bounding Box direct mapping (simplest & most stable):
        // normalized 0~1 maps straight onto goal width/height. Skips viewport ray,
        // reachScale and trackingRangeMultiplier so the glove can't fly past the goal
        // edges. X auto-scales per body (bodyRelative), Y per player (two-point calib).
        if (useGoalBoundingBox && useGoalSpace && goalCenter != null)
        {
            // Optional axis flips (boundingBoxFlipX corrects left/right swapped gloves).
            float bx = boundingBoxFlipX ? (0.5f - norm.x) : (norm.x - 0.5f);
            float by = boundingBoxFlipY ? (0.5f - norm.y) : (norm.y - 0.5f);

            // 側邊 Y 補償 (抵消橫伸時手腕自然下降)
            by += sideReachYLift * Mathf.Abs(norm.x - 0.5f) * 2f;

            Vector3 boxTarget = new Vector3(
                goalCenter.position.x + bx * goalBoundsWidth,
                goalCenter.position.y + verticalCenter + by * goalBoundsHeight,
                goalCenter.position.z);


            // Keep the hand plane at the goal depth (same as legacy goalFrontOffset).
            if (_cam != null)
            {
                Vector3 toCam = (_cam.transform.position - goalCenter.position).normalized;
                if (toCam.sqrMagnitude > 0.001f)
                    boxTarget += toCam * goalFrontOffset;
            }

            if (clampToGoalBounds)
            {
                float hw = goalBoundsWidth * 0.5f;
                float hh = goalBoundsHeight * 0.5f;
                boxTarget.x = Mathf.Clamp(boxTarget.x, goalCenter.position.x - hw, goalCenter.position.x + hw);
                boxTarget.y = Mathf.Clamp(boxTarget.y,
                    goalCenter.position.y + verticalCenter - hh,
                    goalCenter.position.y + verticalCenter + hh);
            }

            // Smooth (same Vector3.Lerp pipeline as before).
            if (IsFinite(boxTarget))
            {
                if (!_hasOnsiteSmoothed) { _onsiteSmoothedPos = boxTarget; _hasOnsiteSmoothed = true; }
                _onsiteSmoothedPos = Vector3.Lerp(_onsiteSmoothedPos, boxTarget, Time.deltaTime * trackingSmoothing);
                transform.position = _onsiteSmoothedPos;
            }
        }
        else if (useGoalSpace && goalCenter != null)
        {
            float reachWidth = playWidth * Mathf.Max(0.1f, horizontalReachScale);

            float reachHeight = playHeight * Mathf.Max(0.1f, verticalReachScale);

            Vector3 target = goalCenter.position;
            bool mappedFromViewport = false;
            if (useCameraViewportGoalMapping)
            {
                mappedFromViewport = TryMapViewportPointToGoalPlane(norm, out target);
                if (mappedFromViewport)
                {
                    target.x = goalCenter.position.x + (target.x - goalCenter.position.x) * Mathf.Max(0.1f, horizontalReachScale);
                    target.y = goalCenter.position.y + verticalCenter + (target.y - goalCenter.position.y) * Mathf.Max(0.1f, verticalReachScale);
                }
            }

            if (!mappedFromViewport)
            {
                // Fallback to explicit play rectangle when viewport-plane mapping is unavailable.
                target = new Vector3(
                    goalCenter.position.x + (norm.x - 0.5f) * reachWidth,
                    goalCenter.position.y + verticalCenter + (0.5f - norm.y) * reachHeight,
                    goalCenter.position.z);
            }

            if (clampToPlayZone && !mappedFromViewport)
            {
                float halfWidth = reachWidth * 0.5f;
                float halfHeight = reachHeight * 0.5f;
                target.x = Mathf.Clamp(target.x, goalCenter.position.x - halfWidth, goalCenter.position.x + halfWidth);
                target.y = Mathf.Clamp(
                    target.y,
                    goalCenter.position.y + verticalCenter - halfHeight,
                    goalCenter.position.y + verticalCenter + halfHeight);
            }

            // Move the whole hand plane along the signed camera-to-goal direction.
            if (_cam != null)
            {
                Vector3 toCam = (_cam.transform.position - goalCenter.position).normalized;
                if (toCam.sqrMagnitude > 0.001f)
                    target += toCam * goalFrontOffset;
            }

            // trackingRangeMultiplier: scale displacement from goal center (X/Y only; Z = depth stays via goalFrontOffset)
            if (Mathf.Abs(trackingRangeMultiplier - 1f) > 0.001f)
            {
                Vector3 disp = target - goalCenter.position;
                disp.x *= trackingRangeMultiplier;
                disp.y *= trackingRangeMultiplier;
                target = goalCenter.position + disp;
            }

            // ── ONSITE: Vector3.Lerp smoothing to filter long-distance Kinect noise ──
            bool onsiteActive = useOnsiteCalibration && rx != null && rx.hasOnsiteRawJoints;
            if (onsiteActive && IsFinite(target))
            {
                if (!_hasOnsiteSmoothed)
                {
                    _onsiteSmoothedPos = target;
                    _hasOnsiteSmoothed = true;
                }
                _onsiteSmoothedPos = Vector3.Lerp(_onsiteSmoothedPos, target, Time.deltaTime * trackingSmoothing);
                target = _onsiteSmoothedPos;
            }
            else
            {
                _hasOnsiteSmoothed = false;
            }

            transform.position = target;
        }

        else
        {
            // Legacy screen-space mapping via camera unprojection
            Vector3 screenPos = new Vector3(norm.x * Screen.width,
                                            (1f - norm.y) * Screen.height, depthZ);
            Vector3 world = _cam.ScreenToWorldPoint(screenPos);
            transform.position = new Vector3(world.x, world.y, transform.position.z);
        }

        // ── Velocity tilt (only after auto-orient completes) ──
        if (!_baseReady || transform.childCount == 0) return;

        float dt = Time.deltaTime;
        if (dt <= Mathf.Epsilon)
        {
            _prevPos = transform.position;
            return;
        }

        Vector3 vel = (transform.position - _prevPos) / dt;
        _prevPos = transform.position;
        if (!IsFinite(vel)) vel = Vector3.zero;

        float tz = Mathf.Clamp(-vel.x * 2.5f, -maxTiltDeg, maxTiltDeg);
        float tx = Mathf.Clamp( vel.y * 2.0f, -maxTiltDeg * 0.7f, maxTiltDeg * 0.7f);
        _currentTilt.x = Mathf.Lerp(_currentTilt.x, tx, dt * tiltSpeed);
        _currentTilt.z = Mathf.Lerp(_currentTilt.z, tz, dt * tiltSpeed);

        // ── Wrist roll from forearm angle (elbow → wrist vector in image plane) ──
        float targetRoll = 0f;
        var rxr = PoseReceiver.Instance;
        if (useWristRoll && rxr != null && rxr.isVisible && rxr.hasElbows)
        {
            bool usePlayerRight = (side == Side.Right) ^ mirrorX;
            Vector2 wrist = usePlayerRight ? rxr.rightWrist01 : rxr.leftWrist01;
            Vector2 elbow = usePlayerRight ? rxr.rightElbow01 : rxr.leftElbow01;

            // Image-space forearm vector. MediaPipe Y axis is top→down; flip for screen-up.
            Vector2 dir = new Vector2(wrist.x - elbow.x, -(wrist.y - elbow.y));
            if (mirrorX) dir.x = -dir.x;

            if (dir.sqrMagnitude > 0.0005f)
            {
                // 0° = forearm points straight up (wrist above elbow, neutral pose).
                float angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                targetRoll = Mathf.Clamp(angle * wristRollGain, -wristRollMax, wristRollMax);
            }
        }
        _currentRoll = Mathf.Lerp(_currentRoll, targetRoll, dt * wristRollSpeed);

        if (!float.IsFinite(_currentTilt.x)) _currentTilt.x = 0f;
        if (!float.IsFinite(_currentTilt.z)) _currentTilt.z = 0f;
        if (!float.IsFinite(_currentRoll)) _currentRoll = 0f;

        // Child: scene-authored base + velocity tilt + visual rotation offset.
        var gloveChild = transform.GetChild(0);
        gloveChild.localRotation =
            _gloveBase * Quaternion.Euler(_currentTilt.x, 0f, _currentTilt.z)
            * Quaternion.Euler(visualRotationOffset);

        // Apply visual position offset on top of scene-authored child base position.
        gloveChild.localPosition = _childBasePos + visualPositionOffset;

        // Parent: scene-authored base, then roll AROUND camera-forward so it reads as
        // clockwise/anti-clockwise turn on screen regardless of model internal axes.
        // Compose roll on the LEFT so it acts in world space, preserving scene orientation.
        Vector3 rollAxis = (_cam != null) ? _cam.transform.forward : Vector3.forward;
        transform.rotation = Quaternion.AngleAxis(-_currentRoll, rollAxis) * _parentBase;
        MaintainWorldScale();
    }

    // ── Shift+R: wipe cached rotation ─────────────────────────────────
    void LateUpdate()
    {
        if (Input.GetKey(KeyCode.LeftShift) && Input.GetKeyDown(KeyCode.R))
        {
            PlayerPrefs.DeleteKey(PREF_X);
            PlayerPrefs.DeleteKey(PREF_Y);
            PlayerPrefs.DeleteKey(PREF_Z);
            PlayerPrefs.Save();
            Debug.Log("[HandFollow] Cache cleared — press Stop then Play to re-detect.");
        }

        // Hotkey: clear locked vertical calibration so the next round re-runs the guided
        // two-pose capture (場地調試用). Only the primary glove triggers the broadcast.
        if (side == Side.Right && Input.GetKeyDown(recalibrateKey))
        {
            foreach (var hand in ActiveHands)
                if (hand != null) hand.ResetCalibration();
            Debug.Log("[HandFollow] Vertical calibration cleared — will re-guide next round.");
        }
    }


    // ── Editor Tools: Right-click HandFollow component in Inspector ────
#if UNITY_EDITOR
    [ContextMenu("↺ 0. 重置手套 Transform (Reset Glove)")]
    void ResetGloveTransform()
    {
        if (transform.childCount == 0) { Debug.LogWarning("[HandFollow] No child found."); return; }
        var glove = transform.GetChild(0);
        UnityEditor.Undo.RecordObject(glove, "Reset Glove Transform");
        glove.localPosition = Vector3.zero;
        glove.localRotation = Quaternion.identity;
        UnityEditor.EditorUtility.SetDirty(glove);
        Debug.Log($"[HandFollow {side}] Glove transform reset to zero.");
    }

    [ContextMenu("✨ 1. 自動置中模型 (Auto Center Mesh)")]
    void AutoCenterMesh()
    {
        if (transform.childCount == 0) { Debug.LogWarning("[HandFollow] No child found."); return; }
        var glove = transform.GetChild(0);
        var renderer = glove.GetComponentInChildren<Renderer>();
        if (renderer == null) { Debug.LogWarning("[HandFollow] No Renderer found in child."); return; }
        UnityEditor.Undo.RecordObject(glove, "Auto Center Glove Mesh");
        // Convert world-space bounds center → parent local space
        // InverseTransformPoint handles Scale.X=-1 on mirrored left hand correctly
        Vector3 worldCenter = renderer.bounds.center;
        Vector3 localCenter = transform.InverseTransformPoint(worldCenter);
        glove.localPosition -= localCenter;
        UnityEditor.EditorUtility.SetDirty(glove);
        Debug.Log($"[HandFollow {side}] Auto-centered. Offset applied: {-localCenter}");
    }

    [ContextMenu("🔄 2. 旋轉手套 +90° Y (Rotate 90)")]
    void AutoRotate90()
    {
        if (transform.childCount == 0) { Debug.LogWarning("[HandFollow] No child found."); return; }
        var glove = transform.GetChild(0);
        UnityEditor.Undo.RecordObject(glove, "Rotate Glove 90");
        glove.localEulerAngles += new Vector3(0f, 90f, 0f);
        UnityEditor.EditorUtility.SetDirty(glove);
        Debug.Log($"[HandFollow {side}] Rotated +90° Y. Current localEulerAngles: {glove.localEulerAngles}");
    }
#endif
}
