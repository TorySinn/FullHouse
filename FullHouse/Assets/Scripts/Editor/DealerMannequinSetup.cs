using System.IO;
using UnityEditor;
using UnityEngine;

// Настройки импорта манекена-крупье. Применяются только при первом импорте,
// поэтому ручные изменения в инспекторе не перезаписываются.
public sealed class DealerMannequinImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != DealerMannequinSetup.ModelPath || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.animationType = ModelImporterAnimationType.Generic;
        model.importAnimation = false;
        model.optimizeGameObjects = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.CalculateMikk;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(DealerMannequinSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;

        switch (Path.GetFileNameWithoutExtension(assetPath))
        {
            case "Dealer_Normal":
                texture.textureType = TextureImporterType.NormalMap;
                break;
            case "Dealer_MetallicSmoothness":
                texture.sRGBTexture = false;
                texture.alphaSource = TextureImporterAlphaSource.FromInput;
                texture.alphaIsTransparency = false;
                break;
            case "Dealer_BaseColor":
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
            case "Dealer_Eye_BaseColor":
                texture.maxTextureSize = 512;
                texture.sRGBTexture = true;
                texture.alphaSource = TextureImporterAlphaSource.None;
                break;
        }
    }
}

// Пересобирает URP-материал и префаб манекена: Tools → FullHouse → Build Dealer Mannequin.
public static class DealerMannequinSetup
{
    public const string ModelPath = "Assets/Models/Dealer/Dealer_Mannequin.fbx";
    public const string TextureFolder = "Assets/Textures/Dealer/";
    public const string MaterialPath = "Assets/Materials/Dealer/M_DealerMannequin.mat";
    public const string EyeLensMaterialPath = "Assets/Materials/Dealer/M_DealerEye_Lens.mat";
    public const string EyeLedMaterialPath = "Assets/Materials/Dealer/M_DealerEye_LED.mat";
    public const string PrefabPath = "Assets/Prefabs/Dealer/DealerMannequin.prefab";

    [MenuItem("Tools/FullHouse/Build Dealer Mannequin")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var baseMap = LoadTexture("Dealer_BaseColor");
        var normalMap = LoadTexture("Dealer_Normal");
        var metallicMap = LoadTexture("Dealer_MetallicSmoothness");
        var eyeMap = LoadTexture("Dealer_Eye_BaseColor");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || baseMap == null || normalMap == null || metallicMap == null || eyeMap == null || shader == null)
        {
            Debug.LogError("Dealer Mannequin: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "Dealer");
        EnsureFolder("Assets/Prefabs", "Dealer");

        var material = LoadOrCreateMaterial(MaterialPath, shader);
        material.SetTexture("_BaseMap", baseMap);
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_MetallicGlossMap", metallicMap);
        material.SetFloat("_Smoothness", 1f);
        material.SetTexture("_BumpMap", normalMap);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);

        var eyeLens = LoadOrCreateMaterial(EyeLensMaterialPath, shader);
        eyeLens.SetTexture("_BaseMap", eyeMap);
        eyeLens.SetColor("_BaseColor", Color.white);
        eyeLens.SetFloat("_Metallic", 0f);
        eyeLens.SetFloat("_Smoothness", 0.94f);
        EditorUtility.SetDirty(eyeLens);

        // Диод почти выключен, но не чисто чёрный: иначе Unity отключит вариант шейдера с emission.
        // Включать из кода через _EmissionColor (второй материал на Eye.L / Eye.R).
        var eyeLed = LoadOrCreateMaterial(EyeLedMaterialPath, shader);
        eyeLed.SetColor("_BaseColor", new Color(0.6f, 0.08f, 0.06f));
        eyeLed.SetFloat("_Metallic", 0f);
        eyeLed.SetFloat("_Smoothness", 0.8f);
        eyeLed.SetColor("_EmissionColor", new Color(0.02f, 0.001f, 0.001f));
        eyeLed.EnableKeyword("_EMISSION");
        eyeLed.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(eyeLed);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        try
        {
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.sharedMaterial = material;

            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name == "Eye.L" || renderer.name == "Eye.R")
                    renderer.sharedMaterials = new[] { eyeLens, eyeLed };
            }

            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Dealer Mannequin: собран " + PrefabPath);
    }

    private static Material LoadOrCreateMaterial(string path, Shader shader)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        return material;
    }

    private static Texture2D LoadTexture(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + name + ".png");
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
