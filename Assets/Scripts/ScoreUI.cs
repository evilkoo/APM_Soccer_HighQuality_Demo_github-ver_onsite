using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Full HUD overhaul — Kinect Soccer style.
/// Top bar: Score (left) | Timer progress bar (center) | Saves (right)
/// Center overlays: Countdown, Get Ready, Calibration, FRENZY, End card.
/// Bottom: Pose status + Difficulty label.
/// </summary>
public class ScoreUI : MonoBehaviour
{
#if UNITY_EDITOR
    const string DisplayFontPath = "Assets/agenecy desgin/game graphic_v3_Folder/game graphic_v3_Folder/Fonts/good timing bd.otf";
    const string AgencyLogoPath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_logo_apm.png";
    const string AgencyStartTitlePath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_game_start_title.png";
    const string AgencyCountdownBadgePath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_countdown_badge.png";
    const string AgencyResultTrophyPath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_result_trophy.png";
    const string AgencyWinnerBadgePath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_result_winner_badge.png";
    const string AgencyConfettiPath = "Assets/agenecy desgin/AgencyArtExported/Layers/agency_confetti_2400x1400.png.png";
    const string AgencyCharacterLeftPath = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 22000.png";
    const string AgencyCharacterMidLeftPath = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 32000.png";
    const string AgencyCharacterMidRightPath = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 42000.png";
    const string AgencyCharacterRightPath = "Assets/agenecy desgin/AgencyArtExported/Layers/character/資產 52000.png";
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
    // Inspector 可調：Attract / Ready 畫面佈局
    // ──────────────────────────────────────────────────────────────

    [Header("Agency Start Layout - Logo")]
    [SerializeField, Range(0f, 1f)] float logoX = 0.5f;
    [SerializeField, Range(0f, 1f)] float logoY = 0.05f;
    [SerializeField, Range(0f, 2f)] float logoWidth = 0.20f;
    [SerializeField, Range(0f, 2f)] float logoHeight = 0.10f;

    [Header("Agency Start Layout - GAME START Button")]
    [SerializeField, Range(0f, 1f)] float startBtnX = 0.5f;
    [SerializeField, Range(0f, 1f)] float startBtnY = 0.5f;
    [SerializeField, Range(0f, 2f)] float startBtnWidth = 0.42f;
    [SerializeField, Range(0f, 2f)] float startBtnHeight = 0.22f;

    [Header("Agency Start Layout - Characters (全部底邊貼齊螢幕最底)")]
    [SerializeField, Range(0f, 1f)] float charLeftX = 0.04f;
    [SerializeField, Range(0f, 2f)] float charLeftWidth = 0.22f;
    [SerializeField, Range(0f, 2f)] float charLeftHeight = 0.62f;

    [SerializeField, Range(0f, 1f)] float charMidLeftX = 0.20f;
    [SerializeField, Range(0f, 2f)] float charMidLeftWidth = 0.16f;
    [SerializeField, Range(0f, 2f)] float charMidLeftHeight = 0.48f;

    [SerializeField, Range(0f, 1f)] float charMidRightX = 0.80f;
    [SerializeField, Range(0f, 2f)] float charMidRightWidth = 0.16f;
    [SerializeField, Range(0f, 2f)] float charMidRightHeight = 0.48f;

    [SerializeField, Range(0f, 1f)] float charRightX = 0.96f;
    [SerializeField, Range(0f, 2f)] float charRightWidth = 0.26f;
    [SerializeField, Range(0f, 2f)] float charRightHeight = 0.72f;   // 紫怪獨立高度

