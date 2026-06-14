using UnityEngine;
using UnityEditor;

public class FixMissZone
{
    [MenuItem("Coplay/Fix MissZone Position")]
    public static void Execute()
    {
        // Find MissZone in scene
        var mz = Object.FindObjectOfType<MissZone>();
        if (mz == null) { Debug.LogError("[FixMissZone] MissZone not found!"); return; }

        // GOAL_HERE is at Z=24.93. Ball comes from positive Z direction toward negative Z.
        // MissZone should be BEHIND the goalkeeper (player side), i.e. lower Z than goal.
        // Place it at Z=22 (2.93 units behind goal), wide enough to catch all missed balls.
        var gm = Object.FindObjectOfType<GameManager>();
        
        // Override: place MissZone at Z=22, behind the goal (player side)
        float newZ = 22f;
        Vector2 newSize = new Vector2(12f, 8f);  // wider and taller to catch all balls
        float newDepth = 0.5f;

        mz.Configure(newZ, newSize, newDepth);

        // Also update GameManager missZone settings to match
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            so.FindProperty("missZoneZ").floatValue = newZ;
            so.FindProperty("missZoneSize").vector2Value = newSize;
            so.FindProperty("missZoneDepth").floatValue = newDepth;
            so.ApplyModifiedProperties();
        }

        Debug.Log($"[FixMissZone] Moved MissZone to Z={newZ}, size={newSize}. Was at Z=26.44 (wrong side of goal).");
        EditorUtility.SetDirty(mz.gameObject);
    }
}
