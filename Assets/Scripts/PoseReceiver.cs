using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// Receives pose data from either the Python MediaPipe UDP server or Kinect v2 and exposes
/// normalized left/right wrist + elbow positions (0..1, origin top-left) for gameplay scripts.
/// </summary>
public class PoseReceiver : MonoBehaviour
{
    public enum PoseInputSource
    {
        Auto,
        Udp,
        KinectV2
    }

    public static PoseReceiver Instance { get; private set; }

    [Header("Input source")]
    public PoseInputSource inputSource = PoseInputSource.Auto;
    [Tooltip("Optional explicit BodySourceManager reference. If empty, PoseReceiver auto-finds one in scene.")]
    public BodySourceManager bodySourceManager;

    [Header("Network")]
    [Tooltip("UDP port the Python pose_server.py sends to. Must match --port.")]
    public int port = 5005;

    [Header("Kinect v2 mapping")]
    [Tooltip("Extra horizontal reach added beyond shoulder width when converting Kinect joints to normalized pose.")]
    [Range(0.05f, 0.8f)] public float kinectHorizontalPadding = 0.22f;
    [Tooltip("How far above the head the normalized play area starts.")]
    [Range(0f, 0.5f)] public float kinectTopPadding = 0.15f;
    [Tooltip("How far below the spine base the normalized play area extends.")]
    [Range(0f, 0.7f)] public float kinectBottomPadding = 0.20f;
    [Tooltip("Mirror Kinect X coordinates so the on-screen hands face the player naturally.")]
    public bool mirrorKinectHorizontal = false;
    [Tooltip("Swap left/right Kinect hands after mapping if the scene rig expects mirrored ownership.")]
    public bool swapKinectHands = false;
    [Tooltip("Maximum normalized Kinect movement allowed per frame before clamping to reduce sudden jumps.")]
    [Range(0.01f, 0.5f)] public float maxKinectStepPerFrame = 0.07f;

    [Header("Kinect live calibration")]
    [Tooltip("Allow runtime hotkeys for quickly calibrating Kinect mirror/swap behaviour in Play Mode.")]
    public bool enableCalibrationHotkeys = true;
    [Tooltip("Hotkey to toggle mirrorKinectHorizontal during Play Mode.")]
    public KeyCode toggleMirrorHotkey = KeyCode.F1;
    [Tooltip("Hotkey to toggle swapKinectHands during Play Mode.")]
    public KeyCode toggleSwapHandsHotkey = KeyCode.F2;
    [Tooltip("Hotkey to print the current Kinect calibration state and latest normalized hand values.")]
    public KeyCode logCalibrationHotkey = KeyCode.F3;
    [Tooltip("Continuously print Kinect wrist/elbow debug data at a throttled rate while Kinect is driving the pose.")]
    public bool logKinectHandDebug = false;
    [Tooltip("Minimum interval between continuous Kinect debug logs.")]
    [Range(0.05f, 2f)] public float debugLogInterval = 0.25f;

    [Header("Kinect motion stabilization")]
    [Tooltip("Base smoothing for Kinect-driven pose. Higher values are steadier but more delayed.")]
    [Range(0f, 1f)] public float smoothing = 0.88f;
    [Tooltip("Ignore tiny wrist/elbow movements smaller than this normalized distance to remove sensor shimmer.")]
    [Range(0f, 0.1f)] public float kinectJitterDeadZone = 0.015f;
    [Tooltip("If a Kinect sample jumps farther than this in one frame, clamp it as a suspicious spike.")]
    [Range(0.05f, 0.6f)] public float kinectTeleportDistance = 0.25f;

