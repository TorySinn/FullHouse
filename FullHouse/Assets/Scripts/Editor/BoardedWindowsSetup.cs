using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the boarded-up apartment windows (#40). Applied only on first import.
public sealed class BoardedWindowsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BoardedWindowsSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(BoardedWindowsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the material and prefabs: Tools → FullHouse → Build Boarded Windows. See docs/BoardedWindows.md.
public static class BoardedWindowsSetup
{
    public const string ModelPath = "Assets/Models/BoardedWindows/BoardedWindows.fbx";
    public const string TextureFolder = "Assets/Textures/BoardedWindows/";
    public const string MaterialFolder = "Assets/Materials/BoardedWindows/";
    public const string PrefabFolder = "Assets/Prefabs/BoardedWindows/";

    [MenuItem("Tools/FullHouse/Build Boarded Windows")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("BoardedWindows_BaseColor") == null)
        {
            Debug.LogError("Boarded Windows: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/BoardedWindows")) AssetDatabase.CreateFolder("Assets/" + f, "BoardedWindows");

        var path = MaterialFolder + "M_BoardedWindows.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white);
        mat.SetTexture("_BaseMap", Tex("BoardedWindows_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("BoardedWindows_MetallicSmoothness"));
        mat.SetFloat("_Smoothness", 1f);
        mat.SetTexture("_BumpMap", Tex("BoardedWindows_Normal"));
        mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);

        foreach (var name in new[] { "BoardedWindow", "BoardedWindow_Kitchen", "BoardedBalconyDoor" })
        {
            var root = new GameObject(name);
            var body = new GameObject("Boards"); body.transform.SetParent(root.transform, false);
            body.AddComponent<MeshFilter>().sharedMesh = meshes[name];
            body.AddComponent<MeshRenderer>().sharedMaterial = mat;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + name + ".prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Boarded Windows: built prefabs in " + PrefabFolder);
    }
}