    [Header("Agency Start Layout - Prompt Box (提示框與字)")]
    [SerializeField, Range(0f, 1f)]  float promptBoxX      = 0.5f;    // 水平中心（0~1）
    [SerializeField, Range(0f, 1f)]  float promptBoxY      = 0.65f;   // 頂邊起始 Y（佔螢幕比）
    [SerializeField, Range(0f, 1f)]  float promptBoxWidth  = 0.48f;   // 框寬（佔螢幕比）
    [SerializeField, Range(0f, 1f)]  float promptBoxHeight = 0.18f;   // 框高（佔螢幕比）
    [SerializeField, Range(10, 100)] int   promptFontSize  = 40;      // 中文提示字大小
    [SerializeField, Range(10, 80)]  int   promptEnFontSize = 22;     // 英文提示字大小

    [Header("Agency Countdown Layout")]
    [SerializeField, Range(0f, 1f)]   float countdownTimerY     = 0.4f;   // 橙色計時器的 Y 軸位置
    [SerializeField, Range(0.1f, 2f)] float countdownTimerScale = 1.0f;   // 橙色計時器的縮放大小
    [SerializeField, Range(10, 150)]  int   countdownNumFontSize = 80;    // 3,2,1 數字字體大小
    [SerializeField, Range(0f, 1f)]   float readyTextY          = 0.65f;  // 「預備守門」文字 Y 軸
    [SerializeField, Range(10, 100)]  int   readyTextFontSize   = 35;     // 「預備守門」文字字體大小
    [SerializeField, Range(0.5f, 3f)] float countdownMaxScale   = 1.8f;   // 3,2,1 最大擴散倍率
    [SerializeField, Range(0.3f, 2f)] float goDisplayDuration   = 1.0f;   // 「開始！」顯示時長（秒）

    [Header("Agency Countdown Layout - Wiggle Options")]
    [SerializeField, Range(0f, 50f)]   float countdownWiggleAmount = 15f;  // 抖動幅度（像素）
    [SerializeField, Range(10f, 100f)] float countdownWiggleSpeed  = 45f;  // 抖動頻率

    // 狀態轉換追蹤（純 ScoreUI 本地，唔郁 GameManager）
    GameManager.State _prevState = GameManager.State.AttractReady;
    float _goStartTime = -10f;
    int   _lastCountdownNum  = -1;
    float _numPulseStartTime = -10f;

    // ──────────────────────────────────────────────────────────────

    public Color accentGold = new Color(1f, 0.82f, 0.25f);
    public Color accentGreen = new Color(0.2f, 0.85f, 0.4f);
    public Color accentRed = new Color(0.95f, 0.2f, 0.2f);
    public Color bgDark = new Color(0f, 0f, 0f, 0.55f);
    public Color timerNormal = new Color(0.2f, 0.7f, 1f);
    public Color timerUrgent = new Color(1f, 0.3f, 0.2f);

    GUIStyle _huge, _big, _med, _small, _chipLabel, _chipValue;
    Texture2D _bgTex, _whiteTex, _timerFillTex, _timerBgTex;
    Texture2D _readyFillTex, _readyBgTex;

