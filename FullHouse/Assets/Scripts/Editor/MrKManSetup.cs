using UnityEditor;
using UnityEngine;

// Настройки импорта людей господина К. Применяются только при первом импорте.
public sealed class MrKManImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != MrKManSetup.ModelPath || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
        // Generic: тот же скелет, что у крупье, у которого Humanoid выкручивал тело из A-позы.
        model.animationType = ModelImporterAnimationType.Generic;
        model.optimizeGameObjects = false;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(MrKManSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 4;
    }
}

// Пересобирает материалы и четыре варианта: Tools → FullHouse → Build Mr K Men.
public static class MrKManSetup
{
    public const string ModelPath = "Assets/Models/MrKMan/MrKMan.fbx";
    public const string TextureFolder = "Assets/Textures/MrKMan/";
    public const string MaterialFolder = "Assets/Materials/MrKMan/";
    public const string PrefabFolder = "Assets/Prefabs/MrKMan/";

    // Текстура сукна нейтральная, цвет пальто и шляпы задаёт материал.
    private static readonly (string name, Color coat, Color hat)[] Variants =
    {
        ("Black", new Color(0.30f, 0.30f, 0.32f), new Color(0.27f, 0.27f, 0.29f)),
        ("Charcoal", new Color(0.37f, 0.37f, 0.39f), new Color(0.27f, 0.27f, 0.29f)),
        ("Brown", new Color(0.40f, 0.30f, 0.23f), new Color(0.31f, 0.23f, 0.18f)),
        ("Slate", new Color(0.31f, 0.33f, 0.37f), new Color(0.37f, 0.37f, 0.39f)),
    };

    [MenuItem("Tools/FullHouse/Build Mr K Men")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var bodyMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "MrKMan_Body_BaseColor.png");
        var bodyData = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "MrKMan_Body_MetallicSmoothness.png");
        var clothMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "MrKMan_Cloth_BaseColor.png");
        var clothData = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "MrKMan_Cloth_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || bodyMap == null || bodyData == null || clothMap == null || clothData == null || shader == null)
        {
            Debug.LogError("Mr K Men: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "MrKMan");
        EnsureFolder("Assets/Prefabs", "MrKMan");

        var body = LoadMaterial("Body", shader, Color.white, bodyMap, bodyData);
        foreach (var (name, coatColor, hatColor) in Variants)
        {
            var coat = LoadMaterial("Coat_" + name, shader, coatColor, clothMap, clothData);
            var hat = LoadMaterial("Hat_" + name, shader, hatColor, clothMap, clothData);

            var man = Object.Instantiate(model);
            man.name = "MrKMan_" + name;
            // Порядок подмешей из FBX: тело, пальто, шляпа.
            man.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials = new[] { body, coat, hat };
            PrefabUtility.SaveAsPrefabAsset(man, PrefabFolder + man.name + ".prefab");
            Object.DestroyImmediate(man);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Mr K Men: собраны префабы в " + PrefabFolder);
    }

    private static Material LoadMaterial(string name, Shader shader, Color color, Texture2D map, Texture2D data)
    {
        var path = MaterialFolder + "M_MrKMan_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetColor("_BaseColor", color);
        material.SetTexture("_BaseMap", map);
        material.SetTexture("_MetallicGlossMap", data);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_SmoothnessTextureChannel", 0f);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
