using UnityEngine;
using UnityEngine.Events;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public enum State
    {
        AttractReady,
        Calibrating,
        Countdown,
        Playing,
        ScoreCheck,
        NameInput,
        ResultShow
    }

    // Client flow table Part 4-8 difficulty stages, driven by playClock.
    public enum PlayPhase
    {
        Tutorial,     // play 0-5s   (flow 11-16s) 教學示範球
        BasicRally,   // play 5-19s  (flow 16-30s) 基本守門回合
        Advanced,     // play 19-31s (flow 30-42s) 進階變化球
        SpecialBalls, // play 31-39s (flow 42-50s) 特別球回合
        FinalRush     // play 39-49s (flow 50-60s) 最後10秒高潮
    }

    [Header("Round settings")]
    [Tooltip("Active play window in seconds (flow table 11-60s = 49s).")]
    public float roundDuration = 49f;
    [Tooltip("3-2-1 opening countdown duration (flow table Part 3, 8-11s).")]
    public float countdownDuration = 3f;
    public float scoreCheckDuration = 1.5f;
    public bool forceNameInput = false;
    public float resultShowDuration = 10f;

    [Header("Result restart (hands-up to play again / next player)")]
    [Tooltip("Let the next player restart from the result screen by raising both hands and holding.")]
    public bool allowResultHandsUpRestart = true;
    [Tooltip("Ignore the ready pose for this long after the result screen appears, so the player who just finished doesn't instantly restart.")]
    public float resultRestartArmDelay = 1.5f;

    [Header("Play phase thresholds (playClock seconds)")]
    public float tutorialEnd = 5f;
    public float basicRallyEnd = 19f;
    public float advancedEnd = 31f;
    public float specialBallsEnd = 39f;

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

    [Header("Guided vertical calibration (ONSITE two-point)")]
    [Tooltip("啟用引導式兩點垂直校準：玩家先垂手(錄低錨點)再舉手(錄高錨點)，HandFollow 用呢兩點做 InverseLerp，徹底解決高炒畸變令上下調唔平衡。")]
    public bool enableGuidedVerticalCalibration = true;
    [Tooltip("STEP 1 低錨點（雙手自然垂下）採樣秒數。2 秒足夠錄到穩定極值。")]
    [Range(0.5f, 5f)] public float calibLowAnchorDuration = 2f;
    [Tooltip("STEP 2 高錨點（雙手舉到最高）採樣秒數。")]
    [Range(0.5f, 5f)] public float calibHighAnchorDuration = 2f;
    [Tooltip("校準完成『Ready!』閃示秒數，之後入 3-2-1 倒數。")]
    [Range(0f, 2f)] public float calibDoneFlashDuration = 0.6f;

    // ── Guided vertical calibration state (read-only, for HandFollow + ScoreUI) ──
    public enum CalibStep { Idle, LowAnchor, HighAnchor, Done }
    [Header("Guided calibration state (read-only)")]
    public CalibStep calibStep = CalibStep.Idle;
    [Tooltip("Current step sampling progress 0..1 (drives the on-screen alignment bar).")]
    public float calibStepProgress01 = 0f;
    [Tooltip("Current step countdown seconds remaining.")]
    public float calibStepTimeLeft = 0f;
    float _calibStepStartedAt;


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
    public float timeRemaining = 49f;
    [Tooltip("Elapsed play time inside Playing state (0 -> roundDuration). Drives difficulty phases.")]
    public float playClock = 0f;
    [Tooltip("Remaining countdown seconds during Countdown state (3..0).")]
    public float countdownRemaining = 0f;
    public string currentPlayerName = "AAAA";
    public float readyHoldProgress01 { get; private set; }
    public float readyHoldTime { get; private set; }
    public bool isReadyPoseActive { get; private set; }
    public bool isUsingDebugReadySimulation { get; private set; }

    // Result-screen restart (hands-up) read-only state for HUD.
    public float resultRestartProgress01 { get; private set; }
    public bool isResultRestartArmed { get; private set; }

    float _stateTimer;
    float _calibrationStartedAt;
    public float _resultStartedAt { get; private set; }
    float _resultRestartHoldTime;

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
            case State.Countdown:
                countdownRemaining -= Time.deltaTime;
                if (countdownRemaining <= 0f)
                {
                    countdownRemaining = 0f;
                    EnterPlayingState();
                }
                break;
            case State.Playing:
                timeRemaining -= Time.deltaTime;
                playClock += Time.deltaTime;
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
                UpdateResultRestart();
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
        ResetResultRestartState();
        score = saves = misses = combo = maxCombo = 0;
        currentPlayerName = defaultPlayerName;
        _stateTimer = 0f;
        timeRemaining = roundDuration;
        playClock = 0f;

        var pose = PoseReceiver.Instance;
        bool shouldCalibrate = requireStartupCalibration
                               && pose != null
                               && pose.ShouldRunStartupCalibration();
        // Guided vertical calibration runs independently of the Kinect body-bounds
        // calibration, so it still works even when ShouldRunStartupCalibration() is false
        // (e.g. KINECT_UNITY_PLUGIN not defined). Only needs a PoseReceiver present.
        bool shouldGuided = enableGuidedVerticalCalibration && pose != null;

        if (shouldCalibrate || shouldGuided)
        {
            if (shouldCalibrate)
                pose.BeginStartupCalibration();
            _calibrationStartedAt = Time.time;
            BeginGuidedVerticalCalibration();
            state = State.Calibrating;
            return;
        }

        // No calibration needed — go straight to 3-2-1 countdown.
        EnterCountdown();
    }


    void BeginGuidedVerticalCalibration()
    {
        if (!enableGuidedVerticalCalibration)
        {
            calibStep = CalibStep.Idle;
            return;
        }
        // Step1 = 舉手(HighAnchor)，Step2 = 放手(LowAnchor)
        calibStep = CalibStep.HighAnchor;
        calibStepProgress01 = 0f;
        calibStepTimeLeft = Mathf.Max(0.1f, calibHighAnchorDuration);
        _calibStepStartedAt = Time.time;
    }

    void AdvanceCalibStep(CalibStep next, float duration)
    {
        calibStep = next;
        calibStepProgress01 = 0f;
        calibStepTimeLeft = Mathf.Max(0f, duration);
        _calibStepStartedAt = Time.time;
    }


    void EnterCountdown()
    {
        countdownRemaining = Mathf.Max(0f, countdownDuration);
        if (countdownRemaining <= 0f)
        {
            EnterPlayingState();
            return;
        }
        state = State.Countdown;
    }

    void UpdateCalibration()
    {
        var pose = PoseReceiver.Instance;
        if (pose == null)
        {
            if (allowRoundStartWhenCalibrationFails)
                EnterCountdown();
            else
                ReturnToAttractReady();
            return;
        }

        // ── Guided two-point vertical calibration (runs in parallel with body calibration) ──
        // The guided routine fully owns the transition into Countdown when it finishes.
        if (enableGuidedVerticalCalibration && calibStep != CalibStep.Idle)
        {
            UpdateGuidedVerticalCalibration();
            return;
        }


        if (pose.IsCalibrationComplete)
        {
            EnterCountdown();
            return;
        }

        bool timedOut = Time.time - _calibrationStartedAt >= Mathf.Max(0.5f, calibrationTimeout);
        if (pose.IsCalibrationFailed || timedOut)
        {
            if (timedOut)
                Debug.LogWarning("[GameManager] Startup calibration timed out.");

            if (allowRoundStartWhenCalibrationFails)
                EnterCountdown();
            else
                ReturnToAttractReady();
        }
    }

    void UpdateGuidedVerticalCalibration()
    {
        float stepDuration =
            calibStep == CalibStep.LowAnchor  ? Mathf.Max(0.1f, calibLowAnchorDuration) :
            calibStep == CalibStep.HighAnchor ? Mathf.Max(0.1f, calibHighAnchorDuration) :
            Mathf.Max(0f, calibDoneFlashDuration);

        float elapsed = Time.time - _calibStepStartedAt;
        calibStepProgress01 = stepDuration > 0f ? Mathf.Clamp01(elapsed / stepDuration) : 1f;
        calibStepTimeLeft = Mathf.Max(0f, stepDuration - elapsed);

        // Feed live samples to both gloves during the active sampling steps.
        if (calibStep == CalibStep.LowAnchor || calibStep == CalibStep.HighAnchor)
        {
            bool isLow = calibStep == CalibStep.LowAnchor;
            foreach (var hand in HandFollow.ActiveHands)
                if (hand != null) hand.CaptureCalibrationSample(isLow);
        }

        if (elapsed < stepDuration)
            return;

        // Step finished -> advance.
        // 順序：HighAnchor(舉手) → LowAnchor(放手) → Done
        if (calibStep == CalibStep.HighAnchor)
        {
            AdvanceCalibStep(CalibStep.LowAnchor, calibLowAnchorDuration);
        }
        else if (calibStep == CalibStep.LowAnchor)
        {
            // 兩個錨點都錄完，Lock calibration
            foreach (var hand in HandFollow.ActiveHands)
                if (hand != null) hand.LockCalibration();
            AdvanceCalibStep(CalibStep.Done, calibDoneFlashDuration);
        }
        else // Done flash finished -> start the round.
        {
            calibStep = CalibStep.Idle;
            EnterCountdown();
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
        if (GameAudioManager.Instance != null) GameAudioManager.Instance.OnSave();
    }

    public void RegisterSave(BallKind kind) => RegisterSave(kind, Vector3.zero);

    public void RegisterMiss()
    {
        if (state != State.Playing) return;
        combo = 0; misses++;
        if (SaveFX.Instance != null) SaveFX.Instance.OnMiss();
        if (GameAudioManager.Instance != null) GameAudioManager.Instance.OnMiss();
    }

    public string Grade()
    {
        if (score >= 500) return "MVP";
        if (score >= 300) return "GOLD";
        if (score >= 150) return "SILVER";
        if (score > 0) return "BRONZE";
        return "-";
    }

    public PlayPhase CurrentPhase()
    {
        float t = playClock;
        if (t < tutorialEnd) return PlayPhase.Tutorial;
        if (t < basicRallyEnd) return PlayPhase.BasicRally;
        if (t < advancedEnd) return PlayPhase.Advanced;
        if (t < specialBallsEnd) return PlayPhase.SpecialBalls;
        return PlayPhase.FinalRush;
    }

    public string DifficultyLabel()
    {
        switch (CurrentPhase())
        {
            case PlayPhase.Tutorial: return "TUTORIAL";
            case PlayPhase.BasicRally: return "NORMAL";
            case PlayPhase.Advanced: return "HARD";
            case PlayPhase.SpecialBalls: return "SPECIAL!";
            case PlayPhase.FinalRush: return "FINAL RUSH!";
            default: return "NORMAL";
        }
    }

    public bool ShouldEnterNameInput()
    {
        // Client requested to skip NameInput entirely.
        return false;
    }

    public void ConfirmDefaultPlayerName()
    {
        currentPlayerName = string.IsNullOrWhiteSpace(defaultPlayerName) ? "AAAA" : defaultPlayerName;
    }

    public void ReturnToAttractReady()
    {
        ResetReadyPoseState();
        ResetResultRestartState();
        _stateTimer = 0f;
        timeRemaining = roundDuration;
        playClock = 0f;
        countdownRemaining = 0f;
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

    void ResetResultRestartState()
    {
        _resultRestartHoldTime = 0f;
        resultRestartProgress01 = 0f;
        isResultRestartArmed = false;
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
        _resultStartedAt = Time.time;
        _resultRestartHoldTime = 0f;
        resultRestartProgress01 = 0f;
        isResultRestartArmed = false;
    }

    void UpdateResultRestart()
    {
        // Optional fixed-duration auto return (only if configured).
        if (resultShowDuration > 0f)
        {
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                ReturnToAttractReady();
                return;
            }
        }

        if (!allowResultHandsUpRestart)
            return;

        // Don't let the player who just finished instantly retrigger; wait a short arm delay.
        isResultRestartArmed = Time.time - _resultStartedAt >= Mathf.Max(0f, resultRestartArmDelay);
        if (!isResultRestartArmed)
        {
            _resultRestartHoldTime = 0f;
            resultRestartProgress01 = 0f;
            return;
        }

        bool held = IsReadyPoseHeld();
        isReadyPoseActive = held;
        if (held)
            _resultRestartHoldTime += Time.deltaTime;
        else
            _resultRestartHoldTime = 0f;

        resultRestartProgress01 = readyHoldDuration > 0f
            ? Mathf.Clamp01(_resultRestartHoldTime / readyHoldDuration)
            : 0f;

        if (readyHoldDuration <= 0f || _resultRestartHoldTime >= readyHoldDuration)
            StartRound();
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
