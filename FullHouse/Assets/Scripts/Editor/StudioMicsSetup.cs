using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the studio microphones and cue cards (#49). Applied only on first import.
public sealed class StudioMicsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != StudioMicsSetup.ModelPath || !assetImporter.importSettingsMissing) return;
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
        if (!assetPath.StartsWith(StudioMicsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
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

// Rebuilds the material and the prefab: Tools → FullHouse → Build Studio Mics. See docs/StudioMics.md.
public static class StudioMicsSetup
{
    public const string ModelPath = "Assets/Models/StudioMics/StudioMics.fbx";
    public const string TextureFolder = "Assets/Textures/StudioMics/";
    public const string MaterialFolder = "Assets/Materials/StudioMics/";
    public const string PrefabPath = "Assets/Prefabs/StudioMics/StudioMics.prefab";
    public const float MicHeight = 1.25f, BoomHeight = 1.8f, DeskHeight = .99f, DeskTilt = 30f;
    public static readonly Quaternion BoomDefault = Quaternion.Euler(-8f, 0f, 0f);       // pole tip a little up, toward +Z

    [MenuItem("Tools/FullHouse/Build Studio Mics")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("StudioMics_BaseColor") == null) { Debug.LogError("Studio Mics: model, textures or URP/Lit not found."); return; }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/StudioMics")) AssetDatabase.CreateFolder("Assets/" + f, "StudioMics");
        var path = MaterialFolder + "M_StudioMics.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
        mat.shader = shader;
        mat.SetColor("_BaseColor", Color.white); mat.SetTexture("_BaseMap", Tex("StudioMics_BaseColor"));
        mat.SetTexture("_MetallicGlossMap", Tex("StudioMics_MetallicSmoothness")); mat.SetFloat("_Smoothness", 1f); mat.EnableKeyword("_METALLICSPECGLOSSMAP");
        mat.SetTexture("_BumpMap", Tex("StudioMics_Normal")); mat.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(mat);

        GameObject Part(string mesh, string name, Transform parent, Vector3 pos)
        {
            var go = new GameObject(name); if (parent != null) go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.AddComponent<MeshFilter>().sharedMesh = meshes[mesh]; go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
        var root = new GameObject("StudioMics");
        var host = Part("HostMic", "HostMic", root.transform, new Vector3(-1f, 0f, 0f));
        Part("HostMic_Mic", "Mic", host.transform, new Vector3(0f, MicHeight, 0f));
        var boom = Part("BoomMic", "BoomMic", root.transform, new Vector3(.5f, 0f, 0f));
        Part("BoomMic_Pole", "Pole", boom.transform, new Vector3(0f, BoomHeight, 0f)).transform.localRotation = BoomDefault;
        var cue = Part("CueCards", "CueCards", root.transform, new Vector3(2.5f, 0f, 0f));
        var tilt = Quaternion.Euler(-DeskTilt, 0f, 0f);                                     // the desk leans back; cards lie on it, Card_1 in front
        for (int i = 1; i <= 5; i++)
        {
            var c = Part("Card", "Card_" + i, cue.transform, new Vector3(0f, DeskHeight, 0f) + tilt * new Vector3(0f, .0085f, .0045f + .0016f * (5 - i)));
            c.transform.localRotation = tilt * Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 1f : -1f) * (i * .5f));
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Studio Mics: built " + PrefabPath);
    }
}