    [Header("Kinect close-hand stabilization")]
    [Tooltip("When both hands are close together, preserve the previous left/right ownership to reduce hand swapping jitter.")]
    public bool stabilizeCloseHands = true;
    [Tooltip("Normalized distance below which close-hand stabilization becomes active.")]
    [Range(0.02f, 0.4f)] public float closeHandsDistanceThreshold = 0.14f;
    [Tooltip("How much better the swapped-vs-direct assignment must be before ownership is changed while hands are close.")]
    [Range(0f, 0.1f)] public float closeHandsSwapBias = 0.02f;
    [Tooltip("Extra smoothing applied while the hands are close together.")]
    [Range(0f, 1f)] public float closeHandsExtraSmoothing = 0.95f;
    [Tooltip("Multiplier applied to maxKinectStepPerFrame while hands are close, reducing sudden swaps near overlaps.")]
    [Range(0.1f, 1f)] public float closeHandsStepMultiplier = 0.5f;

    [Header("Latest Pose (read-only)")]
    public Vector2 leftWrist01 = new Vector2(0.3f, 0.5f);
    public Vector2 rightWrist01 = new Vector2(0.7f, 0.5f);
    public Vector2 leftElbow01 = new Vector2(0.3f, 0.7f);
    public Vector2 rightElbow01 = new Vector2(0.7f, 0.7f);
    public bool hasElbows = false;
    public bool isVisible = false;
    public float lastPacketTime = 0f;

    UdpClient _udp;
    Thread _thread;
    volatile bool _running;

    volatile float _lx, _ly, _rx, _ry;
    volatile float _lex, _ley, _rex, _rey;
    volatile bool _vis, _hasElbow;
    volatile bool _hasNew;

