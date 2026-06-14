using UnityEngine;
using UnityEditor;

public class TestAudioLatency
{
    public static void Execute()
    {
        var mgr = Object.FindObjectOfType<GameAudioManager>();
        if (mgr == null) { Debug.LogError("GameAudioManager not found"); return; }

        // 直接播哨子聲測試即時反應
        mgr.OnKick();
        Debug.Log($"[AudioTest] Played sfxKick. DSP time={AudioSettings.dspTime:F4}s, outputSampleRate={AudioSettings.outputSampleRate}Hz");
    }
}
