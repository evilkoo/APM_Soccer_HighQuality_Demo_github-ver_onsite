using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using System.IO;

public class BuildGame
{
    public static string Execute()
    {
        // ── 1. Apply Player Settings ──
        PlayerSettings.defaultScreenWidth  = 2400;
        PlayerSettings.defaultScreenHeight = 1400;
        PlayerSettings.fullScreenMode      = FullScreenMode.ExclusiveFullScreen;
        PlayerSettings.resizableWindow     = false;
        PlayerSettings.allowFullscreenSwitch = false;
        PlayerSettings.productName         = "APM Goal Keeper";

        // ── 2. Build output path ──
        string buildFolder = Path.Combine(
            System.Environment.GetFolderPath(System.Environment.SpecialFolder.Desktop),
            "APM_GoalKeeper_Build");
        Directory.CreateDirectory(buildFolder);
        string exePath = Path.Combine(buildFolder, "APM_GoalKeeper.exe");

        // ── 3. Collect scenes ──
        var scenes = new string[]
        {
            "Assets/FOOTBALL GUARD INTERACTIVE.unity"
        };

        // ── 4. Build ──
        var options = new BuildPlayerOptions
        {
            scenes            = scenes,
            locationPathName  = exePath,
            target            = BuildTarget.StandaloneWindows64,
            options           = BuildOptions.None
        };

        BuildReport  report  = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            return $"✅ Build SUCCESS!\n" +
                   $"Output: {exePath}\n" +
                   $"Size: {summary.totalSize / 1024 / 1024} MB\n" +
                   $"Time: {summary.totalTime.TotalSeconds:0.0}s\n" +
                   $"Settings: ExclusiveFullScreen 2400x1400";
        }
        else
        {
            return $"❌ Build FAILED: {summary.result}\n" +
                   $"Errors: {summary.totalErrors}";
        }
    }
}
