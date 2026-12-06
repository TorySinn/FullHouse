using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the stage curtain (#51). Applied only on first import.
public sealed class StageCurtainImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != StageCurtainSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(StageCurtainSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the material and the prefab: Tools → FullHouse → Build Stage Curtain. See docs/StageCurtain.md.
public static class StageCurtainSetup
{
    public const string ModelPath = "Assets/Models/StageCurtain/StageCurtain.fbx";
    public const string TextureFolder = "Assets/Textures/StageCurtain/";
    public const string MaterialFolder = "Assets/Materials/StageCurtain/";
    public const string PrefabPath = "Assets/Prefabs/StageCurtain/StageCurtain.prefab";
    public const float Top = 6.6f, Edge = 6f;          // from the stage floor (y 0.4) to the ceiling (7); halves hang at x ±6

    [MenuItem("Tools/FullHouse/Build Stage Curtain")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("StageCurtain_BaseColor") == null) { Debug.LogError("Stage Curtain: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/StageCurtain")) AssetDatabase.CreateFolder("Assets/" + f, "StageCurtain");
        var path = MaterialFolder + "M_StageCurtain.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white); mat.SetTexture("_BaseMap", Tex("StageCurtain_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("StageCurtain_MetallicSmoothness")); mat.SetFloat("_Smoothness", 1f); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_BumpMap", Tex("StageCurtain_Normal")); mat.EnableKeyword("_NORMALMAP");
        mat.SetFloat("_Cull", 0f);                                                       // cloth: seen from the stage and from backstage
        EditorUtility.SetDirty(mat);

        GameObject Part(string mesh, string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            if (mesh != null) { go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat; }
            return go;
        }
        var root = new GameObject("StageCurtain");
        foreach (var (side, x) in new[] { ("L", -Edge), ("R", Edge) })
        {
            var half = Part(null, "Curtain_" + side, root.transform, new Vector3(x, Top, 0f));
            foreach (var state in new[] { "Closed", "Open" })
            {
                var v = Part("Curtain_" + side + "_" + state, state, half.transform, Vector3.zero);
                Part("Fringe_" + side + "_" + state, "Fringe", v.transform, Vector3.zero);
                v.SetActive(state == "Closed");                                         // closed until the hero walks in
            }
        }
        var valance = Part("Valance", "Valance", root.transform, new Vector3(0f, Top, 0f));
        Part("Fringe_Valance", "Fringe", valance.transform, Vector3.zero);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Stage Curtain: built " + PrefabPath);
    }
}
