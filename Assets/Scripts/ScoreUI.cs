using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Full HUD overhaul — Kinect Soccer style.
/// Top bar: Score (left) | Timer progress bar (center) | High Score (right)
/// Center overlays: Countdown, Get Ready, Calibration, FRENZY, End card.
/// Combo pop animation + floating score popups.
/// </summary>
public class ScoreUI : MonoBehaviour
{
#if UNITY_EDITOR
    const string DisplayFontPath          = "Assets/agenecy desgin/game graphic_v3_Folder/game graphic_v3_Folder/Fonts/good timing bd.otf";
    const string AgencyLogoPath           = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_logo_apm.png";
    const string AgencyStartTitlePath     = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_game_start_title.png";
    const string AgencyCountdownBadgePath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_countdown_badge.png";
    const string AgencyResultTrophyPath   = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_result_trophy.png";
    const string AgencyWinnerBadgePath    = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_result_winner_badge.png";
    const string AgencyConfettiPath       = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_confetti_2400x1400.png.png";
    const string AgencyCharacterLeftPath      = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 22000.png";
    const string AgencyCharacterMidLeftPath   = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 32000.png";
    const string AgencyCharacterMidRightPath  = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 42000.png";
    const string AgencyCharacterRightPath     = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 52000.png";
#endif

    [Header("Font")]
    public Font displayFont;

    [Header("Agency Art Layers")]
    public Texture2D agencyLogo;
    public Texture2D agencyStartTitle;
    public Texture2D agencyCountdownBadge;
    public Texture2D agencyResultTrophy;
    public Texture2D agencyWinnerBadge;
    public Texture2D agencyConfetti;
    public Texture2D agencyCharacterLeft;
    public Texture2D agencyCharacterMidLeft;
    public Texture2D agencyCharacterMidRight;
    public Texture2D agencyCharacterRight;
    [Range(0f, 1f)] public float agencyOverlayAlpha = 1f;

    // ──────────────────────────────────────────────────────────────
    // A. UI Text Content — 所有顯示字串可喺 Inspector 自訂
    // ──────────────────────────────────────────────────────────────
    [Header("UI Text Content - Custom Strings")]
    [SerializeField] string labelScore   = "SCORE";
    [SerializeField] string labelBest    = "MY BEST";
    [SerializeField] string labelCombo   = "COMBO";
    [SerializeField] string labelReady   = "雙手舉起並維持 1.5 秒開始";
    [SerializeField] string labelFinal10 = "FINAL 10 SECONDS!";

    // ──────────────────────────────────────────────────────────────
    // B. VFX - Shader Glow React
    // ──────────────────────────────────────────────────────────────
    [Header("VFX - Shader Glow React")]
    [SerializeField] Material  glowMaterial;
    [SerializeField] Texture2D reactTexture;
    [SerializeField, Range(0f, 5f)]    float glowIntensity  = 2.0f;
    [SerializeField, Range(20, 300)]   float popupGlowSize  = 120f;

    // ──────────────────────────────────────────────────────────────
    // 頂部 HUD 排版
    // ──────────────────────────────────────────────────────────────
    [Header("Agency HUD - Top Left (Score)")]
    [SerializeField, Range(0f, 0.5f)]  float scoreX        = 0.05f;
    [SerializeField, Range(0f, 0.5f)]  float scoreY        = 0.05f;
    [SerializeField, Range(50f, 500f)] float scoreBoxWidth  = 220f;
    [SerializeField, Range(10, 80)]    int   scoreFontSize  = 30;

    [Header("Agency HUD - Top Right (High Score)")]
    [SerializeField, Range(0.5f, 1f)]  float recordX        = 0.85f;
    [SerializeField, Range(0f, 0.5f)]  float recordY        = 0.05f;
    [SerializeField, Range(50f, 500f)] float recordBoxWidth = 220f;
    [SerializeField, Range(10, 80)]    int   recordFontSize = 30;

    // C. HUD Label Font Size（Inspector 可調）
    [Header("Agency HUD - Label Font Size")]
    [SerializeField, Range(8, 40)] int hudLabelFontSize = 15;

    // ──────────────────────────────────────────────────────────────
    // Inspector 可調：Attract / Ready 畫面佈局
    // ──────────────────────────────────────────────────────────────
    [Header("Agency Start Layout - Logo")]
    [SerializeField, Range(0f, 1f)] float logoX      = 0.5f;
    [SerializeField, Range(0f, 1f)] float logoY      = 0.05f;
    [SerializeField, Range(0f, 2f)] float logoWidth  = 0.20f;
    [SerializeField, Range(0f, 2f)] float logoHeight = 0.10f;

    [Header("Agency Start Layout - GAME START Button")]
    [SerializeField, Range(0f, 1f)] float startBtnX      = 0.5f;
    [SerializeField, Range(0f, 1f)] float startBtnY      = 0.5f;
    [SerializeField, Range(0f, 2f)] float startBtnWidth  = 0.42f;
    [SerializeField, Range(0f, 2f)] float startBtnHeight = 0.22f;

    [Header("Agency Start Layout - Characters (全部底邊貼齊螢幕最底)")]
    [SerializeField, Range(0f, 1f)] float charLeftX      = 0.04f;
    [SerializeField, Range(0f, 2f)] float charLeftWidth  = 0.22f;
    [SerializeField, Range(0f, 2f)] float charLeftHeight = 0.62f;

    [SerializeField, Range(0f, 1f)] float charMidLeftX      = 0.20f;
    [SerializeField, Range(0f, 2f)] float charMidLeftWidth  = 0.16f;
    [SerializeField, Range(0f, 2f)] float charMidLeftHeight = 0.48f;

    [SerializeField, Range(0f, 1f)] float charMidRightX      = 0.80f;
    [SerializeField, Range(0f, 2f)] float charMidRightWidth  = 0.16f;
    [SerializeField, Range(0f, 2f)] float charMidRightHeight = 0.48f;

