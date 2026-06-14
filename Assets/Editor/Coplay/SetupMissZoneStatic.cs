using UnityEngine;
using UnityEditor;

public class SetupMissZoneStatic
{
    public static void Execute()
    {
        // 1. 找到剛建立的靜態 MissZone
        var go = GameObject.Find("MissZone_Z-6");
        if (go == null) { Debug.LogError("MissZone_Z-6 not found"); return; }

        // 2. 設定 position（中心在 y=2.5，即 size.y=5 的一半）
        go.transform.position = new Vector3(0f, 2.5f, -6f);

        // 3. 呼叫 MissZone.Configure 設定 BoxCollider
        var mz = go.GetComponent<MissZone>();
        if (mz != null)
            mz.Configure(-6f, new Vector2(8f, 5f), 0.3f);

        // 4. 關掉 GameManager 的 autoCreateMissZone，避免 Play Mode 重複生成
        var gmGo = GameObject.Find("GAME_MANAGER");
        if (gmGo != null)
        {
            var gm = gmGo.GetComponent<GameManager>();
            if (gm != null)
            {
                gm.autoCreateMissZone = false;
                EditorUtility.SetDirty(gmGo);
                Debug.Log("[Setup] GameManager.autoCreateMissZone = false");
            }
        }

        EditorUtility.SetDirty(go);
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[Setup] MissZone_Z-6 configured: pos=(0,2.5,-6), size=(8,5), depth=0.3");
    }
}
