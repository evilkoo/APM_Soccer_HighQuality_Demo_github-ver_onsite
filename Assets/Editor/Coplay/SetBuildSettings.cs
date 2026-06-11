using UnityEngine;
using UnityEditor;

public class SetBuildSettings
{
    public static string Execute()
    {
        // ── Resolution & Presentation ──
        PlayerSettings.defaultScreenWidth  = 2400;
        PlayerSettings.defaultScreenHeight = 1400;

        // ExclusiveFullscreen = true fullscreen, no title bar, no taskbar
        PlayerSettings.fullScreenMode = FullScreenMode.ExclusiveFullScreen;

        // Prevent user from resizing the window
        PlayerSettings.resizableWindow = false;

        // Disable Alt+Enter fullscreen toggle
        PlayerSettings.allowFullscreenSwitch = false;

        // ── Display name (optional but clean) ──
        PlayerSettings.productName = "APM Goal Keeper";

        AssetDatabase.SaveAssets();

        return "Player Settings applied:\n" +
               "  Default Screen: 2400 x 1400\n" +
               "  Fullscreen Mode: FullScreenWindow\n" +
               "  Resizable Window: false\n" +
               "  Allow Fullscreen Switch: false";
    }
}
