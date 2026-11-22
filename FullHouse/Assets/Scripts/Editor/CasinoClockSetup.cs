using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта настенных часов казино. Применяются только при первом импорте.
public sealed class CasinoClockImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CasinoClockSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CasinoClockSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool glass = assetPath.EndsWith("Glass.png");
        texture.maxTextureSize = glass ? 512 : 1024;
        texture.sRGBTexture = true;
        texture.alphaSource = glass ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префаб часов: Tools → FullHouse → Build Casino Clock.
public static class CasinoClockSetup
{
    public const string ModelPath = "Assets/Models/CasinoClock/CasinoClock.fbx";
    public const string TextureFolder = "Assets/Textures/CasinoClock/";
    public const string MaterialFolder = "Assets/Materials/CasinoClock/";
    public const string PrefabPath = "Assets/Prefabs/CasinoClock/CasinoClock.prefab";

    [MenuItem("Tools/FullHouse/Build Casino Clock")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var faceMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CasinoClock_Face.png");
        var glassMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CasinoClock_Glass.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || faceMap == null || glassMap == null || shader == null)
        {
            Debug.LogError("Casino Clock: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "CasinoClock");
        EnsureFolder("Assets/Prefabs", "CasinoClock");

        var face = LoadMaterial("Face", shader, Color.white, 0f, 0.3f);
        face.SetTexture("_BaseMap", faceMap);
        var gold = LoadMaterial("Gold", shader, new Color(0.86f, 0.67f, 0.34f), 1f, 0.74f);
        var dark = LoadMaterial("DarkBronze", shader, new Color(0.11f, 0.085f, 0.06f), 1f, 0.6f);
        var glass = LoadMaterial("Glass", shader, Color.white, 0f, 0.95f);
        glass.SetTexture("_BaseMap", glassMap);
        MakeTransparent(glass);
        foreach (var m in new[] { face, gold, dark, glass }) EditorUtility.SetDirty(m);

        var root = new GameObject("CasinoClock");
        AddMesh("Face", root.transform, meshes["Clock_Face"], new[] { face }, false);
        AddMesh("Frame", root.transform, meshes["Clock_Frame"], new[] { gold }, true);
        AddMesh("Trim", root.transform, meshes["Clock_Trim"], new[] { dark }, true);
        AddMesh("Glass", root.transform, meshes["Clock_Glass"], new[] { glass }, false);

        // Код игры задаёт стрелкам угол −θ вокруг локальной Z. Часы смотрят на +Z, поэтому для зрителя
        // это шло бы против часовой. Опора повёрнута на 180° по Y, и тот же угол идёт по часовой.
        var mount = new GameObject("HandsMount").transform;
        mount.SetParent(root.transform, false);
        mount.localRotation = Quaternion.Euler(0f, 180f, 0f);

        var hour = AddMesh("HourHand", mount, meshes["Clock_HourHand"], new[] { dark }, false);
        hour.localPosition = new Vector3(0f, 0f, -0.058f);
        hour.localEulerAngles = new Vector3(0f, 0f, -(3f + 47f / 60f) * 30f);
        var minute = AddMesh("MinuteHand", mount, meshes["Clock_MinuteHand"], new[] { dark }, false);
        minute.localPosition = new Vector3(0f, 0f, -0.065f);
        minute.localEulerAngles = new Vector3(0f, 0f, -47f * 6f);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Casino Clock: собран " + PrefabPath);
    }

    private static Transform AddMesh(string name, Transform parent, Mesh mesh, Material[] materials, bool shadows)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go.transform;
    }

    private static Material LoadMaterial(string name, Shader shader, Color color, float metallic, float smoothness)
    {
        var path = MaterialFolder + "M_CasinoClock_" + name + ".mat";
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

    private static void MakeTransparent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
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
