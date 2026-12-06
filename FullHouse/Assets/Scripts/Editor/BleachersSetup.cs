using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the audience bleachers (#48). Applied only on first import.
public sealed class BleachersImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BleachersSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(BleachersSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the material and the prefab: Tools → FullHouse → Build Bleachers. See docs/Bleachers.md.
public static class BleachersSetup
{
    public const string ModelPath = "Assets/Models/Bleachers/Bleachers.fbx";
    public const string TextureFolder = "Assets/Textures/Bleachers/";
    public const string MaterialFolder = "Assets/Materials/Bleachers/";
    public const string PrefabPath = "Assets/Prefabs/Bleachers/Bleachers.prefab";
    public const float Width = 4f, RowDepth = .8f, Rise = .25f, SeatHeight = .45f, Pitch = .8f;
    public const int Rows = 3;

    [MenuItem("Tools/FullHouse/Build Bleachers")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("Bleachers_BaseColor") == null) { Debug.LogError("Bleachers: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Bleachers")) AssetDatabase.CreateFolder("Assets/" + f, "Bleachers");
        var path = MaterialFolder + "M_Bleachers.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white); mat.SetTexture("_BaseMap", Tex("Bleachers_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("Bleachers_MetallicSmoothness")); mat.SetFloat("_Smoothness", 1f); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_BumpMap", Tex("Bleachers_Normal")); mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);

        var root = new GameObject("Bleachers");
        foreach (var n in new[] { "Bleachers_Steps", "Bleachers_Benches", "Bleachers_Cushions" })
        {
            var go = new GameObject(n.Substring(10)); go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[n]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        for (int r = 1; r <= Rows; r++)
        {
            var step = root.AddComponent<BoxCollider>();                                          // one solid box per step, benches stand on them
            step.center = new Vector3(0f, Rise * r / 2f, -RowDepth * (r - .5f)); step.size = new Vector3(Width, Rise * r, RowDepth);
            for (int i = 1; i <= 5; i++)
            {
                var seat = new GameObject("Seat_" + r + "_" + i); seat.transform.SetParent(root.transform, false);
                seat.transform.localPosition = new Vector3((i - 3) * Pitch, Rise * r + SeatHeight, -RowDepth * r + .265f);
            }
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Bleachers: built " + PrefabPath);
    }
}
