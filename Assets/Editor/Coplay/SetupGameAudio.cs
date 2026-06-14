using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class SetupGameAudio
{
    public static void Execute()
    {
        const string SFX_ROOT = "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/";

        // 1. 找或建立 GameAudioManager GameObject
        var existing = Object.FindObjectOfType<GameAudioManager>();
        GameObject go;
        if (existing != null)
        {
            go = existing.gameObject;
            Debug.Log("[SetupGameAudio] Found existing GameAudioManager.");
        }
        else
        {
            go = new GameObject("GameAudioManager");
            go.AddComponent<AudioSource>();
            go.AddComponent<GameAudioManager>();
            Debug.Log("[SetupGameAudio] Created GameAudioManager.");
        }

        var mgr = go.GetComponent<GameAudioManager>();

        // 2. 綁定所有音效
        mgr.bgMusic        = Load<AudioClip>("Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/00 BG_music.mp3");
        mgr.sfxWhistleStart = Load<AudioClip>(SFX_ROOT + "01 開波吹哨.wav");
        mgr.sfxKick         = Load<AudioClip>(SFX_ROOT + "02 踢波.wav");
        mgr.sfxSave         = Load<AudioClip>(SFX_ROOT + "03 撲到波.wav");
        mgr.sfxMiss         = Load<AudioClip>(SFX_ROOT + "04 撲空.wav");
        mgr.sfxFullTime     = Load<AudioClip>(SFX_ROOT + "05 完場吹哨.wav");
        mgr.sfxCheer        = Load<AudioClip>(SFX_ROOT + "06 歡呼聲_clap studios.wav");

        // 3. 音量預設
        mgr.bgMusicFullVolume = 1.0f;
        mgr.bgMusicHalfVolume = 0.5f;

        EditorUtility.SetDirty(go);
        EditorSceneManager.MarkSceneDirty(go.scene);

        // 4. 回報
        Debug.Log($"[SetupGameAudio] bgMusic      = {(mgr.bgMusic      != null ? "OK" : "MISSING")}");
        Debug.Log($"[SetupGameAudio] sfxWhistle   = {(mgr.sfxWhistleStart != null ? "OK" : "MISSING")}");
        Debug.Log($"[SetupGameAudio] sfxKick      = {(mgr.sfxKick      != null ? "OK" : "MISSING")}");
        Debug.Log($"[SetupGameAudio] sfxSave      = {(mgr.sfxSave      != null ? "OK" : "MISSING")}");
        Debug.Log($"[SetupGameAudio] sfxMiss      = {(mgr.sfxMiss      != null ? "OK" : "MISSING")}");
        Debug.Log($"[SetupGameAudio] sfxFullTime  = {(mgr.sfxFullTime  != null ? "OK" : "MISSING")}");
        Debug.Log($"[SetupGameAudio] sfxCheer     = {(mgr.sfxCheer     != null ? "OK" : "MISSING")}");
    }

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) Debug.LogWarning($"[SetupGameAudio] NOT FOUND: {path}");
        return asset;
    }
}
