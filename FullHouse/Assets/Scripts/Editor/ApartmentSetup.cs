using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the hero's flat (#30). Applied only on first import.
public sealed class ApartmentImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(ApartmentSetup.ModelFolder) || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ApartmentSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and prefabs: Tools → FullHouse → Build Apartment.
// Pivot = centre of the bottom, front along +Z (the rug: centre of its back; the ceiling lamp: where it meets the ceiling).
// Moving parts stand on their hinge / slide point — see docs/Apartment.md for axes and angles.
public static class ApartmentSetup
{
    public const string ModelFolder = "Assets/Models/Apartment/";
    public const string TextureFolder = "Assets/Textures/Apartment/";
    public const string MaterialFolder = "Assets/Materials/Apartment/";
    public const string PrefabFolder = "Assets/Prefabs/Apartment/";

    // Part: (mesh, name in the prefab, parent part or null, local position in prop space).
    static readonly (string prop, string mesh, string name, string parent, Vector3 pos)[] Parts =
    {
        ("Bed", "Bed", "Body", null, Vector3.zero),
        ("Wardrobe", "Wardrobe", "Body", null, Vector3.zero),
        ("Wardrobe", "Wardrobe_Door_L", "Door_L", null, new Vector3(0.6f, 0f, 0.28f)),
        ("Wardrobe", "Wardrobe_Door_R", "Door_R", null, new Vector3(-0.6f, 0f, 0.28f)),
        ("Desk", "Desk", "Body", null, Vector3.zero),
        ("Desk", "Drawer", "Drawer", null, new Vector3(0f, 0.6f, 0.29f)),
        ("Chair", "Chair", "Body", null, Vector3.zero),
        ("Sideboard", "Sideboard", "Body", null, Vector3.zero),
        ("Sideboard", "Sideboard_Door_L", "Door_L", null, new Vector3(0.7f, 0f, 0.21f)),
        ("Sideboard", "Sideboard_Door_R", "Door_R", null, new Vector3(-0.7f, 0f, 0.21f)),
        ("Sideboard", "Sideboard_Glass_L", "Glass_L", null, new Vector3(0.68f, 0f, 0.11f)),
        ("Sideboard", "Sideboard_Glass_L_Pane", "Pane", "Glass_L", Vector3.zero),
        ("Sideboard", "Sideboard_Glass_R", "Glass_R", null, new Vector3(-0.68f, 0f, 0.11f)),
        ("Sideboard", "Sideboard_Glass_R_Pane", "Pane", "Glass_R", Vector3.zero),
        ("SmallTable", "SmallTable", "Body", null, Vector3.zero),
        ("RecordPlayer", "RecordPlayer", "Body", null, Vector3.zero),
        ("RecordPlayer", "Lid", "Lid", null, new Vector3(0f, 0.088f, -0.175f)),
        ("RecordPlayer", "Record", "Record", null, new Vector3(-0.045f, 0.104f, 0f)),
        ("RecordPlayer", "Tonearm", "Tonearm", null, new Vector3(0.135f, 0.105f, -0.105f)),
        ("TV", "TV", "Body", null, Vector3.zero),
        ("TV", "BackCover", "BackCover", null, new Vector3(0f, 0.285f, -0.201f)),
        ("WallRug", "WallRug", "Body", null, Vector3.zero),
        ("WallRug", "Corner", "Corner", null, new Vector3(-0.825f, -0.525f, 0f)),
        ("CeilingLamp", "CeilingLamp", "Body", null, Vector3.zero),
        ("CeilingLamp", "Shade", "Shade", null, Vector3.zero),
        ("CeilingLamp", "Bulb", "Bulb", null, Vector3.zero),
        ("Stove", "Stove", "Body", null, Vector3.zero),
        ("Stove", "OvenDoor", "OvenDoor", null, new Vector3(0f, 0.10f, 0.29f)),
        ("Fridge", "Fridge", "Body", null, Vector3.zero),
        ("Fridge", "Fridge_Door", "Door", null, new Vector3(0.30f, 0f, 0.33f)),
        ("KitchenTable", "KitchenTable", "Body", null, Vector3.zero),
        ("Stool", "Stool", "Body", null, Vector3.zero),
        ("KitchenCabinet", "KitchenCabinet", "Body", null, Vector3.zero),
        ("KitchenCabinet", "KitchenCabinet_Door_L", "Door_L", null, new Vector3(0.4f, 0f, 0.14f)),
        ("KitchenCabinet", "KitchenCabinet_Door_R", "Door_R", null, new Vector3(-0.4f, 0f, 0.14f)),
        ("SinkCabinet", "SinkCabinet", "Body", null, Vector3.zero),
        ("SinkCabinet", "Sink", "Sink", null, Vector3.zero),
        ("SinkCabinet", "SinkCabinet_Door_L", "Door_L", null, new Vector3(0.4f, 0f, 0.28f)),
        ("SinkCabinet", "SinkCabinet_Door_R", "Door_R", null, new Vector3(-0.4f, 0f, 0.28f)),
        ("Breadbox", "Breadbox", "Body", null, Vector3.zero),
        ("Breadbox", "Breadbox_Lid", "Lid", null, new Vector3(0f, 0.2f, -0.125f)),
        ("CoatRack", "CoatRack", "Body", null, Vector3.zero),
        ("ShoeShelf", "ShoeShelf", "Body", null, Vector3.zero),
        ("HallMirror", "HallMirror", "Body", null, Vector3.zero),
        ("HallMirror", "HallMirror_Glass", "Glass", null, new Vector3(0f, 0f, 0.014f)),
        ("PhoneTable", "PhoneTable", "Body", null, Vector3.zero),
        ("FrontDoor", "FrontDoor", "Body", null, Vector3.zero),
        ("FrontDoor", "Handle", "Handle", null, new Vector3(-0.33f, 0.98f, 0.056f)),
        ("ElectricMeter", "ElectricMeter", "Body", null, Vector3.zero),
        ("Bathtub", "Bathtub", "Body", null, Vector3.zero),
        ("Bathtub", "Bathtub_Basin", "Basin", null, Vector3.zero),
        ("Sink", "BathSink", "Body", null, Vector3.zero),
        ("Toilet", "Toilet", "Body", null, Vector3.zero),
        ("Toilet", "TankLid", "TankLid", null, new Vector3(0f, 2.04f, -0.23f)),
        ("MirrorCabinet", "MirrorCabinet", "Body", null, Vector3.zero),
        ("MirrorCabinet", "MirrorCabinet_Door", "Door", null, new Vector3(0.25f, 0f, 0.075f)),
        ("MirrorCabinet", "MirrorCabinet_Glass", "Mirror", "Door", Vector3.zero),
    };

