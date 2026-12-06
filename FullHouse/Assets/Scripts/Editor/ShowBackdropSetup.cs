using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the show backdrop (#50). Applied only on first import.
public sealed class ShowBackdropImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ShowBackdropSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(ShowBackdropSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Show Backdrop. See docs/ShowBackdrop.md.
public static class ShowBackdropSetup
{
    public const string ModelPath = "Assets/Models/ShowBackdrop/ShowBackdrop.fbx";
    public const string TextureFolder = "Assets/Textures/ShowBackdrop/";
    public const string MaterialFolder = "Assets/Materials/ShowBackdrop/";
    public const string PrefabPath = "Assets/Prefabs/ShowBackdrop/ShowBackdrop.prefab";
    public const int BulbCount = 60;
    public const float BulbX = 2.885f, BulbBottom = .115f, BulbTop = 1.485f, SocketTop = .175f, FieldFront = .08f;
    public static readonly Color BulbGlow = new Color(1f, .72f, .38f) * 2.5f;                // M_ShowBackdropBulbOn emission

    // Seen from the front: Bulb_1 is the top corner on the viewer's left (+X), then clockwise.
    public static Vector3 BulbPosition(int i)
    {
        float W = 2 * BulbX, Hh = BulbTop - BulbBottom;
        if (i < 25) return new Vector3(BulbX - W * i / 24f, BulbTop, SocketTop);
        if (i < 30) return new Vector3(-BulbX, BulbTop - Hh * (i - 24) / 6f, SocketTop);
        if (i < 55) return new Vector3(-BulbX + W * (i - 30) / 24f, BulbBottom, SocketTop);
        return new Vector3(BulbX, BulbBottom + Hh * (i - 54) / 6f, SocketTop);
    }

    [MenuItem("Tools/FullHouse/Build Show Backdrop")]
    public static void Build()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (lit == null || meshes.Count == 0 || Tex("ShowBackdrop_BaseColor") == null) { Debug.LogError("Show Backdrop: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/ShowBackdrop")) AssetDatabase.CreateFolder("Assets/" + f, "ShowBackdrop");
        var frame = Mat("M_ShowBackdrop", lit, m =>
        {
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("ShowBackdrop_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex("ShowBackdrop_MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap", Tex("ShowBackdrop_Normal")); m.EnableKeyword("_NORMALMAP");
        });
        void Bulb(Material m, Color glow)
        {
            m.SetColor("_BaseColor", new Color(1f, .93f, .8f)); m.SetFloat("_Smoothness", .85f); m.SetFloat("_Metallic", 0f);
            m.SetColor("_EmissionColor", glow); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        var off = Mat("M_ShowBackdropBulb", lit, m => Bulb(m, new Color(.07f, .045f, .02f)));          // unlit: a faint warm glass
        Mat("M_ShowBackdropBulbOn", lit, m => Bulb(m, BulbGlow));

        var root = new GameObject("ShowBackdrop");
        foreach (var n in new[] { "ShowBackdrop", "Cards" })
        {
            var go = new GameObject(n == "ShowBackdrop" ? "Frame" : n); go.transform.SetParent(root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[n]; go.AddComponent<MeshRenderer>().sharedMaterial = frame;
        }
        var bulbs = new GameObject("Bulbs"); bulbs.transform.SetParent(root.transform, false);
        for (int i = 0; i < BulbCount; i++)
        {
            var b = new GameObject("Bulb_" + (i + 1)); b.transform.SetParent(bulbs.transform, false); b.transform.localPosition = BulbPosition(i);
            b.AddComponent<MeshFilter>().sharedMesh = meshes["Bulb"]; var r = b.AddComponent<MeshRenderer>(); r.sharedMaterial = off; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var letters = new GameObject("Letters"); letters.transform.SetParent(root.transform, false); letters.transform.localPosition = new Vector3(0f, .8f, FieldFront);
        var col = root.AddComponent<BoxCollider>(); col.center = new Vector3(0f, .8f, .1f); col.size = new Vector3(6f, 1.6f, .2f);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Show Backdrop: built " + PrefabPath);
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