    [SerializeField, Range(0f, 1f)] float charRightX      = 0.96f;
    [SerializeField, Range(0f, 2f)] float charRightWidth  = 0.26f;
    [SerializeField, Range(0f, 2f)] float charRightHeight = 0.72f;

    [Header("Agency Start Layout - Prompt Box (提示框與字)")]
    [SerializeField, Range(0f, 1f)]  float promptBoxX       = 0.5f;
    [SerializeField, Range(0f, 1f)]  float promptBoxY       = 0.65f;
    [SerializeField, Range(0f, 1f)]  float promptBoxWidth   = 0.48f;
    [SerializeField, Range(0f, 1f)]  float promptBoxHeight  = 0.18f;
    [SerializeField, Range(10, 100)] int   promptFontSize   = 40;
    [SerializeField, Range(10, 80)]  int   promptEnFontSize = 22;

    [Header("Agency Countdown Layout")]
    [SerializeField, Range(0f, 1f)]   float countdownTimerY     = 0.4f;
    [SerializeField, Range(0.1f, 2f)] float countdownTimerScale = 1.0f;
    [SerializeField, Range(10, 150)]  int   countdownNumFontSize = 80;
    [SerializeField, Range(0f, 1f)]   float readyTextY          = 0.65f;
    [SerializeField, Range(10, 100)]  int   readyTextFontSize   = 35;
    [SerializeField, Range(0.5f, 3f)] float countdownMaxScale   = 1.8f;
    [SerializeField, Range(0.3f, 2f)] float goDisplayDuration   = 1.0f;

    [Header("Agency Countdown Layout - Wiggle Options")]
    [SerializeField, Range(0f, 50f)]   float countdownWiggleAmount = 15f;
    [SerializeField, Range(10f, 100f)] float countdownWiggleSpeed  = 45f;

    [Header("Agency HUD - Combo Display")]
    [SerializeField, Range(0f, 1f)]  float comboTextY       = 0.14f;
    [SerializeField, Range(10, 120)] int   comboBaseFontSize = 52;
    [SerializeField, Range(0f, 1f)]  float comboPopStrength = 0.4f;

    [Header("Agency HUD - Floating Score Popup")]
    [SerializeField, Range(10, 100)] int popupFontSize = 35;

    // ──────────────────────────────────────────────────────────────
    // Score Check Screen
    // ──────────────────────────────────────────────────────────────
    [Header("Score Check Screen")]
    [SerializeField] string labelScoreCheck    = "SCORE CHECK";
    [SerializeField] string labelScoreCheckSub = "總結成績中...";
    [SerializeField, Range(0f, 1f)]   float scoreCheckTitleY      = 0.40f;
    [SerializeField, Range(0f, 1f)]   float scoreCheckSubY        = 0.56f;
    [SerializeField, Range(30, 200)]  int   scoreCheckFontSize    = 90;
    [SerializeField, Range(10, 80)]   int   scoreCheckSubFontSize = 32;
    public Color scoreCheckColor = Color.white;
    public Color scoreCheckSubColor = new Color(1f, 1f, 1f, 0.85f);
    [SerializeField, Range(0.2f, 1.5f)] float scoreCheckFlyDuration  = 0.55f;
    [SerializeField, Range(0f, 1f)]     float scoreCheckOvershoot    = 0.30f;
    [SerializeField, Range(0f, 1f)]     float scoreCheckFlashStrength = 0.80f;
    public enum FlyFromDir { Right, Left, Top, Bottom }
    [SerializeField] FlyFromDir scoreCheckFlyFrom = FlyFromDir.Right;

    // ──────────────────────────────────────────────────────────────
    // 結算畫面 Layout
    // ──────────────────────────────────────────────────────────────
    [Space(10)]
    [Header("=== AGENCY RESULT SCREEN (結算畫面) ===")]

    [Header("1. Background Box (半透明底框)")]
    [SerializeField, Range(0.1f, 1.5f)] float resultBoxWidthMultiplier  = 0.62f;
    [SerializeField, Range(0.1f, 1.5f)] float resultBoxHeightMultiplier = 0.72f;
    [SerializeField] Color resultBoxColor = new Color(0f, 0f, 0f, 0.6f);

    [Header("2. Trophy Graphic (獎盃圖案)")]
    [SerializeField, Range(0f, 1f)]   float resultTrophyX     = 0.5f;
    [SerializeField, Range(0f, 1f)]   float resultTrophyY     = 0.3f;
    [SerializeField, Range(0.1f, 3f)] float resultTrophyScale = 1.0f;