    void OnEnable()
    {
#if UNITY_EDITOR
        AutoAssignAgencyAssets();
#endif
        _bgTex = MakeTex(bgDark);
        _whiteTex = MakeTex(Color.white);
        _timerFillTex = MakeTex(timerNormal);
        _timerBgTex = MakeTex(new Color(0.15f, 0.15f, 0.15f, 0.7f));
        _readyFillTex = MakeTex(accentGreen);
        _readyBgTex = MakeTex(new Color(0.15f, 0.15f, 0.15f, 0.8f));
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
    void OnValidate()
    {
        AutoAssignAgencyAssets();
    }

    void AutoAssignAgencyAssets()
    {
        bool changed = false;
        changed |= AssignIfMissing(ref displayFont, DisplayFontPath);
        changed |= AssignIfMissing(ref agencyLogo, AgencyLogoPath);
        changed |= AssignIfMissing(ref agencyStartTitle, AgencyStartTitlePath);
        changed |= AssignIfMissing(ref agencyCountdownBadge, AgencyCountdownBadgePath);
        changed |= AssignIfMissing(ref agencyResultTrophy, AgencyResultTrophyPath);
        changed |= AssignIfMissing(ref agencyWinnerBadge, AgencyWinnerBadgePath);
        changed |= AssignIfMissing(ref agencyConfetti, AgencyConfettiPath);
        changed |= AssignIfMissing(ref agencyCharacterLeft, AgencyCharacterLeftPath);
        changed |= AssignIfMissing(ref agencyCharacterMidLeft, AgencyCharacterMidLeftPath);
        changed |= AssignIfMissing(ref agencyCharacterMidRight, AgencyCharacterMidRightPath);
        changed |= AssignIfMissing(ref agencyCharacterRight, AgencyCharacterRightPath);

        if (changed)
            EditorUtility.SetDirty(this);
    }

    static bool AssignIfMissing<T>(ref T field, string assetPath) where T : Object
    {
        if (field != null)
            return false;

        field = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        return field != null;
    }
#endif

    void EnsureStyles()
    {
        if (_big != null) return;
        _huge = Style(180, FontStyle.Bold, TextAnchor.MiddleCenter, accentGold);
        _big = Style(52, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        _med = Style(30, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        _small = Style(18, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.75f));
        _chipLabel = Style(15, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.6f));
        _chipValue = Style(42, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
    }

    GUIStyle Style(int size, FontStyle fs, TextAnchor anchor, Color col)
    {
        var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = anchor };
        if (displayFont != null)
            s.font = displayFont;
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
            DrawChip(new Rect(16, 8, 160, 74), "分數 SCORE", gm.score.ToString());

            DrawChip(new Rect(W - 176, 8, 160, 74),
                $"擋 {gm.saves}  漏 {gm.misses}", gm.combo > 0 ? $"COMBO ×{gm.combo}" : "");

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
                           diff == "HARD" ? accentGold : accentGreen;
                var ds = Style(16, FontStyle.Bold, TextAnchor.MiddleCenter, dc);
                GUI.Label(new Rect(barX, barY - 18, barW, 18), diff, ds);
            }
        }

        bool visible = pr != null && pr.isVisible;
        string poseStr = visible ? "● Pose Detected" : "○ Waiting for player";
        Color posCol = visible ? new Color(0.15f, 0.9f, 0.6f) : new Color(0.6f, 0.6f, 0.6f);
        GUI.DrawTexture(new Rect(W - 250, H - 44, 240, 36), _bgTex);
        var ps = Style(16, FontStyle.Normal, TextAnchor.MiddleCenter, posCol);
        GUI.Label(new Rect(W - 250, H - 44, 240, 36), poseStr, ps);

        if (gm == null) return;

        // ── 偵測 Countdown → Playing 轉換，記錄 GO! 開始時間 ──────
        if (_prevState == GameManager.State.Countdown && gm.state == GameManager.State.Playing)
            _goStartTime = Time.time;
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
                // GO! 彈出特效（喺 Playing 頭段疊畫，goDisplayDuration 秒後自動消失）
                DrawGoPop(W, H);
                if (gm.CurrentPhase() == GameManager.PlayPhase.Tutorial)
                {
                    var ts = Style(54, FontStyle.Bold, TextAnchor.MiddleCenter, accentGreen);
                    GUI.Label(new Rect(0, H * 0.10f, W, 70), "教學示範球 — 接住第一球！", ts);
                }
                else if (gm.CurrentPhase() == GameManager.PlayPhase.SpecialBalls)
                {
                    var ss = Style(58, FontStyle.Bold, TextAnchor.MiddleCenter, accentGold);
                    GUI.Label(new Rect(0, H * 0.08f, W, 80), "SPECIAL BALLS!", ss);
                }
                else if (gm.CurrentPhase() == GameManager.PlayPhase.FinalRush)
                {
                    var fs = Style(64, FontStyle.Bold, TextAnchor.MiddleCenter, timerUrgent);
                    GUI.Label(new Rect(0, H * 0.08f, W, 80), "FINAL 10 SECONDS!", fs);
                }
                break;

