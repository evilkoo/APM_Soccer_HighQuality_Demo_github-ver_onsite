using UnityEngine;

/// <summary>
/// Auto-wires the full penalty-kick goalkeeper demo at scene load.
/// - Attaches GameManager / ScoreUI (SaveFX must be placed manually — never auto-generated)
/// - Finds or creates PoseReceiver, applies first-time defaults (respects autoConfigured lock)
/// - Fixes Hand_L/Hand_R tag + collider, applies first-time tuning (respects autoConfigured lock)
/// - Creates NPC footballer at SpawnPoint
/// - Sets BallShooter references
/// </summary>
public static class AutoBootstrap
{
    const float LedWallWidthMeters          = 6.0f;
    const float LedWallHeightMeters         = 3.5f;
    const float LedWallAspect               = 2307f / 1346f;
    // Lower horizontal gain: adaptive reach already remaps the player's wrist range
    // to the full play area, so a large extra gain here would push gloves to the
    // goal edges when hands are down. 1.0 = trust the adaptive mapping.
    const float HandHorizontalGain          = 1.0f;
    const float HandVerticalGain            = 1.0f;
    const float HandHorizontalReachScale    = 1.1f;
    const float HandVerticalReachScale      = 1.1f;
    const float HandGoalFrontOffset         = -10.26f;
    const float HandColliderRadius          = 0.45f;
    const float PlayerUseDistanceMinMeters  = 1.8f;
    const float PlayerUseDistanceMaxMeters  = 2.0f;
    const float TargetPlayerDistanceMeters  = 1.9f;
    const float VenueBaseBlend              = 0.6f;

