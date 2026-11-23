using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта разменной кассы. Применяются только при первом импорте.
public sealed class ChangeBoothImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ChangeBoothSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ChangeBoothSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префаб кассы: Tools → FullHouse → Build Change Booth.
public static class ChangeBoothSetup
{
    public const string ModelPath = "Assets/Models/ChangeBooth/ChangeBooth.fbx";
    public const string TextureFolder = "Assets/Textures/ChangeBooth/";
    public const string MaterialFolder = "Assets/Materials/ChangeBooth/";
    public const string PrefabPath = "Assets/Prefabs/ChangeBooth/ChangeBooth.prefab";

    [MenuItem("Tools/FullHouse/Build Change Booth")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "ChangeBooth_Atlas.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || atlas == null || shader == null)
        {
            Debug.LogError("Change Booth: не найдены модель, атлас или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "ChangeBooth");
        EnsureFolder("Assets/Prefabs", "ChangeBooth");

        var body = LoadMaterial("Body", shader, Color.white, 0.15f, 0.34f);
        body.SetTexture("_BaseMap", atlas);
        var glass = LoadMaterial("Glass", shader, new Color(0.46f, 0.56f, 0.52f, 0.42f), 0f, 0.62f);
        MakeGlass(glass);
        var lamp = LoadMaterial("Lamp", shader, new Color(0.85f, 1f, 0.92f), 0f, 0.6f);
        lamp.EnableKeyword("_EMISSION");
        lamp.SetColor("_EmissionColor", new Color(0.78f, 1f, 0.88f) * 1.8f);
        // С флагом None URP при сохранении снимает _EMISSION, и лампа перестаёт светиться.
        lamp.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { body, glass, lamp }) EditorUtility.SetDirty(m);

        var root = new GameObject("ChangeBooth");
        AddMesh("Shell", root.transform, meshes["Booth_Shell"], body, true);
        AddMesh("Grille", root.transform, meshes["Booth_Grille"], body, true);
        AddMesh("Glass", root.transform, meshes["Booth_Glass"], glass, false);
        AddMesh("Desk", root.transform, meshes["Booth_Interior"], body, true);
        var chair = AddMesh("Chair", root.transform, meshes["Booth_Chair"], body, true);
        chair.localPosition = new Vector3(-0.05f, 0f, 0.15f);
        chair.localRotation = Quaternion.Euler(0f, 24f, 0f);
        AddMesh("Lamp", root.transform, meshes["Booth_Lamp"], lamp, false).localPosition = new Vector3(0f, 2.66f, 0f);
        AddMesh("SignPlate", root.transform, meshes["Booth_SignPlate"], body, false).localPosition = new Vector3(0f, 2.5f, 0.703f);
        AddMesh("Door", root.transform, meshes["Booth_Door"], body, true).localPosition = new Vector3(1.07f, 0f, -0.45f);
        AddMesh("Shutter", root.transform, meshes["Booth_Shutter"], body, true).localPosition = new Vector3(0f, 1.11f, 0.665f);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Change Booth: собран " + PrefabPath);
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
        var path = MaterialFolder + "M_ChangeBooth_" + name + ".mat";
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

    // Мутное оргстекло: прозрачное, видно с обеих сторон.
    private static void MakeGlass(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_Cull", (float)CullMode.Off);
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
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
