using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the hero's keepsakes (#32). Applied only on first import.
public sealed class ApartmentMemoriesImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ApartmentMemoriesSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ApartmentMemoriesSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and prefabs: Tools → FullHouse → Build Apartment Memories. See docs/ApartmentMemories.md.
public static class ApartmentMemoriesSetup
{
    public const string ModelPath = "Assets/Models/ApartmentMemories/ApartmentMemories.fbx";
    public const string TextureFolder = "Assets/Textures/ApartmentMemories/";
    public const string MaterialFolder = "Assets/Materials/ApartmentMemories/";
    public const string PrefabFolder = "Assets/Prefabs/ApartmentMemories/";

    static readonly (string prefab, string mesh, string name, Vector3 pos, string mat)[] Parts =
    {
        ("ToyCar", "ToyCar", "Body", Vector3.zero, "atlas"),
        ("FatherWatch", "FatherWatch", "Body", Vector3.zero, "atlas"),
        ("FatherWatch", "FatherWatch_Dial", "Dial", Vector3.zero, "dial"),
        ("FatherWatch", "FatherWatch_Hour", "Hour", new Vector3(0f, 0.011f, 0f), "atlas"),
        ("FatherWatch", "FatherWatch_Minute", "Minute", new Vector3(0f, 0.011f, 0f), "atlas"),
        ("FatherWatch", "FatherWatch_Lid", "Lid", new Vector3(0f, 0.011f, -0.025f), "atlas"),
        ("Record", "Record_Sleeve", "Sleeve", Vector3.zero, "atlas"),
        ("Record", "Record_Disc", "Disc", new Vector3(0f, 0.0035f, 0.09f), "atlas"),
        ("SchoolDiary", "SchoolDiary", "Body", Vector3.zero, "atlas"),
        ("SchoolDiary", "SchoolDiary_Cover", "Cover", new Vector3(-0.075f, 0.0155f, 0f), "atlas"),
        ("PawnTicket", "PawnTicket", "Body", Vector3.zero, "atlas"),
        ("CoinJar", "CoinJar", "Jar", Vector3.zero, "glass"),
        ("CoinJar", "CoinJar_Coins", "Coins", Vector3.zero, "atlas"),
        ("CoinJar", "CoinJar_Lid", "Lid", new Vector3(0f, 0.138f, 0f), "atlas"),
        ("Coat", "Coat", "Body", Vector3.zero, "atlas"),
        ("Coat", "Coat_Pocket", "Pocket", new Vector3(-0.105f, -0.62f, 0.12f), "atlas"),
        ("Calendar", "Calendar", "Body", Vector3.zero, "atlas"),
        ("Poker", "Poker", "Body", Vector3.zero, "atlas"),
        ("FatherKey", "FatherKey", "Body", Vector3.zero, "atlas"),
        ("Safe", "Safe", "Body", Vector3.zero, "atlas"),
        ("Safe", "Safe_Door", "Door", new Vector3(0.21f, 0f, 0.185f), "atlas"),
        ("Safe", "Safe_Dial", "Dial", new Vector3(-0.21f, 0.36f, 0.015f), "atlas"),        // child of the door: it swings with it
    };

    [MenuItem("Tools/FullHouse/Build Apartment Memories")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("ApartmentMemories_BaseColor") == null)
        {
            Debug.LogError("Apartment Memories: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/ApartmentMemories")) AssetDatabase.CreateFolder("Assets/" + f, "ApartmentMemories");

        var atlas = Mat("M_ApartmentMemories", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("ApartmentMemories_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("ApartmentMemories_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("ApartmentMemories_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var dial = Mat("M_Watch_Dial", shader);
        dial.SetTexture("_BaseMap", Tex("Watch_Dial")); dial.SetColor("_BaseColor", Color.white); dial.SetFloat("_Smoothness", 0.7f);
        var glass = Glass(Mat("M_ApartmentMemoriesGlass", shader));
        foreach (var m in new[] { atlas, dial, glass }) EditorUtility.SetDirty(m);

        foreach (var prefab in Parts.Select(p => p.prefab).Distinct())
        {
            var root = new GameObject(prefab);
            foreach (var p in Parts.Where(p => p.prefab == prefab))
            {
                var go = new GameObject(p.name);
                go.transform.SetParent(p.mesh == "Safe_Dial" ? root.transform.Find("Door") : root.transform, false);
                go.transform.localPosition = p.pos;
                go.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh];
                go.AddComponent<MeshRenderer>().sharedMaterial = p.mat == "dial" ? dial : p.mat == "glass" ? glass : atlas;
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + prefab + ".prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Apartment Memories: built prefabs in " + PrefabFolder);
    }

    static Material Mat(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        return m;
    }

    // Same transparent setup as the bar glasses (premultiplied, keeps the highlights).
    static Material Glass(Material m)
    {
        m.SetColor("_BaseColor", new Color(0.85f, 0.9f, 0.88f, 0.2f));
        m.SetFloat("_Smoothness", 0.93f);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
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
}
