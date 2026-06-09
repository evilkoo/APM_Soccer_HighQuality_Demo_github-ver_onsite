using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// One-shot tool: replaces old paired glove model with new single-hand glb (instanced twice).
/// Menu: Tools ▸ APM ▸ Replace Goalkeeper Gloves
///
/// Safety rules:
///   • NEVER modifies .unity file directly — only operates on live scene objects.
///   • All destructive steps are registered with Undo (Ctrl+Z to revert).
///   • Marks scene dirty at end; YOU must press Ctrl+S to save.
/// </summary>
public static class ReplaceGloveTool
{
    // ── 有空格版本係正確檔名，fallback 試無空格 ──
    const string GLB_PATH_PRIMARY  = "Assets/glove_hands_only .glb";
    const string GLB_PATH_FALLBACK = "Assets/glove_hands_only.glb";

    [MenuItem("Tools/APM/Replace Goalkeeper Gloves")]
    static void Execute()
    {
        // ── 1. 搵到左右 HandFollow ──────────────────────────────────────
        var allHF = Object.FindObjectsOfType<HandFollow>();
        if (allHF == null || allHF.Length == 0)
        {
            EditorUtility.DisplayDialog("Replace Gloves — 失敗",
                "場景中找不到任何 HandFollow 物件！\n請確認場景已開啟。", "OK");
            return;
        }

        HandFollow hfLeft  = allHF.FirstOrDefault(h => h.side == HandFollow.Side.Left);
        HandFollow hfRight = allHF.FirstOrDefault(h => h.side == HandFollow.Side.Right);

        if (hfLeft == null || hfRight == null)
        {
            string missing = hfLeft == null ? "Left" : "Right";
            EditorUtility.DisplayDialog("Replace Gloves — 失敗",
                $"找不到 Side={missing} 的 HandFollow！\n" +
                $"找到的 HandFollow: {string.Join(", ", allHF.Select(h => $"{h.name}({h.side})"))}", "OK");
            return;
        }

        Debug.Log($"[ReplaceGloveTool] 找到左手: {hfLeft.name}, 右手: {hfRight.name}");

        // ── 2. 載入 glb Asset ────────────────────────────────────────────
        GameObject glbAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GLB_PATH_PRIMARY);
        if (glbAsset == null)
        {
            glbAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GLB_PATH_FALLBACK);
            if (glbAsset != null)
                Debug.Log($"[ReplaceGloveTool] 用 fallback 路徑: {GLB_PATH_FALLBACK}");
        }

        if (glbAsset == null)
        {
            EditorUtility.DisplayDialog("Replace Gloves — 失敗",
                $"找不到 glb 模型！\n嘗試路徑:\n  {GLB_PATH_PRIMARY}\n  {GLB_PATH_FALLBACK}\n\n" +
                "請確認檔案存在於 Assets 根目錄。", "OK");
            return;
        }

        Debug.Log($"[ReplaceGloveTool] 載入模型: {AssetDatabase.GetAssetPath(glbAsset)}");

        // ── 確認執行 ─────────────────────────────────────────────────────
        bool confirm = EditorUtility.DisplayDialog("Replace Goalkeeper Gloves",
            $"即將執行手套替換：\n\n" +
            $"• 刪除 [{hfLeft.name}] 和 [{hfRight.name}] 所有舊 child 物件\n" +
            $"• 移除殘留 BoxCollider\n" +
            $"• 實例化 {glbAsset.name} 兩次（左/右手）\n" +
            $"• 左手 Scale.X = -1（鏡像）\n\n" +
            $"此操作可用 Ctrl+Z 撤銷。繼續？",
            "繼續執行", "取消");

        if (!confirm) return;

        Undo.SetCurrentGroupName("Replace Goalkeeper Gloves");
        int undoGroup = Undo.GetCurrentGroup();

        // ── 3. 清理舊 child ──────────────────────────────────────────────
        ClearChildren(hfLeft.gameObject);
        ClearChildren(hfRight.gameObject);

        // ── 4. 清理殘留 BoxCollider（保留 SphereCollider，AutoBootstrap 需要） ──
        RemoveBoxCollider(hfLeft.gameObject);
        RemoveBoxCollider(hfRight.gameObject);

        // ── 5. 實例化新模型，設成 child ──────────────────────────────────
        var newRight = InstantiateAsChild(glbAsset, hfRight.gameObject, "Glove_R");
        var newLeft  = InstantiateAsChild(glbAsset, hfLeft.gameObject,  "Glove_L");

        // ── 6. 歸零 + 鏡像 ───────────────────────────────────────────────
        ResetTransform(newRight, mirrorX: false);  // 右手正常
        ResetTransform(newLeft,  mirrorX: true);   // 左手 X=-1

        // ── 7. HandFollow 腳本設定 ───────────────────────────────────────
        Undo.RecordObject(hfLeft,  "Set preserveSceneRotation");
        Undo.RecordObject(hfRight, "Set preserveSceneRotation");
        hfLeft.preserveSceneRotation  = true;
        hfRight.preserveSceneRotation = true;
        EditorUtility.SetDirty(hfLeft);
        EditorUtility.SetDirty(hfRight);

        // ── 8. 選取兩個新 child 方便微調 ────────────────────────────────
        Selection.objects = new Object[] { newRight, newLeft };

        // ── 完成 ─────────────────────────────────────────────────────────
        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(hfLeft.gameObject.scene);

        Debug.Log("[ReplaceGloveTool] ✅ 完成！請在 Scene View 微調手套方向，滿意後 Ctrl+S 儲存。");
        EditorUtility.DisplayDialog("Replace Gloves — 完成",
            "手套替換成功！\n\n" +
            "✅ 兩個新手套 Child 已選中（Inspector 可見）\n" +
            "• 請檢查 Scene View 手套正反面，調整 Rotation\n" +
            "• 滿意後按 Ctrl+S 儲存場景\n" +
            "• 想還原請按 Ctrl+Z", "OK");
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    static void ClearChildren(GameObject go)
    {
        var toDelete = new List<GameObject>();
        for (int i = 0; i < go.transform.childCount; i++)
            toDelete.Add(go.transform.GetChild(i).gameObject);

        foreach (var child in toDelete)
        {
            Debug.Log($"[ReplaceGloveTool] 刪除舊 child: {child.name} (from {go.name})");
            Undo.DestroyObjectImmediate(child);
        }
    }

    static void RemoveBoxCollider(GameObject go)
    {
        var bc = go.GetComponent<BoxCollider>();
        if (bc != null)
        {
            Debug.Log($"[ReplaceGloveTool] 移除 BoxCollider from {go.name}");
            Undo.DestroyObjectImmediate(bc);
        }
    }

    static GameObject InstantiateAsChild(GameObject prefab, GameObject parent, string instanceName)
    {
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.scene);
        Undo.RegisterCreatedObjectUndo(instance, $"Create {instanceName}");
        instance.name = instanceName;
        Undo.SetTransformParent(instance.transform, parent.transform, $"Parent {instanceName}");
        return instance;
    }

    static void ResetTransform(GameObject go, bool mirrorX)
    {
        Undo.RecordObject(go.transform, "Reset Transform");
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale    = mirrorX ? new Vector3(-1f, 1f, 1f) : Vector3.one;
    }
}
