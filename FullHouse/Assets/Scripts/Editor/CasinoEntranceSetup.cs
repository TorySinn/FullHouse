using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the casino entrance door (#38). Applied only on first import.
public sealed class CasinoEntranceImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CasinoEntranceSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CasinoEntranceSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Casino Entrance. See docs/CasinoEntrance.md.
public static class CasinoEntranceSetup
{
    public const string ModelPath = "Assets/Models/CasinoEntrance/CasinoEntrance.fbx";
    public const string TextureFolder = "Assets/Textures/CasinoEntrance/";
    public const string MaterialFolder = "Assets/Materials/CasinoEntrance/";
    public const string PrefabPath = "Assets/Prefabs/CasinoEntrance/CasinoEntrance.prefab";

    // pos is in prefab space; children get it minus their parent's.
    static readonly (string mesh, string name, string parent, Vector3 pos, bool glass)[] Parts =
    {
        ("CasinoEntrance_Frame", "Frame", null, Vector3.zero, false),
        ("Door_L", "Door_L", null, new Vector3(-0.99f, 0f, 0f), false),
        ("Door_L_Glass", "Glass", "Door_L", new Vector3(-0.99f, 0f, 0f), true),
        ("Handle_L", "Handle_L", "Door_L", new Vector3(-0.095f, 1.45f, 0.115f), false),
        ("Door_R", "Door_R", null, new Vector3(0.99f, 0f, 0f), false),
        ("Door_R_Glass", "Glass", "Door_R", new Vector3(0.99f, 0f, 0f), true),
        ("Handle_R", "Handle_R", "Door_R", new Vector3(0.095f, 1.45f, 0.115f), false),
    };

    [MenuItem("Tools/FullHouse/Build Casino Entrance")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("CasinoEntrance_BaseColor") == null)
        {
            Debug.LogError("Casino Entrance: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/CasinoEntrance")) AssetDatabase.CreateFolder("Assets/" + f, "CasinoEntrance");

        var atlas = Mat("M_CasinoEntrance", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("CasinoEntrance_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("CasinoEntrance_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("CasinoEntrance_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var glass = Mat("M_CasinoEntranceGlass", shader);              // smoked, opaque: nothing shows behind the portholes
        glass.SetColor("_BaseColor", new Color(0.035f, 0.03f, 0.028f));
        glass.SetFloat("_Smoothness", 0.92f);
        glass.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(atlas); EditorUtility.SetDirty(glass);

        var root = new GameObject("CasinoEntrance");
        foreach (var p in Parts)
        {
            var go = new GameObject(p.name);
            var parent = p.parent == null ? root.transform : root.transform.Find(p.parent);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p.pos - (p.parent == null ? Vector3.zero : parent.localPosition);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh];
            go.AddComponent<MeshRenderer>().sharedMaterial = p.glass ? glass : atlas;
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Casino Entrance: built " + PrefabPath);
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