    bool _warnedMissingKinectSupport;
    bool _loggedMissingBodySourceManager;
    bool _loggedNullKinectData;
    bool _loggedNoTrackedBody;
    bool _loggedFirstKinectPose;
    float _nextKinectDebugLogTime;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        if (UsesUdpTransport())
            StartUdpListener();
    }

    void StartUdpListener()
    {
        try
        {
            _udp = new UdpClient(port);
            _udp.Client.ReceiveTimeout = 500;
            _running = true;
            _thread = new Thread(ReceiveLoop) { IsBackground = true };
            _thread.Start();
            Debug.Log($"[PoseReceiver] Listening on udp://0.0.0.0:{port}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[PoseReceiver] Failed to bind port {port}: {e.Message}");
        }
    }

    bool UsesUdpTransport()
    {
        return inputSource == PoseInputSource.Auto || inputSource == PoseInputSource.Udp;
    }

    void ReceiveLoop()
    {
        var anyEP = new IPEndPoint(IPAddress.Any, 0);
        while (_running)
        {
            try
            {
                byte[] data = _udp.Receive(ref anyEP);
                string str = Encoding.UTF8.GetString(data).Trim();
                var parts = str.Split(',');
                if (parts.Length >= 5)
                {
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    _lx = float.Parse(parts[0], inv);
                    _ly = float.Parse(parts[1], inv);
                    _rx = float.Parse(parts[2], inv);
                    _ry = float.Parse(parts[3], inv);
                    _vis = parts[4].Trim() == "1";
                    if (parts.Length >= 9)
                    {
                        _lex = float.Parse(parts[5], inv);
                        _ley = float.Parse(parts[6], inv);
                        _rex = float.Parse(parts[7], inv);
                        _rey = float.Parse(parts[8], inv);
                        _hasElbow = true;
                    }
                    else
                    {
                        _hasElbow = false;
                    }

                    _hasNew = true;
                }
            }
            catch (SocketException)
            {
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PoseReceiver] " + e.Message);
            }
        }
    }

    void Update()
    {
        HandleCalibrationHotkeys();

        bool gotPose = false;

        if (inputSource == PoseInputSource.KinectV2)
        {
            gotPose = TryApplyKinectPose();
            if (!gotPose)
                isVisible = false;
        }
        else if (inputSource == PoseInputSource.Udp)
        {
            gotPose = ApplyUdpPose();
        }
        else
        {
            gotPose = TryApplyKinectPose();
            if (!gotPose)
                gotPose = ApplyUdpPose();
        }

        if (!gotPose && UsesUdpTransport() && Time.time - lastPacketTime > 2f)
            isVisible = false;
    }

    void HandleCalibrationHotkeys()
    {
        if (!enableCalibrationHotkeys)
            return;

        if (Input.GetKeyDown(toggleMirrorHotkey))
        {
            mirrorKinectHorizontal = !mirrorKinectHorizontal;
            LogCalibrationState("Toggled mirrorKinectHorizontal");
        }

        if (Input.GetKeyDown(toggleSwapHandsHotkey))
        {
            swapKinectHands = !swapKinectHands;
            LogCalibrationState("Toggled swapKinectHands");
        }

        if (Input.GetKeyDown(logCalibrationHotkey))
            LogCalibrationState("Manual calibration snapshot");
    }

    bool ApplyUdpPose()
    {
        if (!_hasNew)
            return false;

        _hasNew = false;
        ApplyPose(new Vector2(_lx, _ly), new Vector2(_rx, _ry), _vis,
            _hasElbow ? new Vector2(_lex, _ley) : (Vector2?)null,
            _hasElbow ? new Vector2(_rex, _rey) : (Vector2?)null);
        lastPacketTime = Time.time;
        return true;
    }

    void ApplyPose(Vector2 leftWrist, Vector2 rightWrist, bool visible, Vector2? leftElbow, Vector2? rightElbow, float? smoothingOverride = null)
    {
        float appliedSmoothing = Mathf.Clamp01(smoothingOverride ?? smoothing);

        leftWrist01 = Vector2.Lerp(leftWrist, leftWrist01, appliedSmoothing);
        rightWrist01 = Vector2.Lerp(rightWrist, rightWrist01, appliedSmoothing);

        if (leftElbow.HasValue && rightElbow.HasValue)
        {
            leftElbow01 = Vector2.Lerp(leftElbow.Value, leftElbow01, appliedSmoothing);
            rightElbow01 = Vector2.Lerp(rightElbow.Value, rightElbow01, appliedSmoothing);
            hasElbows = true;
        }
        else
        {
            hasElbows = false;
        }

        isVisible = visible;
    }

    bool TryResolveBodySourceManager()
    {
        if (bodySourceManager != null)
            return true;

        bodySourceManager = FindObjectOfType<BodySourceManager>();
        return bodySourceManager != null;
    }

    bool TryApplyKinectPose()
    {
#if KINECT_UNITY_PLUGIN
        if (!TryResolveBodySourceManager())
        {
            if (!_loggedMissingBodySourceManager)
            {
                Debug.LogWarning("[PoseReceiver] Kinect path active, but no BodySourceManager could be resolved.");
                _loggedMissingBodySourceManager = true;
            }

            return false;
        }

        var data = bodySourceManager.GetData();
        if (data == null)
        {
            if (!_loggedNullKinectData)
            {
                Debug.Log("[PoseReceiver] BodySourceManager resolved, but GetData() is still null.");
                _loggedNullKinectData = true;
            }

            return false;
        }

        Windows.Kinect.Body chosenBody = null;
        float nearestZ = float.MaxValue;
        foreach (var body in data)
        {
            if (body == null || !body.IsTracked)
                continue;

            var spine = body.Joints[Windows.Kinect.JointType.SpineShoulder];
            if (spine.TrackingState == Windows.Kinect.TrackingState.NotTracked)
                continue;

            if (spine.Position.Z < nearestZ)
            {
                nearestZ = spine.Position.Z;
                chosenBody = body;
            }
        }

        if (chosenBody == null)
        {
            if (!_loggedNoTrackedBody)
            {
                Debug.Log("[PoseReceiver] Kinect body data exists, but no tracked body is currently usable.");
                _loggedNoTrackedBody = true;
            }

            return false;
        }

        var joints = chosenBody.Joints;
        if (!TryGetTrackedJoint(joints, Windows.Kinect.JointType.WristLeft, out var wristLeft) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.WristRight, out var wristRight) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.ElbowLeft, out var elbowLeft) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.ElbowRight, out var elbowRight) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.ShoulderLeft, out var shoulderLeft) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.ShoulderRight, out var shoulderRight) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.Head, out var head) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.SpineBase, out var spineBase))
        {
            return false;
        }

        float centerX = (shoulderLeft.Position.X + shoulderRight.Position.X) * 0.5f;
        float shoulderSpan = Mathf.Abs(shoulderRight.Position.X - shoulderLeft.Position.X);
        float halfWidth = Mathf.Max(0.35f, shoulderSpan * 0.5f + kinectHorizontalPadding);
        float topY = head.Position.Y + kinectTopPadding;
        float bottomY = spineBase.Position.Y - kinectBottomPadding;
        if (topY <= bottomY)
            topY = bottomY + 0.5f;

        Vector2 leftWristNorm = ToNormalizedKinectPoint(wristLeft.Position.X, wristLeft.Position.Y, centerX, halfWidth, topY, bottomY);
        Vector2 rightWristNorm = ToNormalizedKinectPoint(wristRight.Position.X, wristRight.Position.Y, centerX, halfWidth, topY, bottomY);
        Vector2 leftElbowNorm = ToNormalizedKinectPoint(elbowLeft.Position.X, elbowLeft.Position.Y, centerX, halfWidth, topY, bottomY);
        Vector2 rightElbowNorm = ToNormalizedKinectPoint(elbowRight.Position.X, elbowRight.Position.Y, centerX, halfWidth, topY, bottomY);

        ApplyKinectCalibration(ref leftWristNorm, ref rightWristNorm, ref leftElbowNorm, ref rightElbowNorm);

        bool handsAreClose = AreHandsClose(leftWristNorm, rightWristNorm);
        if (handsAreClose)
            StabilizeCloseHands(ref leftWristNorm, ref rightWristNorm, ref leftElbowNorm, ref rightElbowNorm);

        float stepMultiplier = handsAreClose ? Mathf.Clamp(closeHandsStepMultiplier, 0.1f, 1f) : 1f;
        ClampKinectStep(ref leftWristNorm, leftWrist01, stepMultiplier);
        ClampKinectStep(ref rightWristNorm, rightWrist01, stepMultiplier);
        ClampKinectStep(ref leftElbowNorm, leftElbow01, stepMultiplier);
        ClampKinectStep(ref rightElbowNorm, rightElbow01, stepMultiplier);

        float appliedSmoothing = handsAreClose
            ? Mathf.Max(smoothing, closeHandsExtraSmoothing)
            : smoothing;

        ApplyPose(leftWristNorm, rightWristNorm, true, leftElbowNorm, rightElbowNorm, appliedSmoothing);
        lastPacketTime = Time.time;

        if (logKinectHandDebug && Time.time >= _nextKinectDebugLogTime)
        {
            _nextKinectDebugLogTime = Time.time + Mathf.Max(0.05f, debugLogInterval);
            Debug.Log(
                $"[PoseReceiver] Kinect debug | mirror={mirrorKinectHorizontal} swap={swapKinectHands} " +
                $"| leftWrist={leftWristNorm} rightWrist={rightWristNorm} leftElbow={leftElbowNorm} rightElbow={rightElbowNorm}");
        }

        if (!_loggedFirstKinectPose)
        {
            Debug.Log($"[PoseReceiver] First Kinect pose applied. left={leftWrist01} right={rightWrist01}");
            LogCalibrationState("Initial Kinect calibration state");
            _loggedFirstKinectPose = true;
        }

        return true;
