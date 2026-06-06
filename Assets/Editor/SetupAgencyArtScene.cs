using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupAgencyArtScene
{
    public static string Execute()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
            throw new InvalidOperationException("No active scene is open.");

        var canvasGo = GameObject.Find("AgencyArtCanvas");
        if (canvasGo == null)
        {
            canvasGo = new GameObject("AgencyArtCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(canvasGo, "Create AgencyArtCanvas");
        }

        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2400f, 1400f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        StretchFull(canvasGo.GetComponent<RectTransform>());

        EnsureEventSystem();

        var root = canvasGo.transform;
        var startPanel = EnsurePanel(root, "StartPanel");
        var calibratingPanel = EnsurePanel(root, "CalibratingPanel");
        var countdownPanel = EnsurePanel(root, "CountdownPanel");
        var gameplayPanel = EnsurePanel(root, "GameplayPanel");
        var resultPanel = EnsurePanel(root, "ResultPanel");
        var fallbackPanel = EnsurePanel(root, "FallbackPanel");
        var gameplayWorldRoot = EnsureGameplayWorldRoot();

        SetupStartPanel(startPanel);
        SetupCalibratingPanel(calibratingPanel);
        SetupCountdownPanel(countdownPanel);
        SetupGameplayPanel(gameplayPanel);
        SetupResultPanel(resultPanel);
        SetupFallbackPanel(fallbackPanel);

        EnsureAgencyFlow(canvasGo, startPanel, calibratingPanel, countdownPanel, gameplayPanel, resultPanel, fallbackPanel, gameplayWorldRoot);
        AssignGoodTimingFont();

        EditorUtility.SetDirty(canvasGo);
        if (gameplayWorldRoot != null)
            EditorUtility.SetDirty(gameplayWorldRoot);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        return "AgencyArtCanvas created/updated and scene saved.";
    }

    static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() != null)
            return;

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(eventSystem, "Create EventSystem");
    }

    static GameObject EnsurePanel(Transform parent, string name)
    {
        var existing = parent.Find(name);
        if (existing != null)
            return existing.gameObject;

        var panel = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(panel, "Create Panel");
        panel.transform.SetParent(parent, false);
        StretchFull(panel.GetComponent<RectTransform>());
        return panel;
    }

    static void SetupStartPanel(GameObject panel)
    {
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/agency_01_start_2400x1400.png", false);
        EnsureRawImage(panel.transform, "StartBackground", "Assets/agenecy desgin/AgencyArtExported/agency_01_start_2400x1400.png", Vector2.zero, Vector2.zero, true, 0);
        var logo = EnsureRawImage(panel.transform, "Logo", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_logo_apm.png", new Vector2(0f, 420f), new Vector2(480f, 180f), false, 10);
        var startTitle = EnsureRawImage(panel.transform, "StartTitle", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_game_start_title.png", new Vector2(0f, 40f), new Vector2(1400f, 460f), false, 20);
        EnsureLayerFx(logo, AgencyArtLayerFX.Preset.LogoBreathing);
        EnsureLayerFx(startTitle, AgencyArtLayerFX.Preset.StartTitlePop);
    }

    static void SetupCalibratingPanel(GameObject panel)
    {
        EnsureRawImage(panel.transform, "CalibratingBackground", "Assets/agenecy desgin/AgencyArtExported/agency_01_start_2400x1400.png", Vector2.zero, Vector2.zero, true, 0);
        var logo = EnsureRawImage(panel.transform, "Logo", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_logo_apm.png", new Vector2(0f, 420f), new Vector2(480f, 180f), false, 10);
        var startTitle = EnsureRawImage(panel.transform, "StartTitle", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_game_start_title.png", new Vector2(0f, 40f), new Vector2(1400f, 460f), false, 20);
        EnsureLayerFx(logo, AgencyArtLayerFX.Preset.LogoBreathing);
        EnsureLayerFx(startTitle, AgencyArtLayerFX.Preset.StartTitlePop);
    }

    static void SetupCountdownPanel(GameObject panel)
    {
        EnsureRawImage(panel.transform, "CountdownBackground", "Assets/agenecy desgin/AgencyArtExported/agency_02_countdown_2400x1400.png", Vector2.zero, Vector2.zero, true, 0);
        var badge = EnsureRawImage(panel.transform, "CountdownBadge", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_countdown_badge.png", new Vector2(0f, 0f), new Vector2(720f, 720f), false, 20);
        EnsureLayerFx(badge, AgencyArtLayerFX.Preset.CountdownBadgePulse);
    }

    static void SetupGameplayPanel(GameObject panel)
    {
        var sidePlayground = EnsureRawImage(panel.transform, "SidePlayground", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_side_footballplayground.2400x1400.png", Vector2.zero, Vector2.zero, true, 5);
        var goalFrame = EnsureRawImage(panel.transform, "GoalFrame", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_goal_frame_2400x1400.png", Vector2.zero, Vector2.zero, true, 10);
        var sideCharacters = EnsureRawImage(panel.transform, "SideCharacters", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_side_characters_2400x1400.png", Vector2.zero, Vector2.zero, true, 20);
        EnsureLayerFx(sidePlayground, AgencyArtLayerFX.Preset.MidgroundFloat);
        EnsureLayerFx(goalFrame, AgencyArtLayerFX.Preset.GoalFrameShimmer);
        EnsureLayerFx(sideCharacters, AgencyArtLayerFX.Preset.SideCharactersFloat);

        var tutorial = EnsureEmptyOverlay(panel.transform, "TutorialOverlay", 100);
        var special = EnsureEmptyOverlay(panel.transform, "SpecialBallsOverlay", 110);
        var finalRush = EnsureEmptyOverlay(panel.transform, "FinalRushOverlay", 120);
        tutorial.SetActive(false);
        special.SetActive(false);
        finalRush.SetActive(false);
    }

    static void SetupResultPanel(GameObject panel)
    {
        EnsureRawImage(panel.transform, "ResultBackground", "Assets/agenecy desgin/AgencyArtExported/agency_04_result_2400x1400.png", Vector2.zero, Vector2.zero, true, 0);
        var confetti = EnsureRawImage(panel.transform, "Confetti", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_confetti_2400x1400.png.png", Vector2.zero, Vector2.zero, true, 10);
        var trophy = EnsureRawImage(panel.transform, "ResultTrophy", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_result_trophy.png", new Vector2(0f, -40f), new Vector2(500f, 500f), false, 20);
        var winnerBadge = EnsureRawImage(panel.transform, "WinnerBadge", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_result_winner_badge.png", new Vector2(0f, 360f), new Vector2(720f, 220f), false, 30);
        var logo = EnsureRawImage(panel.transform, "Logo", "Assets/agenecy desgin/AgencyArtExported/Layers/agency_logo_apm.png", new Vector2(0f, 500f), new Vector2(420f, 150f), false, 40);
        EnsureLayerFx(confetti, AgencyArtLayerFX.Preset.ConfettiDrift);
        EnsureLayerFx(trophy, AgencyArtLayerFX.Preset.ResultTrophyBounce);
        EnsureLayerFx(winnerBadge, AgencyArtLayerFX.Preset.WinnerBadgePulse);
        EnsureLayerFx(logo, AgencyArtLayerFX.Preset.LogoBreathing);
    }

    static void SetupFallbackPanel(GameObject panel)
    {
        EnsureRawImage(panel.transform, "FallbackBackground", "Assets/agenecy desgin/AgencyArtExported/agency_01_start_2400x1400.png", Vector2.zero, Vector2.zero, true, 0);
    }

    static GameObject EnsureGameplayWorldRoot()
    {
        var root = GameObject.Find("GameplayWorldRoot");
        if (root == null)
        {
            root = new GameObject("GameplayWorldRoot");
            Undo.RegisterCreatedObjectUndo(root, "Create GameplayWorldRoot");
        }

        root.SetActive(false);

        // Fake3DStadiumBuilder has been removed. Background is now built manually.
        // We just configure the texture importers here for convenience.
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/skybackground.png", true);
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/clould11400.png", true);
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/clould21400.png", true);
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/Bleachers .png", true);
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/Bleacherwall.png", true);
        ConfigureTextureImporter("Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/glass1400.png", true);

        EditorUtility.SetDirty(root);
        return root;
    }

    static GameObject EnsureEmptyOverlay(Transform parent, string name, int siblingIndex)
    {
        var child = parent.Find(name);
        GameObject go;
        if (child != null)
        {
            go = child.gameObject;
        }
        else
        {
            go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create Overlay");
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
        }

        go.transform.SetSiblingIndex(Math.Min(siblingIndex, parent.childCount - 1));
        return go;
    }

    static GameObject EnsureRawImage(Transform parent, string name, string assetPath, Vector2 anchoredPosition, Vector2 size, bool stretchFull, int siblingIndex)
    {
        var child = parent.Find(name);
        GameObject go;
        if (child != null)
        {
            go = child.gameObject;
        }
        else
        {
            go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            Undo.RegisterCreatedObjectUndo(go, "Create RawImage");
            go.transform.SetParent(parent, false);
        }

        var rect = go.GetComponent<RectTransform>();
        if (stretchFull)
        {
            StretchFull(rect);
        }
        else
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;
        }

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (tex == null)
            throw new InvalidOperationException("Missing texture: " + assetPath);

        var raw = go.GetComponent<RawImage>();
        raw.texture = tex;
        raw.color = Color.white;
        raw.raycastTarget = false;
        go.transform.SetSiblingIndex(Math.Min(siblingIndex, parent.childCount - 1));
        EditorUtility.SetDirty(go);
        return go;
    }

    static void EnsureAgencyFlow(GameObject canvasGo, GameObject startPanel, GameObject calibratingPanel, GameObject countdownPanel, GameObject gameplayPanel, GameObject resultPanel, GameObject fallbackPanel, GameObject gameplayWorldRoot)
    {
        var flow = canvasGo.GetComponent<AgencyArtFlowUI>();
        if (flow == null)
            flow = Undo.AddComponent<AgencyArtFlowUI>(canvasGo);

        flow.gameManager = ResolveSceneObject<GameManager>();
        flow.legacyScoreUI = ResolveSceneObject<ScoreUI>();
        flow.startPanel = startPanel;
        flow.calibratingPanel = calibratingPanel;
        flow.countdownPanel = countdownPanel;
        flow.gameplayPanel = gameplayPanel;
        flow.resultPanel = resultPanel;
        flow.fallbackPanel = fallbackPanel;
        flow.gameplayWorldRoot = gameplayWorldRoot;
        flow.tutorialOverlay = gameplayPanel.transform.Find("TutorialOverlay")?.gameObject;
        flow.specialBallsOverlay = gameplayPanel.transform.Find("SpecialBallsOverlay")?.gameObject;
        flow.finalRushOverlay = gameplayPanel.transform.Find("FinalRushOverlay")?.gameObject;
        flow.countdownBadge = countdownPanel.transform.Find("CountdownBadge");
        flow.resultTrophy = resultPanel.transform.Find("ResultTrophy")?.gameObject;
        flow.resultWinnerBadge = resultPanel.transform.Find("WinnerBadge")?.gameObject;
        flow.resultConfetti = resultPanel.transform.Find("Confetti")?.gameObject;
        flow.keepLegacyHud = true;
        flow.hideLegacyHudOnResult = false;

        EditorUtility.SetDirty(flow);
    }

    static void EnsureLayerFx(GameObject target, AgencyArtLayerFX.Preset preset)
    {
        if (target == null)
            return;

        var fx = target.GetComponent<AgencyArtLayerFX>();
        if (fx == null)
            fx = Undo.AddComponent<AgencyArtLayerFX>(target);

        fx.preset = preset;
        EditorUtility.SetDirty(fx);
    }

    static void AssignGoodTimingFont()
    {
        var scoreUi = ResolveSceneObject<ScoreUI>();
        if (scoreUi == null)
            return;

        var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/agenecy desgin/game graphic_v3_Folder/game graphic_v3_Folder/Fonts/good timing bd.otf");
        if (font == null)
            return;

        scoreUi.displayFont = font;
        EditorUtility.SetDirty(scoreUi);
    }

    static void ConfigureTextureImporter(string assetPath, bool preferSprite)
    {
        if (string.IsNullOrEmpty(assetPath))
            return;

        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        importer.textureType = preferSprite ? TextureImporterType.Sprite : TextureImporterType.Default;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, 2048);
        importer.SaveAndReimport();
    }

    static T ResolveSceneObject<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>()
            .FirstOrDefault(x => x != null && x.gameObject.scene.IsValid());
    }

    static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.anchoredPosition = Vector2.zero;
    }
}
