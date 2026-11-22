using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта табло. Применяются только при первом импорте.
public sealed class JackpotBoardImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != JackpotBoardSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(JackpotBoardSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 1024;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префаб табло: Tools → FullHouse → Build Jackpot Board.
public static class JackpotBoardSetup
{
    public const string ModelPath = "Assets/Models/JackpotBoard/JackpotBoard.fbx";
    public const string TextureFolder = "Assets/Textures/JackpotBoard/";
    public const string MaterialFolder = "Assets/Materials/JackpotBoard/";
    public const string PrefabPath = "Assets/Prefabs/JackpotBoard/JackpotBoard.prefab";

    // Перегоревшие лампочки: индексы в порядке обхода по часовой стрелке.
    public static readonly int[] DeadBulbs = { 7, 19, 20, 38, 52 };

    [MenuItem("Tools/FullHouse/Build Jackpot Board")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "JackpotBoard_Atlas.png");
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (meshes.Count == 0 || atlas == null || lit == null || unlit == null)
        {
            Debug.LogError("Jackpot Board: не найдены модель, атлас или шейдеры URP.");
            return;
        }

        EnsureFolder("Assets/Materials", "JackpotBoard");
        EnsureFolder("Assets/Prefabs", "JackpotBoard");

        var frame = LoadMaterial("Frame", lit, Color.white, 0f, 0.35f);
        frame.SetTexture("_BaseMap", atlas);
        var chrome = LoadMaterial("Chrome", lit, new Color(0.78f, 0.78f, 0.82f), 1f, 0.72f);
        var display = LoadMaterial("Display", unlit, new Color(0.012f, 0.014f, 0.022f), 0f, 0f);
        var bulb = LoadMaterial("Bulb", lit, new Color(1f, 0.86f, 0.55f), 0f, 0.7f);
        bulb.EnableKeyword("_EMISSION");
        bulb.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.32f) * 1.8f);
        // С флагом None URP при сохранении снимает _EMISSION, и лампочки перестают светиться.
        bulb.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        var dead = LoadMaterial("BulbDead", lit, new Color(0.16f, 0.15f, 0.14f), 0f, 0.55f);
        foreach (var m in new[] { frame, chrome, display, bulb, dead }) EditorUtility.SetDirty(m);

        var root = new GameObject("JackpotBoard");
        AddMesh("Frame", root.transform, meshes["Board_Frame"], frame, true);
        AddMesh("Trim", root.transform, meshes["Board_Chrome"], chrome, true);
        AddMesh("Display", root.transform, meshes["Board_Display"], display, false).localPosition = new Vector3(0f, 0f, 0.072f);

        var bulbs = new GameObject("Bulbs").transform;
        bulbs.SetParent(root.transform, false);
        var spots = BulbPositions();
        for (int i = 0; i < spots.Length; i++)
        {
            var material = DeadBulbs.Contains(i) ? dead : bulb;
            AddMesh("Bulb_" + i.ToString("00"), bulbs, meshes["Board_Bulb"], material, false).localPosition = spots[i];
        }

        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Jackpot Board: собран " + PrefabPath);
    }

    // Обход по часовой стрелке, если смотреть на табло спереди, от левого верхнего угла (там +X).
    private static Vector3[] BulbPositions()
    {
        const float z = 0.095f;
        var list = new System.Collections.Generic.List<Vector3>();
        for (int k = 0; k < 24; k++) list.Add(new Vector3(1.15f - k * 0.1f, 0.40f, z));
        for (int k = 1; k <= 8; k++) list.Add(new Vector3(-1.15f, 0.40f - k * 0.1f, z));
        for (int k = 1; k < 24; k++) list.Add(new Vector3(-1.15f + k * 0.1f, -0.40f, z));
        for (int k = 1; k < 8; k++) list.Add(new Vector3(1.15f, -0.40f + k * 0.1f, z));
        return list.ToArray();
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
        var path = MaterialFolder + "M_JackpotBoard_" + name + ".mat";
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
