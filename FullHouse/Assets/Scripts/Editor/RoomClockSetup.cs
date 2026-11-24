using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта часов первой комнаты. Применяются только при первом импорте.
public sealed class RoomClockImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != RoomClockSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(RoomClockSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префаб: Tools → FullHouse → Build Room Clock.
public static class RoomClockSetup
{
    public const string ModelPath = "Assets/Models/RoomClock/RoomClock.fbx";
    public const string TextureFolder = "Assets/Textures/RoomClock/";
    public const string MaterialFolder = "Assets/Materials/RoomClock/";
    public const string PrefabPath = "Assets/Prefabs/RoomClock/RoomClock.prefab";

    [MenuItem("Tools/FullHouse/Build Room Clock")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RoomClock_BaseColor.png");
        var data = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RoomClock_MetallicSmoothness.png");
        var dialMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "RoomClock_Dial.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || map == null || data == null || dialMap == null || shader == null)
        {
            Debug.LogError("Room Clock: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "RoomClock");
        EnsureFolder("Assets/Prefabs", "RoomClock");

        var body = LoadMaterial("Body", shader, Color.white, 0f, 1f);
        body.SetTexture("_BaseMap", map);
        body.SetTexture("_MetallicGlossMap", data);
        body.SetFloat("_SmoothnessTextureChannel", 0f);
        body.EnableKeyword("_METALLICSPECGLOSSMAP");
        var dial = LoadMaterial("Dial", shader, Color.white, 0f, 0.28f);
        dial.SetTexture("_BaseMap", dialMap);
        var glass = LoadMaterial("Glass", shader, new Color(0.62f, 0.66f, 0.6f, 0.22f), 0f, 0.9f);
        MakeGlass(glass);
        var led = LoadMaterial("LED", shader, new Color(0.35f, 0.02f, 0.02f), 0f, 0.7f);
        led.EnableKeyword("_EMISSION");
        led.SetColor("_EmissionColor", new Color(1f, 0.05f, 0.03f) * 2.2f);
        // С флагом None URP при сохранении снимает _EMISSION, и диод перестаёт светиться.
        led.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { body, dial, glass, led }) EditorUtility.SetDirty(m);

        var root = new GameObject("RoomClock");
        AddMesh("Body", root.transform, meshes["Clock_Body"], body, true);
        AddMesh("ClockFace", root.transform, meshes["Clock_Dial"], dial, true);
        AddMesh("HourHand", root.transform, meshes["Clock_HourHand"], body, true);
        AddMesh("MinuteHand", root.transform, meshes["Clock_MinuteHand"], body, true);
        AddMesh("Pendulum", root.transform, meshes["Clock_Pendulum"], body, true).localPosition = new Vector3(0f, -1.15f, -0.06f);
        var door = AddMesh("CaseDoor", root.transform, meshes["Clock_Door"], body, true);
        door.localPosition = new Vector3(-0.42f, -1.85f, 0.135f);
        AddMesh("DoorGlass", door, meshes["Clock_DoorGlass"], glass, false);
        AddMesh("SecretDrawer", root.transform, meshes["Clock_Drawer"], body, true).localPosition = new Vector3(0f, -2.78f, -0.17f);
        AddMesh("CameraLED", root.transform, meshes["Clock_LED"], led, false).localPosition = new Vector3(-0.207f, -1.307f, 0.062f);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Room Clock: собран " + PrefabPath);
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
        var path = MaterialFolder + "M_RoomClock_" + name + ".mat";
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

    // Стекло дверцы: прозрачное, видно с обеих сторон, тени не отбрасывает.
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
