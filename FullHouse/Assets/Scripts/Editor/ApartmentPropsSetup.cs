using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the fake props of room 4 (#31). Applied only on first import.
public sealed class ApartmentPropsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ApartmentPropsSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ApartmentPropsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 4;
        texture.wrapMode = TextureWrapMode.Clamp;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        bool cutout = assetPath.Contains("DoorHandle_Painted") || assetPath.EndsWith("WindowView_Real.png");
        texture.alphaSource = data || cutout ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = cutout;
    }
}

// Rebuilds the materials and prefabs: Tools → FullHouse → Build Apartment Props. See docs/ApartmentProps.md.
public static class ApartmentPropsSetup
{
    public const string ModelPath = "Assets/Models/ApartmentProps/ApartmentProps.fbx";
    public const string TextureFolder = "Assets/Textures/ApartmentProps/";
    public const string MaterialFolder = "Assets/Materials/ApartmentProps/";
    public const string PrefabFolder = "Assets/Prefabs/ApartmentProps/";

    // prefab, mesh, child name, local position (Unity axes), material: "atlas", "glass" or a picture name
    static readonly (string prefab, string mesh, string name, Vector3 pos, string mat)[] Parts = Build_Parts();

    static (string, string, string, Vector3, string)[] Build_Parts()
    {
        var list = new System.Collections.Generic.List<(string, string, string, Vector3, string)>();
        foreach (var s in new[] { "", "_Fake" })
        {
            list.Add(("FruitBowl" + s, "FruitBowl" + s + "_Bowl", "Bowl", Vector3.zero, "atlas"));
            list.Add(("FruitBowl" + s, "FruitBowl" + s + "_Apples", "Apples", Vector3.zero, "atlas"));
            list.Add(("BookRow" + s, "BookRow" + s, "Body", Vector3.zero, "atlas"));
            list.Add(("WallClock" + s, "WallClock" + s, "Body", Vector3.zero, "atlas"));
            list.Add(("WallClock" + s, "WallClock" + s + "_Dial", "Dial", Vector3.zero, s == "" ? "Clock_Dial" : "Clock_Dial_Painted"));
            list.Add(("WallClock" + s, "WallClock" + s + "_Glass", "Glass", Vector3.zero, "glass"));
            list.Add(("Phone" + s, "Phone" + s, "Body", Vector3.zero, "atlas"));
            list.Add(("Phone" + s, "Phone" + s + "_Handset", "Handset", new Vector3(0f, 0.12f, -0.015f), "atlas"));
            list.Add(("FamilyPhoto" + s, "FamilyPhoto" + s, "Body", Vector3.zero, "atlas"));
            list.Add(("FamilyPhoto" + s, "FamilyPhoto" + s + "_Picture", "Picture", Vector3.zero, "FamilyPhoto" + s));
            list.Add(("FamilyPhoto" + s, "FamilyPhoto" + s + "_Glass", "Glass", Vector3.zero, "glass"));
            list.Add(("Vase" + s, "Vase" + s, "Body", Vector3.zero, "atlas"));
            list.Add(("Vase" + s, "Vase" + s + "_Flowers", "Flowers", Vector3.zero, "atlas"));
            list.Add(("Candy" + s, "Candy" + s, "Body", Vector3.zero, "atlas"));
            list.Add(("Bread" + s, "Bread" + s, "Body", Vector3.zero, "atlas"));
        }
        list.Add(("WallClock", "WallClock_Hour", "Hour", new Vector3(0f, 0.15f, 0.015f), "atlas"));
        list.Add(("WallClock", "WallClock_Minute", "Minute", new Vector3(0f, 0.15f, 0.015f), "atlas"));
        list.Add(("Candy", "Candy_Lid", "Lid", new Vector3(0f, 0.02f, 0f), "atlas"));
        list.Add(("WindowView", "WindowView", "Picture", Vector3.zero, "WindowView_Painted"));
        list.Add(("BalconyBackdrop", "BalconyBackdrop", "Canvas", Vector3.zero, "BalconyBackdrop"));
        list.Add(("BalconyBackdrop", "BalconyBackdrop_Frame", "Frame", Vector3.zero, "atlas"));
        list.Add(("BalconyBackdrop", "BalconyBackdrop_Back", "Back", Vector3.zero, "atlas"));
        list.Add(("DoorHandle_Painted", "DoorHandle_Painted", "Decal", Vector3.zero, "DoorHandle_Painted"));
        return list.ToArray();
    }

    [MenuItem("Tools/FullHouse/Build Apartment Props")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("ApartmentProps_BaseColor") == null)
        {
            Debug.LogError("Apartment Props: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/ApartmentProps")) AssetDatabase.CreateFolder("Assets/" + f, "ApartmentProps");

        var atlas = Mat("M_ApartmentProps", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("ApartmentProps_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("ApartmentProps_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("ApartmentProps_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        atlas.SetFloat("_Cull", (float)CullMode.Off);                   // thin petals, leaves and the open book-row backs are single faces
        atlas.doubleSidedGI = true;
        var glass = Glass(Mat("M_ApartmentPropsGlass", shader));
        var pictures = new System.Collections.Generic.Dictionary<string, Material>();
        foreach (var pic in new[] { "Clock_Dial", "Clock_Dial_Painted", "FamilyPhoto", "FamilyPhoto_Fake", "WindowView_Painted", "WindowView_Real", "WindowView_Real_Far", "BalconyBackdrop", "DoorHandle_Painted" })
        {
            var m = Mat("M_" + pic, shader);
            m.SetTexture("_BaseMap", Tex(pic)); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", pic.StartsWith("FamilyPhoto") ? 0.5f : 0.15f);
            if (pic == "DoorHandle_Painted" || pic == "WindowView_Real")            // cut out around the drawing
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest; m.SetOverrideTag("RenderType", "TransparentCutout");
            }
            EditorUtility.SetDirty(m); pictures[pic] = m;
        }
        foreach (var m in new[] { atlas, glass }) EditorUtility.SetDirty(m);

        foreach (var prefab in Parts.Select(p => p.prefab).Distinct())
        {
            var root = new GameObject(prefab);
            foreach (var p in Parts.Where(p => p.prefab == prefab))
            {
                var go = new GameObject(p.name);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = p.pos;
                go.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh];
                go.AddComponent<MeshRenderer>().sharedMaterial = p.mat == "atlas" ? atlas : p.mat == "glass" ? glass : pictures[p.mat];
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + prefab + ".prefab");
            Object.DestroyImmediate(root);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Apartment Props: built prefabs in " + PrefabFolder);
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
        m.SetColor("_BaseColor", new Color(0.9f, 0.92f, 0.92f, 0.12f));
        m.SetFloat("_Smoothness", 0.95f);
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
