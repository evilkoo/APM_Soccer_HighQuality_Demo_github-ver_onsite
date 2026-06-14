using UnityEngine;
using UnityEditor;

public class InspectBallPrefab
{
    public static void Execute()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/football/football_ball.prefab");
        if (prefab == null) { Debug.LogError("prefab not found"); return; }

        foreach (var comp in prefab.GetComponentsInChildren<Component>(true))
            Debug.Log($"[BallPrefab] {comp.gameObject.name} -> {comp.GetType().Name}");
    }
}
