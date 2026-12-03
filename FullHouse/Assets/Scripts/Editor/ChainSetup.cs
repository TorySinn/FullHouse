using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the prison chain (#34). Applied only on first import.
public sealed class ChainImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ChainSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ChainSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 1024;
        texture.anisoLevel = 4;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the material and prefabs: Tools → FullHouse → Build Chain. See docs/Chain.md.
public static class ChainSetup
{
    public const string ModelPath = "Assets/Models/Chain/Chain.fbx";
    public const string TextureFolder = "Assets/Textures/Chain/";
    public const string MaterialPath = "Assets/Materials/Chain/M_Chain.mat";
    public const string PrefabFolder = "Assets/Prefabs/Chain/";

    public const float LinkPitch = 0.074f;                                  // centre-to-centre distance of two hooked links
    public static readonly Vector3 RingPivot = new Vector3(0f, 0.067f, 0f);  // top of the floor staple
    public const float CuffMid = 0.03f;                                     // the shackle's root is the centre of the bracelet, half way up
    public static readonly Vector3 CuffHinge = new Vector3(0.0615f, 0f, 0f);

    [MenuItem("Tools/FullHouse/Build Chain")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Chain_" + n + ".png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || Tex("BaseColor") == null || shader == null)
        {
            Debug.LogError("Chain: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Chain")) AssetDatabase.CreateFolder("Assets/" + f, "Chain");

        var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, MaterialPath); }
        m.shader = shader;
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", Tex("BaseColor"));
        m.SetTexture("_MetallicGlossMap", Tex("MetallicSmoothness"));
        m.SetFloat("_Smoothness", 1f);
        m.SetTexture("_BumpMap", Tex("Normal"));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);

        Save(Root("ChainLink", meshes["ChainLink"], m, Vector3.zero));
        var anchor = Root("FloorAnchor", meshes["FloorAnchor"], m, Vector3.zero);
        Add("Ring", anchor.transform, meshes["Ring"], m, RingPivot);
        Save(anchor);
        var cuff = new GameObject("Shackle");
        Add("Body", cuff.transform, meshes["Shackle"], m, new Vector3(0f, -CuffMid, 0f));
        Add("Half", cuff.transform, meshes["Shackle_Half"], m, CuffHinge);
        Save(cuff);
        var padlock = Root("Padlock", meshes["Padlock"], m, Vector3.zero);
        Add("Bar", padlock.transform, meshes["Padlock_Bar"], m, new Vector3(-0.022f, 0.055f, 0f));
        Save(padlock);
        AssetDatabase.SaveAssets();
        Debug.Log("Chain: built prefabs in " + PrefabFolder);
    }

    static GameObject Root(string name, Mesh mesh, Material m, Vector3 pos)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static Transform Add(string name, Transform parent, Mesh mesh, Material m, Vector3 pos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go.transform;
    }

    static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab");
        Object.DestroyImmediate(go);
    }
}
