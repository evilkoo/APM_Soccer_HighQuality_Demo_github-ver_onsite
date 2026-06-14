using UnityEditor;
using UnityEngine;

public class FixAudioImportSettings
{
    public static void Execute()
    {
        string[] audioPaths = new string[]
        {
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/00 BG_music.mp3",
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/01 開波吹哨.wav",
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/02 踢波.wav",
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/03 撲到波.wav",
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/04 撲空.wav",
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/05 完場吹哨.wav",
            "Assets/agenecy desgin/AgencyArtExported/足球sfx-20260613T213157Z-3-001/足球sfx/06 歡呼聲_clap studios.wav",
        };

        foreach (var path in audioPaths)
        {
            var importer = AssetImporter.GetAtPath(path) as AudioImporter;
            if (importer == null) { Debug.LogWarning($"NOT FOUND: {path}"); continue; }

            var settings = importer.defaultSampleSettings;

            if (path.EndsWith(".mp3"))
            {
                // BGM：Streaming（長音樂唔需要全部載入記憶體）
                // 但改用 Decompress On Load 消除 decode lag
                settings.loadType        = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM; // 解壓成 PCM，零 decode lag
            }
            else
            {
                // SFX：全部 Decompress On Load + PCM，確保即時播放無延遲
                settings.loadType          = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.PCM;
            }

            settings.quality = 1f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            Debug.Log($"[AudioImport] Fixed: {System.IO.Path.GetFileName(path)} → DecompressOnLoad + PCM");
        }

        Debug.Log("[AudioImport] All audio reimported. Lag should be gone.");
    }
}
