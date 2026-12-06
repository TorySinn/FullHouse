using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the studio light signs (#52). Applied only on first import.
public sealed class StudioSignsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != StudioSignsSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(StudioSignsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Studio Signs. See docs/StudioSigns.md.
public static class StudioSignsSetup
{
    public const string ModelPath = "Assets/Models/StudioSigns/StudioSigns.fbx";
    public const string TextureFolder = "Assets/Textures/StudioSigns/";
    public const string MaterialFolder = "Assets/Materials/StudioSigns/";
    public const string PrefabPath = "Assets/Prefabs/StudioSigns/StudioSigns.prefab";
    // Glow colours for the glass (HDR, _EmissionColor). Off = black.
    public static readonly Color OnAirGlow = new Color(1f, .03f, .015f) * 2.2f;
    public static readonly Color ApplauseGlow = new Color(1f, .38f, .04f) * 2.2f;

    [MenuItem("Tools/FullHouse/Build Studio Signs")]
    public static void Build()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (lit == null || meshes.Count == 0 || Tex("StudioSigns_BaseColor") == null) { Debug.LogError("Studio Signs: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/StudioSigns")) AssetDatabase.CreateFolder("Assets/" + f, "StudioSigns");

        var housing = Mat("M_StudioSigns", lit, m =>
        {
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("StudioSigns_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex("StudioSigns_MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap", Tex("StudioSigns_Normal")); m.EnableKeyword("_NORMALMAP");
        });
        Material Glass(string name, Color tint) => Mat(name, lit, m =>
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", .08f); m.SetFloat("_EnvironmentReflections", 0f); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");   // frosted: no mirror shine
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black);       // the game lights it: OnAirGlow / ApplauseGlow
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });
        var red = Glass("M_StudioSignGlass_OnAir", new Color(.5f, .02f, .02f, .9f));
        var amber = Glass("M_StudioSignGlass_Applause", new Color(.55f, .26f, .02f, .9f));

        var root = new GameObject("StudioSigns");
        GameObject Part(string mesh, string name, Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }
        var on = Part("OnAirLamp", "OnAirLamp", root.transform, Vector3.zero, housing);
        Part("OnAirLamp_Glass", "Glass", on.transform, Vector3.zero, red);
        Part(null, "Text", on.transform, new Vector3(0f, 0f, .116f), null);          // just in front of the glass: behind it the glow swallows the letters
        var ap = Part("ApplauseSign", "ApplauseSign", root.transform, new Vector3(2f, 1.6f, 0f), housing);
        Part("ApplauseSign_Glass", "Glass", ap.transform, Vector3.zero, amber);
        Part(null, "Text", ap.transform, new Vector3(0f, -1.2f, .092f), null);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Studio Signs: built " + PrefabPath);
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
