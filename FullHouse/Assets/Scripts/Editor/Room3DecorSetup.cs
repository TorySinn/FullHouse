using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the room 3 decor (#29). Applied only on first import.
public sealed class Room3DecorImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Room3DecorSetup.ModelFolder) || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(Room3DecorSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and prefabs: Tools → FullHouse → Build Room 3 Decor.
// Every prefab: pivot = centre of the bottom, front along +Z; the board's pivot is the centre of its back.
public static class Room3DecorSetup
{
    public const string ModelFolder = "Assets/Models/Room3Decor/";
    public const string TextureFolder = "Assets/Textures/Room3Decor/";
    public const string MaterialFolder = "Assets/Materials/Room3Decor/";
    public const string PrefabFolder = "Assets/Prefabs/Room3Decor/";

    // Photo_1..7 left to right as seen from the room: centre (x, y) on the board and a slight tilt (degrees around Z).
    public static readonly Vector3[] Photos =
    {
        new Vector3(1.17f, 0.010f, -2.5f), new Vector3(0.78f, -0.006f, 3.0f), new Vector3(0.39f, 0.014f, -1.5f), new Vector3(0f, -0.010f, 2.0f),
        new Vector3(-0.39f, 0.004f, -3.5f), new Vector3(-0.78f, -0.012f, 1.5f), new Vector3(-1.17f, 0.008f, -2.0f),
    };
    public const float PhotoZ = 0.0405f;   // back of a photo, on the cork
    public const float PinUp = 0.150f;     // push-pin above the photo centre

    [MenuItem("Tools/FullHouse/Build Room 3 Decor")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var stand = Meshes("ParticipantsStand"); var litter = Meshes("Room3Litter"); var furniture = Meshes("Room3Furniture"); var juke = Meshes("Jukebox");
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || stand.Count == 0 || litter.Count == 0 || furniture.Count == 0 || juke.Count == 0 || Tex("Room3_Photos") == null)
        {
            Debug.LogError("Room 3 Decor: models, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Room3Decor")) AssetDatabase.CreateFolder("Assets/" + f, "Room3Decor");

        Material Atlas(string name, string prefix)
        {
            var m = Mat(name, shader);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BaseMap", Tex(prefix + "BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex(prefix + "MetallicSmoothness"));
            m.SetFloat("_Smoothness", 1f);
            m.SetTexture("_BumpMap", Tex(prefix + "Normal"));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_NORMALMAP");
            return m;
        }
        var standMat = Atlas("M_Room3Stand", "Room3Stand_");
        var photoMat = Mat("M_Room3Photos", shader);
        photoMat.SetTexture("_BaseMap", Tex("Room3_Photos")); photoMat.SetColor("_BaseColor", Color.white); photoMat.SetFloat("_Smoothness", 0.45f);
        var litterMat = Atlas("M_Room3Litter", "Room3Litter_");
        var glass = Glass(Mat("M_Room3Glass", shader), new Color(0.80f, 0.86f, 0.84f, 0.28f));
        var bottleGlass = Glass(Mat("M_Room3BottleGlass", shader), new Color(0.12f, 0.36f, 0.16f, 0.55f));
        var furnitureMat = Atlas("M_Room3Furniture", "Room3Furniture_");
        var jukeMat = Atlas("M_Jukebox", "Jukebox_");
        // Tube light: lit by default; blink or tint through _EmissionColor.
        var lights = Mat("M_Jukebox_Lights", shader);
        lights.SetColor("_BaseColor", new Color(1f, 0.55f, 0.75f)); lights.SetFloat("_Smoothness", 0.8f);
        lights.SetColor("_EmissionColor", new Color(1f, 0.25f, 0.55f) * 2.5f); lights.EnableKeyword("_EMISSION");
        lights.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { standMat, photoMat, litterMat, glass, bottleGlass, furnitureMat, jukeMat, lights }) EditorUtility.SetDirty(m);

        var board = new GameObject("ParticipantsStand");
        Add("Board", board.transform, stand["Stand"], standMat, Vector3.zero);
        for (int i = 0; i < 7; i++)
        {
            var p = Photos[i];
            var photo = Add("Photo_" + (i + 1), board.transform, stand["Photo_" + (i + 1)], photoMat, new Vector3(p.x, p.y, PhotoZ));
            photo.localRotation = Quaternion.Euler(0f, 0f, p.z);
            Add("Pin", photo, stand["Pin_" + (i + 1)], standMat, new Vector3(0f, PinUp, 0.0015f));
        }
        Save(board);

        var ash = new GameObject("Ashtray");
        Add("Glass", ash.transform, litter["Ashtray"], glass, Vector3.zero);
        Add("Contents", ash.transform, litter["Ashtray_Contents"], litterMat, Vector3.zero);
        Save(ash);
        var bottle = new GameObject("Bottle");
        Add("Glass", bottle.transform, litter["Bottle"], bottleGlass, Vector3.zero);
        Add("Label", bottle.transform, litter["Bottle_Label"], litterMat, Vector3.zero);
        Save(bottle);
        foreach (var n in new[] { "PaperCup", "PaperCupCrushed", "PaperBall" }) Single(n, litter[n], litterMat);
        Single("Sofa", furniture["Sofa"], furnitureMat);
        Single("CoffeeTable", furniture["CoffeeTable"], furnitureMat);
        var jb = new GameObject("Jukebox");
        Add("Body", jb.transform, juke["Jukebox"], jukeMat, Vector3.zero);
        Add("Lights", jb.transform, juke["Jukebox_Lights"], lights, Vector3.zero);
        Save(jb);

        AssetDatabase.SaveAssets();
        Debug.Log("Room 3 Decor: built prefabs in " + PrefabFolder);
    }

    static Dictionary<string, Mesh> Meshes(string file) =>
        AssetDatabase.LoadAllAssetsAtPath(ModelFolder + file + ".fbx").OfType<Mesh>().ToDictionary(m => m.name);

    static Material Mat(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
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

    static Transform Add(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go.transform;
    }

    static void Single(string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        Save(go);
    }

    static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab");
        Object.DestroyImmediate(go);
    }
}
