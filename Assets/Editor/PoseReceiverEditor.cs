using System;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Custom Inspector for PoseReceiver.
///   1. Draws the default PoseReceiver inspector.
///   2. "Apply PoseReceiver Play Mode Values" — captures runtime values and writes
///      them back to the scene object the moment Play Mode ends.
///   3. "HandFollow Live Tuning" foldout — shows all HandFollow components found
///      in the scene so you can tune glove movement without switching selections.
///   4. "Apply HandFollow Play Mode Values" — same capture/restore flow for
///      every HandFollow in the scene.
/// </summary>
[CustomEditor(typeof(PoseReceiver))]
public class PoseReceiverEditor : Editor
{
    // ── SessionState keys — PoseReceiver ────────────────────────────────
    const string PR_FLAG = "PoseReceiverEditor.HasPendingValues";
    const string PR_PATH = "PoseReceiverEditor.PendingHierarchyPath";
    const string PR_JSON = "PoseReceiverEditor.PendingJson";

    // ── SessionState keys — HandFollow ──────────────────────────────────
    const string HF_FLAG  = "HandFollowEditor.HasPendingValues";
    const string HF_COUNT = "HandFollowEditor.PendingCount";
    const string HF_PATH  = "HandFollowEditor.PendingPath.";   // + index
    const string HF_JSON  = "HandFollowEditor.PendingJson.";   // + index

    // ── Foldout persistence ─────────────────────────────────────────────
    static bool _hfFoldout = true;

    // ── Colour helpers ──────────────────────────────────────────────────
    static GUIStyle _warnStyle;
    static GUIStyle _headerStyle;

    // ── Lifecycle ───────────────────────────────────────────────────────
    [InitializeOnLoadMethod]
    static void Init()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    // ── Inspector GUI ───────────────────────────────────────────────────
    public override void OnInspectorGUI()
    {
        EnsureStyles();

        // ── 1. Default PoseReceiver inspector ──
        DrawDefaultInspector();

        var pr = (PoseReceiver)target;

        // ── 2. Lock status banner ──
        EditorGUILayout.Space(8);
        DrawLockBanner(pr);

        // ── 3. PoseReceiver Apply section ──
        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            Application.isPlaying
                ? "Editing runtime values. Click below to save them back to the scene when Play Mode stops."
                : "Edit Mode — changes are already persistent. Ctrl+S to save the scene.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("▶  Apply PoseReceiver Play Mode Values  →  Edit Mode", GUILayout.Height(28)))
                CapturePlayModeValues(pr);
        }