#else
        if ((inputSource == PoseInputSource.KinectV2 || inputSource == PoseInputSource.Auto) && !_warnedMissingKinectSupport)
        {
            Debug.LogWarning("[PoseReceiver] Kinect v2 selected, but KINECT_UNITY_PLUGIN is not enabled. Falling back to UDP if available.");
            _warnedMissingKinectSupport = true;
        }

        return false;
#endif
    }

#if KINECT_UNITY_PLUGIN
    static bool TryGetTrackedJoint(System.Collections.Generic.IReadOnlyDictionary<Windows.Kinect.JointType, Windows.Kinect.Joint> joints, Windows.Kinect.JointType jointType, out Windows.Kinect.Joint joint)
    {
        if (!joints.TryGetValue(jointType, out joint))
            return false;

        return joint.TrackingState != Windows.Kinect.TrackingState.NotTracked;
    }
#endif

    void ApplyKinectCalibration(ref Vector2 leftWrist, ref Vector2 rightWrist, ref Vector2 leftElbow, ref Vector2 rightElbow)
    {
        if (mirrorKinectHorizontal)
        {
            leftWrist.x = 1f - leftWrist.x;
            rightWrist.x = 1f - rightWrist.x;
            leftElbow.x = 1f - leftElbow.x;
            rightElbow.x = 1f - rightElbow.x;
        }

        if (swapKinectHands)
        {
            Swap(ref leftWrist, ref rightWrist);
            Swap(ref leftElbow, ref rightElbow);
        }
    }

    bool AreHandsClose(Vector2 leftWrist, Vector2 rightWrist)
    {
        return Vector2.Distance(leftWrist, rightWrist) < Mathf.Max(0f, closeHandsDistanceThreshold);
    }

    void StabilizeCloseHands(ref Vector2 leftWrist, ref Vector2 rightWrist, ref Vector2 leftElbow, ref Vector2 rightElbow)
    {
        if (!stabilizeCloseHands) return;

        Vector2 wristMid = (leftWrist + rightWrist) * 0.5f;
        Vector2 elbowMid = (leftElbow + rightElbow) * 0.5f;

        leftWrist = Vector2.Lerp(leftWrist, wristMid, 0.5f);
        rightWrist = Vector2.Lerp(rightWrist, wristMid, 0.5f);
        leftElbow = Vector2.Lerp(leftElbow, elbowMid, 0.5f);
        rightElbow = Vector2.Lerp(rightElbow, elbowMid, 0.5f);
    }

    void ClampKinectStep(ref Vector2 current, Vector2 previous, float stepMultiplier = 1f)
    {
        float effectiveMultiplier = Mathf.Clamp(stepMultiplier, 0.1f, 1f);
        float maxStep = Mathf.Max(0.01f, maxKinectStepPerFrame * effectiveMultiplier);
        float teleportDistance = Mathf.Max(maxStep, kinectTeleportDistance);
        Vector2 delta = current - previous;
        float deltaMagnitude = delta.magnitude;

        if (deltaMagnitude <= Mathf.Max(0f, kinectJitterDeadZone))
        {
            current = previous;
            return;
        }

        if (deltaMagnitude > teleportDistance)
        {
            current = previous + delta.normalized * maxStep;
            return;
        }

        if (deltaMagnitude > maxStep)
            current = previous + delta.normalized * maxStep;
    }

    void LogCalibrationState(string reason)
    {
        Debug.Log(
            $"[PoseReceiver] {reason} | inputSource={inputSource} mirror={mirrorKinectHorizontal} swap={swapKinectHands} " +
            $"| leftWrist01={leftWrist01} rightWrist01={rightWrist01} leftElbow01={leftElbow01} rightElbow01={rightElbow01} " +
            $"| hotkeys(F1/F2/F3)={toggleMirrorHotkey}/{toggleSwapHandsHotkey}/{logCalibrationHotkey}");
    }

    static void Swap(ref Vector2 a, ref Vector2 b)
    {
        Vector2 temp = a;
        a = b;
        b = temp;
    }

    Vector2 ToNormalizedKinectPoint(float x, float y, float centerX, float halfWidth, float topY, float bottomY)
    {
        float nx = Mathf.InverseLerp(centerX - halfWidth, centerX + halfWidth, x);
        float ny = Mathf.InverseLerp(topY, bottomY, y);
        return new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
    }

    void OnDestroy()
    {
        _running = false;
        try { _udp?.Close(); } catch { }
        try { _thread?.Join(500); } catch { }
        if (Instance == this) Instance = null;
    }

    /// <summary>Convert normalized (0..1) pose coord to Unity screen position (pixels).</summary>
    public Vector3 ToScreen(Vector2 norm01, float z = 2f)
    {
        float sx = norm01.x * Screen.width;
        float sy = (1f - norm01.y) * Screen.height;
        return new Vector3(sx, sy, z);
    }
}
