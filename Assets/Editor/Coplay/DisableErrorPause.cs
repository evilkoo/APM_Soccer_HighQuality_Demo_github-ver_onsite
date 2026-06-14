using UnityEditor;
using UnityEngine;

public class DisableErrorPause
{
    /// <summary>關閉 Console 的 Error Pause（防止 Error 自動暫停遊戲）</summary>
    public static void Execute()
    {
        // ConsoleFlagError = 8, ConsoleFlagWarning = 4
        // StepPlayModeOnError 對應 Error Pause
        bool current = EditorPrefs.GetBool("kStepPlayModeOnError", false);
        if (current)
        {
            EditorPrefs.SetBool("kStepPlayModeOnError", false);
            Debug.Log("[DisableErrorPause] Error Pause was ON → now turned OFF.");
        }
        else
        {
            Debug.Log("[DisableErrorPause] Error Pause was already OFF.");
        }
    }
}