    [MenuItem("Tools/FullHouse/Build Apartment")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        // One model and one texture atlas per part of the flat; mesh names are unique across them.
        var models = new[] { "ApartmentRoom", "ApartmentKitchen", "ApartmentHallBath" };
        var meshes = new Dictionary<string, Mesh>(); var atlasOf = new Dictionary<string, string>();
        foreach (var model in models)
            foreach (var m in AssetDatabase.LoadAllAssetsAtPath(ModelFolder + model + ".fbx").OfType<Mesh>()) { meshes[m.name] = m; atlasOf[m.name] = model; }
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("ApartmentRoom_BaseColor") == null)
        {
            Debug.LogError("Apartment: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Apartment")) AssetDatabase.CreateFolder("Assets/" + f, "Apartment");

        var atlas = new Dictionary<string, Material>();
        foreach (var model in models)
        {
            var m = Mat("M_" + model, shader);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", Tex(model + "_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex(model + "_MetallicSmoothness"));
            m.SetFloat("_Smoothness", 1f);
            m.SetTexture("_BumpMap", Tex(model + "_Normal"));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
            atlas[model] = m;
        }
        var glass = Glass(Mat("M_ApartmentGlass", shader), new Color(0.85f, 0.9f, 0.88f, 0.18f));
        // Silk shade glows warm when the lamp is on; the bulb is bright. Dim or switch them through _EmissionColor.
        var shade = Glow(Mat("M_ApartmentLampShade", shader), new Color(0.85f, 0.55f, 0.22f), new Color(0.55f, 0.32f, 0.10f));
        shade.SetFloat("_Cull", (float)CullMode.Off);
        shade.doubleSidedGI = true;
        var bulb = Glow(Mat("M_ApartmentBulb", shader), new Color(1f, 0.92f, 0.75f), new Color(1f, 0.85f, 0.6f) * 3f);
        var mirror = Mat("M_ApartmentMirror", shader);                             // silvered glass: shows whatever reflection probe the room has
        mirror.SetColor("_BaseColor", new Color(0.85f, 0.87f, 0.87f)); mirror.SetFloat("_Metallic", 1f); mirror.SetFloat("_Smoothness", 0.96f);
        foreach (var m in new[] { glass, shade, bulb, mirror }) EditorUtility.SetDirty(m);

        foreach (var prop in Parts.Select(p => p.prop).Distinct())
        {
            var root = new GameObject(prop);
            var made = new Dictionary<string, Transform>();
            foreach (var p in Parts.Where(p => p.prop == prop))
            {
                var parent = p.parent == null ? root.transform : made[p.parent];
                var go = new GameObject(p.name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = p.parent == null ? p.pos : p.pos - Vector3.zero;
                go.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh];
                go.AddComponent<MeshRenderer>().sharedMaterial = p.mesh.EndsWith("_Pane") ? glass : p.mesh == "Shade" ? shade : p.mesh == "Bulb" ? bulb : p.mesh.EndsWith("Mirror_Glass") || p.mesh == "MirrorCabinet_Glass" ? mirror : atlas[atlasOf[p.mesh]];
                made[p.name] = go.transform;
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + prop + ".prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Apartment: built prefabs in " + PrefabFolder);
    }

    static Material Mat(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        return m;
    }

    static Material Glow(Material m, Color color, Color emission)
    {
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0.3f);
        m.SetColor("_EmissionColor", emission);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }

    // Same transparent setup as the bar glasses (premultiplied, keeps the highlights).
    static Material Glass(Material m, Color color)
    {
        m.SetColor("_BaseColor", color);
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