        // ── 3. HandFollow Live Tuning ──
        EditorGUILayout.Space(14);
        DrawHandFollowSection();
    }

    // ── PoseReceiver lock banner ─────────────────────────────────────────
    void DrawLockBanner(PoseReceiver pr)
    {
        EnsureStyles();
        bool locked = pr.autoConfigured;

        if (locked)
        {
            // Green: values are safe
            var style = new GUIStyle(EditorStyles.helpBox);
            GUI.backgroundColor = new Color(0.2f, 0.8f, 0.3f, 0.25f);
            EditorGUILayout.BeginVertical(style);
            GUI.backgroundColor = Color.white;
            EditorGUILayout.LabelField("🔒  VALUES LOCKED  (autoConfigured = true)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "AutoBootstrap will NOT overwrite on Play.\n" +
                "Calibration will NOT overwrite stabilization params (maxKinectStepPerFrame etc.).",
                EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("🔓  Unlock (let AutoBootstrap / Calibration re-apply defaults)", GUILayout.Height(24)))
            {
                Undo.RecordObject(pr, "Unlock PoseReceiver");
                pr.autoConfigured = false;
                EditorUtility.SetDirty(pr);
                EditorSceneManager.MarkSceneDirty(pr.gameObject.scene);
            }
            EditorGUILayout.EndVertical();
        }
        else
        {
            // Yellow warning: values may be overwritten
            var style = new GUIStyle(EditorStyles.helpBox);
            GUI.backgroundColor = new Color(1f, 0.85f, 0.1f, 0.25f);
            EditorGUILayout.BeginVertical(style);
            GUI.backgroundColor = Color.white;
            EditorGUILayout.LabelField("⚠️  NOT LOCKED  (autoConfigured = false)", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "AutoBootstrap WILL overwrite tuning on next Play.\n" +
                "Calibration WILL overwrite maxKinectStepPerFrame / jitterDeadZone.\n" +
                "Click Lock to preserve your current values.",
                EditorStyles.wordWrappedMiniLabel);
            if (GUILayout.Button("🔒  Lock Values Now (prevent AutoBootstrap + Calibration overwrite)", GUILayout.Height(28)))
            {
                Undo.RecordObject(pr, "Lock PoseReceiver Values");
                pr.autoConfigured = true;
                EditorUtility.SetDirty(pr);
                EditorSceneManager.MarkSceneDirty(pr.gameObject.scene);
                Debug.Log("[PoseReceiverEditor] PoseReceiver locked. Ctrl+S to save permanently.");
            }
            EditorGUILayout.EndVertical();
        }
    }

    // ── HandFollow Live Tuning section ──────────────────────────────────
    void DrawHandFollowSection()
    {
        EnsureStyles();

        _hfFoldout = EditorGUILayout.BeginFoldoutHeaderGroup(_hfFoldout, "▸  HandFollow Live Tuning");
        if (!_hfFoldout)
        {
            EditorGUILayout.EndFoldoutHeaderGroup();
            return;
        }

        var hands = FindAllHandFollows();

        if (hands.Length == 0)
        {
            EditorGUILayout.HelpBox("No HandFollow components found in the active scene.", MessageType.None);
        }
        else
        {
            // ── Motion responsiveness quick-set ──
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("MOTION RESPONSIVENESS", _headerStyle);
            EditorGUILayout.HelpBox(
                "Slow / bullet-time movement?  →  Lower PoseReceiver.smoothing above.\n" +
                "0.88 (default) ≈ 300 ms lag.  0.5 ≈ 67 ms.  0.3 ≈ 33 ms (mouse-like).",
                MessageType.Warning);

            EditorGUILayout.Space(8);

            // ── Per-hand panels ──
            foreach (var hf in hands)
            {
                if (hf == null) continue;
                DrawHandFollowPanel(hf);
                EditorGUILayout.Space(6);
            }
        }

        // ── Apply button ──
        EditorGUILayout.Space(4);
        EditorGUILayout.HelpBox(
            Application.isPlaying
                ? "Adjust values above live during Play Mode, then click Apply to persist them to the scene."
                : "Press Play to tune HandFollow values live, then click Apply to save back to scene.",
            MessageType.None);

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("▶  Apply HandFollow Play Mode Values  →  Edit Mode", GUILayout.Height(28)))
                CaptureHandFollowValues(hands);
        }

        EditorGUILayout.EndFoldoutHeaderGroup();
    }

    static void DrawHandFollowPanel(HandFollow hf)
    {
        if (hf == null) return;

        var so = new SerializedObject(hf);
        so.Update();

        // Header
        var rect = EditorGUILayout.BeginVertical(GUI.skin.box);
        EditorGUILayout.LabelField($"  {hf.gameObject.name}  [{hf.side}]", EditorStyles.boldLabel);
        EditorGUILayout.Space(2);

        EditorGUILayout.LabelField("── Position Mapping ──", EditorStyles.miniLabel);
        DrawProp(so, "horizontalGain",       "Horizontal Gain");
        DrawProp(so, "verticalGain",         "Vertical Gain");
        DrawProp(so, "goalFrontOffset",      "Goal Front Offset (Z)");
        DrawProp(so, "verticalCenter",       "Vertical Center");
        DrawProp(so, "horizontalReachScale", "H Reach Scale");
        DrawProp(so, "verticalReachScale",   "V Reach Scale");
        DrawProp(so, "spreadBoost",          "Spread Boost");
        DrawProp(so, "clampToPlayZone",      "Clamp To Play Zone");

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("── Velocity Tilt ──", EditorStyles.miniLabel);
        DrawProp(so, "maxTiltDeg", "Max Tilt °");
        DrawProp(so, "tiltSpeed",  "Tilt Speed");

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("── Wrist Roll ──", EditorStyles.miniLabel);
        DrawProp(so, "useWristRoll",    "Use Wrist Roll");
        DrawProp(so, "wristRollGain",   "Wrist Roll Gain");
        DrawProp(so, "wristRollMax",    "Wrist Roll Max °");
        DrawProp(so, "wristRollSpeed",  "Wrist Roll Speed");

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("── Options ──", EditorStyles.miniLabel);
        DrawProp(so, "mirrorX",         "Mirror X");
        DrawProp(so, "fallbackToMouse", "Fallback To Mouse");
        DrawProp(so, "forceMouseControl", "Force Mouse Control (Debug)");

        EditorGUILayout.EndVertical();

        so.ApplyModifiedProperties();
    }

    static void DrawProp(SerializedObject so, string propName, string label)
    {
        var prop = so.FindProperty(propName);
        if (prop != null)
            EditorGUILayout.PropertyField(prop, new GUIContent(label));
    }

    static HandFollow[] FindAllHandFollows()
    {
        return FindObjectsOfType<HandFollow>();
    }

    // ── PoseReceiver capture / apply ────────────────────────────────────
    static void CapturePlayModeValues(PoseReceiver source)
    {
        if (source == null) return;

        SessionState.SetString(PR_PATH, source.transform.GetHierarchyPath());
        SessionState.SetString(PR_JSON, EditorJsonUtility.ToJson(source));
        SessionState.SetBool(PR_FLAG, true);

        Debug.Log("[PoseReceiverEditor] PoseReceiver values captured. Will apply when Play Mode stops.");
    }

    static void ApplyCapturedPoseReceiverValues(string hierarchyPath, string json)
    {
        var target = FindScenePoseReceiverByPath(hierarchyPath);
        if (target == null)
        {
            foreach (var pr in Resources.FindObjectsOfTypeAll<PoseReceiver>())
            {
                if (EditorUtility.IsPersistent(pr)) continue;
                if ((pr.hideFlags & HideFlags.DontSave) != 0) continue;
                target = pr;
                break;
            }
        }

        if (target == null)
        {
            Debug.LogWarning("[PoseReceiverEditor] Could not find a scene PoseReceiver to apply values to.");
            return;
        }

        Undo.RecordObject(target, "Apply PoseReceiver Play Mode Values");
        EditorJsonUtility.FromJsonOverwrite(json, target);
        EditorUtility.SetDirty(target);
        EditorSceneManager.MarkSceneDirty(target.gameObject.scene);

        Debug.Log("[PoseReceiverEditor] PoseReceiver Play Mode values applied. Ctrl+S to save permanently.");
    }

    static PoseReceiver FindScenePoseReceiverByPath(string hierarchyPath)
    {
        if (string.IsNullOrEmpty(hierarchyPath)) return null;

        foreach (var pr in Resources.FindObjectsOfTypeAll<PoseReceiver>())
        {
            if (EditorUtility.IsPersistent(pr)) continue;
            if ((pr.hideFlags & HideFlags.DontSave) != 0) continue;
            if (pr.transform.GetHierarchyPath() == hierarchyPath) return pr;
        }

        return null;
    }

    // ── HandFollow capture / apply ───────────────────────────────────────
    static void CaptureHandFollowValues(HandFollow[] hands)
    {
        int count = 0;
        foreach (var hf in hands)
        {
            if (hf == null) continue;
            SessionState.SetString(HF_PATH + count, hf.transform.GetHierarchyPath());
            SessionState.SetString(HF_JSON + count, EditorJsonUtility.ToJson(hf));
            count++;
        }

        SessionState.SetInt(HF_COUNT, count);
        SessionState.SetBool(HF_FLAG, true);

        Debug.Log($"[PoseReceiverEditor] {count} HandFollow value(s) captured. Will apply when Play Mode stops.");
    }

    static void ApplyCapturedHandFollowValues()
    {
        int count = SessionState.GetInt(HF_COUNT, 0);
        int applied = 0;

        for (int i = 0; i < count; i++)
        {
            string path = SessionState.GetString(HF_PATH + i, "");
            string json = SessionState.GetString(HF_JSON + i, "");
            if (string.IsNullOrEmpty(json)) continue;

            HandFollow target = FindHandFollowByPath(path);

            if (target == null)
            {
                Debug.LogWarning($"[PoseReceiverEditor] Could not find HandFollow at path: {path}");
                continue;
            }

            Undo.RecordObject(target, "Apply HandFollow Play Mode Values");
            EditorJsonUtility.FromJsonOverwrite(json, target);
            EditorUtility.SetDirty(target);
            EditorSceneManager.MarkSceneDirty(target.gameObject.scene);
            applied++;
        }

        if (applied > 0)
            Debug.Log($"[PoseReceiverEditor] Applied {applied} HandFollow Play Mode value set(s). Ctrl+S to save permanently.");
    }

    static HandFollow FindHandFollowByPath(string hierarchyPath)
    {
        if (string.IsNullOrEmpty(hierarchyPath)) return null;

        // Try exact path match first
        foreach (var hf in Resources.FindObjectsOfTypeAll<HandFollow>())
        {
            if (EditorUtility.IsPersistent(hf)) continue;
            if ((hf.hideFlags & HideFlags.DontSave) != 0) continue;
            if (hf.transform.GetHierarchyPath() == hierarchyPath) return hf;
        }

        // Fallback: match by leaf name (last segment of path)
        string leafName = hierarchyPath.Contains("/")
            ? hierarchyPath.Substring(hierarchyPath.LastIndexOf('/') + 1)
            : hierarchyPath;

        foreach (var hf in Resources.FindObjectsOfTypeAll<HandFollow>())
        {
            if (EditorUtility.IsPersistent(hf)) continue;
            if ((hf.hideFlags & HideFlags.DontSave) != 0) continue;
            if (hf.gameObject.name == leafName) return hf;
        }

        return null;
    }

    // ── Play mode state change handler ───────────────────────────────────
    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;

        // Restore PoseReceiver
        if (SessionState.GetBool(PR_FLAG, false))
        {
            SessionState.SetBool(PR_FLAG, false);
            string path = SessionState.GetString(PR_PATH, "");
            string json = SessionState.GetString(PR_JSON, "");
            if (!string.IsNullOrEmpty(json))
                ApplyCapturedPoseReceiverValues(path, json);
        }

        // Restore HandFollow(s)
        if (SessionState.GetBool(HF_FLAG, false))
        {
            SessionState.SetBool(HF_FLAG, false);
            ApplyCapturedHandFollowValues();
        }
    }

    // ── Style helpers ────────────────────────────────────────────────────
    static void EnsureStyles()
    {
        if (_headerStyle != null) return;

        _headerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 11,
            normal = { textColor = new Color(0.55f, 0.85f, 1f) }
        };
    }
}

// ── Shared extension (must live outside the editor class) ────────────────
static class TransformHierarchyPathExtensions
{
    public static string GetHierarchyPath(this Transform transform)
    {
        if (transform == null) return string.Empty;

        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }

        return path;
    }
}
