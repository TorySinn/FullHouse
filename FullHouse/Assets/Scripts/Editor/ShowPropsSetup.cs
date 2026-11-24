using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the show props (#26): radio «Удача» and the security camera. Applied only on first import.
public sealed class ShowPropsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(ShowPropsSetup.ModelFolder) || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ShowPropsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = assetPath.Contains("SecurityCamera") ? 512 : 1024;
        texture.anisoLevel = 4;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the materials and both prefabs: Tools → FullHouse → Build Show Props.
public static class ShowPropsSetup
{
    public const string ModelFolder = "Assets/Models/ShowProps/";
    public const string TextureFolder = "Assets/Textures/ShowProps/";
    public const string MaterialFolder = "Assets/Materials/ShowProps/";
    public const string PrefabFolder = "Assets/Prefabs/ShowProps/";

    // Radio parts, in radio space (origin = centre of the bottom, front along +Z).
    public static readonly Vector3 DialCenter = new Vector3(-0.105f, 0.155f, 0.09f);
    static readonly Vector3 KnobL = new Vector3(-0.155f, 0.045f, 0.09f), KnobR = new Vector3(-0.055f, 0.045f, 0.09f), Lamp = new Vector3(-0.105f, 0.268f, 0.09f);
    // Camera: root = where the bracket meets the ceiling; Head turns around the joint.
    public static readonly Vector3 Joint = new Vector3(0f, -0.07f, 0f);
    static readonly Vector3 LensPos = new Vector3(0f, -0.103f, 0.149f), LedPos = new Vector3(0.029f, -0.086f, 0.1355f);

    [MenuItem("Tools/FullHouse/Build Show Props")]
    public static void Build()
    {
        var radioMeshes = Meshes("Radio.fbx"); var camMeshes = Meshes("SecurityCamera.fbx");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (radioMeshes.Count == 0 || camMeshes.Count == 0 || shader == null || Tex("Radio_BaseColor") == null || Tex("SecurityCamera_BaseColor") == null || Tex("Radio_Dial") == null)
        {
            Debug.LogError("Show Props: models, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/ShowProps")) AssetDatabase.CreateFolder("Assets/" + f, "ShowProps");

        var radio = Atlas(Mat("M_Radio", shader), Tex("Radio_BaseColor"), Tex("Radio_MetallicSmoothness"), Tex("Radio_Normal"));
        var dial = Mat("M_Radio_Dial", shader);                                   // backlit scale: warm glow through the paper
        dial.SetTexture("_BaseMap", Tex("Radio_Dial")); dial.SetColor("_BaseColor", Color.white); dial.SetFloat("_Smoothness", 0.55f);
        Glow(dial, new Color(0.55f, 0.40f, 0.22f)); dial.SetTexture("_EmissionMap", Tex("Radio_Dial"));
        // Lamps are nearly off but not black (Unity would strip the emission variant); blink them through _EmissionColor.
        var onAir = Glow(Solid(Mat("M_Radio_OnAir", shader), new Color(0.75f, 0.12f, 0.05f), 0.85f), new Color(0.05f, 0.006f, 0.002f));
        var cam = Atlas(Mat("M_SecurityCamera", shader), Tex("SecurityCamera_BaseColor"), Tex("SecurityCamera_MetallicSmoothness"), Tex("SecurityCamera_Normal"));
        var lens = Solid(Mat("M_SecurityCamera_Lens", shader), new Color(0.012f, 0.014f, 0.022f), 0.95f); lens.SetFloat("_Metallic", 0.3f);
        var led = Glow(Solid(Mat("M_SecurityCamera_Led", shader), new Color(0.8f, 0.05f, 0.04f), 0.8f), new Color(0.06f, 0.003f, 0.002f));
        foreach (var m in new[] { radio, dial, onAir, cam, lens, led }) EditorUtility.SetDirty(m);

        var r = new GameObject("Radio");
        Add("Body", r.transform, radioMeshes["Radio"], radio, Vector3.zero);
        Add("Dial", r.transform, radioMeshes["Dial"], dial, DialCenter + new Vector3(0, 0, 0.0012f));
        Add("Needle", r.transform, radioMeshes["Needle"], radio, DialCenter);
        Add("Knob_L", r.transform, radioMeshes["Knob_L"], radio, KnobL);
        Add("Knob_R", r.transform, radioMeshes["Knob_R"], radio, KnobR);
        Add("OnAirLamp", r.transform, radioMeshes["OnAirLamp"], onAir, Lamp);
        Save(r, "Radio");

        var c = new GameObject("SecurityCamera");
        Add("Mount", c.transform, camMeshes["Mount"], cam, Vector3.zero);
        var head = Add("Head", c.transform, camMeshes["Head"], cam, Joint);
        Add("Lens", head, camMeshes["Lens"], lens, LensPos - Joint);
        Add("RecLed", head, camMeshes["RecLed"], led, LedPos - Joint);
        Save(c, "SecurityCamera");
        AssetDatabase.SaveAssets();
        Debug.Log("Show Props: built Radio and SecurityCamera in " + PrefabFolder);
    }

    static System.Collections.Generic.Dictionary<string, Mesh> Meshes(string file) =>
        AssetDatabase.LoadAllAssetsAtPath(ModelFolder + file).OfType<Mesh>().ToDictionary(m => m.name);

    static Material Mat(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        return m;
    }

    static Material Atlas(Material m, Texture2D baseMap, Texture2D data, Texture2D normal)
    {
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", baseMap);
        m.SetTexture("_MetallicGlossMap", data);
        m.SetFloat("_Smoothness", 1f);
        m.SetTexture("_BumpMap", normal);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.EnableKeyword("_NORMALMAP");
        return m;
    }

    static Material Solid(Material m, Color color, float smoothness)
    {
        m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smoothness); m.SetFloat("_Metallic", 0f);
        return m;
    }

    static Material Glow(Material m, Color emission)
    {
        m.SetColor("_EmissionColor", emission);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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

    static void Save(GameObject go, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(go);
    }
}
