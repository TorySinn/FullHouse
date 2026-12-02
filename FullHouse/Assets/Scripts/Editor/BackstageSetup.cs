using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the room 4 backstage set (#33). Applied only on first import.
public sealed class BackstageImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BackstageSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(BackstageSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and prefabs: Tools → FullHouse → Build Backstage. See docs/Backstage.md.
public static class BackstageSetup
{
    public const string ModelPath = "Assets/Models/Backstage/Backstage.fbx";
    public const string TextureFolder = "Assets/Textures/Backstage/";
    public const string MaterialFolder = "Assets/Materials/Backstage/";
    public const string PrefabFolder = "Assets/Prefabs/Backstage/";

    // mesh = null: an empty group. pos is in prefab space; children get it minus their parent's.
    static readonly (string prefab, string mesh, string name, string parent, Vector3 pos, string mat)[] Parts =
    {
        ("FakeWallPanel", "FakeWallPanel", "Body", null, Vector3.zero, "atlas"),
        ("FakeWallPanel_Broken", "FakeWallPanel_Broken", "Body", null, Vector3.zero, "atlas"),
        ("FakeWallPanel_Broken", null, "Splinters", null, new Vector3(0f, 0.95f, 0.019f), null),
        ("SandBag", "SandBag", "Body", null, Vector3.zero, "atlas"),
        ("FlatBrace", "FlatBrace", "Body", null, Vector3.zero, "atlas"),
        ("FlatBrace", "FlatBrace_Bags", "Bags", null, Vector3.zero, "atlas"),
        ("CableBundle", "Cable_0", "Segment0", null, Vector3.zero, "atlas"),
        ("CableBundle", "Cable_1", "Segment1", "Segment0", new Vector3(0f, 0f, 0.75f), "atlas"),
        ("CableBundle", "Cable_2", "Segment2", "Segment1", new Vector3(0f, 0f, 1.5f), "atlas"),
        ("CableBundle", "Cable_3", "Segment3", "Segment2", new Vector3(0f, 0f, 2.25f), "atlas"),
        ("StudioLight", "StudioLight", "Body", null, Vector3.zero, "atlas"),
        ("StudioLight", "StudioLight_Yoke", "Yoke", null, new Vector3(0f, 1.55f, 0f), "atlas"),
        ("StudioLight", "StudioLight_Head", "Head", "Yoke", new Vector3(0f, 1.77f, 0f), "atlas"),
        ("StudioLight", "StudioLight_Lens", "Lens", "Head", new Vector3(0f, 1.77f, 0f), "lens"),
        ("DirectorChair", "DirectorChair", "Body", null, Vector3.zero, "atlas"),
        ("DirectorChair", "DirectorChair_Back", "Back", null, new Vector3(0f, 0.79f, -0.22f), "canvas"),
        ("Script", "Script", "Body", null, Vector3.zero, "atlas"),
        ("Script", "Script_Top", "Top", null, new Vector3(0f, 0.0104f, 0f), "page"),
        ("Clapperboard", "Clapperboard", "Body", null, Vector3.zero, "atlas"),
        ("Clapperboard", "Clapperboard_Clapper", "Clapper", null, new Vector3(0.128f, 0.207f, 0f), "atlas"),
    };

    [MenuItem("Tools/FullHouse/Build Backstage")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("Backstage_BaseColor") == null)
        {
            Debug.LogError("Backstage: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Backstage")) AssetDatabase.CreateFolder("Assets/" + f, "Backstage");

        var atlas = Mat("M_Backstage", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("Backstage_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("Backstage_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("Backstage_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var canvas = Mat("M_DirectorChairCanvas", shader);
        canvas.SetTexture("_BaseMap", Tex("DirectorChair_Canvas")); canvas.SetColor("_BaseColor", Color.white); canvas.SetFloat("_Smoothness", 0.1f);
        var page = Mat("M_ScriptPage", shader);
        page.SetTexture("_BaseMap", Tex("Script_Page")); page.SetColor("_BaseColor", Color.white); page.SetFloat("_Smoothness", 0.15f);
        var lens = Mat("M_StudioLightLens", shader);                  // glowing fresnel; set _EmissionColor to black to switch it off
        lens.SetColor("_BaseColor", new Color(1f, 0.88f, 0.68f));
        lens.SetFloat("_Smoothness", 0.85f);
        lens.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.6f) * 1.2f);
        lens.EnableKeyword("_EMISSION");
        lens.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { atlas, canvas, page, lens }) EditorUtility.SetDirty(m);

        var nodes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Transform>().ToDictionary(t => t.name);

        foreach (var prefab in Parts.Select(p => p.prefab).Distinct())
        {
            var root = new GameObject(prefab);
            foreach (var p in Parts.Where(p => p.prefab == prefab)) Add(root, p.name, p.parent, p.pos, p.mesh, p.mat);
            if (prefab == "FakeWallPanel_Broken")                       // each piece is its own object: give them Rigidbodies to knock them out
                for (int i = 0; i < 12; i++)
                {
                    var name = "Splinter_" + i.ToString("00");
                    Add(root, name, "Splinters", nodes[name].localPosition, name, "atlas");
                }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + prefab + ".prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Backstage: built prefabs in " + PrefabFolder);

        void Add(GameObject root, string name, string parent, Vector3 pos, string mesh, string mat)
        {
            var go = new GameObject(name);
            var parentT = parent == null ? root.transform : root.GetComponentsInChildren<Transform>().First(t => t.name == parent);
            go.transform.SetParent(parentT, false);
            go.transform.localPosition = pos - (parentT == root.transform ? Vector3.zero : PrefabPos(root.transform, parentT));
            if (mesh == null) return;
            go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh];
            go.AddComponent<MeshRenderer>().sharedMaterial = mat == "canvas" ? canvas : mat == "page" ? page : mat == "lens" ? lens : atlas;
        }
    }

    static Vector3 PrefabPos(Transform root, Transform t)
    {
        var p = Vector3.zero;
        for (; t != root; t = t.parent) p += t.localPosition;
        return p;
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
