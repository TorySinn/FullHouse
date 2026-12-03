using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the backroom iron door (#39). Applied only on first import.
public sealed class BackroomDoorImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BackroomDoorSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(BackroomDoorSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Backroom Door. See docs/BackroomDoor.md.
public static class BackroomDoorSetup
{
    public const string ModelPath = "Assets/Models/BackroomDoor/BackroomDoor.fbx";
    public const string TextureFolder = "Assets/Textures/BackroomDoor/";
    public const string MaterialFolder = "Assets/Materials/BackroomDoor/";
    public const string PrefabPath = "Assets/Prefabs/BackroomDoor/BackroomDoor.prefab";

    // pos is in prefab space; children get it minus their parent's.
    static readonly (string mesh, string name, string parent, Vector3 pos, string mat)[] Parts =
    {
        ("BackroomDoor_Frame", "Frame", null, Vector3.zero, "atlas"),
        ("Door", "Door", null, new Vector3(-0.53f, 0f, 0.04f), "atlas"),
        ("Peephole", "Peephole", "Door", new Vector3(0f, 1.6f, 0.061f), "atlas"),
        ("Handle", "Handle", "Door", new Vector3(0.4f, 1.06f, 0.12f), "atlas"),
        ("LED", "LED", null, new Vector3(0.555f, 2.253f, 0.072f), "led"),
        ("Lamp_Bulb", "LampBulb", null, new Vector3(0f, 2.58f, 0.15f), "bulb"),
    };

    [MenuItem("Tools/FullHouse/Build Backroom Door")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("BackroomDoor_BaseColor") == null)
        {
            Debug.LogError("Backroom Door: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/BackroomDoor")) AssetDatabase.CreateFolder("Assets/" + f, "BackroomDoor");

        var atlas = Mat("M_BackroomDoor", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("BackroomDoor_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("BackroomDoor_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("BackroomDoor_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var led = Emissive(Mat("M_BackroomDoorLED", shader), new Color(1f, 0.05f, 0.03f), 4f);       // blink it through _EmissionColor
        var bulb = Emissive(Mat("M_BackroomDoorBulb", shader), new Color(1f, 0.78f, 0.45f), 2f);
        foreach (var m in new[] { atlas, led, bulb }) EditorUtility.SetDirty(m);

        var root = new GameObject("BackroomDoor");
        foreach (var p in Parts)
        {
            var go = new GameObject(p.name);
            var parent = p.parent == null ? root.transform : root.transform.Find(p.parent);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p.pos - (p.parent == null ? Vector3.zero : parent.localPosition);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh];
            go.AddComponent<MeshRenderer>().sharedMaterial = p.mat == "led" ? led : p.mat == "bulb" ? bulb : atlas;
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Backroom Door: built " + PrefabPath);
    }

    static Material Emissive(Material m, Color c, float k)
    {
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.8f);
        m.SetColor("_EmissionColor", c * k);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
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
