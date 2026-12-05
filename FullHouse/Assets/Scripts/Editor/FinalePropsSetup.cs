using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the finale props (#54). Applied only on first import.
public sealed class FinalePropsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != FinalePropsSetup.ModelPath || !assetImporter.importSettingsMissing) return;
        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.bakeAxisConversion = true;
        model.animationType = ModelImporterAnimationType.None;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.CalculateMikk;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(FinalePropsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the material and the prefab: Tools → FullHouse → Build Finale Props. See docs/FinaleProps.md.
public static class FinalePropsSetup
{
    public const string ModelPath = "Assets/Models/FinaleProps/FinaleProps.fbx";
    public const string TextureFolder = "Assets/Textures/FinaleProps/";
    public const string MaterialFolder = "Assets/Materials/FinaleProps/";
    public const string PrefabPath = "Assets/Prefabs/FinaleProps/FinaleProps.prefab";
    public const float PocketFloor = 0.028f, StandHeight = 1.0f;
    public static readonly float[] Pockets = { .148f, .074f, 0f, -.074f, -.148f };   // Card_1..5, left to right as seen from +Z (the hero)

    [MenuItem("Tools/FullHouse/Build Finale Props")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("FinaleProps_BaseColor") == null) { Debug.LogError("Finale Props: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/FinaleProps")) AssetDatabase.CreateFolder("Assets/" + f, "FinaleProps");
        var path = MaterialFolder + "M_FinaleProps.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", Tex("FinaleProps_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("FinaleProps_MetallicSmoothness")); mat.SetFloat("_Smoothness", 1f); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_BumpMap", Tex("FinaleProps_Normal")); mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Cull", 0f);                                                     // the paper and the cheque's thin edges are seen from both sides
        EditorUtility.SetDirty(mat);

        var root = new GameObject("FinaleProps");
        GameObject Part(string mesh, string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }
        var tray = Part("CardTray", "CardTray", root.transform, Vector3.zero);
        for (int i = 0; i < 5; i++) Part(null, "Card_" + (i + 1), tray.transform, new Vector3(Pockets[i], PocketFloor + .0005f, 0f));
        var iou = Part(null, "IOU", root.transform, new Vector3(.35f, 0f, 0f));
        Part("IOU_Folded", "Folded", iou.transform, Vector3.zero);
        Part("IOU_Open", "Open", iou.transform, Vector3.zero).SetActive(false);
        var cheque = Part("PrizeCheque", "PrizeCheque", root.transform, new Vector3(1.2f, StandHeight, 0f));
        Part("Stand", "Stand", cheque.transform, new Vector3(0f, -StandHeight, 0f));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Finale Props: built " + PrefabPath);
    }
}
