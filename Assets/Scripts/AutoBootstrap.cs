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
        EnsureComp<GameManager>(gmGo);
        EnsureComp<ScoreUI>(gmGo);
        EnsureComp<SaveFX>(gmGo);

        var prGo = FindOrCreate("_PoseReceiver");
        var poseReceiver = EnsureComp<PoseReceiver>(prGo);
        SetupPoseReceiver(poseReceiver);
    }

    static void SetupPoseReceiver(PoseReceiver poseReceiver)
    {
        if (poseReceiver == null)
            return;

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

        // Tag root as Hand so Ball.cs TryHand() passes
        try { go.tag = "Hand"; } catch { }

        // Ensure root has a trigger collider for ball detection
        if (go.GetComponent<Collider>() == null)
        {
            var sc = go.AddComponent<SphereCollider>();
            sc.radius    = 0.8f;       // wider hitbox (was 0.55) for pose jitter
            sc.isTrigger = true;
        }

        // Also tag every child so colliders on fingers/palm also count as saves
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
        {
            try { t.gameObject.tag = "Hand"; } catch { }
        }

        Debug.Log($"[AutoBootstrap] Hand wired: {go.name} (side={hf.side})");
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