    [Header("3. Typography (字體大小與顏色)")]
    [SerializeField] Color resultMainScoreColor = Color.white;
    [SerializeField, Range(20, 150)] int resultMainScoreFontSize = 70;
    [SerializeField] Color resultSubTextColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField, Range(10, 100)] int resultSubTextFontSize = 35;

    [Header("4. Layout Spacing (排版間距)")]
    [SerializeField, Range(0f, 1f)]   float resultTextStartY      = 0.5f;
    [SerializeField, Range(10f, 150f)] float resultTextLineSpacing = 60f;
    [SerializeField, Range(0f, 1f)]   float resultPromptY         = 0.85f;

    // ──────────────────────────────────────────────────────────────
    // 狀態轉換追蹤
    // ──────────────────────────────────────────────────────────────
    GameManager.State _prevState        = GameManager.State.AttractReady;
    float _goStartTime            = -10f;
    float _scoreCheckStartTime    = -10f;
    int   _lastCountdownNum  = -1;
    float _numPulseStartTime = -10f;

    int   _lastCombo         = 0;
    float _comboPopStartTime = -10f;

    static int _sessionHighScore = 0;

    // ──────────────────────────────────────────────────────────────
    // 漂浮分數
    // ──────────────────────────────────────────────────────────────
    struct FloatingScore
    {
        public Vector3 worldPos;
        public string  text;
        public float   startTime;
        public Color   color;
    }
    readonly List<FloatingScore> _floats = new List<FloatingScore>();

    public void TriggerScorePopup(Vector3 worldPos, int amount, Color color)
    {
        _floats.Add(new FloatingScore
        {
            worldPos  = worldPos,
            text      = "+" + amount,
            startTime = Time.time,
            color     = color
        });
    }

    // ──────────────────────────────────────────────────────────────
    public Color accentGold  = new Color(1f,  0.82f, 0.25f);
    public Color accentGreen = new Color(0.2f, 0.85f, 0.4f);
    public Color accentRed   = new Color(0.95f, 0.2f, 0.2f);
    public Color bgDark      = new Color(0f, 0f, 0f, 0.55f);
    public Color timerNormal = new Color(0.2f, 0.7f, 1f);
    public Color timerUrgent = new Color(1f, 0.3f, 0.2f);

    GUIStyle  _huge, _big, _med, _small, _chipLabel, _chipValue;
    Texture2D _bgTex, _whiteTex, _timerFillTex, _timerBgTex;
    Texture2D _readyFillTex, _readyBgTex;

    void OnEnable()
    {
#if UNITY_EDITOR
        AutoAssignAgencyAssets();
#endif
        _bgTex        = MakeTex(bgDark);
        _whiteTex     = MakeTex(Color.white);
        _timerFillTex = MakeTex(timerNormal);
        _timerBgTex   = MakeTex(new Color(0.15f, 0.15f, 0.15f, 0.7f));
        _readyFillTex = MakeTex(accentGreen);
        _readyBgTex   = MakeTex(new Color(0.15f, 0.15f, 0.15f, 0.8f));
    }

    void OnDisable()
    {
        DestroyTex(ref _bgTex);
        DestroyTex(ref _whiteTex);
        DestroyTex(ref _timerFillTex);
        DestroyTex(ref _timerBgTex);
        DestroyTex(ref _readyFillTex);
        DestroyTex(ref _readyBgTex);
    }

    static Texture2D MakeTex(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }
    static void DestroyTex(ref Texture2D t) { if (t != null) { Destroy(t); t = null; } }

#if UNITY_EDITOR
    void OnValidate() { AutoAssignAgencyAssets(); }

    void AutoAssignAgencyAssets()
    {
        bool changed = false;
        changed |= AssignIfMissing(ref displayFont,              DisplayFontPath);
        changed |= AssignIfMissing(ref agencyLogo,               AgencyLogoPath);
        changed |= AssignIfMissing(ref agencyStartTitle,         AgencyStartTitlePath);
        changed |= AssignIfMissing(ref agencyCountdownBadge,     AgencyCountdownBadgePath);
        changed |= AssignIfMissing(ref agencyResultTrophy,       AgencyResultTrophyPath);
        changed |= AssignIfMissing(ref agencyWinnerBadge,        AgencyWinnerBadgePath);
        changed |= AssignIfMissing(ref agencyConfetti,           AgencyConfettiPath);
        changed |= AssignIfMissing(ref agencyCharacterLeft,      AgencyCharacterLeftPath);
        changed |= AssignIfMissing(ref agencyCharacterMidLeft,   AgencyCharacterMidLeftPath);
        changed |= AssignIfMissing(ref agencyCharacterMidRight,  AgencyCharacterMidRightPath);
        changed |= AssignIfMissing(ref agencyCharacterRight,     AgencyCharacterRightPath);
        if (changed) EditorUtility.SetDirty(this);
    }

    static bool AssignIfMissing<T>(ref T field, string assetPath) where T : Object
    {
        if (field != null) return false;
        field = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        return field != null;
    }
