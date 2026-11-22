using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Настройки импорта мебели казино. Применяются только при первом импорте.
public sealed class CasinoFurnitureImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CasinoFurnitureSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CasinoFurnitureSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 1024;
        texture.anisoLevel = 4;

        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "CasinoFurniture_BaseColor":
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
            case "CasinoFurniture_MetallicSmoothness":
                texture.sRGBTexture = false;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.alphaIsTransparency = false;
                break;
        }
    }
}

// Пересобирает материал и префабы мебели: Tools → FullHouse → Build Casino Furniture.
public static class CasinoFurnitureSetup
{
    public const string ModelPath = "Assets/Models/CasinoFurniture/CasinoFurniture.fbx";
    public const string TextureFolder = "Assets/Textures/CasinoFurniture/";
    public const string MaterialPath = "Assets/Materials/CasinoFurniture/M_CasinoFurniture.mat";
    public const string PrefabFolder = "Assets/Prefabs/CasinoFurniture/";

    private static readonly string[] Items = { "Furniture_BarStool", "Furniture_Chair", "Furniture_HeroJacket" };

    [MenuItem("Tools/FullHouse/Build Casino Furniture")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CasinoFurniture_BaseColor.png");
        var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CasinoFurniture_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || baseMap == null || metallicMap == null || shader == null)
        {
            Debug.LogError("Casino Furniture: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "CasinoFurniture");
        EnsureFolder("Assets/Prefabs", "CasinoFurniture");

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
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);

        foreach (var name in Items)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[name];
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + name + ".prefab");
            Object.DestroyImmediate(go);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Casino Furniture: префабы собраны в " + PrefabFolder);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