    // ── Camera 控制開關（Method A+）──────────────────────────────────
    // AlignCameraXToGoal = true  → Play 時只將 Camera.X 對齊球門中心（射球準確）
    //                             Rotation / Y / Z 完全唔郁
    // AlignCameraXToGoal = false → 完全唔動 Camera（你手動擺係咩位就係咩位）
    const bool AlignCameraXToGoal = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SetupManagers();
        SetupHands();
        SetupNPC();
    }

    // ── 1. Core singletons ─────────────────────────────────────────────
    static void SetupManagers()
    {
        var gmGo = FindOrCreate("GAME_MANAGER");
        var gameManager = EnsureComp<GameManager>(gmGo);
        if (gmGo.GetComponent<ScoreUI>() == null)
            Debug.LogError("[AutoBootstrap] 請手動將 ScoreUI 掛載到 GAME_MANAGER 上！");
        SetupGameManager(gameManager);

        // Use the already-existing PoseReceiver singleton first (it may live in
        // DontDestroyOnLoad from a previous scene load). Creating a duplicate would
        // get immediately destroyed by Awake, so our tuning would never reach the
        // instance that actually drives gameplay.
        var poseReceiver = PoseReceiver.Instance;
        if (poseReceiver == null)
        {
            var prGo = FindOrCreate("_PoseReceiver");
            poseReceiver = EnsureComp<PoseReceiver>(prGo);
        }
        SetupPoseReceiver(poseReceiver);

        SetupCameraAndGoal();
    }

    static void SetupGameManager(GameManager gameManager)
    {
        if (gameManager == null)
            return;

        // Fixed installation: skip startup calibration entirely.
        // Calibration was causing worse results than no calibration on a fixed venue.
        gameManager.requireStartupCalibration         = false;
        gameManager.calibrationTimeout                = Mathf.Max(gameManager.calibrationTimeout, 6f);
        gameManager.allowRoundStartWhenCalibrationFails = true;

        // Flow table alignment: 49s active play window (flow 11-60s) + 3-2-1 opening countdown.
        gameManager.roundDuration    = 49f;
        gameManager.countdownDuration = 3f;
        gameManager.tutorialEnd      = 5f;
        gameManager.basicRallyEnd    = 19f;
        gameManager.advancedEnd      = 31f;
        gameManager.specialBallsEnd  = 39f;

        gameManager.autoCreateMissZone = true;
        gameManager.missZoneSize       = new Vector2(LedWallWidthMeters + 0.8f, LedWallHeightMeters + 0.7f);
        gameManager.missZoneDepth      = 0.35f;
    }

    static void SetupPoseReceiver(PoseReceiver poseReceiver)
    {
        if (poseReceiver == null)
            return;

        // autoConfigured = true means the user has manually tuned and locked values.
        // Skip all default-setting so Play Mode never resets their work.
        if (!poseReceiver.autoConfigured)
        {
            // Responsive smoothing: default 0.88 ≈ 300 ms lag; 0.5 ≈ 67 ms.
            if (poseReceiver.smoothing > 0.5f)
                poseReceiver.smoothing = 0.5f;

            // Fixed installation: calibration is OFF by default.
            // The venue is fixed — Kinect position, wall, player zone never change.
            // Turn ON enableStartupCalibration only if you want auto-calibration.
            poseReceiver.enableStartupCalibration       = false;
            poseReceiver.autoTuneStabilizationFromCalibration = false;
            poseReceiver.useLedWallMountCalibrationBase = true;
            poseReceiver.ledWallWidthMeters             = LedWallWidthMeters;
            poseReceiver.ledWallHeightMeters            = LedWallHeightMeters;
            poseReceiver.kinectMountHeightMeters        = LedWallHeightMeters;
            poseReceiver.playerUseDistanceMinMeters     = PlayerUseDistanceMinMeters;
            poseReceiver.playerUseDistanceMaxMeters     = PlayerUseDistanceMaxMeters;
            poseReceiver.targetPlayerDistanceMeters     = TargetPlayerDistanceMeters;
            poseReceiver.autoEstimateDownTilt           = true;
            poseReceiver.venueBaseBlend                 = VenueBaseBlend;
            // Responsive defaults: low smoothing, generous step for fast arm movement.
            poseReceiver.smoothing                      = 0.2f;
            poseReceiver.maxKinectStepPerFrame          = 0.18f;
            poseReceiver.kinectJitterDeadZone           = 0.01f;

            // Adaptive reach replaces startup calibration: auto-fits big/small players.
            poseReceiver.enableAdaptiveReachCalibration = true;
            poseReceiver.adaptiveReachLiveExpansion     = true;
            poseReceiver.seedReachWidth                 = 0.5f;
            poseReceiver.seedReachHeight                = 0.65f;

            poseReceiver.autoConfigured = true;
            Debug.Log("[AutoBootstrap] PoseReceiver first-time default tuning applied (autoConfigured=true).");
        }
        else
        {
            Debug.Log("[AutoBootstrap] PoseReceiver already autoConfigured — keeping user-tuned values.");
        }

        // Always wire the structural reference — this is not a tuning value.
        if (poseReceiver.bodySourceManager == null)
            poseReceiver.bodySourceManager = Object.FindObjectOfType<BodySourceManager>();

        if (poseReceiver.inputSource == PoseReceiver.PoseInputSource.KinectV2 && poseReceiver.bodySourceManager == null)
            Debug.LogWarning("[AutoBootstrap] PoseReceiver is set to KinectV2, but no BodySourceManager exists in the scene.");
        else if (poseReceiver.bodySourceManager != null)
            Debug.Log($"[AutoBootstrap] PoseReceiver linked to BodySourceManager on '{poseReceiver.bodySourceManager.gameObject.name}'. Source={poseReceiver.inputSource}");
        else
            Debug.Log($"[AutoBootstrap] PoseReceiver ready. Source={poseReceiver.inputSource} (UDP fallback available)");
    }

    // ── 2. Hands ───────────────────────────────────────────────────────
    static void SetupHands()
    {
        var hands = Object.FindObjectsOfType<HandFollow>();
        if (hands == null || hands.Length == 0)
        {
            Debug.LogWarning("[AutoBootstrap] No HandFollow found in scene.");
            return;
        }
        foreach (var hf in hands)
            SetupHand(hf);
    }

    static void SetupHand(HandFollow hf)
    {
        var go = hf.gameObject;

        // autoConfigured = true means the user has locked their tuning.
        // Only apply built-in defaults on the very first run.
        if (!hf.autoConfigured)
        {
            hf.useGoalSpace              = true;
            hf.playWidth                 = LedWallWidthMeters;
            hf.playHeight                = LedWallHeightMeters;
            hf.goalFrontOffset           = HandGoalFrontOffset;
            hf.verticalCenter            = 0f;
            hf.horizontalGain            = HandHorizontalGain;
            hf.verticalGain              = HandVerticalGain;
            hf.horizontalReachScale      = HandHorizontalReachScale;
            hf.verticalReachScale        = HandVerticalReachScale;
            hf.clampToPlayZone           = false;
            hf.useCameraViewportGoalMapping = true;
            hf.spreadBoost               = 0f;
            hf.preserveSceneRotation     = true;
            hf.depthZ                    = 4.5f;
            hf.maxTiltDeg                = Mathf.Min(hf.maxTiltDeg, 24f);
            hf.autoConfigured            = true;
            Debug.Log($"[AutoBootstrap] Hand '{go.name}' first-time default tuning applied (autoConfigured=true).");
        }
        else
        {
            Debug.Log($"[AutoBootstrap] Hand '{go.name}' already autoConfigured — keeping user-tuned values.");
        }

        // Always (re)wire structural references — not user-tuned values.
        if (hf.goalCenter == null)
        {
            var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER") ?? GameObject.Find("GoalCenter");
            if (goal != null) hf.goalCenter = goal.transform;
        }

        TrySetTag(go, "Hand");

        var sc = go.GetComponent<SphereCollider>();
        if (sc == null) sc = go.AddComponent<SphereCollider>();
        sc.radius    = HandColliderRadius;
        sc.isTrigger = true;

        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            TrySetTag(t.gameObject, "Hand");

        Debug.Log($"[AutoBootstrap] Hand wired: {go.name} (side={hf.side}, play={hf.playWidth:0.##}x{hf.playHeight:0.##}, offset={hf.goalFrontOffset:0.##})");
    }

    // ── 3. BallShooter wiring ──────────────────────────────────────────
    // 【重要】此方法不再自動創建任何 NPC GameObject。
    // 3D ShooterNPC 已被 2D NpcKickerSprite (NPC_Kicker) 取代。
    // Hierarchy 中物件的啟用/停用狀態完全由設計師手動控制，代碼不得干涉。
    /// <summary>
    /// 安全設 tag：先確認 tag 已在 TagManager 定義，避免 Unity 內部 LogError。
    /// </summary>
    static void TrySetTag(GameObject go, string tag)
    {
        // GameObject.CompareTag 在 tag 未定義時會 throw，但不會 LogError。
        // 用 try/catch 靜靜略過即可。
        try
        {
            // 先測試 tag 是否已定義（CompareTag 會 throw TagUndefinedException）
            go.CompareTag(tag);
            // 定義了才設
            go.tag = tag;
        }
        catch { /* tag 未定義，略過，不產生任何 Error log */ }
    }

    static void SetupNPC()
    {
        var shooter = Object.FindObjectOfType<BallShooter>();
        if (shooter == null)
        {
            Debug.LogWarning("[AutoBootstrap] BallShooter not found in scene — skipping NPC wiring.");
            return;
        }

        SetupBallShooter(shooter);

        // Wire goalCenter if not already assigned in scene
        if (shooter.goalCenter == null)
        {
            var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER") ?? GameObject.Find("GoalCenter");
            if (goal != null)
            {
                shooter.goalCenter = goal.transform;
                Debug.Log($"[AutoBootstrap] BallShooter.goalCenter wired to '{goal.name}'.");
            }
            else
            {
                Debug.LogWarning("[AutoBootstrap] BallShooter.goalCenter not assigned and no GOAL_HERE/GOAL_CENTER found.");
            }
        }

        Debug.Log("[AutoBootstrap] BallShooter wired (no NPC auto-creation — NPC_Kicker is in scene).");
    }

    static void SetupBallShooter(BallShooter shooter)
    {
        if (shooter == null) return;
        shooter.goalHalfW          = LedWallWidthMeters * 0.5f;
        shooter.goalMinH           = 0.35f;
        shooter.goalMaxH           = 3.0f;
        shooter.alignTargetToCamera = false;   // 射球中心用 goalCenter，唔跟 camera X
    }

    static void SetupCameraAndGoal()
    {
        var cam  = Camera.main;
        if (cam == null) return;

        // 顯示比例 — 唔係 transform，永遠應用
        cam.aspect = LedWallAspect;

        // Rotation / Y / Z 永遠唔郁（Art Director 手動調校）
        if (AlignCameraXToGoal)
        {
            var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER") ?? GameObject.Find("GoalCenter");
            if (goal != null)
            {
                var p = cam.transform.position;
                p.x = goal.transform.position.x;   // 只改 X，確保射球目標對齊球門中心
                cam.transform.position = p;
                Debug.Log($"[AutoBootstrap] Camera X aligned to goal ({p.x:0.##}). Rotation/Y/Z untouched.");
            }
        }
        else
        {
            Debug.Log("[AutoBootstrap] Camera X alignment skipped (AlignCameraXToGoal=false). Scene camera used as-is.");
        }
    }

    // ── Helpers ────────────────────────────────────────────────────────
    static GameObject FindOrCreate(string name) =>
        GameObject.Find(name) ?? new GameObject(name);

    static T EnsureComp<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }
}
