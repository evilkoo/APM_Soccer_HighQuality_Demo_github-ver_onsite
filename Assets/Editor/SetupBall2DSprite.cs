using UnityEngine;
using UnityEditor;

public static class SetupBall2DSprite
{
    [MenuItem("Tools/Setup Ball 2D Sprite")]
    public static void Execute()
    {
        // 1. Set texture to Sprite type
        string texturePath = "Assets/football/textures/football_2d_sprite.png";
        TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
            Debug.Log($"[SetupBall2DSprite] Texture set to Sprite: {texturePath}");
        }
        else
        {
            Debug.LogError($"[SetupBall2DSprite] Texture not found: {texturePath}");
            return;
        }

        AssetDatabase.Refresh();

        // 2. Load prefab
        string prefabPath = "Assets/football/football_ball.prefab";
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogError($"[SetupBall2DSprite] Prefab not found: {prefabPath}");
            return;
        }

        // 3. Edit prefab
        string assetPath = AssetDatabase.GetAssetPath(prefab);
        GameObject prefabInstance = PrefabUtility.LoadPrefabContents(assetPath);

        // Remove MeshRenderer and MeshFilter
        var meshRenderer = prefabInstance.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            Object.DestroyImmediate(meshRenderer);
            Debug.Log("[SetupBall2DSprite] Removed MeshRenderer");
        }

        var meshFilter = prefabInstance.GetComponent<MeshFilter>();
        if (meshFilter != null)
        {
            Object.DestroyImmediate(meshFilter);
            Debug.Log("[SetupBall2DSprite] Removed MeshFilter");
        }

        // Add SpriteRenderer
        var spriteRenderer = prefabInstance.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null)
        {
            spriteRenderer = prefabInstance.AddComponent<SpriteRenderer>();
            Debug.Log("[SetupBall2DSprite] Added SpriteRenderer");
        }

        // Load sprite
        Sprite ballSprite = AssetDatabase.LoadAssetAtPath<Sprite>(texturePath);
        if (ballSprite != null)
        {
            spriteRenderer.sprite = ballSprite;
            spriteRenderer.sortingOrder = 10;
            Debug.Log($"[SetupBall2DSprite] Assigned sprite: {ballSprite.name}");
        }
        else
        {
            Debug.LogError("[SetupBall2DSprite] Failed to load sprite after import!");
        }

        // Add Billboard component
        var billboard = prefabInstance.GetComponent<BallBillboard>();
        if (billboard == null)
        {
            prefabInstance.AddComponent<BallBillboard>();
            Debug.Log("[SetupBall2DSprite] Added BallBillboard component");
        }

        // Save prefab
        PrefabUtility.SaveAsPrefabAsset(prefabInstance, assetPath);
        PrefabUtility.UnloadPrefabContents(prefabInstance);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("[SetupBall2DSprite] ✓ Football prefab converted to 2D sprite with billboard!");
    }
}
