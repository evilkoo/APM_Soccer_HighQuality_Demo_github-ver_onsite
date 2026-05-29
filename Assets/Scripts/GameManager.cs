using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public enum State
    {
        AttractReady,
        Calibrating,
        Playing,
        ScoreCheck,
        NameInput,
        ResultShow
    }

    [Header("Round settings")]
    public float roundDuration = 60f;
    public float scoreCheckDuration = 1.5f;
    public bool forceNameInput = false;
    public float resultShowDuration = 0f;

    [Header("Ready pose start")]
    public float readyHoldDuration = 1.5f;
    [Range(0f, 1f)] public float handsUpScreenThreshold = 0.4f;
    public float wristAboveElbowMargin = 0.03f;

    [Header("Startup calibration")]
    [Tooltip("Require startup calibration before the round starts when PoseReceiver is using Kinect.")]
    public bool requireStartupCalibration = true;
    [Tooltip("How long to wait before failing calibration if no valid Kinect samples are collected.")]
    public float calibrationTimeout = 5f;
    [Tooltip("If calibration fails or times out, continue into the round instead of blocking the game.")]
    public bool allowRoundStartWhenCalibrationFails = true;

    [Header("Ready pose debug")]
    public bool enableDebugReadySimulation = true;
    public KeyCode debugReadyKey = KeyCode.R;

    [Header("Scoring")]
    public int pointsNormal = 10;
    public int pointsGold = 50;
    public int pointsSpin = 20;

    [Header("Name input placeholder")]
    public float nameInputDuration = 10f;
    public string defaultPlayerName = "AAAA";

    [Header("Miss zone")]
    public bool autoCreateMissZone = true;
    public float missZoneZ = -6f;
    public Vector2 missZoneSize = new Vector2(8f, 5f);
    public float missZoneDepth = 0.3f;

    [Header("State (read-only)")]
    public State state = State.AttractReady;
    public int score = 0, saves = 0, misses = 0, combo = 0, maxCombo = 0;
    public float timeRemaining = 60f;
    public string currentPlayerName = "AAAA";
    public float readyHoldProgress01 { get; private set; }
    public float readyHoldTime { get; private set; }
    public bool isReadyPoseActive { get; private set; }
    public bool isUsingDebugReadySimulation { get; private set; }

    float _stateTimer;
    float _calibrationStartedAt;

    public UnityEvent onRoundStart = new UnityEvent();
    public UnityEvent onRoundEnd = new UnityEvent();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        currentPlayerName = defaultPlayerName;
        timeRemaining = roundDuration;
    }

    void Start()
    {
        EnsureMissZone();
    }

    void Update()
    {
        switch (state)
        {
            case State.AttractReady:
                UpdateReadyStart();
                break;
            case State.Calibrating:
                UpdateCalibration();
                break;
            case State.Playing:
                timeRemaining -= Time.deltaTime;
                if (timeRemaining <= 0f)
                {
                    timeRemaining = 0f;
                    onRoundEnd.Invoke();
                    EnterScoreCheck();
                }
                break;
            case State.ScoreCheck:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    if (ShouldEnterNameInput()) EnterNameInput();
                    else EnterResultShow();
                }
                break;
            case State.NameInput:
                _stateTimer -= Time.deltaTime;
                if (_stateTimer <= 0f)
                {
                    ConfirmDefaultPlayerName();
                    EnterResultShow();
                }
                break;
            case State.ResultShow:
                if (resultShowDuration > 0f)
                {
                    _stateTimer -= Time.deltaTime;
                    if (_stateTimer <= 0f) ReturnToAttractReady();
                }
                break;
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (state == State.AttractReady || state == State.ResultShow)
            {
                StartRound();
            }
            else if (state == State.NameInput)
            {
                ConfirmDefaultPlayerName();
                EnterResultShow();
            }
        }
    }

    public void StartRound()
    {
        ResetReadyPoseState();
        score = saves = misses = combo = maxCombo = 0;
        currentPlayerName = defaultPlayerName;
        _stateTimer = 0f;
        timeRemaining = roundDuration;

        var pose = PoseReceiver.Instance;
        bool shouldCalibrate = requireStartupCalibration && pose != null && pose.ShouldRunStartupCalibration();
        if (shouldCalibrate)
        {
            pose.BeginStartupCalibration();
            _calibrationStartedAt = Time.time;
            state = State.Calibrating;
            return;
        }

        EnterPlayingState();
    }

    void UpdateCalibration()
    {
        var pose = PoseReceiver.Instance;
        if (pose == null)
        {
            if (allowRoundStartWhenCalibrationFails)
                EnterPlayingState();
            else
                ReturnToAttractReady();
            return;
        }

        if (pose.IsCalibrationComplete)
        {
            EnterPlayingState();
            return;
        }

        bool timedOut = Time.time - _calibrationStartedAt >= Mathf.Max(0.5f, calibrationTimeout);
        if (pose.IsCalibrationFailed || timedOut)
        {
            if (timedOut)
                Debug.LogWarning("[GameManager] Startup calibration timed out.");

            if (allowRoundStartWhenCalibrationFails)
                EnterPlayingState();
            else
                ReturnToAttractReady();
        }
    }

    void EnterPlayingState()
    {
        state = State.Playing;
        onRoundStart.Invoke();
    }

    public void RegisterSave(BallKind kind, Vector3 contactPoint)
    {
        if (state != State.Playing) return;
        combo++;
        if (combo > maxCombo) maxCombo = combo;
        float mult = combo >= 5 ? 2.0f : combo >= 3 ? 1.5f : 1.0f;
        int basePts = kind == BallKind.Gold ? pointsGold : kind == BallKind.Spin ? pointsSpin : pointsNormal;
        int earned = Mathf.RoundToInt(basePts * mult);
        score += earned;
        saves++;
        if (SaveFX.Instance != null) SaveFX.Instance.OnSave(contactPoint, earned, combo);
    }

    public void RegisterSave(BallKind kind) => RegisterSave(kind, Vector3.zero);

    public void RegisterMiss()
    {
        if (state != State.Playing) return;
        combo = 0; misses++;
        if (SaveFX.Instance != null) SaveFX.Instance.OnMiss();
    }

    public string Grade()
    {
        if (score >= 500) return "MVP";
        if (score >= 300) return "GOLD";
        if (score >= 150) return "SILVER";
        if (score > 0) return "BRONZE";
        return "-";
    }

    public string DifficultyLabel()
    {
        float e = roundDuration - timeRemaining;
        if (e >= 40f) return "FRENZY!";
        if (e >= 20f) return "HARD";
        return "NORMAL";
    }

    public bool ShouldEnterNameInput()
    {
        return forceNameInput;
    }

    public void ConfirmDefaultPlayerName()
    {
        currentPlayerName = string.IsNullOrWhiteSpace(defaultPlayerName) ? "AAAA" : defaultPlayerName;
    }

    public void ReturnToAttractReady()
    {
        ResetReadyPoseState();
        _stateTimer = 0f;
        timeRemaining = roundDuration;
        state = State.AttractReady;
    }

    void UpdateReadyStart()
    {
        isReadyPoseActive = IsReadyPoseHeld();

        if (isReadyPoseActive)
        {
            readyHoldTime += Time.deltaTime;
        }
        else
        {
            readyHoldTime = 0f;
        }

        readyHoldProgress01 = readyHoldDuration > 0f
            ? Mathf.Clamp01(readyHoldTime / readyHoldDuration)
            : 0f;

        if (readyHoldDuration <= 0f)
            return;

        if (readyHoldTime >= readyHoldDuration)
            StartRound();
    }

    bool IsReadyPoseHeld()
    {
        bool poseReady = IsRealReadyPoseHeld();
        bool debugReady = enableDebugReadySimulation && Input.GetKey(debugReadyKey);
        isUsingDebugReadySimulation = !poseReady && debugReady;
        return poseReady || debugReady;
    }

    bool IsRealReadyPoseHeld()
    {
        var pose = PoseReceiver.Instance;
        if (pose == null || !pose.isVisible)
            return false;

        bool leftHighEnough = pose.leftWrist01.y <= handsUpScreenThreshold;
        bool rightHighEnough = pose.rightWrist01.y <= handsUpScreenThreshold;

        if (pose.hasElbows)
        {
            leftHighEnough &= pose.leftWrist01.y <= pose.leftElbow01.y - wristAboveElbowMargin;
            rightHighEnough &= pose.rightWrist01.y <= pose.rightElbow01.y - wristAboveElbowMargin;
        }

        return leftHighEnough && rightHighEnough;
    }

    void ResetReadyPoseState()
    {
        readyHoldTime = 0f;
        readyHoldProgress01 = 0f;
        isReadyPoseActive = false;
        isUsingDebugReadySimulation = false;
    }

    void EnterScoreCheck()
    {
        state = State.ScoreCheck;
        _stateTimer = Mathf.Max(0f, scoreCheckDuration);
    }

    void EnterNameInput()
    {
        state = State.NameInput;
        _stateTimer = Mathf.Max(0f, nameInputDuration);
    }

    void EnterResultShow()
    {
        state = State.ResultShow;
        _stateTimer = Mathf.Max(0f, resultShowDuration);
    }

    void EnsureMissZone()
    {
        if (!autoCreateMissZone)
            return;

        var existing = FindObjectOfType<MissZone>();
        if (existing != null)
        {
            existing.Configure(missZoneZ, missZoneSize, missZoneDepth);
            return;
        }

        var go = new GameObject($"MissZone_Z{missZoneZ:0.##}");
        var missZone = go.AddComponent<MissZone>();
        missZone.Configure(missZoneZ, missZoneSize, missZoneDepth);
    }
}

public enum BallKind { Normal, Spin, Gold }
