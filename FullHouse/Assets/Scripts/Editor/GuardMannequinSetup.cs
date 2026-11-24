using System.IO;
using UnityEditor;
using UnityEngine;

// Import settings for the guard mannequin. They apply only on first import,
// so manual changes in the inspector are kept.
public sealed class GuardMannequinImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != GuardMannequinSetup.ModelPath || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.globalScale = 1.044f; // the dealer form is 1.77 m, the guard is 1.85 m
        model.animationType = ModelImporterAnimationType.Generic;
        model.importAnimation = false;
        model.optimizeGameObjects = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.CalculateMikk;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(GuardMannequinSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) texture.textureType = TextureImporterType.NormalMap;
        else if (assetPath.EndsWith("_MetallicSmoothness.png"))
        {
            texture.sRGBTexture = false;
            texture.alphaSource = TextureImporterAlphaSource.FromInput;
        }
        else texture.alphaSource = TextureImporterAlphaSource.None;
    }
}

// Rebuilds the guard prefab: Tools → FullHouse → Build Guard Mannequin.
// Head, hands, stand and the camera eyes are the dealer mannequin's, so the guard reuses its materials (build the dealer first).
public static class GuardMannequinSetup
{
    public const string ModelPath = "Assets/Models/GuardMannequin/GuardMannequin.fbx";
    public const string TextureFolder = "Assets/Textures/GuardMannequin/";
    public const string ClothesMaterialPath = "Assets/Materials/GuardMannequin/M_Guard_Clothes.mat";
    public const string PrefabPath = "Assets/Prefabs/GuardMannequin/GuardMannequin.prefab";

    [MenuItem("Tools/FullHouse/Build Guard Mannequin")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "GuardMannequin_Clothes_BaseColor.png");
        var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "GuardMannequin_Clothes_MetallicSmoothness.png");
        var normalMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "GuardMannequin_Clothes_Normal.png");
        var body = AssetDatabase.LoadAssetAtPath<Material>(DealerMannequinSetup.MaterialPath);
        var eyeLens = AssetDatabase.LoadAssetAtPath<Material>(DealerMannequinSetup.EyeLensMaterialPath);
        var eyeLed = AssetDatabase.LoadAssetAtPath<Material>(DealerMannequinSetup.EyeLedMaterialPath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (body == null) { DealerMannequinSetup.Build(); body = AssetDatabase.LoadAssetAtPath<Material>(DealerMannequinSetup.MaterialPath); eyeLens = AssetDatabase.LoadAssetAtPath<Material>(DealerMannequinSetup.EyeLensMaterialPath); eyeLed = AssetDatabase.LoadAssetAtPath<Material>(DealerMannequinSetup.EyeLedMaterialPath); }
        if (model == null || baseMap == null || metallicMap == null || normalMap == null || body == null || shader == null)
        {
            Debug.LogError("Guard Mannequin: model, textures, dealer materials or URP/Lit not found.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials/GuardMannequin")) AssetDatabase.CreateFolder("Assets/Materials", "GuardMannequin");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/GuardMannequin")) AssetDatabase.CreateFolder("Assets/Prefabs", "GuardMannequin");

        var clothes = AssetDatabase.LoadAssetAtPath<Material>(ClothesMaterialPath);
        if (clothes == null) { clothes = new Material(shader); AssetDatabase.CreateAsset(clothes, ClothesMaterialPath); }
        clothes.shader = shader;
        clothes.SetTexture("_BaseMap", baseMap);
        clothes.SetColor("_BaseColor", Color.white);
        clothes.SetTexture("_MetallicGlossMap", metallicMap);
        clothes.SetFloat("_Smoothness", 1f);
        clothes.EnableKeyword("_METALLICSPECGLOSSMAP");
        clothes.SetTexture("_BumpMap", normalMap);
        clothes.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(clothes);

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
        try
        {
            foreach (var renderer in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                renderer.sharedMaterial = renderer.name == "Guard_Clothes" ? clothes : body;
            foreach (var renderer in instance.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.name == "Eye.L" || renderer.name == "Eye.R")
                    renderer.sharedMaterials = new[] { eyeLens, eyeLed };
            PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Guard Mannequin: built " + PrefabPath);
    }
}
