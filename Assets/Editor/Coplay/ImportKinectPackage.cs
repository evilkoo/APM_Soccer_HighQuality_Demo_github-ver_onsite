using UnityEditor;
using UnityEngine;

public class ImportKinectPackage
{
    public static string Execute()
    {
        string packagePath = "Assets/KinectForWindows_UnityPro_2.0.1410/Kinect.2.0.1410.19000.unitypackage";
        
        // Import the package non-interactively
        AssetDatabase.ImportPackage(packagePath, false);
        AssetDatabase.Refresh();
        
        return "Kinect package imported successfully from: " + packagePath;
    }
}
