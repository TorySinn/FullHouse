using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the studio camera (#47). Applied only on first import.
public sealed class StudioCameraImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != StudioCameraSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(StudioCameraSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Studio Camera. See docs/StudioCamera.md.
public static class StudioCameraSetup
{
    public const string ModelPath = "Assets/Models/StudioCamera/StudioCamera.fbx";
    public const string TextureFolder = "Assets/Textures/StudioCamera/";
    public const string MaterialFolder = "Assets/Materials/StudioCamera/";
    public const string PrefabPath = "Assets/Prefabs/StudioCamera/StudioCamera.prefab";
    public static readonly Vector3 HeadPosition = new Vector3(0f, 1.08f, 0f);        // pan-tilt head on top of the column
    public static readonly Vector3 TurretPosition = new Vector3(0f, .24f, .275f);    // in the head, on the front of the body
    public static readonly Vector3 TallyPosition = new Vector3(0f, .44f, .2f);       // in the head, on top of the body
    public static readonly Color TallyGlow = new Color(1f, .05f, .02f) * 3f;          // _EmissionColor when on air; off = black
    public const float TurretStep = 90f;                                              // one lens to the next: turn Turret about its Z

    [MenuItem("Tools/FullHouse/Build Studio Camera")]
    public static void Build()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (lit == null || meshes.Count == 0 || Tex("StudioCamera_BaseColor") == null) { Debug.LogError("Studio Camera: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/StudioCamera")) AssetDatabase.CreateFolder("Assets/" + f, "StudioCamera");
        var body = Mat("M_StudioCamera", lit, m =>
        {
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("StudioCamera_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex("StudioCamera_MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap", Tex("StudioCamera_Normal")); m.EnableKeyword("_NORMALMAP");
        });
        var tally = Mat("M_StudioCameraTally", lit, m =>
        {
            m.SetColor("_BaseColor", new Color(.45f, .03f, .02f)); m.SetFloat("_Smoothness", .85f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });

        GameObject Part(string mesh, Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject(mesh); if (parent != null) go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
        var root = Part("StudioCamera", null, Vector3.zero, body);
        var head = Part("Head", root.transform, HeadPosition, body);
        Part("Turret", head.transform, TurretPosition, body);
        Part("Tally", head.transform, TallyPosition, tally);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Studio Camera: built " + PrefabPath);
    }

    private static Material Mat(string name, Shader shader, System.Action<Material> set)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader; set(m); EditorUtility.SetDirty(m);
        return m;
    }
}
