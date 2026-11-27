using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the casino cashier booth (#25). Applied only on first import.
public sealed class CasinoCashierImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CasinoCashierSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CasinoCashierSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the materials and prefab: Tools → FullHouse → Build Casino Cashier.
// Root = centre of the bottom, front along +Z. Door stands on its hinge (CasinoCashier.hingeLocal = (0.5, 0, 0.7), openAngle = −100 opens it inwards).
public static class CasinoCashierSetup
{
    public const string ModelPath = "Assets/Models/CasinoCashier/CasinoCashier.fbx";
    public const string TextureFolder = "Assets/Textures/CasinoCashier/";
    public const string MaterialFolder = "Assets/Materials/CasinoCashier/";
    public const string PrefabPath = "Assets/Prefabs/CasinoCashier/CasinoCashier.prefab";

    public static readonly Vector3 Hinge = new Vector3(0.5f, 0f, 0.7f);
    public static readonly Vector3 SignCenter = new Vector3(0f, 2.62f, 0.751f);   // centre of the sign's front face
    static readonly Vector3 ShadePos = new Vector3(-0.82f, 1.17f, 0.44f);
    static readonly Vector3 BowlPos = new Vector3(0f, 2.80f, -0.10f);

    [MenuItem("Tools/FullHouse/Build Casino Cashier")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CasinoCashier_" + n + ".png");
        var baseMap = Tex("BaseColor"); var data = Tex("MetallicSmoothness"); var normal = Tex("Normal");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || baseMap == null || data == null || normal == null || shader == null)
        {
            Debug.LogError("Casino Cashier: model, textures or URP/Lit not found.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials/CasinoCashier")) AssetDatabase.CreateFolder("Assets/Materials", "CasinoCashier");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/CasinoCashier")) AssetDatabase.CreateFolder("Assets/Prefabs", "CasinoCashier");

        var main = LoadMaterial("M_CasinoCashier", shader);
        main.SetColor("_BaseColor", Color.white);
        main.SetTexture("_BaseMap", baseMap);
        main.SetTexture("_MetallicGlossMap", data);
        main.SetFloat("_Smoothness", 1f);
        main.SetTexture("_BumpMap", normal);
        main.EnableKeyword("_METALLICSPECGLOSSMAP");
        main.EnableKeyword("_NORMALMAP");
        // Emissive glass: without RealtimeEmissive URP drops _EMISSION on save.
        var shade = Glow(LoadMaterial("M_CasinoCashier_LampShade", shader), new Color(0.05f, 0.30f, 0.12f), new Color(0.015f, 0.10f, 0.04f), 0.9f);
        var bowl = Glow(LoadMaterial("M_CasinoCashier_CeilingGlass", shader), new Color(1f, 0.85f, 0.6f), new Color(1f, 0.78f, 0.5f) * 1.6f, 0.6f);
        foreach (var m in new[] { main, shade, bowl }) EditorUtility.SetDirty(m);

        var root = new GameObject("CasinoCashier");
        AddMesh("Body", root.transform, meshes["Body"], main, Vector3.zero);
        AddMesh("Door", root.transform, meshes["Door"], main, Hinge);
        AddMesh("SignPlate", root.transform, meshes["SignPlate"], main, SignCenter);
        AddMesh("LampShade", root.transform, meshes["LampShade"], shade, ShadePos);
        AddMesh("CeilingGlass", root.transform, meshes["CeilingGlass"], bowl, BowlPos);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Casino Cashier: built " + PrefabPath);
    }

    static Material Glow(Material m, Color baseColor, Color emission, float smoothness)
    {
        m.SetColor("_BaseColor", baseColor);
        m.SetFloat("_Smoothness", smoothness);
        m.SetColor("_EmissionColor", emission);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }

    static Material LoadMaterial(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        return m;
    }

    static Transform AddMesh(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go.transform;
    }
}
