using UnityEngine;
using UnityEditor;

public class FixAudioSources
{
    public static void Execute()
    {
        var go = GameObject.Find("GameAudioManager");
        if (go == null) { Debug.LogError("GameAudioManager not found"); return; }

        // 強制所有 AudioSource 改成 2D（spatialBlend = 0）
        foreach (var src in go.GetComponents<AudioSource>())
        {
            src.spatialBlend = 0f;   // 純 2D，唔受距離影響
            src.rolloffMode  = AudioRolloffMode.Linear;
            src.minDistance  = 1f;
            src.maxDistance  = 500f;
            EditorUtility.SetDirty(src);
        }

        // 確認場景有 AudioListener
        var listener = Object.FindObjectOfType<AudioListener>();
        if (listener == null)
        {
            var cam = Camera.main;
            if (cam != null)
            {
                cam.gameObject.AddComponent<AudioListener>();
                Debug.Log("[FixAudio] Added AudioListener to Main Camera.");
            }
            else
            {
                Debug.LogWarning("[FixAudio] No Main Camera found — AudioListener not added!");
            }
        }
        else
        {
            Debug.Log($"[FixAudio] AudioListener exists on: {listener.gameObject.name}");
        }

        Debug.Log("[FixAudio] All AudioSources set to 2D (spatialBlend=0). Done.");
    }
}
