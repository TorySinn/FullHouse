using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the room 5 lottery drum (#44). Applied only on first import.
public sealed class LotteryDrumImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != LotteryDrumSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(LotteryDrumSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Rebuilds the materials and prefabs: Tools → FullHouse → Build Lottery Drum. See docs/LotteryDrum.md.
public static class LotteryDrumSetup
{
    public const string ModelPath = "Assets/Models/LotteryDrum/LotteryDrum.fbx";
    public const string TextureFolder = "Assets/Textures/LotteryDrum/";
    public const string MaterialFolder = "Assets/Materials/LotteryDrum/";
    public const string PrefabFolder = "Assets/Prefabs/LotteryDrum/";
    public const float BallRadius = 0.03f;

    [MenuItem("Tools/FullHouse/Build Lottery Drum")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("LotteryDrum_BaseColor") == null)
        {
            Debug.LogError("Lottery Drum: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/LotteryDrum")) AssetDatabase.CreateFolder("Assets/" + f, "LotteryDrum");

        var atlas = Mat("M_LotteryDrum", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("LotteryDrum_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("LotteryDrum_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("LotteryDrum_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var ball = Mat("M_LottoBall", shader);                            // the ball's colour: tint per ball with a MaterialPropertyBlock (_BaseColor)
        ball.SetColor("_BaseColor", new Color(0.72f, 0.05f, 0.05f)); ball.SetFloat("_Smoothness", 0.9f);
        var spot = Mat("M_LottoBallSpot", shader);                        // the light spot for the number: put the number texture in _BaseMap
        spot.SetColor("_BaseColor", new Color(0.93f, 0.91f, 0.86f)); spot.SetFloat("_Smoothness", 0.9f);
        foreach (var m in new[] { atlas, ball, spot }) EditorUtility.SetDirty(m);

        var root = new GameObject("LotteryDrum");
        GameObject Part(string mesh, string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = atlas; }
            return go;
        }
        Part("LotteryDrum_Stand", "Stand", root.transform, Vector3.zero);
        var drum = Part("Drum", "Drum", root.transform, new Vector3(0f, 1f, 0f));
        Part(null, "BallsInside", drum.transform, new Vector3(0f, 1f, 0f));
        Part("Crank", "Crank", root.transform, new Vector3(-0.36f, 1f, 0f));
        Part("Gate", "Gate", root.transform, new Vector3(0f, 0.915f, 0.32f));
        Part(null, "Tray", root.transform, new Vector3(0f, 0.822f + BallRadius, 0.44f));
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "LotteryDrum.prefab");
        Object.DestroyImmediate(root);

        var b = new GameObject("LottoBall");
        b.AddComponent<MeshFilter>().sharedMesh = meshes["LottoBall"];
        int si = SpotSubmesh(meshes["LottoBall"]);                                // the spot faces +Z: find it, the FBX submesh order is not fixed
        b.AddComponent<MeshRenderer>().sharedMaterials = si == 0 ? new[] { spot, ball } : new[] { ball, spot };
        PrefabUtility.SaveAsPrefabAsset(b, PrefabFolder + "LottoBall.prefab");
        Object.DestroyImmediate(b);
        AssetDatabase.SaveAssets();
        Debug.Log("Lottery Drum: built prefabs in " + PrefabFolder);
    }

    // Index of the ball's light spot: the submesh whose vertices lie furthest along +Z.
    public static int SpotSubmesh(Mesh m)
    {
        var v = m.vertices; int best = 0; float bz = float.MinValue;
        for (int i = 0; i < m.subMeshCount; i++)
        {
            var idx = m.GetIndices(i); float z = idx.Average(k => v[k].z);
            if (z > bz) { bz = z; best = i; }
        }
        return best;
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
