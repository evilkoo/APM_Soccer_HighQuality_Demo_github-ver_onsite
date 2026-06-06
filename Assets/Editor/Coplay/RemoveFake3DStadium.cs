using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class RemoveFake3DStadium
{
    public static string Execute()
    {
        string result = "";
        
        // 1. Find and destroy the GameplayWorldRoot GameObject
        GameObject root = GameObject.Find("GameplayWorldRoot");
        if (root != null)
        {
            Object.DestroyImmediate(root);
            result += "Successfully deleted 'GameplayWorldRoot' GameObject from the scene.\n";
            
            // Mark scene as dirty so the deletion is saved
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
        }
        else
        {
            result += "'GameplayWorldRoot' GameObject not found in the scene.\n";
        }

        return result;
    }
}
