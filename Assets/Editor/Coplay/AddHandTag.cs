using UnityEngine;
using UnityEditor;

public class AddHandTag
{
    public static void Execute()
    {
        // 讀取 TagManager
        var tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        var tagsProp = tagManager.FindProperty("tags");

        // 檢查 "Hand" tag 是否已存在
        for (int i = 0; i < tagsProp.arraySize; i++)
        {
            if (tagsProp.GetArrayElementAtIndex(i).stringValue == "Hand")
            {
                Debug.Log("[AddHandTag] Tag 'Hand' already exists.");
                return;
            }
        }

        // 新增 "Hand" tag
        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = "Hand";
        tagManager.ApplyModifiedProperties();

        Debug.Log("[AddHandTag] Tag 'Hand' added successfully.");
    }
}
