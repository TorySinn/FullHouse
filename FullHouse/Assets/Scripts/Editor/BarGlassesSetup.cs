using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта бокалов и украшений. Применяются только при первом импорте.
public sealed class BarGlassesImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BarGlassesSetup.ModelPath || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.bakeAxisConversion = true;
        model.animationType = ModelImporterAnimationType.None;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
    }

    private void OnPreprocessTexture()
    {
        if (assetPath != BarGlassesSetup.TexturePath || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 512;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.FromInput;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
    }
}

// Пересобирает материалы и префабы: Tools → FullHouse → Build Bar Glasses.
public static class BarGlassesSetup
{
    public const string ModelPath = "Assets/Models/BarGlasses/BarGlasses.fbx";
    public const string TexturePath = "Assets/Textures/BarGlasses/BarGlasses_Atlas.png";
    public const string GlassMaterialPath = "Assets/Materials/BarGlasses/M_BarGlass.mat";
    public const string GarnishMaterialPath = "Assets/Materials/BarGlasses/M_BarGarnish.mat";
    public const string OverlayMaterialPath = "Assets/Materials/BarGlasses/M_BarOverlay.mat";
    public const string PrefabFolder = "Assets/Prefabs/BarGlasses/";
    private const float LiquidDiscRadius = 0.05f;

    private struct GlassData
    {
        public string Name;
        public float Height, RimRadius, Floor, LiquidY, LiquidRadius;

        public GlassData(string name, float height, float rimRadius, float floor, float liquidY, float liquidRadius)
        {
            Name = name; Height = height; RimRadius = rimRadius; Floor = floor; LiquidY = liquidY; LiquidRadius = liquidRadius;
        }
    }

    private static readonly GlassData[] Glasses =
    {
        new GlassData("Highball", 0.15f, 0.0338f, 0.012f, 0.0534f, 0.0312f),
        new GlassData("Rocks", 0.09f, 0.0429f, 0.021f, 0.0417f, 0.0395f),
        new GlassData("Martini", 0.17f, 0.0592f, 0.1045f, 0.1241f, 0.0191f),
        new GlassData("Wine", 0.2f, 0.0322f, 0.0925f, 0.1247f, 0.0351f),
        new GlassData("Flute", 0.23f, 0.0218f, 0.106f, 0.1432f, 0.0199f),
        new GlassData("Coupe", 0.14f, 0.0541f, 0.1005f, 0.1124f, 0.0338f),
        new GlassData("Shot", 0.06f, 0.0211f, 0.017f, 0.0299f, 0.0178f),
        new GlassData("Mug", 0.15f, 0.0382f, 0.014f, 0.0548f, 0.035f),
    };

    private static readonly string[] Garnishes = { "Olive", "Lemon", "Cherry", "Umbrella", "Mint", "Ice", "Straw" };

    [MenuItem("Tools/FullHouse/Build Bar Glasses")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || atlas == null || shader == null)
        {
            Debug.LogError("Bar Glasses: не найдены модель, текстура или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "BarGlasses");
        EnsureFolder("Assets/Prefabs", "BarGlasses");

        var glass = LoadOrCreateMaterial(GlassMaterialPath, shader);
        glass.SetTexture("_BaseMap", atlas);
        glass.SetColor("_BaseColor", Color.white);
        glass.SetFloat("_Metallic", 0f);
        glass.SetFloat("_Smoothness", 0.95f);
        MakeTransparent(glass, true);
        EditorUtility.SetDirty(glass);

        // След помады и жидкость: обычная прозрачность, без бликов на пустых участках.
        var overlay = LoadOrCreateMaterial(OverlayMaterialPath, shader);
        overlay.SetTexture("_BaseMap", atlas);
        overlay.SetColor("_BaseColor", Color.white);
        overlay.SetFloat("_Metallic", 0f);
        overlay.SetFloat("_Smoothness", 0.55f);
        MakeTransparent(overlay, false);
        EditorUtility.SetDirty(overlay);

        var garnish = LoadOrCreateMaterial(GarnishMaterialPath, shader);
        garnish.SetTexture("_BaseMap", atlas);
        garnish.SetColor("_BaseColor", Color.white);
        garnish.SetFloat("_Metallic", 0f);
        garnish.SetFloat("_Smoothness", 0.45f);
        EditorUtility.SetDirty(garnish);

        foreach (var data in Glasses)
        {
            var root = CreateObject("Glass_" + data.Name, meshes, glass, false);
            AddAnchor(root, "Anchor_Rim", new Vector3(-data.RimRadius, data.Height, 0f), Quaternion.Euler(0f, -90f, 0f), Vector3.one);
            AddAnchor(root, "Anchor_Inside", new Vector3(0f, data.Floor, 0f), Quaternion.identity, Vector3.one);
            float scale = data.LiquidRadius / LiquidDiscRadius;
            AddAnchor(root, "Anchor_Liquid", new Vector3(0f, data.LiquidY, 0f), Quaternion.identity, new Vector3(scale, 1f, scale));
            Save(root);
            Save(CreateObject("Lipstick_" + data.Name, meshes, overlay, false));
        }

        foreach (var name in Garnishes)
        {
            bool ice = name == "Ice";
            Save(CreateObject("Garnish_" + name, meshes, ice ? glass : garnish, !ice));
        }

        Save(CreateObject("Liquid_Disc", meshes, overlay, false));
        AssetDatabase.SaveAssets();
        Debug.Log("Bar Glasses: префабы собраны в " + PrefabFolder);
    }

    private static GameObject CreateObject(string name, System.Collections.Generic.Dictionary<string, Mesh> meshes, Material material, bool shadows)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = meshes[name];
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    private static void AddAnchor(GameObject root, string name, Vector3 position, Quaternion rotation, Vector3 scale)
    {
        var anchor = new GameObject(name).transform;
        anchor.SetParent(root.transform, false);
        anchor.localPosition = position;
        anchor.localRotation = rotation;
        anchor.localScale = scale;
    }

    private static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab");
        Object.DestroyImmediate(go);
    }

    private static void MakeTransparent(Material m, bool preserveSpecular)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_BlendModePreserveSpecular", preserveSpecular ? 1f : 0f);
        m.SetFloat("_SrcBlend", (float)(preserveSpecular ? BlendMode.One : BlendMode.SrcAlpha));
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_Cull", (float)CullMode.Back);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (preserveSpecular) m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        else m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("SHADOWCASTER", false);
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

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
