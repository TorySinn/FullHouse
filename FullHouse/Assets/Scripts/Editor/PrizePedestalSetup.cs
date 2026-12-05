using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the room 5 prize pedestal (#45). Applied only on first import.
public sealed class PrizePedestalImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != PrizePedestalSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(PrizePedestalSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Prize Pedestal. See docs/PrizePedestal.md.
public static class PrizePedestalSetup
{
    public const string ModelPath = "Assets/Models/PrizePedestal/PrizePedestal.fbx";
    public const string TextureFolder = "Assets/Textures/PrizePedestal/";
    public const string MaterialFolder = "Assets/Materials/PrizePedestal/";
    public const string PrefabPath = "Assets/Prefabs/PrizePedestal/PrizePedestal.prefab";
    public const float CardHeight = 1.0647f;        // top of the cushion in the middle: lay the card here (+0.00015 for its half thickness)

    [MenuItem("Tools/FullHouse/Build Prize Pedestal")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("PrizePedestal_BaseColor") == null)
        {
            Debug.LogError("Prize Pedestal: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/PrizePedestal")) AssetDatabase.CreateFolder("Assets/" + f, "PrizePedestal");

        var atlas = Mat("M_PrizePedestal", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("PrizePedestal_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("PrizePedestal_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("PrizePedestal_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var glass = Glass(Mat("M_PrizePedestalGlass", shader));
        var lens = Mat("M_PrizePedestalLens", shader);
        lens.SetColor("_BaseColor", new Color(1f, 0.9f, 0.7f));
        lens.SetColor("_EmissionColor", new Color(1f, 0.88f, 0.65f) * 3f);
        lens.EnableKeyword("_EMISSION");
        lens.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { atlas, glass, lens }) EditorUtility.SetDirty(m);

        var root = new GameObject("PrizePedestal");
        GameObject Part(string mesh, string name, Transform parent, Vector3 worldPos, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }
        var body = Part("PrizePedestal", "Body", root.transform, Vector3.zero, atlas);
        Part("PrizePedestal_Spot", "Spot", body.transform, new Vector3(0f, 1.9f, -0.17f), atlas);
        Part("PrizePedestal_Lens", "SpotLens", body.transform, new Vector3(0f, 1.9f, -0.17f), lens);
        var dome = Part(null, "Dome", root.transform, new Vector3(0f, 1f, 0f), null);
        Part("Dome_Glass", "Glass", dome.transform, new Vector3(0f, 1f, 0f), glass);
        Part("Dome_Brass", "Brass", dome.transform, new Vector3(0f, 1f, 0f), atlas);
        var card = Part(null, "CardSpot", root.transform, new Vector3(0f, CardHeight, 0f), null);
        card.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);        // a PlayingCard placed here with no rotation reads upright from the front
        var light = Part(null, "Light", root.transform, new Vector3(0f, 1.9f, -0.17f), null);
        light.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.981f, 0.196f));   // the spot's own aim, at the cushion
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Prize Pedestal: built " + PrefabPath);
    }

    // Clear, two-sided, keeps its highlights (premultiplied), no shadows.
    static Material Glass(Material m)
    {
        m.SetColor("_BaseColor", new Color(0.35f, 0.38f, 0.40f, 0.06f));
        m.SetFloat("_Smoothness", 0.98f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_Cull", (float)CullMode.Off);
        m.SetFloat("_BlendModePreserveSpecular", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.One);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("SHADOWCASTER", false);
        return m;
    }

    static Material Mat(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        return m;
    }
}
