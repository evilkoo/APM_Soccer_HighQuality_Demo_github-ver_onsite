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

    // PlayerPrefs (shared, both hands use the same rotation + per-hand scale)
    const string PREF_X = "GloveRot_X";
    const string PREF_Y = "GloveRot_Y";
    const string PREF_Z = "GloveRot_Z";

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
            havePose = true;
        }
        else return;

        if (!havePose) return;

        // ── Map to world position ──
        if (useGoalSpace && goalCenter != null)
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
