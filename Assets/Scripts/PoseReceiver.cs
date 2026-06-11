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

    public enum StartupCalibrationState
    {
        Idle,
        Sampling,
        Complete,
        Failed
    }

    public static PoseReceiver Instance { get; private set; }

    [Header("Auto-config lock")]
    [Tooltip(
        "When TRUE:\n" +
        "  • AutoBootstrap will NOT overwrite your tuning on Play.\n" +
        "  • Kinect startup calibration will NOT overwrite stabilization values\n" +
        "    (maxKinectStepPerFrame / kinectJitterDeadZone / kinectTeleportDistance).\n\n" +
        "Set to TRUE by clicking 'Lock Values Now' in the Inspector, or by using\n" +
        "'Apply PoseReceiver Play Mode Values' and stopping Play Mode.\n\n" +
        "Untick to let AutoBootstrap / calibration re-apply built-in defaults.")]
    public bool autoConfigured = false;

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

    [Header("Kinect startup calibration")]
    [Tooltip("When Kinect drives the pose, run a short sample pass before the round starts and auto-fit the player's body to the gameplay area.")]
    public bool enableStartupCalibration = true;
    [Tooltip("Use the real venue geometry as the calibration baseline: Kinect mounted above the 6m x 3.5m LED wall, tilted down toward the player zone.")]
    public bool useLedWallMountCalibrationBase = true;
    [Tooltip("Physical LED wall width in meters.")]
    [Range(1f, 20f)] public float ledWallWidthMeters = 6.0f;
    [Tooltip("Physical LED wall height in meters.")]
    [Range(1f, 10f)] public float ledWallHeightMeters = 3.5f;
    [Tooltip("Kinect mounting height above the floor in meters.")]
    [Range(1f, 6f)] public float kinectMountHeightMeters = 3.5f;
    [Tooltip("Nearest ground distance from the LED wall/Kinect projection where the player is expected to stand.")]
    [Range(0.5f, 5f)] public float playerUseDistanceMinMeters = 1.8f;
    [Tooltip("Farthest ground distance from the LED wall/Kinect projection where the player is expected to stand.")]
    [Range(0.5f, 5f)] public float playerUseDistanceMaxMeters = 2.0f;
    [Tooltip("Preferred center distance of the player zone in meters. Used for status feedback and as a fallback when venue mode is off.")]
    [Range(0.8f, 4f)] public float targetPlayerDistanceMeters = 1.9f;
    [Tooltip("Allowed distance error before UI warns the player to step forward/back when venue mode is off.")]
    [Range(0.05f, 1.5f)] public float distanceToleranceMeters = 0.45f;
    [Tooltip("Camera tilt angle in degrees when not auto-derived from mount height and player zone. Positive values tilt downward.")]
    [Range(0f, 75f)] public float kinectDownTiltDegrees = 60f;
    [Tooltip("If enabled, derive the expected downward tilt from mount height and the player zone center distance.")]
    public bool autoEstimateDownTilt = true;
    [Tooltip("Blend between pure sampled player bounds and the LED wall venue baseline. Higher values keep more real-world venue geometry.")]
    [Range(0f, 1f)] public float venueBaseBlend = 0.6f;
    [Tooltip("How long to sample Kinect body data before locking calibration.")]
    [Range(0.5f, 4f)] public float calibrationDuration = 1.6f;
    [Tooltip("Minimum valid Kinect samples required to complete startup calibration.")]
    [Range(10, 240)] public int calibrationMinSamples = 45;
    [Tooltip("Extra width added beyond the sampled hand/shoulder span.")]
    [Range(0f, 0.4f)] public float calibrationHorizontalMargin = 0.12f;
    [Tooltip("Extra height added above the highest sampled hand/head point.")]
    [Range(0f, 0.3f)] public float calibrationTopMargin = 0.08f;
    [Tooltip("Extra height added below the sampled spine base.")]
    [Range(0f, 0.4f)] public float calibrationBottomMargin = 0.12f;
    [Tooltip("If enabled, use the sampled body bounds instead of the generic shoulder-width mapping.")]
    public bool autoApplyCalibratedBounds = true;
    [Tooltip("If enabled, derive dead zone and step limits from the player's measured jitter.")]
    public bool autoTuneStabilizationFromCalibration = true;
    [Range(1f, 4f)] public float calibrationDeadZoneMultiplier = 1.8f;
    [Range(2f, 10f)] public float calibrationMaxStepMultiplier = 5f;
    [Range(4f, 20f)] public float calibrationTeleportMultiplier = 10f;

    [Header("Adaptive reach calibration")]
    [Tooltip("Use startup calibration samples to remap the player's actual hand reach into the full gameplay area.")]
    public bool enableAdaptiveReachCalibration = true;
    [Tooltip("Keep expanding the calibrated reach window during Play Mode if the player stretches farther than the startup sample.")]
    public bool adaptiveReachLiveExpansion = true;
    [Tooltip("Extra horizontal margin added to the calibrated reach range.")]
    [Range(0f, 0.3f)] public float adaptiveReachHorizontalMargin = 0.05f;
    [Tooltip("Extra normalized room added above the highest calibrated hand reach.")]
    [Range(0f, 0.3f)] public float adaptiveReachTopMargin = 0.04f;
    [Tooltip("Extra normalized room added below the lowest calibrated hand reach.")]
    [Range(0f, 0.3f)] public float adaptiveReachBottomMargin = 0.06f;
    [Tooltip("Minimum normalized width preserved after adaptive reach calibration.")]
    [Range(0.1f, 1f)] public float adaptiveReachMinWidth = 0.45f;
    [Tooltip("Minimum normalized height preserved after adaptive reach calibration.")]
    [Range(0.1f, 1f)] public float adaptiveReachMinHeight = 0.55f;
    [Tooltip("How quickly runtime reach bounds expand toward newly observed extremes.")]
    [Range(0.01f, 1f)] public float adaptiveReachExpansionLerp = 0.35f;
    [Header("Adaptive reach — no-calibration seed")]
    [Tooltip("Initial conservative reach window used when running WITHOUT startup calibration. " +
             "Assumes a small player (short arms) so gloves start near centre, then expands as the player reaches out. " +
             "X: how far left/right the seed window covers (normalized). Y: how far up/down.")]
    [Range(0.2f, 0.9f)] public float seedReachWidth = 0.5f;
    [Range(0.2f, 0.95f)] public float seedReachHeight = 0.65f;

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

    // ── ONSITE high-mount distortion compensation data (read-only) ──────────
    // Camera-space raw joint data exposed for HandFollow's onsite Z->Y compensation
    // and adult/child body-relative mapping. Only populated when Kinect drives the pose.
    [Header("ONSITE Kinect raw joints (read-only)")]
    [Tooltip("True when the raw camera-space joint data below is valid (Kinect mode only).")]
    public bool hasOnsiteRawJoints = false;
    [Tooltip("Camera-space depth (Z, metres) of the left/right wrist. Larger = farther from Kinect.")]
    public float leftWristZ = 0f;
    public float rightWristZ = 0f;
    [Tooltip("Camera-space vertical height (Y, metres) of the left/right wrist.")]
    public float leftWristRawY = 0f;
    public float rightWristRawY = 0f;
    [Tooltip("Camera-space vertical height (Y, metres) of the SpineShoulder joint — the body-relative reference.")]
    public float shoulderRawY = 0f;



    [Header("Startup calibration status (read-only)")]
    public StartupCalibrationState calibrationState = StartupCalibrationState.Idle;
    [Range(0f, 1f)] public float calibrationProgress01 = 0f;
    public int calibrationCollectedSamples = 0;
    public float measuredPlayerDistanceMeters = 0f;
    public float measuredPlayerGroundDistanceMeters = 0f;
    public bool isPlayerDistanceAcceptable = false;
    public float estimatedKinectDownTiltDegrees = 0f;
    public float calibratedBodyCenterX = 0f;
    public float calibratedHalfWidthMeters = 0.6f;
    public float calibratedTopY = 1.8f;
    public float calibratedBottomY = 0.4f;
    public float measuredKinectJitter = 0.01f;
    public float calibratedReachMinX = 0f;
    public float calibratedReachMaxX = 1f;
    public float calibratedReachMinY = 0f;
    public float calibratedReachMaxY = 1f;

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

    float _calibrationStartedAt;
    float _sumCalibrationCenterX;
    float _sumCalibrationHalfWidth;
    float _sumCalibrationTopY;
    float _sumCalibrationBottomY;
    float _sumCalibrationDistance;
    float _sumCalibrationShoulderY;
    float _sumCalibrationJitter;
    Vector2 _prevCalibrationLeftWrist;
    Vector2 _prevCalibrationRightWrist;
    bool _hasPrevCalibrationWrists;
    float _calibrationReachMinX = 1f;
    float _calibrationReachMaxX = 0f;
    float _calibrationReachMinY = 1f;
    float _calibrationReachMaxY = 0f;
    float _runtimeReachMinX = 0f;
    float _runtimeReachMaxX = 1f;
    float _runtimeReachMinY = 0f;
    float _runtimeReachMaxY = 1f;
    bool _adaptiveReachSeeded = false;

    public bool IsCalibrationRunning => calibrationState == StartupCalibrationState.Sampling;
    public bool IsCalibrationComplete => calibrationState == StartupCalibrationState.Complete;
    public bool IsCalibrationFailed => calibrationState == StartupCalibrationState.Failed;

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

    public bool ShouldRunStartupCalibration()
    {
#if KINECT_UNITY_PLUGIN
        if (!enableStartupCalibration)
            return false;

        if (inputSource == PoseInputSource.Udp)
            return false;

        if (inputSource == PoseInputSource.Auto && !TryResolveBodySourceManager())
            return false;

        return true;
#else
        return false;
#endif
    }

    public void BeginStartupCalibration()
    {
        if (!ShouldRunStartupCalibration())
            return;

        calibrationState = StartupCalibrationState.Sampling;
        calibrationProgress01 = 0f;
        calibrationCollectedSamples = 0;
        measuredPlayerDistanceMeters = 0f;
        measuredPlayerGroundDistanceMeters = 0f;
        isPlayerDistanceAcceptable = false;
        estimatedKinectDownTiltDegrees = GetExpectedDownTiltDegrees();
        measuredKinectJitter = Mathf.Max(0.001f, measuredKinectJitter);

        _calibrationStartedAt = Time.time;
        _sumCalibrationCenterX = 0f;
        _sumCalibrationHalfWidth = 0f;
        _sumCalibrationTopY = 0f;
        _sumCalibrationBottomY = 0f;
        _sumCalibrationDistance = 0f;
        _sumCalibrationShoulderY = 0f;
        _sumCalibrationJitter = 0f;
        _hasPrevCalibrationWrists = false;
        _calibrationReachMinX = 1f;
        _calibrationReachMaxX = 0f;
        _calibrationReachMinY = 1f;
        _calibrationReachMaxY = 0f;
        ResetRuntimeAdaptiveReach();

        Debug.Log("[PoseReceiver] Startup calibration started.");
    }

    void FailStartupCalibration(string reason)
    {
        calibrationState = StartupCalibrationState.Failed;
        calibrationProgress01 = 0f;
        Debug.LogWarning($"[PoseReceiver] Startup calibration failed: {reason}");
    }

    void CompleteStartupCalibration()
    {
        if (calibrationCollectedSamples <= 0)
        {
            FailStartupCalibration("No valid samples were captured.");
            return;
        }

        float inv = 1f / calibrationCollectedSamples;
        calibratedBodyCenterX = _sumCalibrationCenterX * inv;
        calibratedHalfWidthMeters = Mathf.Max(0.35f, _sumCalibrationHalfWidth * inv);
        calibratedTopY = _sumCalibrationTopY * inv;
        calibratedBottomY = _sumCalibrationBottomY * inv;
        measuredPlayerDistanceMeters = _sumCalibrationDistance * inv;
        float measuredPlayerShoulderY = _sumCalibrationShoulderY * inv;
        estimatedKinectDownTiltDegrees = GetExpectedDownTiltDegrees();
        measuredPlayerGroundDistanceMeters = EstimateGroundDistanceMeters(measuredPlayerShoulderY, measuredPlayerDistanceMeters, estimatedKinectDownTiltDegrees);
        measuredKinectJitter = Mathf.Max(0.001f, _sumCalibrationJitter * inv);
        isPlayerDistanceAcceptable = IsPlayerDistanceWithinCalibrationZone(measuredPlayerDistanceMeters, measuredPlayerGroundDistanceMeters);

        float blendedVenueHalfWidth = Mathf.Max(0.35f, ledWallWidthMeters * 0.5f * 0.35f);
        float blendedVenueTopY = Mathf.Lerp(calibratedBottomY + 0.8f, kinectMountHeightMeters - calibrationTopMargin, 0.35f);
        float blend = useLedWallMountCalibrationBase ? Mathf.Clamp01(venueBaseBlend) : 0f;
        if (blend > 0f)
        {
            calibratedHalfWidthMeters = Mathf.Lerp(calibratedHalfWidthMeters, blendedVenueHalfWidth, blend);
            calibratedTopY = Mathf.Lerp(calibratedTopY, blendedVenueTopY, blend * 0.5f);
        }

        // autoConfigured = true means the user has manually locked stabilization values;
        // skip auto-tune so maxKinectStepPerFrame / jitterDeadZone are never overwritten.
        if (autoTuneStabilizationFromCalibration && !autoConfigured)
        {
            kinectJitterDeadZone   = Mathf.Clamp(measuredKinectJitter * calibrationDeadZoneMultiplier,   0.002f, 0.08f);
            maxKinectStepPerFrame  = Mathf.Clamp(measuredKinectJitter * calibrationMaxStepMultiplier,    0.02f,  0.25f);
            kinectTeleportDistance = Mathf.Clamp(measuredKinectJitter * calibrationTeleportMultiplier,   maxKinectStepPerFrame, 0.45f);
            Debug.Log($"[PoseReceiver] Calibration auto-tuned stabilization: step={maxKinectStepPerFrame:F4} deadZone={kinectJitterDeadZone:F4}");
        }
        else if (autoConfigured)
        {
            Debug.Log("[PoseReceiver] autoConfigured=true — stabilization values kept as manually set.");
        }

        if (enableAdaptiveReachCalibration)
        {
            calibratedReachMinX = _calibrationReachMinX;
            calibratedReachMaxX = _calibrationReachMaxX;
            calibratedReachMinY = _calibrationReachMinY;
            calibratedReachMaxY = _calibrationReachMaxY;

            ExpandReachRange(
                ref calibratedReachMinX,
                ref calibratedReachMaxX,
                Mathf.Max(0f, adaptiveReachHorizontalMargin),
                Mathf.Max(0.1f, adaptiveReachMinWidth));

            calibratedReachMinY = Mathf.Clamp01(calibratedReachMinY - Mathf.Max(0f, adaptiveReachTopMargin));
            calibratedReachMaxY = Mathf.Clamp01(calibratedReachMaxY + Mathf.Max(0f, adaptiveReachBottomMargin));
            ExpandReachRange(
                ref calibratedReachMinY,
                ref calibratedReachMaxY,
                0f,
                Mathf.Max(0.1f, adaptiveReachMinHeight));

            ResetRuntimeAdaptiveReach();
        }
        else
        {
            calibratedReachMinX = 0f;
            calibratedReachMaxX = 1f;
            calibratedReachMinY = 0f;
            calibratedReachMaxY = 1f;
            ResetRuntimeAdaptiveReach();
        }

        calibrationState = StartupCalibrationState.Complete;
        calibrationProgress01 = 1f;

        Debug.Log(
            $"[PoseReceiver] Startup calibration complete. samples={calibrationCollectedSamples} " +
            $"distance={measuredPlayerDistanceMeters:F2}m ground={measuredPlayerGroundDistanceMeters:F2}m acceptable={isPlayerDistanceAcceptable} tilt={estimatedKinectDownTiltDegrees:F1}deg " +
            $"centerX={calibratedBodyCenterX:F3} halfWidth={calibratedHalfWidthMeters:F3} " +
            $"topY={calibratedTopY:F3} bottomY={calibratedBottomY:F3} jitter={measuredKinectJitter:F4}");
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

        if (IsCalibrationRunning)
        {
            calibrationProgress01 = calibrationDuration > 0f
                ? Mathf.Clamp01((Time.time - _calibrationStartedAt) / calibrationDuration)
                : 0f;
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
        // UDP / MediaPipe carries no camera-space depth; onsite Z->Y compensation is Kinect-only.
        hasOnsiteRawJoints = false;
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
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.SpineBase, out var spineBase) ||
            !TryGetTrackedJoint(joints, Windows.Kinect.JointType.SpineShoulder, out var spineShoulder))
        {
            return false;
        }

        float liveCenterX = (shoulderLeft.Position.X + shoulderRight.Position.X) * 0.5f;
        float shoulderSpan = Mathf.Abs(shoulderRight.Position.X - shoulderLeft.Position.X);
        float liveHalfWidth = Mathf.Max(0.35f, shoulderSpan * 0.5f + kinectHorizontalPadding);
        float highestTrackedY = Mathf.Max(
            head.Position.Y,
            Mathf.Max(wristLeft.Position.Y, wristRight.Position.Y),
            Mathf.Max(elbowLeft.Position.Y, elbowRight.Position.Y));
        float liveTopY = highestTrackedY + kinectTopPadding;
        float liveBottomY = spineBase.Position.Y - kinectBottomPadding;
        if (liveTopY <= liveBottomY)
            liveTopY = liveBottomY + 0.5f;

        // ── ONSITE: expose raw camera-space joint data for HandFollow Z->Y compensation ──
        // These are the player's real left/right wrists as Kinect labels them (pre mirror/swap).
        // HandFollow re-selects the correct one using the same usePlayerRight logic.
        leftWristRawY = wristLeft.Position.Y;
        rightWristRawY = wristRight.Position.Y;
        leftWristZ = wristLeft.Position.Z;
        rightWristZ = wristRight.Position.Z;
        shoulderRawY = spineShoulder.Position.Y;
        hasOnsiteRawJoints = true;


        if (IsCalibrationRunning)
        {
            CollectCalibrationSample(
                liveCenterX,
                shoulderSpan,
                highestTrackedY,
                spineBase.Position.Y,
                spineShoulder.Position.Y,
                spineShoulder.Position.Z,
                wristLeft.Position.X,
                wristLeft.Position.Y,
                wristRight.Position.X,
                wristRight.Position.Y);
        }

        float centerX = liveCenterX;
        float halfWidth = liveHalfWidth;
        float topY = liveTopY;
        float bottomY = liveBottomY;

        if (autoApplyCalibratedBounds && IsCalibrationComplete)
        {
            centerX = calibratedBodyCenterX;
            halfWidth = Mathf.Max(0.35f, calibratedHalfWidthMeters);
            topY = calibratedTopY;
            bottomY = calibratedBottomY;
        }

        Vector2 leftWristNorm = ToNormalizedKinectPoint(wristLeft.Position.X, wristLeft.Position.Y, centerX, halfWidth, topY, bottomY);
        Vector2 rightWristNorm = ToNormalizedKinectPoint(wristRight.Position.X, wristRight.Position.Y, centerX, halfWidth, topY, bottomY);
        Vector2 leftElbowNorm = ToNormalizedKinectPoint(elbowLeft.Position.X, elbowLeft.Position.Y, centerX, halfWidth, topY, bottomY);
        Vector2 rightElbowNorm = ToNormalizedKinectPoint(elbowRight.Position.X, elbowRight.Position.Y, centerX, halfWidth, topY, bottomY);

        // Adaptive reach now works WITHOUT startup calibration.
        // First Kinect frame seeds a conservative reach window so hands-down does
        // not push gloves to the goal edges; the window then expands as the player
        // reaches out (auto-fits big adults and small kids without a calibration pass).
        if (enableAdaptiveReachCalibration)
        {
            if (!_adaptiveReachSeeded && !IsCalibrationComplete)
                SeedConservativeAdaptiveReach();

            UpdateRuntimeAdaptiveReach(leftWristNorm, rightWristNorm);
            leftWristNorm = RemapAdaptiveReach(leftWristNorm);
            rightWristNorm = RemapAdaptiveReach(rightWristNorm);
            leftElbowNorm = RemapAdaptiveReach(leftElbowNorm);
            rightElbowNorm = RemapAdaptiveReach(rightElbowNorm);
        }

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
    void CollectCalibrationSample(
        float centerX,
        float shoulderSpan,
        float highestTrackedY,
        float spineBaseY,
        float spineShoulderY,
        float playerDistanceMeters,
        float leftWristX,
        float leftWristY,
        float rightWristX,
        float rightWristY)
    {
        if (!IsCalibrationRunning)
            return;

        calibrationCollectedSamples++;
        calibrationProgress01 = calibrationDuration > 0f
            ? Mathf.Clamp01((Time.time - _calibrationStartedAt) / calibrationDuration)
            : 0f;

        float sampledHalfWidth = Mathf.Max(
            0.35f,
            Mathf.Max(
                shoulderSpan * 0.5f + calibrationHorizontalMargin,
                Mathf.Max(Mathf.Abs(leftWristX - centerX), Mathf.Abs(rightWristX - centerX)) + calibrationHorizontalMargin));
        float sampledTopY = highestTrackedY + calibrationTopMargin;
        float sampledBottomY = spineBaseY - calibrationBottomMargin;
        if (sampledTopY <= sampledBottomY)
            sampledTopY = sampledBottomY + 0.5f;

        _sumCalibrationCenterX += centerX;
        _sumCalibrationHalfWidth += sampledHalfWidth;
        _sumCalibrationTopY += sampledTopY;
        _sumCalibrationBottomY += sampledBottomY;
        _sumCalibrationDistance += playerDistanceMeters;
        _sumCalibrationShoulderY += spineShoulderY;

        Vector2 leftNorm = ToNormalizedKinectPoint(leftWristX, leftWristY, centerX, sampledHalfWidth, sampledTopY, sampledBottomY);
        Vector2 rightNorm = ToNormalizedKinectPoint(rightWristX, rightWristY, centerX, sampledHalfWidth, sampledTopY, sampledBottomY);
        AccumulateReach(leftNorm);
        AccumulateReach(rightNorm);

        if (_hasPrevCalibrationWrists)
        {
            float wristJitter = 0.5f * (
                Vector2.Distance(leftNorm, _prevCalibrationLeftWrist) +
                Vector2.Distance(rightNorm, _prevCalibrationRightWrist));
            _sumCalibrationJitter += wristJitter;
        }

        _prevCalibrationLeftWrist = leftNorm;
        _prevCalibrationRightWrist = rightNorm;
        _hasPrevCalibrationWrists = true;
        measuredPlayerDistanceMeters = playerDistanceMeters;
        estimatedKinectDownTiltDegrees = GetExpectedDownTiltDegrees();
        measuredPlayerGroundDistanceMeters = EstimateGroundDistanceMeters(spineShoulderY, playerDistanceMeters, estimatedKinectDownTiltDegrees);
        isPlayerDistanceAcceptable = IsPlayerDistanceWithinCalibrationZone(playerDistanceMeters, measuredPlayerGroundDistanceMeters);

        if (Time.time - _calibrationStartedAt < calibrationDuration)
            return;

        if (calibrationCollectedSamples < Mathf.Max(1, calibrationMinSamples))
        {
            FailStartupCalibration($"Only {calibrationCollectedSamples} samples collected; need at least {calibrationMinSamples}.");
            return;
        }

        CompleteStartupCalibration();
    }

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
        if (!stabilizeCloseHands)
            return;

        float directCost = Vector2.Distance(leftWrist, leftWrist01) + Vector2.Distance(rightWrist, rightWrist01);
        float swappedCost = Vector2.Distance(leftWrist, rightWrist01) + Vector2.Distance(rightWrist, leftWrist01);

        if (swappedCost + Mathf.Max(0f, closeHandsSwapBias) < directCost)
        {
            Swap(ref leftWrist, ref rightWrist);
            Swap(ref leftElbow, ref rightElbow);
        }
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
            $"| calibState={calibrationState} distance={measuredPlayerDistanceMeters:F2}m ground={measuredPlayerGroundDistanceMeters:F2}m acceptable={isPlayerDistanceAcceptable} tilt={estimatedKinectDownTiltDegrees:F1}deg " +
            $"| reachX=({calibratedReachMinX:F3},{calibratedReachMaxX:F3}) runtimeX=({_runtimeReachMinX:F3},{_runtimeReachMaxX:F3}) " +
            $"reachY=({calibratedReachMinY:F3},{calibratedReachMaxY:F3}) runtimeY=({_runtimeReachMinY:F3},{_runtimeReachMaxY:F3}) " +
            $"| leftWrist01={leftWrist01} rightWrist01={rightWrist01} leftElbow01={leftElbow01} rightElbow01={rightElbow01} " +
            $"| hotkeys(F1/F2/F3)={toggleMirrorHotkey}/{toggleSwapHandsHotkey}/{logCalibrationHotkey}");
    }

    void AccumulateReach(Vector2 normalizedPoint)
    {
        _calibrationReachMinX = Mathf.Min(_calibrationReachMinX, normalizedPoint.x);
        _calibrationReachMaxX = Mathf.Max(_calibrationReachMaxX, normalizedPoint.x);
        _calibrationReachMinY = Mathf.Min(_calibrationReachMinY, normalizedPoint.y);
        _calibrationReachMaxY = Mathf.Max(_calibrationReachMaxY, normalizedPoint.y);
    }

    void ResetRuntimeAdaptiveReach()
    {
        _runtimeReachMinX = calibratedReachMinX;
        _runtimeReachMaxX = calibratedReachMaxX;
        _runtimeReachMinY = calibratedReachMinY;
        _runtimeReachMaxY = calibratedReachMaxY;
    }

    // Seed a conservative reach window for the no-calibration path.
    // Centered horizontally, biased toward the lower-middle vertically (where a
    // relaxed player's hands rest), so hands-down keeps gloves near centre.
    void SeedConservativeAdaptiveReach()
    {
        float halfW = Mathf.Clamp01(seedReachWidth) * 0.5f;
        float halfH = Mathf.Clamp01(seedReachHeight) * 0.5f;

        _runtimeReachMinX = Mathf.Clamp01(0.5f - halfW);
        _runtimeReachMaxX = Mathf.Clamp01(0.5f + halfW);
        // Bias vertical centre slightly upward (0.45) since wrists usually sit
        // a bit above body centre when blocking.
        _runtimeReachMinY = Mathf.Clamp01(0.45f - halfH);
        _runtimeReachMaxY = Mathf.Clamp01(0.45f + halfH);

        // Also seed the calibrated baseline so ResetRuntimeAdaptiveReach keeps it.
        calibratedReachMinX = _runtimeReachMinX;
        calibratedReachMaxX = _runtimeReachMaxX;
        calibratedReachMinY = _runtimeReachMinY;
        calibratedReachMaxY = _runtimeReachMaxY;

        _adaptiveReachSeeded = true;
        Debug.Log($"[PoseReceiver] Adaptive reach seeded (no-calibration): X=({_runtimeReachMinX:F2},{_runtimeReachMaxX:F2}) Y=({_runtimeReachMinY:F2},{_runtimeReachMaxY:F2})");
    }

    void UpdateRuntimeAdaptiveReach(Vector2 leftWrist, Vector2 rightWrist)
    {
        if (!adaptiveReachLiveExpansion)
            return;

        ExpandRuntimeEdge(ref _runtimeReachMinX, Mathf.Min(leftWrist.x, rightWrist.x), true);
        ExpandRuntimeEdge(ref _runtimeReachMaxX, Mathf.Max(leftWrist.x, rightWrist.x), false);
        ExpandRuntimeEdge(ref _runtimeReachMinY, Mathf.Min(leftWrist.y, rightWrist.y), true);
        ExpandRuntimeEdge(ref _runtimeReachMaxY, Mathf.Max(leftWrist.y, rightWrist.y), false);
    }

    void ExpandRuntimeEdge(ref float current, float target, bool isMin)
    {
        float lerp = Mathf.Clamp01(adaptiveReachExpansionLerp);
        if (isMin)
        {
            if (target < current)
                current = Mathf.Lerp(current, target, lerp);
        }
        else
        {
            if (target > current)
                current = Mathf.Lerp(current, target, lerp);
        }
    }

    Vector2 RemapAdaptiveReach(Vector2 normalizedPoint)
    {
        float minX = Mathf.Min(_runtimeReachMinX, _runtimeReachMaxX - 0.01f);
        float maxX = Mathf.Max(_runtimeReachMaxX, minX + 0.01f);
        float minY = Mathf.Min(_runtimeReachMinY, _runtimeReachMaxY - 0.01f);
        float maxY = Mathf.Max(_runtimeReachMaxY, minY + 0.01f);

        return new Vector2(
            Mathf.Clamp01(Mathf.InverseLerp(minX, maxX, normalizedPoint.x)),
            Mathf.Clamp01(Mathf.InverseLerp(minY, maxY, normalizedPoint.y)));
    }

    void ExpandReachRange(ref float min, ref float max, float margin, float minimumSpan)
    {
        min = Mathf.Clamp01(min - Mathf.Max(0f, margin));
        max = Mathf.Clamp01(max + Mathf.Max(0f, margin));

        float span = max - min;
        if (span >= minimumSpan)
            return;

        float center = 0.5f * (min + max);
        float half = 0.5f * minimumSpan;
        min = Mathf.Clamp01(center - half);
        max = Mathf.Clamp01(center + half);

        span = max - min;
        if (span < minimumSpan)
        {
            if (min <= 0f)
                max = Mathf.Clamp01(min + minimumSpan);
            else if (max >= 1f)
                min = Mathf.Clamp01(max - minimumSpan);
        }
    }

    bool IsPlayerDistanceWithinCalibrationZone(float directDistanceMeters, float groundDistanceMeters)
    {
        if (useLedWallMountCalibrationBase)
        {
            float minDistance = Mathf.Min(playerUseDistanceMinMeters, playerUseDistanceMaxMeters);
            float maxDistance = Mathf.Max(playerUseDistanceMinMeters, playerUseDistanceMaxMeters);
            return groundDistanceMeters >= minDistance && groundDistanceMeters <= maxDistance;
        }

        return Mathf.Abs(directDistanceMeters - targetPlayerDistanceMeters) <= Mathf.Max(0.01f, distanceToleranceMeters);
    }

    float EstimateGroundDistanceMeters(float cameraSpaceY, float cameraSpaceZ, float tiltDegrees)
    {
        if (cameraSpaceZ <= 0.001f)
            return 0f;

        float tiltRadians = Mathf.Clamp(tiltDegrees, 0f, 89f) * Mathf.Deg2Rad;
        float forwardDistance = cameraSpaceZ * Mathf.Cos(tiltRadians) - cameraSpaceY * Mathf.Sin(tiltRadians);
        return Mathf.Max(0f, forwardDistance);
    }

    float GetExpectedGroundDistanceMeters()
    {
        if (useLedWallMountCalibrationBase)
            return 0.5f * (playerUseDistanceMinMeters + playerUseDistanceMaxMeters);

        return targetPlayerDistanceMeters;
    }

    float GetExpectedDownTiltDegrees()
    {
        if (!autoEstimateDownTilt)
            return Mathf.Clamp(kinectDownTiltDegrees, 0f, 89f);

        float height = Mathf.Max(0.01f, kinectMountHeightMeters);
        float groundDistance = Mathf.Max(0.01f, GetExpectedGroundDistanceMeters());
        return Mathf.Atan2(height, groundDistance) * Mathf.Rad2Deg;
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
