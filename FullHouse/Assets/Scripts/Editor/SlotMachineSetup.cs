using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта игрового автомата. Применяются только при первом импорте.
public sealed class SlotMachineImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != SlotMachineSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(SlotMachineSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 2048;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префаб автомата: Tools → FullHouse → Build Slot Machine.
public static class SlotMachineSetup
{
    public const string ModelPath = "Assets/Models/SlotMachine/SlotMachine.fbx";
    public const string TextureFolder = "Assets/Textures/SlotMachine/";
    public const string MaterialFolder = "Assets/Materials/SlotMachine/";
    public const string PrefabPath = "Assets/Prefabs/SlotMachine/SlotMachine.prefab";

    [MenuItem("Tools/FullHouse/Build Slot Machine")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "SlotMachine_Atlas.png");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (meshes.Count == 0 || atlas == null || lit == null || unlit == null)
        {
            Debug.LogError("Slot Machine: не найдены модель, атлас или шейдеры URP.");
            return;
        }

        EnsureFolder("Assets/Materials", "SlotMachine");
        EnsureFolder("Assets/Prefabs", "SlotMachine");

        var body = LoadMaterial("Body", lit, Color.white, 0f, 0.42f);
        body.SetTexture("_BaseMap", atlas);
        var chrome = LoadMaterial("Chrome", lit, new Color(0.78f, 0.78f, 0.82f), 1f, 0.72f);
        var bulbs = LoadMaterial("Bulbs", lit, new Color(1f, 0.86f, 0.55f), 0f, 0.7f);
        bulbs.EnableKeyword("_EMISSION");
        bulbs.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.32f) * 1.6f);
        // С флагом None URP при сохранении снимает _EMISSION, и лампочки перестают светиться.
        bulbs.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var screen = LoadMaterial("Screen", unlit, new Color(0.03f, 0.07f, 0.06f), 0f, 0f);
        foreach (var m in new[] { body, chrome, bulbs, screen }) EditorUtility.SetDirty(m);

        var root = new GameObject("SlotMachine");
        AddMesh("Cabinet", root.transform, meshes["Slot_Cabinet"], body, true);
        AddMesh("Trim", root.transform, meshes["Slot_Chrome"], chrome, true);
        AddMesh("Bulbs", root.transform, meshes["Slot_Bulbs"], bulbs, false);

        // Если смотреть на автомат спереди, +X находится слева: Reel_1 — левый барабан.
        AddMesh("Reel_1", root.transform, meshes["Reel_1"], body, false).localPosition = new Vector3(0.105f, 1.30f, 0.105f);
        AddMesh("Reel_2", root.transform, meshes["Reel_1"], body, false).localPosition = new Vector3(0f, 1.30f, 0.105f);
        AddMesh("Reel_3", root.transform, meshes["Reel_1"], body, false).localPosition = new Vector3(-0.105f, 1.30f, 0.105f);

        AddMesh("SpinButton", root.transform, meshes["Slot_SpinButton"], body, false).localPosition = new Vector3(0f, 1.05f, 0.22f);
        var lever = AddMesh("Lever", root.transform, meshes["Slot_LeverArm"], chrome, true);
        lever.localPosition = new Vector3(-0.372f, 1.25f, 0.02f);
        AddMesh("LeverBall", lever, meshes["Slot_LeverBall"], body, true);
        AddMesh("PayoutTray", root.transform, meshes["Slot_PayoutTray"], chrome, false).localPosition = new Vector3(0f, 0.555f, 0.10f);
        AddMesh("CoinSlot", root.transform, meshes["Slot_CoinSlot"], body, false).localPosition = new Vector3(-0.2f, 1.05f, 0.22f);
        AddMesh("NumberPlate", root.transform, meshes["Slot_NumberPlate"], body, false).localPosition = new Vector3(0f, 1.7875f, 0.203f);
        AddMesh("Screen", root.transform, meshes["Slot_Screen"], screen, false).localPosition = new Vector3(0f, 1.515f, 0.2215f);

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Slot Machine: собран " + PrefabPath);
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
        var path = MaterialFolder + "M_SlotMachine_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
