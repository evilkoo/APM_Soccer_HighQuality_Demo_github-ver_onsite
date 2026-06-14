using UnityEditor;
using UnityEngine;

public class FixAudioForBluetooth
{
    public static void Execute()
    {
        var audio = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);

        // Best Performance buffer（大 buffer 反而更穩定配合 BT 延遲）
        var dsp = audio.FindProperty("m_DSPBufferSize");
        if (dsp != null) { dsp.intValue = 3; } // 3 = Best Performance

        // Sample rate 配合 BT codec（通常 44100）
        var sr = audio.FindProperty("m_SampleRate");
        if (sr != null) { sr.intValue = 44100; }

        audio.ApplyModifiedProperties();
        Debug.Log("[FixAudioBT] DSP=Best Performance, SampleRate=44100 — optimised for Bluetooth.");
    }
}
