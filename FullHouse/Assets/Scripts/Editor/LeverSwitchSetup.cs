using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта рубильника. Применяются только при первом импорте.
public sealed class LeverSwitchImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != LeverSwitchSetup.ModelPath || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.bakeAxisConversion = true;
        model.animationType = ModelImporterAnimationType.None;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(LeverSwitchSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 1024;
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 4;
    }
}

// Пересобирает материалы и префаб: Tools → FullHouse → Build Lever Switch.
public static class LeverSwitchSetup
{
    public const string ModelPath = "Assets/Models/LeverSwitch/LeverSwitch.fbx";
    public const string TextureFolder = "Assets/Textures/LeverSwitch/";
    public const string MaterialFolder = "Assets/Materials/LeverSwitch/";
    public const string PrefabPath = "Assets/Prefabs/LeverSwitch/LeverSwitch.prefab";

    [MenuItem("Tools/FullHouse/Build Lever Switch")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "LeverSwitch_BaseColor.png");
        var data = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "LeverSwitch_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || map == null || data == null || shader == null)
        {
            Debug.LogError("Lever Switch: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "LeverSwitch");
        EnsureFolder("Assets/Prefabs", "LeverSwitch");

        var body = LoadMaterial("Body", shader, Color.white, 0f, 1f);
        body.SetTexture("_BaseMap", map);
        body.SetTexture("_MetallicGlossMap", data);
        body.SetFloat("_SmoothnessTextureChannel", 0f);
        body.EnableKeyword("_METALLICSPECGLOSSMAP");
        var lamp = LoadMaterial("Lamp", shader, new Color(0.08f, 0.08f, 0.08f), 0f, 0.75f);
        // LightSwitch меняет свечение через MaterialPropertyBlock, поэтому эмиссия включена, а цвет по умолчанию чёрный.
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor", Color.black);
        // С флагом None URP при сохранении снимает _EMISSION, и лампа перестаёт светиться.
        lamp.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { body, lamp }) EditorUtility.SetDirty(m);

        var root = new GameObject("LeverSwitch");
        AddMesh("Plate", root.transform, meshes["LeverSwitch_Plate"], body, true);
        AddMesh("LeverPivot", root.transform, meshes["LeverSwitch_Lever"], body, true).localPosition = new Vector3(0f, -0.03f, 0.095f);
        AddMesh("Lamp", root.transform, meshes["LeverSwitch_Lamp"], lamp, false).localPosition = new Vector3(0f, 0.268f, 0.074f);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Lever Switch: собран " + PrefabPath);
    }

    private static Transform AddMesh(string name, Transform parent, Mesh mesh, Material material, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go.transform;
    }

    private static Material LoadMaterial(string name, Shader shader, Color color, float metallic, float smoothness)
    {
        var path = MaterialFolder + "M_LeverSwitch_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
