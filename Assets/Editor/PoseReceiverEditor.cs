using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(PoseReceiver))]
public class PoseReceiverEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        var poseReceiver = (PoseReceiver)target;

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            Application.isPlaying
                ? "You are editing runtime values. Click the button below to copy the current Play Mode values into the scene object so they remain after Play Mode stops."
                : "Edit Mode changes are already persistent. Save the scene after adjusting values.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            if (GUILayout.Button("Apply Play Mode Values To Edit Mode"))
                ApplyPlayModeValues(poseReceiver);
        }
    }

    static void ApplyPlayModeValues(PoseReceiver source)
    {
        if (source == null)
            return;

        var scenePath = source.gameObject.scene.path;
        if (string.IsNullOrEmpty(scenePath))
        {
            Debug.LogWarning("[PoseReceiverEditor] Cannot apply values because the target is not part of a saved scene.");
            return;
        }

        var sceneObject = FindScenePoseReceiverByPath(source.transform.GetHierarchyPath());
        if (sceneObject == null)
        {
            Debug.LogWarning("[PoseReceiverEditor] Failed to find matching edit-mode PoseReceiver object in the scene.");
            return;
        }

        Undo.RecordObject(sceneObject, "Apply PoseReceiver Play Mode Values");
        CopySerializedParameters(source, sceneObject);
        EditorUtility.SetDirty(sceneObject);
        EditorSceneManager.MarkSceneDirty(sceneObject.gameObject.scene);
        Debug.Log("[PoseReceiverEditor] Applied current Play Mode values back to the scene object. Save the scene to keep them permanently.");
    }

    static PoseReceiver FindScenePoseReceiverByPath(string hierarchyPath)
    {
        foreach (var poseReceiver in Resources.FindObjectsOfTypeAll<PoseReceiver>())
        {
            if (EditorUtility.IsPersistent(poseReceiver))
                continue;

            if (!string.Equals(poseReceiver.transform.GetHierarchyPath(), hierarchyPath, System.StringComparison.Ordinal))
                continue;

            if ((poseReceiver.hideFlags & HideFlags.DontSave) != 0)
                continue;

            return poseReceiver;
        }

        return null;
    }

    static void CopySerializedParameters(PoseReceiver source, PoseReceiver destination)
    {
        destination.inputSource = source.inputSource;
        destination.bodySourceManager = source.bodySourceManager;
        destination.port = source.port;

        destination.kinectHorizontalPadding = source.kinectHorizontalPadding;
        destination.kinectTopPadding = source.kinectTopPadding;
        destination.kinectBottomPadding = source.kinectBottomPadding;
        destination.mirrorKinectHorizontal = source.mirrorKinectHorizontal;
        destination.swapKinectHands = source.swapKinectHands;
        destination.maxKinectStepPerFrame = source.maxKinectStepPerFrame;

        destination.enableCalibrationHotkeys = source.enableCalibrationHotkeys;
        destination.toggleMirrorHotkey = source.toggleMirrorHotkey;
        destination.toggleSwapHandsHotkey = source.toggleSwapHandsHotkey;
        destination.logCalibrationHotkey = source.logCalibrationHotkey;
        destination.logKinectHandDebug = source.logKinectHandDebug;
        destination.debugLogInterval = source.debugLogInterval;

        destination.smoothing = source.smoothing;
        destination.kinectJitterDeadZone = source.kinectJitterDeadZone;
        destination.kinectTeleportDistance = source.kinectTeleportDistance;

        destination.enableStartupCalibration = source.enableStartupCalibration;
        destination.useLedWallMountCalibrationBase = source.useLedWallMountCalibrationBase;
        destination.ledWallWidthMeters = source.ledWallWidthMeters;
        destination.ledWallHeightMeters = source.ledWallHeightMeters;
        destination.kinectMountHeightMeters = source.kinectMountHeightMeters;
        destination.playerUseDistanceMinMeters = source.playerUseDistanceMinMeters;
        destination.playerUseDistanceMaxMeters = source.playerUseDistanceMaxMeters;
        destination.targetPlayerDistanceMeters = source.targetPlayerDistanceMeters;
        destination.distanceToleranceMeters = source.distanceToleranceMeters;
        destination.kinectDownTiltDegrees = source.kinectDownTiltDegrees;
        destination.autoEstimateDownTilt = source.autoEstimateDownTilt;
        destination.venueBaseBlend = source.venueBaseBlend;
        destination.calibrationDuration = source.calibrationDuration;
        destination.calibrationMinSamples = source.calibrationMinSamples;
        destination.calibrationHorizontalMargin = source.calibrationHorizontalMargin;
        destination.calibrationTopMargin = source.calibrationTopMargin;
        destination.calibrationBottomMargin = source.calibrationBottomMargin;
        destination.autoApplyCalibratedBounds = source.autoApplyCalibratedBounds;
        destination.autoTuneStabilizationFromCalibration = source.autoTuneStabilizationFromCalibration;
        destination.calibrationDeadZoneMultiplier = source.calibrationDeadZoneMultiplier;
        destination.calibrationMaxStepMultiplier = source.calibrationMaxStepMultiplier;
        destination.calibrationTeleportMultiplier = source.calibrationTeleportMultiplier;

        destination.stabilizeCloseHands = source.stabilizeCloseHands;
        destination.closeHandsDistanceThreshold = source.closeHandsDistanceThreshold;
        destination.closeHandsSwapBias = source.closeHandsSwapBias;
        destination.closeHandsExtraSmoothing = source.closeHandsExtraSmoothing;
        destination.closeHandsStepMultiplier = source.closeHandsStepMultiplier;
    }
}

static class TransformHierarchyPathExtensions
{
    public static string GetHierarchyPath(this Transform transform)
    {
        if (transform == null)
            return string.Empty;

        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }

        return path;
    }
}
