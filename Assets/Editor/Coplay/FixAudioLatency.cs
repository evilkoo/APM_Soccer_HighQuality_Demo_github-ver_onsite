using UnityEditor;
using UnityEngine;

public class FixAudioLatency
{
    public static void Execute()
    {
        var audio = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);

        // m_DSPBufferSize: 0=Default, 1=Best Latency, 2=Good Latency, 3=Best Performance
        var dsp = audio.FindProperty("m_DSPBufferSize");
        if (dsp != null)
        {
            int before = dsp.intValue;
            dsp.intValue = 1; // Best Latency
            audio.ApplyModifiedProperties();
            Debug.Log($"[FixAudioLatency] DSP Buffer: {before} → 1 (Best Latency)");
        }
        else
        {
            Debug.LogWarning("[FixAudioLatency] m_DSPBufferSize property not found.");
        }
    }
}
