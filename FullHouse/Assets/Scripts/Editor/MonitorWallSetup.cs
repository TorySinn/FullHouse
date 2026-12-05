using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the studio monitor wall (#46). Applied only on first import.
public sealed class MonitorWallImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != MonitorWallSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(MonitorWallSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Monitor Wall. See docs/MonitorWall.md.
public static class MonitorWallSetup
{
    public const string ModelPath = "Assets/Models/MonitorWall/MonitorWall.fbx";
    public const string TextureFolder = "Assets/Textures/MonitorWall/";
    public const string MaterialFolder = "Assets/Materials/MonitorWall/";
    public const string PrefabPath = "Assets/Prefabs/MonitorWall/MonitorWall.prefab";

    [MenuItem("Tools/FullHouse/Build Monitor Wall")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var assets = AssetDatabase.LoadAllAssetsAtPath(ModelPath);
        var meshes = assets.OfType<Mesh>().ToDictionary(m => m.name);
        var nodes = assets.OfType<Transform>().ToDictionary(t => t.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("MonitorWall_BaseColor") == null)
        {
            Debug.LogError("Monitor Wall: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/MonitorWall")) AssetDatabase.CreateFolder("Assets/" + f, "MonitorWall");

        var atlas = Mat("M_MonitorWall", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("MonitorWall_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("MonitorWall_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("MonitorWall_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(atlas);

        var root = new GameObject("MonitorWall");
        GameObject Part(string mesh, string name, Transform parent, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.position = nodes[mesh].localPosition;                    // FBX nodes sit at their pivots, in prefab space
            go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
        Part("MonitorWall_Rack", "Rack", root.transform, atlas);
        Part("MonitorWall_Cables", "Cables", root.transform, atlas);
        for (int i = 1; i <= 12; i++)
        {
            var tv = Part("TV_" + i, "TV_" + i, root.transform, atlas);
            var screen = Mat("M_MonitorScreen_" + i.ToString("00"), shader);     // its own material: a RenderTexture per screen, no code needed
            screen.SetColor("_BaseColor", new Color(0.035f, 0.045f, 0.05f));
            screen.SetFloat("_Smoothness", 0.95f);
            screen.SetColor("_EmissionColor", Color.black);
            screen.EnableKeyword("_EMISSION");
            screen.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(screen);
            Part("TV_" + i + "_Screen", "Screen", tv.transform, screen);
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Monitor Wall: built " + PrefabPath);
    }

    // Put a picture (a RenderTexture or a still) on a screen and make it glow.
    public static void ShowOn(Material screen, Texture picture, float brightness = 1.2f)
    {
        screen.SetTexture("_BaseMap", picture); screen.SetColor("_BaseColor", Color.black);
        screen.SetTexture("_EmissionMap", picture); screen.SetColor("_EmissionColor", Color.white * brightness);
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
