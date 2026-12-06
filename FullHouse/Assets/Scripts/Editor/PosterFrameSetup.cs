using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the poster frames (#56). Applied only on first import.
public sealed class PosterFrameImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != PosterFrameSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(PosterFrameSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 4;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        bool crack = assetPath.EndsWith("_Cracked.png");
        texture.sRGBTexture = !data;
        texture.alphaSource = data || crack ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = crack;
    }
}

// Rebuilds the materials and the prefabs: Tools → FullHouse → Build Poster Frames. See docs/PosterFrame.md.
public static class PosterFrameSetup
{
    public const string ModelPath = "Assets/Models/PosterFrame/PosterFrame.fbx";
    public const string TextureFolder = "Assets/Textures/PosterFrame/";
    public const string MaterialFolder = "Assets/Materials/PosterFrame/";
    public const string PrefabFolder = "Assets/Prefabs/PosterFrame/";
    public static readonly string[] Variants = { "Brass", "BlackWood", "Gold" };

    [MenuItem("Tools/FullHouse/Build Poster Frames")]
    public static void Build()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (lit == null || meshes.Count == 0 || Tex("PosterFrame_BaseColor") == null) { Debug.LogError("Poster Frames: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/PosterFrame")) AssetDatabase.CreateFolder("Assets/" + f, "PosterFrame");

        var frame = Mat("M_PosterFrame", lit, m =>
        {
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("PosterFrame_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex("PosterFrame_MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap", Tex("PosterFrame_Normal")); m.EnableKeyword("_NORMALMAP");
        });
        var poster = Mat("M_Poster", lit, m => { m.SetColor("_BaseColor", new Color(.8f, .78f, .72f)); m.SetFloat("_Smoothness", .2f); });   // the game puts its poster in _BaseMap
        void Transparent(Material m)
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        }
        var glass = Mat("M_PosterGlass", lit, m => { Transparent(m); m.SetColor("_BaseColor", new Color(.9f, .93f, .95f, .06f)); m.SetFloat("_Smoothness", .95f); });
        var cracked = Mat("M_PosterGlassCracked", lit, m => { Transparent(m); m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("PosterGlass_Cracked")); m.SetFloat("_Smoothness", .95f); });

        GameObject Make(string variant, Material glassMat)
        {
            var root = new GameObject("PosterFrame_" + variant);
            void Part(string mesh, string name, Material mat)
            {
                var go = new GameObject(name); go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Part("Frame_" + variant, "Frame", frame); Part("Backing", "Backing", frame); Part("Poster", "Poster", poster); Part("Glass", "Glass", glassMat);
            return root;
        }
        foreach (var v in Variants)
        {
            var go = Make(v, v == "Gold" ? cracked : glass);
            PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab"); Object.DestroyImmediate(go);
        }
        // The set: three frames side by side; the wooden one hangs crooked, the gilt one has cracked glass.
        var set = new GameObject("PosterFrame");
        for (int i = 0; i < Variants.Length; i++)
        {
            var go = Make(Variants[i], Variants[i] == "Gold" ? cracked : glass); go.transform.SetParent(set.transform, false);
            go.transform.localPosition = new Vector3((i - 1) * .8f, 0f, 0f);
            if (Variants[i] == "BlackWood") go.transform.localRotation = Quaternion.Euler(0f, 0f, 3.5f);
        }
        PrefabUtility.SaveAsPrefabAsset(set, PrefabFolder + "PosterFrame.prefab"); Object.DestroyImmediate(set);
        AssetDatabase.SaveAssets();
        Debug.Log("Poster Frames: built " + PrefabFolder);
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
