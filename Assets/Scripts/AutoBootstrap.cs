using UnityEngine;

/// <summary>
/// Auto-wires the full penalty-kick goalkeeper demo at scene load.
/// - Attaches GameManager / ScoreUI / SaveFX / PoseReceiver
/// - Fixes Hand_L/Hand_R (remove Cube mesh, mirror left glove)
/// - Creates NPC footballer at SpawnPoint + 11 units forward (penalty distance)
/// - Sets BallShooter references: spawnPoint = NPC foot, goalCenter = GOAL_HERE
/// </summary>
public static class AutoBootstrap
{
    const float LedWallWidthMeters = 6.0f;
    const float LedWallHeightMeters = 3.5f;
    const float LedWallAspect = 2307f / 1346f;
    const float HandHorizontalGain = 3.2f;
    const float HandVerticalGain = 1.25f;
    const float HandGoalFrontOffset = -10.26f;
    const float HandColliderRadius = 0.45f;
    const float PlayerUseDistanceMinMeters = 1.8f;
    const float PlayerUseDistanceMaxMeters = 2.0f;
    const float TargetPlayerDistanceMeters = 1.9f;
    const float VenueBaseBlend = 0.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        SetupManagers();
        SetupHands();
        SetupNPC();
    }

    // ── 1. Core singletons ─────────────────────
    static void SetupManagers()
    {
        var gmGo = FindOrCreate("GAME_MANAGER");
        var gameManager = EnsureComp<GameManager>(gmGo);
        EnsureComp<ScoreUI>(gmGo);
        EnsureComp<SaveFX>(gmGo);
        SetupGameManager(gameManager);

        var prGo = FindOrCreate("_PoseReceiver");
        var poseReceiver = EnsureComp<PoseReceiver>(prGo);
        SetupPoseReceiver(poseReceiver);

        SetupCameraAndGoal();
    }

    static void SetupGameManager(GameManager gameManager)
    {
        if (gameManager == null)
            return;

        gameManager.requireStartupCalibration = true;
        gameManager.calibrationTimeout = Mathf.Max(gameManager.calibrationTimeout, 6f);
        gameManager.allowRoundStartWhenCalibrationFails = true;

        gameManager.autoCreateMissZone = true;
        gameManager.missZoneSize = new Vector2(LedWallWidthMeters + 0.8f, LedWallHeightMeters + 0.7f);
        gameManager.missZoneDepth = 0.35f;
    }

    static void SetupPoseReceiver(PoseReceiver poseReceiver)
    {
        if (poseReceiver == null)
            return;

        poseReceiver.enableStartupCalibration = true;
        poseReceiver.useLedWallMountCalibrationBase = true;
        poseReceiver.ledWallWidthMeters = LedWallWidthMeters;
        poseReceiver.ledWallHeightMeters = LedWallHeightMeters;
        poseReceiver.kinectMountHeightMeters = LedWallHeightMeters;
        poseReceiver.playerUseDistanceMinMeters = PlayerUseDistanceMinMeters;
        poseReceiver.playerUseDistanceMaxMeters = PlayerUseDistanceMaxMeters;
        poseReceiver.targetPlayerDistanceMeters = TargetPlayerDistanceMeters;
        poseReceiver.autoEstimateDownTilt = true;
        poseReceiver.venueBaseBlend = VenueBaseBlend;

        if (poseReceiver.bodySourceManager == null)
            poseReceiver.bodySourceManager = Object.FindObjectOfType<BodySourceManager>();

        if (poseReceiver.inputSource == PoseReceiver.PoseInputSource.KinectV2 && poseReceiver.bodySourceManager == null)
        {
            Debug.LogWarning("[AutoBootstrap] PoseReceiver is set to KinectV2, but no BodySourceManager exists in the scene. Kinect input will stay inactive until one is added.");
        }
        else if (poseReceiver.bodySourceManager != null)
        {
            Debug.Log($"[AutoBootstrap] PoseReceiver linked to BodySourceManager on '{poseReceiver.bodySourceManager.gameObject.name}'. Source={poseReceiver.inputSource}");
        }
        else
        {
            Debug.Log($"[AutoBootstrap] PoseReceiver ready. Source={poseReceiver.inputSource} (UDP fallback available)");
        }
    }

    // ── 2. Hands ───────────────────────────────
    // Find every HandFollow in scene (works for ANY model name) and ensure
    // it has the "Hand" tag + trigger collider so Ball.cs can detect saves.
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

        hf.useGoalSpace = true;
        hf.playWidth = LedWallWidthMeters;
        hf.playHeight = LedWallHeightMeters;
        hf.goalFrontOffset = HandGoalFrontOffset;
        hf.verticalCenter = 0f;
        hf.horizontalGain = HandHorizontalGain;
        hf.verticalGain = HandVerticalGain;
        hf.spreadBoost = 0f;
        hf.preserveSceneRotation = true;
        hf.depthZ = 4.5f;
        hf.maxTiltDeg = Mathf.Min(hf.maxTiltDeg, 24f);
        if (hf.goalCenter == null)
        {
            var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER") ?? GameObject.Find("GoalCenter");
            if (goal != null)
                hf.goalCenter = goal.transform;
        }

        // Tag root as Hand so Ball.cs TryHand() passes
        try { go.tag = "Hand"; } catch { }

        // Ensure root has a trigger collider for ball detection
        var sc = go.GetComponent<SphereCollider>();
        if (sc == null)
            sc = go.AddComponent<SphereCollider>();
        sc.radius = HandColliderRadius;
        sc.isTrigger = true;

        // Also tag every child so colliders on fingers/palm also count as saves
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            try { t.gameObject.tag = "Hand"; } catch { }
        }

        Debug.Log($"[AutoBootstrap] Hand wired: {go.name} (side={hf.side}, play={hf.playWidth:0.##}x{hf.playHeight:0.##}, offset={hf.goalFrontOffset:0.##})");
    }

    // ── 3. NPC footballer ──────────────────────
    static void SetupNPC()
    {
        if (Object.FindObjectOfType<NpcFootballer>() != null) return; // already exists

        // Find SpawnPoint or START_HERE as reference position
        var sp = GameObject.Find("SpawnPoint") ?? GameObject.Find("START_HERE");
        Vector3 npcPos = sp != null ? sp.transform.position : new Vector3(0, 0, 11f);

        // Create NPC
        var npcGo = new GameObject("ShooterNPC");
        npcGo.transform.position = npcPos;
        // Face toward goal (negative Z)
        npcGo.transform.rotation = Quaternion.LookRotation(Vector3.back);
        var npc = npcGo.AddComponent<NpcFootballer>();

        // Wire up BallShooter
        var shooter = Object.FindObjectOfType<BallShooter>();
        if (shooter != null)
        {
            SetupBallShooter(shooter);

            // Foot pivot: placed 0.9 units below NPC root
            var footProxy = new GameObject("NpcFoot_Proxy").transform;
            footProxy.SetParent(npcGo.transform, false);
            footProxy.localPosition = new Vector3(0.16f, -0.8f, 0.15f);

            shooter.spawnPoint = footProxy;

            // Look for GOAL_HERE or GOAL_CENTER as goal target
            var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER")
                     ?? GameObject.Find("GoalCenter");
            if (goal != null) shooter.goalCenter = goal.transform;
        }

        Debug.Log("[AutoBootstrap] NPC Footballer created at " + npcPos);
    }

    static void SetupBallShooter(BallShooter shooter)
    {
        if (shooter == null)
            return;

        shooter.goalHalfW = LedWallWidthMeters * 0.5f;
        shooter.goalMinH = 0.35f;
        shooter.goalMaxH = 3.0f;
        shooter.alignTargetToCamera = true;
    }

    static void SetupCameraAndGoal()
    {
        var cam = Camera.main;
        var goal = GameObject.Find("GOAL_HERE") ?? GameObject.Find("GOAL_CENTER") ?? GameObject.Find("GoalCenter");
        if (cam == null)
            return;

        cam.aspect = LedWallAspect;

        if (goal != null)
        {
            var p = cam.transform.position;
            p.x = goal.transform.position.x;
            cam.transform.position = p;
        }
    }

    // ── Helpers ────────────────────────────────
    static GameObject FindOrCreate(string name)
    {
        return GameObject.Find(name) ?? new GameObject(name);
    }

    static T EnsureComp<T>(GameObject go) where T : Component
    {
        var c = go.GetComponent<T>();
        return c != null ? c : go.AddComponent<T>();
    }
}