            case GameManager.State.ScoreCheck:
                GUI.Label(new Rect(0, H * 0.32f, W, 120), "SCORE CHECK", _big);
                GUI.Label(new Rect(0, H * 0.46f, W, 80),
                    "正在確認是否進入排行榜...", _med);
                break;

            case GameManager.State.NameInput:
                GUI.Label(new Rect(0, H * 0.28f, W, 120), "NEW HIGH SCORE", _big);
                GUI.Label(new Rect(0, H * 0.42f, W, 80),
                    "Name Input Placeholder", _med);
                GUI.Label(new Rect(0, H * 0.50f, W, 60),
                    $"PLAYER: {gm.currentPlayerName}", _med);
                GUI.Label(new Rect(0, H * 0.58f, W, 60),
                    "按 SPACE 確認預設名字  /  Press SPACE to confirm", _small);
                break;

            case GameManager.State.ResultShow:
                DrawEndCard(gm);
                break;
        }
    }

    void DrawChip(Rect r, string label, string value)
    {
        GUI.DrawTexture(r, _bgTex);
        GUI.Label(new Rect(r.x, r.y + 4, r.width, 20), label, _chipLabel);
        GUI.Label(new Rect(r.x, r.y + 20, r.width, 50), value, _chipValue);
    }

    void DrawAttractReadyOverlay(GameManager gm)
    {
        float W = Screen.width, H = Screen.height;

        // ── Logo：頂部置中 + Alpha 閃爍 ──────────────────────────
        float logoAlpha = 0.6f + 0.4f * Mathf.Sin(Time.time * 3f);
        // pivot (0.5, 0) → 頂邊中央錨點
        DrawAgencyAnchored(agencyLogo,
            W * logoX, H * logoY,
            W * logoWidth, H * logoHeight,
            0.5f, 0f, logoAlpha);

        // ── 公仔：底邊 100% 貼齊螢幕最底 ────────────────────────
        DrawAttractCharacterLayers(W, H);

        // ── GAME START：正中央 + 呼吸縮放 ────────────────────────
        float breathe = 1f + Mathf.Sin(Time.time * 4f) * 0.05f;
        float gsW = W * startBtnWidth * breathe;
        float gsH = H * startBtnHeight * breathe;
        DrawAgencyCentered(agencyStartTitle, W * startBtnX, H * startBtnY, gsW, gsH, 1f);

        // ── 提示框 ────────────────────────────────────────────────
        float pct    = Mathf.Clamp01(gm.readyHoldProgress01);
        float panelW = W * promptBoxWidth;
        float panelH = H * promptBoxHeight;
        float panelX = W * promptBoxX - panelW * 0.5f;   // 水平置中
        float panelY = H * promptBoxY;

        float barW = panelW * 0.78f;
        float barH = 20f;
        float barX = panelX + (panelW - barW) * 0.5f;
        float barY = panelY + panelH * 0.68f;             // 框高 68% 處畫進度條

        Color readyCol = gm.isReadyPoseActive ? accentGreen : new Color(0.55f, 0.55f, 0.55f);
        _readyFillTex.SetPixel(0, 0, readyCol); _readyFillTex.Apply();

        // 1. 先畫黑框（最底層）
        GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), _bgTex);

        // 2. 再畫閃爍文字（在框上方）
        float blink = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
        var bigPrompt   = Style(promptFontSize,   FontStyle.Bold,   TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, blink));
        var smallPrompt = Style(promptEnFontSize, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, blink * 0.9f));

        float zhH = panelH * 0.40f;
        float enH = panelH * 0.25f;
        GUI.Label(new Rect(panelX, panelY + panelH * 0.04f, panelW, zhH), "雙手舉起並維持 1.5 秒開始", bigPrompt);
        GUI.Label(new Rect(panelX, panelY + panelH * 0.44f, panelW, enH), "Raise both hands and hold to start", smallPrompt);

        // 3. 進度條（不閃，確保可讀）
        GUI.DrawTexture(new Rect(barX, barY, barW, barH), _readyBgTex);
        GUI.DrawTexture(new Rect(barX, barY, barW * pct, barH), _readyFillTex);

        string progressText = gm.isReadyPoseActive
            ? $"準備中 {gm.readyHoldTime:0.0} / {gm.readyHoldDuration:0.0}s"
            : "請先把雙手舉高";
        GUI.Label(new Rect(barX, barY + barH + 2f, barW, 26f), progressText, _small);
    }

    void DrawAttractCharacterLayers(float W, float H)
    {
        // 全部 anchorY = H，pivotY = 1f → 底邊 100% 貼齊螢幕最底，無 margin
        // pivotX: 左兩隻 = 0（往右延伸），右兩隻 = 1（往左延伸）
        DrawAgencyAnchored(agencyCharacterLeft,
            W * charLeftX,    H,
            W * charLeftWidth,    H * charLeftHeight,
            0f, 1f, 1f);

        DrawAgencyAnchored(agencyCharacterMidLeft,
            W * charMidLeftX, H,
            W * charMidLeftWidth, H * charMidLeftHeight,
            0f, 1f, 1f);

        DrawAgencyAnchored(agencyCharacterMidRight,
            W * charMidRightX, H,
            W * charMidRightWidth, H * charMidRightHeight,
            1f, 1f, 1f);

        DrawAgencyAnchored(agencyCharacterRight,
            W * charRightX,   H,
            W * charRightWidth,   H * charRightHeight,   // 紫怪獨立高度
            1f, 1f, 1f);
    }

    void DrawCountdownOverlay(GameManager gm)
    {
        float W = Screen.width, H = Screen.height;

        // ── 1. 跳秒偵測（local time trigger） ───────────────────
        int currentNum = Mathf.CeilToInt(Mathf.Max(0f, gm.countdownRemaining));
        if (currentNum != _lastCountdownNum && currentNum > 0)
        {
            _numPulseStartTime = Time.time;
            _lastCountdownNum  = currentNum;
        }

        // ── 2. 動畫時間軸 ────────────────────────────────────────
        float elapsed  = Time.time - _numPulseStartTime;
        float progress = Mathf.Clamp01(elapsed / 1.0f);
        float scaleMul = 1f + progress * (countdownMaxScale - 1f);
        float alpha    = Mathf.Pow(1f - progress, 2f);

        // ── 3. Wiggle 2D 抖動（平方衰減，跳字瞬間最強） ─────────
        float decay    = Mathf.Pow(1f - progress, 2f);
        float wiggleX  = Mathf.Sin(elapsed * countdownWiggleSpeed)        * countdownWiggleAmount * decay;
        float wiggleY  = Mathf.Cos(elapsed * countdownWiggleSpeed * 1.2f) * countdownWiggleAmount * decay;

        float wiggledCx = W * 0.5f          + wiggleX;
        float wiggledCy = H * countdownTimerY + wiggleY;

        // ── 4. Badge（整體跟 wiggle 震） ─────────────────────────
        float badgeW = W * 0.28f * countdownTimerScale;
        float badgeH = H * 0.5f  * countdownTimerScale;
        DrawAgencyCentered(agencyCountdownBadge, wiggledCx, wiggledCy, badgeW, badgeH, 1f);

        // ── 5. 數字（fontSize 縮放 + 同 badge 一起震） ───────────
        if (currentNum > 0)
        {
            int scaledFontSize = Mathf.RoundToInt(countdownNumFontSize * scaleMul);
            var bigNum = Style(scaledFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, accentGold);
            float numH = scaledFontSize * 1.6f;
            GUI.color  = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            // x 偏移 wiggleX，y 以 wiggledCy 為中心
            GUI.Label(new Rect(wiggleX, wiggledCy - numH * 0.5f, W, numH), currentNum.ToString(), bigNum);
            GUI.color  = Color.white;
        }

        // ── 6. 「預備守門」：固定不震，保持易讀 ──────────────────
        var readyStyle = Style(readyTextFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, Color.white);
        GUI.Label(new Rect(0, H * readyTextY, W, readyTextFontSize * 1.8f), "預備守門！ Get Ready!", readyStyle);
    }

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

        float pct = pr != null ? Mathf.Clamp01(pr.calibrationProgress01) : 0f;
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
                        ? "  |  Step slightly toward the wall"
                        : "  |  Step slightly away from the wall";
                }
                else if (pr.isPlayerDistanceAcceptable)
                {
                    distanceText += "  |  OK";
                }
            }
            else
            {
                distanceText = $"Distance {pr.measuredPlayerDistanceMeters:0.00}m / Target {pr.targetPlayerDistanceMeters:0.00}m";
                if (!pr.isPlayerDistanceAcceptable && pr.measuredPlayerDistanceMeters > 0.01f)
                {
                    distanceText += pr.measuredPlayerDistanceMeters > pr.targetPlayerDistanceMeters
                        ? "  |  Move slightly closer"
                        : "  |  Move slightly back";
                }
                else if (pr.isPlayerDistanceAcceptable)
                {
                    distanceText += "  |  OK";
                }
            }
        }

        GUI.Label(new Rect(0, barY + 38f, W, 36f), distanceText, _small);
        if (pr != null)
        {
            GUI.Label(new Rect(0, barY + 70f, W, 36f),
                $"Samples: {pr.calibrationCollectedSamples}   Jitter: {pr.measuredKinectJitter:0.0000}   Direct Z: {pr.measuredPlayerDistanceMeters:0.00}m", _small);
        }
    }

    void DrawEndCard(GameManager gm)
    {
        float W = Screen.width, H = Screen.height;
        DrawAgencyFullScreen(agencyConfetti, 0f, 0f, W, H, ScaleMode.ScaleAndCrop, 0.9f, 0.22f);
        float cW = W * 0.62f, cH = H * 0.68f;
        float cX = (W - cW) * 0.5f, cY = (H - cH) * 0.5f;
        GUI.DrawTexture(new Rect(cX, cY, cW, cH), _bgTex);

        float y = cY + 20;
        DrawAgencyCentered(agencyResultTrophy, W * 0.5f, H * 0.48f, W * 0.24f, H * 0.34f, 1f);
        DrawAgencyCentered(agencyWinnerBadge, W * 0.5f, H * 0.22f, W * 0.34f, H * 0.13f, 1f);
        GUI.Label(new Rect(cX, y, cW, 50), "FULL TIME", _med); y += 50;
        GUI.Label(new Rect(cX, y, cW, 200), gm.Grade(), _huge); y += 180;
        GUI.Label(new Rect(cX, y, cW, 50), $"總分 Score: {gm.score}", _big); y += 50;
        GUI.Label(new Rect(cX, y, cW, 40),
            $"擋到 {gm.saves}  |  漏波 {gm.misses}  |  最長 Combo ×{gm.maxCombo}", _med); y += 50;

        GUI.Label(new Rect(cX, y, cW, 40),
            $"本局排名 Ranking: #1 / Top 10", _med); y += 50;

        float remainingResultTime = Mathf.Max(0f, gm.resultShowDuration - (Time.time - gm._resultStartedAt));
        GUI.Label(new Rect(cX, y, cW, 30),
            $"拍照留念 Photo Time: {Mathf.CeilToInt(remainingResultTime)}s", _small); y += 40;

        if (gm.allowResultHandsUpRestart)
        {
            float barW = cW * 0.62f;
            float barH = 24f;
            float barX = cX + (cW - barW) * 0.5f;
            float barY = y;

            float pct = Mathf.Clamp01(gm.resultRestartProgress01);
            Color fillCol = gm.isReadyPoseActive ? accentGreen : new Color(0.55f, 0.55f, 0.55f);
            _readyFillTex.SetPixel(0, 0, fillCol); _readyFillTex.Apply();
            GUI.DrawTexture(new Rect(barX, barY, barW, barH), _readyBgTex);
            GUI.DrawTexture(new Rect(barX, barY, barW * pct, barH), _readyFillTex);
            y += barH + 8;

            string prompt;
            if (!gm.isResultRestartArmed)
                prompt = "請放下雙手...  /  Lower your hands...";
            else if (gm.isReadyPoseActive)
                prompt = $"下一位玩家準備中 {gm.resultRestartProgress01 * gm.readyHoldDuration:0.0} / {gm.readyHoldDuration:0.0}s";
            else
                prompt = "下一位玩家：雙手舉起並維持開始  /  Next player: raise both hands to start";
            GUI.Label(new Rect(cX, y, cW, 34), prompt, _small);
        }
        else
        {
            GUI.Label(new Rect(cX, y, cW, 34),
                "按 SPACE 再玩  /  Press SPACE to play again", _small);
        }
    }

    void DrawGoPop(float W, float H)
    {
        float elapsed = Time.time - _goStartTime;
        if (elapsed < 0f || elapsed >= goDisplayDuration) return;

        float goProgress = elapsed / goDisplayDuration;   // 0→1

        // Pop 彈出曲線：前 0.3 快速放大→1.2，再回彈→1.0，之後維持
        float scaleMul;
        if      (goProgress < 0.3f) scaleMul = Mathf.Lerp(0f,   1.2f, goProgress / 0.3f);
        else if (goProgress < 0.5f) scaleMul = Mathf.Lerp(1.2f, 1.0f, (goProgress - 0.3f) / 0.2f);
        else                        scaleMul = 1.0f;

        // 最後 0.3 秒淡出
        float goAlpha = goProgress > 0.7f ? 1f - (goProgress - 0.7f) / 0.3f : 1f;

        float cy    = H * countdownTimerY;   // 同 badge 同一中心 Y
        float numH  = countdownNumFontSize * 1.6f * scaleMul;
        var goStyle = Style(countdownNumFontSize, FontStyle.Bold, TextAnchor.MiddleCenter, accentGreen);
        var oldCol  = GUI.color;
        GUI.color   = new Color(1f, 1f, 1f, Mathf.Clamp01(goAlpha));
        GUI.Label(new Rect(0, cy - numH * 0.5f, W, numH), "開始！", goStyle);
        GUI.color   = oldCol;
    }

    void DrawAgencyCentered(Texture2D tex, float centerX, float centerY, float width, float height, float alpha = 1f)
    {
        if (tex == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * agencyOverlayAlpha));
        GUI.DrawTexture(new Rect(centerX - width * 0.5f, centerY - height * 0.5f, width, height), tex, ScaleMode.ScaleToFit, true);
        GUI.color = old;
    }

    void DrawAgencyFullScreen(Texture2D tex, float x, float y, float width, float height, ScaleMode scaleMode, float alpha = 1f, float heightFactor = 1f)
    {
        if (tex == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * agencyOverlayAlpha));
        GUI.DrawTexture(new Rect(x, y, width, height * heightFactor), tex, scaleMode, true);
        GUI.color = old;
    }

    void DrawAgencyAnchored(Texture2D tex, float anchorX, float anchorY, float width, float height, float pivotX, float pivotY, float alpha = 1f)
    {
        if (tex == null) return;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha * agencyOverlayAlpha));
        GUI.DrawTexture(new Rect(anchorX - width * pivotX, anchorY - height * pivotY, width, height), tex, ScaleMode.ScaleToFit, true);
        GUI.color = old;
    }
}
