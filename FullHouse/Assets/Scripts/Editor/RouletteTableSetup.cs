using System.IO;
using UnityEditor;
using UnityEngine;

// Настройки импорта стола рулетки. Применяются только при первом импорте,
// поэтому ручные изменения в инспекторе не перезаписываются.
public sealed class RouletteTableImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != RouletteTableSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(RouletteTableSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;

        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "RouletteTable_BaseColor":
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
            case "RouletteTable_MetallicSmoothness":
                texture.sRGBTexture = false;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.alphaIsTransparency = false;
                break;
        }
    }
}

// Пересобирает URP-материал и префаб стола: Tools → FullHouse → Build Roulette Table.
public static class RouletteTableSetup
{
    public const string ModelPath = "Assets/Models/RouletteTable/RouletteTable.fbx";
    public const string TextureFolder = "Assets/Textures/RouletteTable/";
    public const string MaterialPath = "Assets/Materials/RouletteTable/M_RouletteTable.mat";
    public const string PrefabPath = "Assets/Prefabs/RouletteTable/RouletteTable.prefab";

    [MenuItem("Tools/FullHouse/Build Roulette Table")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RouletteTable_BaseColor.png");
        var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RouletteTable_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || baseMap == null || metallicMap == null || shader == null)
        {
            Debug.LogError("Roulette Table: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "RouletteTable");
        EnsureFolder("Assets/Prefabs", "RouletteTable");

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
        Debug.Log("Roulette Table: собран " + PrefabPath);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
