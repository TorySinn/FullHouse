using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Настройки импорта барной стойки и полок. Применяются только при первом импорте.
public sealed class BarModelImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BarSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(BarSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;

        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "Bar_BaseColor":
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
            case "Bar_MetallicSmoothness":
                texture.sRGBTexture = false;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.alphaIsTransparency = false;
                break;
        }
    }
}

// Пересобирает материал и префабы бара: Tools → FullHouse → Build Bar.
public static class BarSetup
{
    public const string ModelPath = "Assets/Models/Bar/Bar.fbx";
    public const string TextureFolder = "Assets/Textures/Bar/";
    public const string MaterialPath = "Assets/Materials/Bar/M_Bar.mat";
    public const string PrefabFolder = "Assets/Prefabs/Bar/";

    private static readonly string[] Modules = { "Bar_Counter", "Bar_CounterEnd_L", "Bar_CounterEnd_R", "Bar_BackShelf" };
    private static readonly string[] Bottles = { "Whisky", "Gin", "Wine", "Liqueur", "Rum", "Vermouth" };
    private static readonly float[] ShelfHeights = { 1.42f, 1.97f, 2.52f };

    [MenuItem("Tools/FullHouse/Build Bar")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Bar_BaseColor.png");
        var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Bar_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || baseMap == null || metallicMap == null || shader == null)
        {
            Debug.LogError("Bar: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "Bar");
        EnsureFolder("Assets/Prefabs", "Bar");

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

        foreach (var name in Modules)
            SaveObject(CreateObject(name, meshes[name], material));

        var bottlePrefabs = new GameObject[Bottles.Length];
        for (int i = 0; i < Bottles.Length; i++)
        {
            var name = "Bar_Bottle_" + Bottles[i];
            bottlePrefabs[i] = SaveObject(CreateObject(name, meshes[name], material));
        }

        BuildStockedShelf(meshes["Bar_BackShelf"], material, bottlePrefabs);
        AssetDatabase.SaveAssets();
        Debug.Log("Bar: префабы собраны в " + PrefabFolder);
    }

    // Секция полки с готовой расстановкой: 3 полки по 6 бутылок.
    private static void BuildStockedShelf(Mesh shelfMesh, Material material, GameObject[] bottles)
    {
        var root = CreateObject("Bar_BackShelf_Stocked", shelfMesh, material);
        for (int shelf = 0; shelf < ShelfHeights.Length; shelf++)
        {
            for (int i = 0; i < 6; i++)
            {
                int type = (i * 5 + shelf * 2 + (i % 2) * shelf) % bottles.Length;
                var bottle = (GameObject)PrefabUtility.InstantiatePrefab(bottles[type], root.transform);
                float depth = 0.018f * Mathf.Sin(i * 2.4f + shelf * 1.7f);
                float turn = 13f * Mathf.Sin(i * 1.9f + shelf * 2.3f);
                bottle.transform.localPosition = new Vector3(-0.6f + i * 0.24f, ShelfHeights[shelf], depth);
                bottle.transform.localRotation = Quaternion.Euler(0f, turn, 0f);
            }
        }

        SaveObject(root);
    }

    private static GameObject CreateObject(string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static GameObject SaveObject(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
