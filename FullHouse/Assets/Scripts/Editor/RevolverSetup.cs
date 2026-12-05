using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the boss's revolver (#42). Applied only on first import.
public sealed class RevolverImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != RevolverSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(RevolverSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the material and the prefab: Tools → FullHouse → Build Revolver. See docs/Revolver.md.
public static class RevolverSetup
{
    public const string ModelPath = "Assets/Models/Revolver/Revolver.fbx";
    public const string TextureFolder = "Assets/Textures/Revolver/";
    public const string MaterialFolder = "Assets/Materials/Revolver/";
    public const string PrefabPath = "Assets/Prefabs/Revolver/Revolver.prefab";
    public static readonly Quaternion HammerCocked = Quaternion.Euler(-30f, 0f, 0f);   // hammer drawn back

    [MenuItem("Tools/FullHouse/Build Revolver")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("Revolver_BaseColor") == null)
        {
            Debug.LogError("Revolver: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Revolver")) AssetDatabase.CreateFolder("Assets/" + f, "Revolver");
        var path = MaterialFolder + "M_Revolver.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", Tex("Revolver_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("Revolver_MetallicSmoothness"));
        mat.SetFloat("_Smoothness", 1f);
        mat.SetTexture("_BumpMap", Tex("Revolver_Normal"));
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);

        var root = new GameObject("Revolver");
        void Part(string mesh, string name, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(root.transform, false); go.transform.localPosition = pos;
            if (mesh == null) return;
            go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        Part("Revolver", "Body", Vector3.zero);
        Part("Cylinder", "Cylinder", new Vector3(0f, 0.0725f, 0.0275f));
        Part("Hammer", "Hammer", new Vector3(0f, 0.07f, -0.017f));
        Part("Trigger", "Trigger", new Vector3(0f, 0.046f, 0.02f));
        Part(null, "Muzzle", new Vector3(0f, 0.085f, 0.172f));                // flash and smoke come out along its +Z
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Revolver: built " + PrefabPath);
    }
}