#endif

    void EnsureStyles()
    {
        if (_big != null) return;
        _huge      = Style(180, FontStyle.Bold,   TextAnchor.MiddleCenter, accentGold);
        _big       = Style(52,  FontStyle.Bold,   TextAnchor.MiddleCenter, Color.white);
        _med       = Style(30,  FontStyle.Bold,   TextAnchor.MiddleCenter, Color.white);
        _small     = Style(18,  FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1,1,1,0.75f));
        _chipLabel = Style(15,  FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1,1,1,0.6f));
        _chipValue = Style(42,  FontStyle.Bold,   TextAnchor.MiddleCenter, Color.white);
    }

    GUIStyle Style(int size, FontStyle fs, TextAnchor anchor, Color col)
    {
        var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = anchor };
        if (displayFont != null) s.font = displayFont;
        s.normal.textColor = col;
        return s;
    }

    void OnGUI()
    {
        EnsureStyles();
        var gm = GameManager.Instance;
        var pr = PoseReceiver.Instance;
        float W = Screen.width, H = Screen.height;

        GUI.DrawTexture(new Rect(0, 0, W, 90), _bgTex);

        if (gm != null)
        {
            if (gm.score > _sessionHighScore) _sessionHighScore = gm.score;

            // ── 左上：Score ──────────────────────────────────────
            float sX = W * scoreX;
            float sY = H * scoreY;
            DrawHudBox(new Rect(sX, sY, scoreBoxWidth, 74),
                labelScore, gm.score.ToString(), scoreFontSize);

            // ── 右上：High Score ──────────────────────────────────
            float rW = recordBoxWidth;
            float rX = W * recordX - rW;
            float rY = H * recordY;
            DrawHudBox(new Rect(rX, rY, rW, 74),
                $"{labelBest}  擋{gm.saves} 漏{gm.misses}",
                _sessionHighScore.ToString(), recordFontSize);

            // ── 中上：計時進度條 ──────────────────────────────────
            float pct = gm.roundDuration > 0f ? gm.timeRemaining / gm.roundDuration : 0f;
            pct = Mathf.Clamp01(pct);
            bool urgent = gm.timeRemaining <= 10f;
            Color fillCol = urgent ? timerUrgent : timerNormal;
            _timerFillTex.SetPixel(0, 0, fillCol); _timerFillTex.Apply();

            float barX = W * 0.28f, barW = W * 0.44f, barY = 28f, barH = 22f;
            GUI.DrawTexture(new Rect(barX, barY, barW, barH), _timerBgTex);
            GUI.DrawTexture(new Rect(barX, barY, barW * pct, barH), _timerFillTex);

            string timeStr = Mathf.CeilToInt(Mathf.Max(0, gm.timeRemaining)).ToString();
            GUI.Label(new Rect(barX, barY + 22, barW, 28), timeStr, _med);

            if (gm.state == GameManager.State.Playing)
            {
                string diff = gm.DifficultyLabel();
                Color dc = diff == "FRENZY!" ? accentRed :
                           diff == "HARD"    ? accentGold : accentGreen;
                GUI.Label(new Rect(barX, barY - 18, barW, 18), diff,
                    Style(16, FontStyle.Bold, TextAnchor.MiddleCenter, dc));
            }
        }

        // ── Pose 狀態（右下）────────────────────────────────────
        bool visible = pr != null && pr.isVisible;
        string poseStr = visible ? "● Pose Detected" : "○ Waiting for player";
        Color posCol   = visible ? new Color(0.15f, 0.9f, 0.6f) : new Color(0.6f, 0.6f, 0.6f);
        GUI.DrawTexture(new Rect(W - 250, H - 44, 240, 36), _bgTex);
        GUI.Label(new Rect(W - 250, H - 44, 240, 36), poseStr,
            Style(16, FontStyle.Normal, TextAnchor.MiddleCenter, posCol));

        if (gm == null) return;

        if (_prevState == GameManager.State.Countdown && gm.state == GameManager.State.Playing)
            _goStartTime = Time.time;
        if (_prevState != GameManager.State.ScoreCheck && gm.state == GameManager.State.ScoreCheck)
            _scoreCheckStartTime = Time.time;
        _prevState = gm.state;

        switch (gm.state)
        {
            case GameManager.State.AttractReady:
                DrawAttractReadyOverlay(gm);
                break;

            case GameManager.State.Calibrating:
                DrawCalibrationOverlay(pr);
                break;

            case GameManager.State.Countdown:
                DrawCountdownOverlay(gm);
                break;

            case GameManager.State.Playing:
                DrawGoPop(W, H);
                DrawComboDisplay(gm, W, H);
                DrawPhaseBanner(gm, W, H);
                break;

            case GameManager.State.ScoreCheck:
                DrawScoreCheckOverlay(W, H);
                break;

            case GameManager.State.NameInput:
                GUI.Label(new Rect(0, H * 0.28f, W, 120), "NEW HIGH SCORE", _big);
                GUI.Label(new Rect(0, H * 0.42f, W, 80), "Name Input Placeholder", _med);
                GUI.Label(new Rect(0, H * 0.50f, W, 60), $"PLAYER: {gm.currentPlayerName}", _med);
                GUI.Label(new Rect(0, H * 0.58f, W, 60),
                    "按 SPACE 確認預設名字  /  Press SPACE to confirm", _small);
                break;

            case GameManager.State.ResultShow:
                DrawEndCard(gm);
                break;
        }

        DrawFloatingScores(W, H);
    }

    // ──────────────────────────────────────────────────────────────
    // HUD Box — C. hudLabelFontSize 可調
    // ──────────────────────────────────────────────────────────────
    void DrawHudBox(Rect r, string label, string value, int valFontSize)
    {
        GUI.DrawTexture(r, _bgTex);
        var labelStyle = Style(hudLabelFontSize, FontStyle.Normal, TextAnchor.MiddleCenter,
                               new Color(1, 1, 1, 0.6f));
        var valueStyle = Style(valFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        GUI.Label(new Rect(r.x, r.y + 4,  r.width, 20),           label, labelStyle);
        GUI.Label(new Rect(r.x, r.y + 22, r.width, r.height - 22), value, valueStyle);
    }

    // ──────────────────────────────────────────────────────────────
    // Combo — A. labelCombo
    // ──────────────────────────────────────────────────────────────
    void DrawComboDisplay(GameManager gm, float W, float H)
    {
        if (gm.combo <= 0) { _lastCombo = 0; return; }

        if (gm.combo > _lastCombo)
            _comboPopStartTime = Time.time;
        _lastCombo = gm.combo;

        float popElapsed  = Time.time - _comboPopStartTime;
        float popProgress = Mathf.Clamp01(popElapsed / 0.3f);
        float popScale    = 1f + Mathf.Sin(popProgress * Mathf.PI) * comboPopStrength;

        Color comboColor;
        if      (gm.combo >= 10) comboColor = new Color(1f, 0.92f, 0.016f);
        else if (gm.combo >= 5)  comboColor = new Color(1f, 0.5f,  0f);
        else                     comboColor = new Color(0.85f, 0.85f, 0.85f);

        if (gm.combo >= 10)
            popScale += Mathf.Sin(Time.time * 18f) * 0.06f;

        int   fontSize = Mathf.RoundToInt(comboBaseFontSize * popScale);
        float cy       = H * comboTextY;
        float labelH   = fontSize * 1.5f;
        var   st       = Style(fontSize, FontStyle.Bold, TextAnchor.MiddleCenter, comboColor);
        GUI.Label(new Rect(0, cy - labelH * 0.5f, W, labelH),
            $"{labelCombo} ×{gm.combo}", st);
    }

    // ──────────────────────────────────────────────────────────────
    // Playing 階段橫幅 — A. labelFinal10
    // ──────────────────────────────────────────────────────────────
    void DrawPhaseBanner(GameManager gm, float W, float H)
    {
        if (gm.CurrentPhase() == GameManager.PlayPhase.Tutorial)
        {
            GUI.Label(new Rect(0, H * 0.10f, W, 70), "教學示範球 — 接住第一球！",
                Style(54, FontStyle.Bold, TextAnchor.MiddleCenter, accentGreen));
        }
        else if (gm.CurrentPhase() == GameManager.PlayPhase.SpecialBalls)
        {
            GUI.Label(new Rect(0, H * 0.08f, W, 80), "SPECIAL BALLS!",
                Style(58, FontStyle.Bold, TextAnchor.MiddleCenter, accentGold));
        }
        else if (gm.CurrentPhase() == GameManager.PlayPhase.FinalRush)
        {
            GUI.Label(new Rect(0, H * 0.08f, W, 80), labelFinal10,
                Style(64, FontStyle.Bold, TextAnchor.MiddleCenter, timerUrgent));
        }
    }

    // ──────────────────────────────────────────────────────────────
    // 漂浮得分 popup
    // B. Graphics.DrawTexture glow (Repaint guard)
    // C. Rect 寬度改 W*0.25f，TextAnchor.MiddleCenter
    // ──────────────────────────────────────────────────────────────
    void DrawFloatingScores(float W, float H)
    {
        if (_floats.Count == 0) return;
        if (Camera.main == null) return;

        float lifetime   = 1.0f;
        float risePixels = 80f;

        for (int i = _floats.Count - 1; i >= 0; i--)
        {
            var   f        = _floats[i];
            float t        = Time.time - f.startTime;
            if (t >= lifetime) { _floats.RemoveAt(i); continue; }

            float progress = t / lifetime;
            float alpha    = Mathf.Pow(1f - progress, 1.5f);

            Vector3 screen = Camera.main.WorldToScreenPoint(f.worldPos);
            if (screen.z < 0f) continue;

            float sx = screen.x;
            float sy = H - screen.y - progress * risePixels;

            float fs     = popupFontSize;
            float rectW  = W * 0.25f;
            float rectH  = fs * 1.8f;
            var   popRect = new Rect(sx - rectW * 0.5f, sy - fs * 0.5f, rectW, rectH);

            // B. Glow texture（僅 Repaint 事件呼叫 Graphics.DrawTexture）
            if (glowMaterial != null && reactTexture != null &&
                Event.current.type == EventType.Repaint)
            {
                float glowAlpha = Mathf.Clamp01(alpha * glowIntensity * 0.4f);
                var   glowRect  = new Rect(
                    sx - popupGlowSize * 0.5f,
                    sy - popupGlowSize * 0.5f,
                    popupGlowSize, popupGlowSize);
                var oldColor = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, glowAlpha);
                Graphics.DrawTexture(glowRect, reactTexture, glowMaterial);
                GUI.color = oldColor;
            }

            // 文字 popup
            var st = Style((int)fs, FontStyle.Bold, TextAnchor.MiddleCenter,
                           new Color(f.color.r, f.color.g, f.color.b, alpha));
            GUI.Label(popRect, f.text, st);
        }
    }

    // ──────────────────────────────────────────────────────────────
    // Score Check — Motion Graphic 沖入效果
    // ──────────────────────────────────────────────────────────────
    void DrawScoreCheckOverlay(float W, float H)
    {
        float elapsed  = Mathf.Max(0f, Time.time - _scoreCheckStartTime);
        float flyT     = Mathf.Clamp01(elapsed / scoreCheckFlyDuration);

        // EaseOutBack：過衝再彈返
        float s        = scoreCheckOvershoot + 1f;
        float easedT   = flyT == 1f ? 1f :
            1f + s * Mathf.Pow(flyT - 1f, 3f) + scoreCheckOvershoot * Mathf.Pow(flyT - 1f, 2f);
        easedT         = Mathf.Clamp(easedT, -0.3f, 1.3f);

        // 起始偏移（由螢幕外沖入）
        float offX = 0f, offY = 0f;
        switch (scoreCheckFlyFrom)
        {
            case FlyFromDir.Right:  offX =  W * (1f - easedT); break;
            case FlyFromDir.Left:   offX = -W * (1f - easedT); break;
            case FlyFromDir.Top:    offY = -H * (1f - easedT); break;
            case FlyFromDir.Bottom: offY =  H * (1f - easedT); break;
        }

        // Overshoot 瞬間 scale（約 flyT 0.5~0.65 是 overshoot peak）
        float scalePeak = Mathf.Clamp01((flyT - 0.45f) / 0.2f) *
                          Mathf.Clamp01((0.8f - flyT)  / 0.15f);
        float scaleMul  = 1f + scalePeak * 0.18f;

        // Entry Flash：撞擊爆白（flyT ≈ 0.52~0.65）
        float flashRaw  = Mathf.Clamp01((flyT - 0.50f) / 0.04f) *
                          Mathf.Clamp01((0.65f - flyT)  / 0.13f);
        float flashA    = flashRaw * scoreCheckFlashStrength;

        // 主標題
        int   titleFs   = Mathf.RoundToInt(scoreCheckFontSize * scaleMul);
        float titleCy   = H * scoreCheckTitleY;
        Color titleCol  = Color.Lerp(scoreCheckColor, Color.white, flashA);
        titleCol.a      = scoreCheckColor.a + flashA * 0.5f;

        // 副標題：延遲 0.15s 淡入
        float subElapsed = Mathf.Max(0f, elapsed - 0.15f);
        float subAlpha   = Mathf.Clamp01(subElapsed / 0.3f);
        float subOffY    = (1f - subAlpha) * 18f;

        // ── 背景半透明條 ──
        float stripH = titleFs * 2.2f;
        GUI.DrawTexture(new Rect(0, titleCy + offY - stripH * 0.35f, W, stripH), _bgTex);

        // ── 主標題（帶位移 + scale pivot 中央）──
        Matrix4x4 oldMatrix = GUI.matrix;
        float pivotX = W * 0.5f;
        float pivotY = titleCy + offY;
        GUIUtility.ScaleAroundPivot(new Vector2(scaleMul, scaleMul), new Vector2(pivotX, pivotY));
        GUI.Label(
            new Rect(offX, titleCy + offY - titleFs * 0.8f, W, titleFs * 1.6f),
            labelScoreCheck,
            Style(titleFs, FontStyle.Bold, TextAnchor.MiddleCenter, titleCol));
        GUI.matrix = oldMatrix;

        // ── 副標題 ──
        if (subAlpha > 0f)
        {
            Color sc = scoreCheckSubColor;
            sc.a *= subAlpha;
            GUI.Label(
                new Rect(0, H * scoreCheckSubY + subOffY, W, scoreCheckSubFontSize * 1.8f),
                labelScoreCheckSub,
                Style(scoreCheckSubFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, sc));
        }

        // ── 爆白閃光蓋層 ──
        if (flashA > 0.01f)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, flashA * 0.55f);
            GUI.DrawTexture(new Rect(0, 0, W, H), _whiteTex);
            GUI.color = old;
        }
    }

    // ──────────────────────────────────────────────────────────────
    // Attract / Ready 畫面 — A. labelReady
    // ──────────────────────────────────────────────────────────────
    void DrawAttractReadyOverlay(GameManager gm)
    {
        float W = Screen.width, H = Screen.height;

        float logoAlpha = 0.6f + 0.4f * Mathf.Sin(Time.time * 3f);
        DrawAgencyAnchored(agencyLogo,
            W * logoX, H * logoY, W * logoWidth, H * logoHeight, 0.5f, 0f, logoAlpha);

        DrawAttractCharacterLayers(W, H);

        float breathe = 1f + Mathf.Sin(Time.time * 4f) * 0.05f;
        DrawAgencyCentered(agencyStartTitle,
            W * startBtnX, H * startBtnY,
            W * startBtnWidth * breathe, H * startBtnHeight * breathe, 1f);

        float pct    = Mathf.Clamp01(gm.readyHoldProgress01);
        float panelW = W * promptBoxWidth;
        float panelH = H * promptBoxHeight;
        float panelX = W * promptBoxX - panelW * 0.5f;
        float panelY = H * promptBoxY;

        float barW = panelW * 0.78f;
        float barH = 20f;
        float barX = panelX + (panelW - barW) * 0.5f;
        float barY = panelY + panelH * 0.68f;

        Color readyCol = gm.isReadyPoseActive ? accentGreen : new Color(0.55f, 0.55f, 0.55f);
        _readyFillTex.SetPixel(0, 0, readyCol); _readyFillTex.Apply();

        GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), _bgTex);

        float blink     = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
        var bigPrompt   = Style(promptFontSize,   FontStyle.Bold,   TextAnchor.MiddleCenter, new Color(1f,1f,1f,blink));
        var smallPrompt = Style(promptEnFontSize, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1f,1f,1f,blink*0.9f));

        // A. labelReady 替換硬碼字串
        GUI.Label(new Rect(panelX, panelY + panelH * 0.04f, panelW, panelH * 0.40f),
            labelReady, bigPrompt);
        GUI.Label(new Rect(panelX, panelY + panelH * 0.44f, panelW, panelH * 0.25f),
            "Raise both hands and hold to start", smallPrompt);

        GUI.DrawTexture(new Rect(barX, barY, barW, barH), _readyBgTex);
        GUI.DrawTexture(new Rect(barX, barY, barW * pct, barH), _readyFillTex);

        string progressText = gm.isReadyPoseActive
            ? $"準備中 {gm.readyHoldTime:0.0} / {gm.readyHoldDuration:0.0}s"
            : "請先把雙手舉高";
        GUI.Label(new Rect(barX, barY + barH + 2f, barW, 26f), progressText, _small);
    }

    void DrawAttractCharacterLayers(float W, float H)
    {
        DrawAgencyAnchored(agencyCharacterLeft,
            W * charLeftX, H, W * charLeftWidth, H * charLeftHeight, 0f, 1f, 1f);
        DrawAgencyAnchored(agencyCharacterMidLeft,
            W * charMidLeftX, H, W * charMidLeftWidth, H * charMidLeftHeight, 0f, 1f, 1f);
        DrawAgencyAnchored(agencyCharacterMidRight,
            W * charMidRightX, H, W * charMidRightWidth, H * charMidRightHeight, 1f, 1f, 1f);
        DrawAgencyAnchored(agencyCharacterRight,
            W * charRightX, H, W * charRightWidth, H * charRightHeight, 1f, 1f, 1f);
    }

    // ──────────────────────────────────────────────────────────────
    // Countdown
    // ──────────────────────────────────────────────────────────────
    void DrawCountdownOverlay(GameManager gm)
    {
        float W = Screen.width, H = Screen.height;

        int currentNum = Mathf.CeilToInt(Mathf.Max(0f, gm.countdownRemaining));
        if (currentNum != _lastCountdownNum && currentNum > 0)
        {
            _numPulseStartTime = Time.time;
            _lastCountdownNum  = currentNum;
        }

        float elapsed  = Time.time - _numPulseStartTime;
        float progress = Mathf.Clamp01(elapsed / 1.0f);
        float scaleMul = 1f + progress * (countdownMaxScale - 1f);
        float alpha    = Mathf.Pow(1f - progress, 2f);

        float decay   = Mathf.Pow(1f - progress, 2f);
        float wiggleX = Mathf.Sin(elapsed * countdownWiggleSpeed)        * countdownWiggleAmount * decay;
        float wiggleY = Mathf.Cos(elapsed * countdownWiggleSpeed * 1.2f) * countdownWiggleAmount * decay;

        float wiggledCx = W * 0.5f           + wiggleX;
        float wiggledCy = H * countdownTimerY + wiggleY;

        float badgeW = W * 0.28f * countdownTimerScale;
        float badgeH = H * 0.5f  * countdownTimerScale;
        DrawAgencyCentered(agencyCountdownBadge, wiggledCx, wiggledCy, badgeW, badgeH, 1f);

        if (currentNum > 0)
        {
            int scaledFontSize = Mathf.RoundToInt(countdownNumFontSize * scaleMul);
            var bigNum = Style(scaledFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, accentGold);
            float numH = scaledFontSize * 1.6f;
            GUI.color  = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            GUI.Label(new Rect(wiggleX, wiggledCy - numH * 0.5f, W, numH),
                currentNum.ToString(), bigNum);
            GUI.color  = Color.white;
        }

        var readyStyle = Style(readyTextFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        GUI.Label(new Rect(0, H * readyTextY, W, readyTextFontSize * 1.8f),
            "預備守門！ Get Ready!", readyStyle);
    }

    // ──────────────────────────────────────────────────────────────
    // GO! 彈出
    // ──────────────────────────────────────────────────────────────
    void DrawGoPop(float W, float H)
    {
        float elapsed = Time.time - _goStartTime;
        if (elapsed < 0f || elapsed >= goDisplayDuration) return;

        float goProgress = elapsed / goDisplayDuration;
        float scaleMul;
        if      (goProgress < 0.3f) scaleMul = Mathf.Lerp(0f,   1.2f, goProgress / 0.3f);
        else if (goProgress < 0.5f) scaleMul = Mathf.Lerp(1.2f, 1.0f, (goProgress - 0.3f) / 0.2f);
        else                        scaleMul = 1.0f;

        float goAlpha = goProgress > 0.7f ? 1f - (goProgress - 0.7f) / 0.3f : 1f;

        float cy   = H * countdownTimerY;
        float numH = countdownNumFontSize * 1.6f * scaleMul;
        var oldCol = GUI.color;
        GUI.color  = new Color(1f, 1f, 1f, Mathf.Clamp01(goAlpha));
        GUI.Label(new Rect(0, cy - numH * 0.5f, W, numH), "開始！",
            Style(countdownNumFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, accentGreen));
        GUI.color  = oldCol;
    }

    // ──────────────────────────────────────────────────────────────
    // Calibration
    // ──────────────────────────────────────────────────────────────
    void DrawCalibrationOverlay(PoseReceiver pr)
    {
        float W = Screen.width, H = Screen.height;
        GUI.Label(new Rect(0, H * 0.24f, W, 120), "CALIBRATING PLAYER", _big);

        string headlineZh = "請站在玩家區，雙手保持穩定";
        string headlineEn = "Stand in the player zone and hold both hands steady";
        if (pr != null && pr.useLedWallMountCalibrationBase)
        {
            headlineZh = $"請站在牆前地面 {pr.playerUseDistanceMinMeters:0.0}m - {pr.playerUseDistanceMaxMeters:0.0}m 玩家區，雙手保持穩定";
            headlineEn = $"Stand {pr.playerUseDistanceMinMeters:0.0}m - {pr.playerUseDistanceMaxMeters:0.0}m from the wall in the player zone and hold steady";
        }
        else if (pr != null)
        {
            headlineZh = $"請站在 Kinect 前方約 {pr.targetPlayerDistanceMeters:0.0}m，雙手保持穩定";
            headlineEn = $"Stand around {pr.targetPlayerDistanceMeters:0.0}m from Kinect and hold both hands steady";
        }

        GUI.Label(new Rect(0, H * 0.36f, W, 48), headlineZh, _med);
        GUI.Label(new Rect(0, H * 0.42f, W, 36), headlineEn, _small);

        float pct  = pr != null ? Mathf.Clamp01(pr.calibrationProgress01) : 0f;
        float barW = Mathf.Min(560f, W * 0.56f);
        float barH = 28f;
        float barX = (W - barW) * 0.5f;
        float barY = H * 0.52f;
        _readyFillTex.SetPixel(0, 0, accentGold); _readyFillTex.Apply();
        GUI.DrawTexture(new Rect(barX, barY, barW, barH), _readyBgTex);
        GUI.DrawTexture(new Rect(barX, barY, barW * pct, barH), _readyFillTex);

        string distanceText = "Waiting for Kinect samples...";
        if (pr != null)
        {
            if (pr.useLedWallMountCalibrationBase)
            {
                distanceText = $"Ground distance {pr.measuredPlayerGroundDistanceMeters:0.00}m / Zone {pr.playerUseDistanceMinMeters:0.00}-{pr.playerUseDistanceMaxMeters:0.00}m   |   Tilt {pr.estimatedKinectDownTiltDegrees:0.0}°";
                if (!pr.isPlayerDistanceAcceptable && pr.measuredPlayerGroundDistanceMeters > 0.01f)
                {
                    float zoneMid = 0.5f * (pr.playerUseDistanceMinMeters + pr.playerUseDistanceMaxMeters);
                    distanceText += pr.measuredPlayerGroundDistanceMeters > zoneMid
                        ? "  |  Step slightly toward the wall" : "  |  Step slightly away from the wall";
                }
                else if (pr.isPlayerDistanceAcceptable) distanceText += "  |  OK";
            }
            else
            {
                distanceText = $"Distance {pr.measuredPlayerDistanceMeters:0.00}m / Target {pr.targetPlayerDistanceMeters:0.00}m";
                if (!pr.isPlayerDistanceAcceptable && pr.measuredPlayerDistanceMeters > 0.01f)
                    distanceText += pr.measuredPlayerDistanceMeters > pr.targetPlayerDistanceMeters
                        ? "  |  Move slightly closer" : "  |  Move slightly back";
                else if (pr.isPlayerDistanceAcceptable) distanceText += "  |  OK";
            }
        }
        GUI.Label(new Rect(0, barY + 38f, W, 36f), distanceText, _small);
        if (pr != null)
            GUI.Label(new Rect(0, barY + 70f, W, 36f),
                $"Samples: {pr.calibrationCollectedSamples}   Jitter: {pr.measuredKinectJitter:0.0000}   Direct Z: {pr.measuredPlayerDistanceMeters:0.00}m", _small);
    }

    // ──────────────────────────────────────────────────────────────
    // End Card  (參數化 Layout v2)
    // ──────────────────────────────────────────────────────────────
    void DrawEndCard(GameManager gm)
    {
        float W = Screen.width, H = Screen.height;

        // ── 1. confetti 全屏背景 ──────────────────────────────────
        DrawAgencyFullScreen(agencyConfetti, 0f, 0f, W, H, ScaleMode.ScaleAndCrop, 0.9f, 0.22f);

        // ── 2. 半透明底框（用 resultBoxColor 控制顏色/透明度）────────
        float cW = W * resultBoxWidthMultiplier;
        float cH = H * resultBoxHeightMultiplier;
        float cX = (W - cW) * 0.5f;
        float cY = (H - cH) * 0.5f;
        var   oldGuiColor = GUI.color;
        GUI.color = resultBoxColor;
        GUI.DrawTexture(new Rect(cX, cY, cW, cH), _whiteTex);
        GUI.color = oldGuiColor;

        // ── 3. 獎盃 + 徽章（resultTrophyX / Y / Scale）──────────────
        float trophyW  = W * 0.24f * resultTrophyScale;
        float trophyH  = H * 0.34f * resultTrophyScale;
        float badgeW   = W * 0.34f * resultTrophyScale;
        float badgeH   = H * 0.13f * resultTrophyScale;
        float trophyCx = W * resultTrophyX;
        float trophyCy = H * resultTrophyY;
        DrawAgencyCentered(agencyResultTrophy, trophyCx, trophyCy,                   trophyW, trophyH, 1f);
        DrawAgencyCentered(agencyWinnerBadge,  trophyCx, trophyCy - trophyH * 0.62f, badgeW,  badgeH,  1f);

        // ── 4. 文字區（resultTextStartY 起，每行 += resultTextLineSpacing）──
        float ty = H * resultTextStartY;
        float sp = resultTextLineSpacing;

        // "FULL TIME" — 主色
        var stMain = Style(resultSubTextFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, resultMainScoreColor);
        GUI.Label(new Rect(cX, ty, cW, sp), "FULL TIME", stMain);
        ty += sp;

        // Grade 大字 — 保持金色 accentGold
        var stGrade = Style(resultMainScoreFontSize + 30, FontStyle.Bold, TextAnchor.MiddleCenter, accentGold);
        float gradeH = (resultMainScoreFontSize + 30) * 1.5f;
        GUI.Label(new Rect(cX, ty, cW, gradeH), gm.Grade(), stGrade);
        ty += gradeH * 0.85f;

        // 總分 — 主色
        var stScore = Style(resultMainScoreFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, resultMainScoreColor);
        GUI.Label(new Rect(cX, ty, cW, sp), $"總分 Score: {gm.score}", stScore);
        ty += sp;

        // 擋/漏/Combo 細節 — 副色
        var stSub = Style(resultSubTextFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, resultSubTextColor);
        GUI.Label(new Rect(cX, ty, cW, sp),
            $"擋到 {gm.saves}  |  漏波 {gm.misses}  |  最長 Combo ×{gm.maxCombo}", stSub);
        ty += sp;

        // 排名 — 主色
        GUI.Label(new Rect(cX, ty, cW, sp), "本局排名 Ranking: #1 / Top 10", stScore);
        ty += sp;

        // 拍照倒數 — 純數字
        float remainingResultTime = Mathf.Max(0f, gm.resultShowDuration - (Time.time - gm._resultStartedAt));
        var stTiny = Style(resultSubTextFontSize - 6, FontStyle.Normal, TextAnchor.MiddleCenter,
                           new Color(resultSubTextColor.r, resultSubTextColor.g, resultSubTextColor.b, 0.75f));
        GUI.Label(new Rect(cX, ty, cW, sp), $"{Mathf.CeilToInt(remainingResultTime)}", stTiny);

        // ── 5. 底部提示/進度條（固定在 resultPromptY）──────────────
        float promptY = H * resultPromptY;

        if (gm.allowResultHandsUpRestart)
        {
            float barW = cW * 0.62f;
            float barH = 24f;
            float barX = cX + (cW - barW) * 0.5f;
            float pct  = Mathf.Clamp01(gm.resultRestartProgress01);
            Color fillCol = gm.isReadyPoseActive ? accentGreen : new Color(0.55f, 0.55f, 0.55f);
            _readyFillTex.SetPixel(0, 0, fillCol); _readyFillTex.Apply();
            GUI.DrawTexture(new Rect(barX, promptY, barW, barH), _readyBgTex);
            GUI.DrawTexture(new Rect(barX, promptY, barW * pct, barH), _readyFillTex);

            string prompt;
            if (!gm.isResultRestartArmed)
                prompt = "請放下雙手...  /  Lower your hands...";
            else if (gm.isReadyPoseActive)
                prompt = $"下一位玩家準備中 {gm.resultRestartProgress01 * gm.readyHoldDuration:0.0} / {gm.readyHoldDuration:0.0}s";
            else
                prompt = "下一位玩家：雙手舉起並維持開始  /  Next player: raise both hands to start";
            GUI.Label(new Rect(cX, promptY + barH + 4f, cW, 34), prompt, stTiny);
        }
        else
        {
            GUI.Label(new Rect(cX, promptY, cW, 34),
                "按 SPACE 再玩  /  Press SPACE to play again", stTiny);
        }
    }

    // ──────────────────────────────────────────────────────────────
    // 繪圖工具
    // ──────────────────────────────────────────────────────────────
    void DrawAgencyCentered(Texture2D tex, float centerX, float centerY,
        float width, float height, float alpha = 1f)
    {
        if (tex == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * agencyOverlayAlpha));
        GUI.DrawTexture(new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height),
            tex, ScaleMode.ScaleToFit, true);
        GUI.color = old;
    }

    void DrawAgencyFullScreen(Texture2D tex, float x, float y, float width, float height,
        ScaleMode scaleMode, float alpha = 1f, float heightFactor = 1f)
    {
        if (tex == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * agencyOverlayAlpha));
        GUI.DrawTexture(new Rect(x, y, width, height * heightFactor), tex, scaleMode, true);
        GUI.color = old;
    }

    void DrawAgencyAnchored(Texture2D tex, float anchorX, float anchorY,
        float width, float height, float pivotX, float pivotY, float alpha = 1f)
    {
        if (tex == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * agencyOverlayAlpha));
        GUI.DrawTexture(new Rect(anchorX - width * pivotX, anchorY - height * pivotY, width, height),
            tex, ScaleMode.ScaleToFit, true);
        GUI.color = old;
    }
}
