using System.IO;
using UnityEditor;
using UnityEngine;

// Настройки импорта колеса рулетки. Применяются только при первом импорте,
// поэтому ручные изменения в инспекторе не перезаписываются.
public sealed class RouletteWheelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != RouletteWheelSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(RouletteWheelSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;

        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "RouletteWheel_BaseColor":
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
            case "RouletteWheel_MetallicSmoothness":
                texture.sRGBTexture = false;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.alphaIsTransparency = false;
                break;
        }
    }
}

// Пересобирает URP-материал и префаб колеса: Tools → FullHouse → Build Roulette Wheel.
public static class RouletteWheelSetup
{
    public const string ModelPath = "Assets/Models/RouletteWheel/RouletteWheel.fbx";
    public const string TextureFolder = "Assets/Textures/RouletteWheel/";
    public const string MaterialPath = "Assets/Materials/RouletteWheel/M_RouletteWheel.mat";
    public const string PrefabPath = "Assets/Prefabs/RouletteWheel/RouletteWheel.prefab";

    [MenuItem("Tools/FullHouse/Build Roulette Wheel")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RouletteWheel_BaseColor.png");
        var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RouletteWheel_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || baseMap == null || metallicMap == null || shader == null)
        {
            Debug.LogError("Roulette Wheel: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "RouletteWheel");
        EnsureFolder("Assets/Prefabs", "RouletteWheel");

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
        Debug.Log("Roulette Wheel: собран " + PrefabPath);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
