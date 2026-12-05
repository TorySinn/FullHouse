using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the confetti cannon (#55). Applied only on first import.
public sealed class ConfettiCannonImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ConfettiCannonSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(ConfettiCannonSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 4;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the material and the prefab: Tools → FullHouse → Build Confetti Cannon. See docs/ConfettiCannon.md.
public static class ConfettiCannonSetup
{
    public const string ModelPath = "Assets/Models/ConfettiCannon/ConfettiCannon.fbx";
    public const string TextureFolder = "Assets/Textures/ConfettiCannon/";
    public const string MaterialFolder = "Assets/Materials/ConfettiCannon/";
    public const string PrefabPath = "Assets/Prefabs/ConfettiCannon/ConfettiCannon.prefab";
    public const float HingeHeight = 0.50f, MuzzleDistance = 0.40f;
    public static readonly Quaternion DefaultTilt = Quaternion.Euler(25f, 0f, 0f);      // barrel up and 25° toward +Z

    [MenuItem("Tools/FullHouse/Build Confetti Cannon")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("ConfettiCannon_BaseColor") == null) { Debug.LogError("Confetti Cannon: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/ConfettiCannon")) AssetDatabase.CreateFolder("Assets/" + f, "ConfettiCannon");
        var path = MaterialFolder + "M_ConfettiCannon.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", Tex("ConfettiCannon_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("ConfettiCannon_MetallicSmoothness")); mat.SetFloat("_Smoothness", 1f); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_BumpMap", Tex("ConfettiCannon_Normal")); mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);

        var root = new GameObject("ConfettiCannon");
        GameObject Part(string mesh, string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }
        Part("Stand", "Stand", root.transform, Vector3.zero);
        var barrel = Part("Barrel", "Barrel", root.transform, new Vector3(0f, HingeHeight, 0f));
        barrel.transform.localRotation = DefaultTilt;
        var muzzle = Part(null, "Muzzle", barrel.transform, new Vector3(0f, MuzzleDistance, 0f));
        muzzle.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);             // +Z out of the barrel
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Confetti Cannon: built " + PrefabPath);
    }
}
