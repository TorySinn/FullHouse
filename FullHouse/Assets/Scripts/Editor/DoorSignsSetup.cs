using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Import settings for the signs over the exit door (#57). Applied only on first import.
public sealed class DoorSignsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != DoorSignsSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(DoorSignsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Door Signs. See docs/DoorSigns.md.
public static class DoorSignsSetup
{
    public const string ModelPath = "Assets/Models/DoorSigns/DoorSigns.fbx";
    public const string TextureFolder = "Assets/Textures/DoorSigns/";
    public const string MaterialFolder = "Assets/Materials/DoorSigns/";
    public const string PrefabPath = "Assets/Prefabs/DoorSigns/DoorSigns.prefab";
    public const float TimerHeight = 2.75f, ExitHeight = 3.15f;      // centres above the floor; the cables are cut to reach a 3.5 m ceiling

    [MenuItem("Tools/FullHouse/Build Door Signs")]
    public static void Build()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (lit == null || meshes.Count == 0 || Tex("DoorSigns_BaseColor") == null) { Debug.LogError("Door Signs: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/DoorSigns")) AssetDatabase.CreateFolder("Assets/" + f, "DoorSigns");

        var body = Mat("M_DoorSigns", lit, m =>
        {
            m.SetColor("_BaseColor", Color.white); m.SetTexture("_BaseMap", Tex("DoorSigns_BaseColor"));
            m.SetTexture("_MetallicGlossMap", Tex("DoorSigns_MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetTexture("_BumpMap", Tex("DoorSigns_Normal")); m.EnableKeyword("_NORMALMAP");
        });
        var glass = Mat("M_DoorSignsDisplay", lit, m =>
        {
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetColor("_BaseColor", new Color(.03f, .035f, .04f, .5f)); m.SetFloat("_Smoothness", .9f);    // dark smoked glass
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
        });

        var root = new GameObject("DoorSigns");
        GameObject Part(string mesh, string name, Transform parent, Vector3 pos, Material mat)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }
        var timer = Part("AirTimer", "AirTimer", root.transform, new Vector3(0f, TimerHeight, 0f), body);
        Part("AirTimer_Display", "Display", timer.transform, Vector3.zero, glass);
        Part(null, "Digits", timer.transform, new Vector3(0f, 0f, .133f), null);         // behind the dark glass: bright digits show through it
        var exit = Part("ExitSign", "ExitSign", root.transform, new Vector3(0f, ExitHeight, 0f), body);
        Part(null, "Letters", exit.transform, new Vector3(0f, 0f, .12f), null);          // the plane of the tube holders' tips
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Door Signs: built " + PrefabPath);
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
