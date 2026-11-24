using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта двери камеры. Применяются только при первом импорте.
public sealed class CellDoorImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CellDoorSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CellDoorSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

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

// Пересобирает материалы и префабы: Tools → FullHouse → Build Cell Door.
public static class CellDoorSetup
{
    public const string ModelPath = "Assets/Models/CellDoor/CellDoor.fbx";
    public const string TextureFolder = "Assets/Textures/CellDoor/";
    public const string MaterialFolder = "Assets/Materials/CellDoor/";
    public const string PrefabFolder = "Assets/Prefabs/CellDoor/";

    // Барабаны по парам (ранг, масть), считая от петли.
    public static readonly float[] WheelX = { 1.04f, 1.16f, 1.36f, 1.48f, 1.68f, 1.80f };
    public const float LockY = 1.40f;

    [MenuItem("Tools/FullHouse/Build Cell Door")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CellDoor_BaseColor.png");
        var data = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CellDoor_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || map == null || data == null || shader == null)
        {
            Debug.LogError("Cell Door: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "CellDoor");
        EnsureFolder("Assets/Prefabs", "CellDoor");

        var body = LoadMaterial("Body", shader, Color.white, 0f, 1f);
        body.SetTexture("_BaseMap", map);
        body.SetTexture("_MetallicGlossMap", data);
        body.SetFloat("_SmoothnessTextureChannel", 0f);
        body.EnableKeyword("_METALLICSPECGLOSSMAP");
        var light = LoadMaterial("Light", shader, new Color(0.9f, 0.1f, 0.1f), 0f, 0.8f);
        // CombinationLock красит лампу через MaterialPropertyBlock; эмиссия включена, чтобы цвет светился.
        light.EnableKeyword("_EMISSION");
        light.SetColor("_EmissionColor", new Color(0.9f, 0.1f, 0.1f) * 1.5f);
        // С флагом None URP при сохранении снимает _EMISSION, и лампа перестаёт светиться.
        light.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        foreach (var m in new[] { body, light }) EditorUtility.SetDirty(m);

        // Дверь: корень стоит на оси петли у пола, сама дверь — дочерний Door, его и вращает DoorLock.
        var root = new GameObject("CellDoor");
        var door = AddMesh("Door", root.transform, meshes["Door"], body, true);
        AddMesh("Bolt_Top", door, meshes["Bolt"], body, true).localPosition = new Vector3(2.0f, 2.6f, -0.14f);
        AddMesh("Bolt_Bottom", door, meshes["Bolt"], body, true).localPosition = new Vector3(2.0f, 0.4f, -0.14f);
        for (int i = 0; i < 6; i++)
        {
            var wheel = AddMesh("Wheel_" + i, door, meshes["Wheel"], body, true);
            wheel.localPosition = new Vector3(WheelX[i], LockY, -0.15f);
            wheel.localRotation = Quaternion.Euler(0f, 0f, 90f); // так их ставит CombinationLock
            AddMesh("Up_" + i, door, meshes["ButtonUp"], body, false).localPosition = new Vector3(WheelX[i], LockY + 0.155f, -0.15f);
            AddMesh("Down_" + i, door, meshes["ButtonDown"], body, false).localPosition = new Vector3(WheelX[i], LockY - 0.155f, -0.15f);
        }
        AddMesh("StatusLight", door, meshes["StatusLight"], light, false).localPosition = new Vector3(1.885f, 1.585f, -0.159f);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabFolder + "CellDoor.prefab");
        Object.DestroyImmediate(root);

        var frame = new GameObject("CellDoorFrame");
        AddMesh("Frame", frame.transform, meshes["Frame"], body, true);
        PrefabUtility.SaveAsPrefabAsset(frame, PrefabFolder + "CellDoorFrame.prefab");
        Object.DestroyImmediate(frame);

        AssetDatabase.SaveAssets();
        Debug.Log("Cell Door: собраны префабы в " + PrefabFolder);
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
        var path = MaterialFolder + "M_CellDoor_" + name + ".mat";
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
