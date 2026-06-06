using UnityEngine;

public class AgencyArtFlowUI : MonoBehaviour
{
    [Header("Core refs")]
    public GameManager gameManager;
    public ScoreUI legacyScoreUI;

    [Header("Panel roots")]
    public GameObject startPanel;
    public GameObject calibratingPanel;
    public GameObject countdownPanel;
    public GameObject gameplayPanel;
    public GameObject resultPanel;
    public GameObject fallbackPanel;

    [Header("Gameplay world")]
    public GameObject gameplayWorldRoot;

    [Header("Gameplay overlays")]
    public GameObject tutorialOverlay;
    public GameObject specialBallsOverlay;
    public GameObject finalRushOverlay;

    [Header("Countdown art")]
    public Transform countdownBadge;
    public float countdownPulseScale = 0.12f;
    public float countdownPulseSpeed = 6f;

    [Header("Result art")]
    public GameObject resultTrophy;
    public GameObject resultWinnerBadge;
    public GameObject resultConfetti;

    [Header("Legacy HUD coexist")]
    [Tooltip("Keep the existing OnGUI HUD active while Agency art panels are being integrated.")]
    public bool keepLegacyHud = true;
    [Tooltip("Hide the legacy ScoreUI during result screen if the Agency result panel already contains enough information.")]
    public bool hideLegacyHudOnResult = false;

    GameManager.State _lastState = (GameManager.State)(-1);
    GameManager.PlayPhase _lastPhase = (GameManager.PlayPhase)(-1);
    Vector3 _countdownBadgeBaseScale = Vector3.one;

    void Awake()
    {
        if (gameManager == null)
            gameManager = GameManager.Instance;

        if (legacyScoreUI == null)
            legacyScoreUI = FindObjectOfType<ScoreUI>();

        if (countdownBadge != null)
            _countdownBadgeBaseScale = countdownBadge.localScale;
    }

    void OnEnable()
    {
        RefreshAll(true);
    }

    void Update()
    {
        if (gameManager == null)
            gameManager = GameManager.Instance;

        if (gameManager == null)
        {
            SetOnlyActive(fallbackPanel);
            UpdateLegacyHudVisibility(false);
            return;
        }

        bool stateChanged = gameManager.state != _lastState;
        bool phaseChanged = gameManager.CurrentPhase() != _lastPhase;
        if (stateChanged || phaseChanged)
            RefreshAll(stateChanged);

        AnimateCountdownBadge();
    }

    void RefreshAll(bool forceStateRefresh)
    {
        if (gameManager == null)
            return;

        if (forceStateRefresh || gameManager.state != _lastState)
            ApplyState(gameManager.state);

        ApplyPhase(gameManager.CurrentPhase());
        UpdateLegacyHudVisibility(true);

        _lastState = gameManager.state;
        _lastPhase = gameManager.CurrentPhase();
    }

    void ApplyState(GameManager.State state)
    {
        bool showGameplayWorld = false;

        switch (state)
        {
            case GameManager.State.AttractReady:
                SetOnlyActive(startPanel);
                break;
            case GameManager.State.Calibrating:
                SetOnlyActive(calibratingPanel != null ? calibratingPanel : startPanel);
                break;
            case GameManager.State.Countdown:
                SetOnlyActive(countdownPanel);
                break;
            case GameManager.State.Playing:
            case GameManager.State.ScoreCheck:
            case GameManager.State.NameInput:
                SetOnlyActive(gameplayPanel);
                showGameplayWorld = true;
                break;
            case GameManager.State.ResultShow:
                SetOnlyActive(resultPanel);
                break;
            default:
                SetOnlyActive(fallbackPanel);
                break;
        }

        // SetActive(gameplayWorldRoot, showGameplayWorld);

        bool showResultDecor = state == GameManager.State.ResultShow;
        SetActive(resultTrophy, showResultDecor);
        SetActive(resultWinnerBadge, showResultDecor);
        SetActive(resultConfetti, showResultDecor);

        if (state != GameManager.State.Countdown && countdownBadge != null)
            countdownBadge.localScale = _countdownBadgeBaseScale;
    }

    void ApplyPhase(GameManager.PlayPhase phase)
    {
        bool playing = gameManager != null && gameManager.state == GameManager.State.Playing;

        SetActive(tutorialOverlay, playing && phase == GameManager.PlayPhase.Tutorial);
        SetActive(specialBallsOverlay, playing && phase == GameManager.PlayPhase.SpecialBalls);
        SetActive(finalRushOverlay, playing && phase == GameManager.PlayPhase.FinalRush);
    }

    void AnimateCountdownBadge()
    {
        if (gameManager == null || gameManager.state != GameManager.State.Countdown || countdownBadge == null)
            return;

        float pulse = 1f + Mathf.Sin(Time.time * Mathf.Max(0.01f, countdownPulseSpeed)) * Mathf.Max(0f, countdownPulseScale);
        countdownBadge.localScale = _countdownBadgeBaseScale * pulse;
    }

    void UpdateLegacyHudVisibility(bool hasGameManager)
    {
        if (legacyScoreUI == null)
            return;

        bool show = keepLegacyHud && hasGameManager;
        if (show && hideLegacyHudOnResult && gameManager != null && gameManager.state == GameManager.State.ResultShow)
            show = false;

        if (legacyScoreUI.enabled != show)
            legacyScoreUI.enabled = show;
    }

    void SetOnlyActive(GameObject activeRoot)
    {
        SetActive(startPanel, activeRoot == startPanel);
        SetActive(calibratingPanel, activeRoot == calibratingPanel);
        SetActive(countdownPanel, activeRoot == countdownPanel);
        SetActive(gameplayPanel, activeRoot == gameplayPanel);
        SetActive(resultPanel, activeRoot == resultPanel);
        SetActive(fallbackPanel, activeRoot == fallbackPanel);
    }

    static void SetActive(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }
}
