using System.IO;
using UnityEditor;
using UnityEngine;

// Настройки импорта стола для блэкджека. Применяются только при первом импорте,
// поэтому ручные изменения в инспекторе не перезаписываются.
public sealed class BlackjackTableImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BlackjackTableSetup.ModelPath || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.bakeAxisConversion = true;
        model.animationType = ModelImporterAnimationType.None;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BlackjackTableSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;

        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "BlackjackTable_BaseColor":
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
            case "BlackjackTable_MetallicSmoothness":
                texture.sRGBTexture = false;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.alphaIsTransparency = false;
                break;
        }
    }
}

// Пересобирает URP-материал и префаб стола: Tools → FullHouse → Build Blackjack Table.
public static class BlackjackTableSetup
{
    public const string ModelPath = "Assets/Models/BlackjackTable/BlackjackTable.fbx";
    public const string TextureFolder = "Assets/Textures/BlackjackTable/";
    public const string MaterialPath = "Assets/Materials/BlackjackTable/M_BlackjackTable.mat";
    public const string PrefabPath = "Assets/Prefabs/BlackjackTable/BlackjackTable.prefab";

    [MenuItem("Tools/FullHouse/Build Blackjack Table")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "BlackjackTable_BaseColor.png");
        var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "BlackjackTable_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || baseMap == null || metallicMap == null || shader == null)
        {
            Debug.LogError("Blackjack Table: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "BlackjackTable");
        EnsureFolder("Assets/Prefabs", "BlackjackTable");

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, MaterialPath);
        }

        material.shader = shader;
        material.SetTexture("_BaseMap", baseMap);
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_MetallicGlossMap", metallicMap);
        material.SetFloat("_Smoothness", 1f);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        try
        {
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterial = material;

            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Blackjack Table: собран " + PrefabPath);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
