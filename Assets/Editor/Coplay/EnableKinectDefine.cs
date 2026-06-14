using UnityEditor;
using UnityEngine;

public class EnableKinectDefine
{
    public static void Execute()
    {
        var target = BuildTargetGroup.Standalone;
        string defines = PlayerSettings.GetScriptingDefineSymbolsForGroup(target);

        if (defines.Contains("KINECT_UNITY_PLUGIN"))
        {
            Debug.Log("[KinectDefine] KINECT_UNITY_PLUGIN already defined.");
        }
        else
        {
            defines = string.IsNullOrEmpty(defines)
                ? "KINECT_UNITY_PLUGIN"
                : defines + ";KINECT_UNITY_PLUGIN";
            PlayerSettings.SetScriptingDefineSymbolsForGroup(target, defines);
            Debug.Log("[KinectDefine] KINECT_UNITY_PLUGIN added. Unity will recompile.");
        }

        Debug.Log($"[KinectDefine] Current defines: {PlayerSettings.GetScriptingDefineSymbolsForGroup(target)}");
    }
}
