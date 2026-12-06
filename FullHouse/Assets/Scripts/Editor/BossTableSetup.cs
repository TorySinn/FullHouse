using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the boss's side table set (#53). Applied only on first import.
public sealed class BossTableImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != BossTableSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(BossTableSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the materials and the prefabs: Tools → FullHouse → Build Boss Table. See docs/BossTable.md.
public static class BossTableSetup
{
    public const string ModelPath = "Assets/Models/BossTable/BossTable.fbx";
    public const string TextureFolder = "Assets/Textures/BossTable/";
    public const string MaterialFolder = "Assets/Materials/BossTable/";
    public const string PrefabFolder = "Assets/Prefabs/BossTable/";
    public const float Top = 0.60f;

    [MenuItem("Tools/FullHouse/Build Boss Table")]
    public static void Build()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (lit == null || meshes.Count == 0 || Tex("BossTable_BaseColor") == null) { Debug.LogError("Boss Table: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/BossTable")) AssetDatabase.CreateFolder("Assets/" + f, "BossTable");

        var wood = Mat("M_BossTable", lit, m =>
        {
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("BossTable_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex("BossTable_MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap", Tex("BossTable_Normal")); m.EnableKeyword("_NORMALMAP");
        });
        var glass = Mat("M_BossTableGlass", lit, m =>
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetColor("_BaseColor", new Color(.82f, .88f, .9f, .14f)); m.SetFloat("_Smoothness", .96f); m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        });
        var ember = Mat("M_CigarEmber", lit, m =>
        {
            m.SetColor("_BaseColor", new Color(.35f, .08f, .02f)); m.SetFloat("_Smoothness", .2f);
            m.SetColor("_EmissionColor", new Color(1f, .35f, .08f) * 3f); m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });

        GameObject Part(string mesh, string name, Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }

        // --- the cigar on its own, for the boss's hand (CigarGrip): pivot at the grip, lit end along +Z ---
        GameObject Cigar(Transform parent)
        {
            var c = Part("Cigar", "Cigar", parent, Vector3.zero, wood);
            Part("Ember", "Ember", c.transform, new Vector3(0f, 0f, .0995f), ember);
            return c;
        }
        var lone = new GameObject("Cigar_Root"); var cig = Cigar(lone.transform); cig.transform.SetParent(null); Object.DestroyImmediate(lone);
        PrefabUtility.SaveAsPrefabAsset(cig, PrefabFolder + "Cigar.prefab"); Object.DestroyImmediate(cig);

        // --- the full set ---
        var root = new GameObject("BossTable");
        var table = Part("SideTable", "SideTable", root.transform, Vector3.zero, wood);
        table.AddComponent<CapsuleCollider>().center = new Vector3(0f, .3f, 0f);
        var cap = table.GetComponent<CapsuleCollider>(); cap.radius = .25f; cap.height = .6f;
        Part(null, "TraySpot", table.transform, new Vector3(-.12f, Top, 0f), null);
        var gun = Part(null, "GunSpot", table.transform, new Vector3(-.18f, Top + .019f, .04f), null);
        gun.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);                 // a Revolver child with zero position/rotation lies on its side, barrel along +Z

        var dec = Part("Decanter", "Decanter", root.transform, new Vector3(.10f, Top, -.12f), glass);
        Part("Decanter_Whisky", "Whisky", dec.transform, Vector3.zero, wood);
        Part("Stopper", "Stopper", dec.transform, new Vector3(0f, .209f, 0f), glass);
        var tumbler = Part("WhiskyGlass", "WhiskyGlass", root.transform, new Vector3(.17f, Top, .04f), glass);
        Part("WhiskyGlass_Whisky", "Whisky", tumbler.transform, Vector3.zero, wood);
        Part("WhiskyGlass_Ice", "Ice", tumbler.transform, Vector3.zero, glass);
        var tray = Part("Ashtray", "Ashtray", root.transform, new Vector3(.07f, Top, .15f), glass);
        Part("Ashtray_Ash", "Ash", tray.transform, Vector3.zero, wood);

        // The cigar rests in the ashtray notch that points away from the glass.
        var rim = meshes["Ashtray"].vertices.Where(v => v.y > .019f && v.y < .026f && new Vector2(v.x, v.z).magnitude > .05f).ToArray();
        var away = new Vector3(-.5f, 0f, .87f);
        var notch = rim.Select(v => new Vector3(v.x, 0f, v.z).normalized).OrderByDescending(d => Vector3.Dot(d, away)).FirstOrDefault();
        if (notch == Vector3.zero) notch = away.normalized;
        var resting = Cigar(tray.transform);
        resting.transform.localPosition = notch * .05f + new Vector3(0f, .029f, 0f);
        resting.transform.localRotation = Quaternion.LookRotation(notch, Vector3.up);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "BossTable.prefab");
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Boss Table: built " + PrefabFolder + "BossTable.prefab and Cigar.prefab, notch " + notch.ToString("F2"));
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
