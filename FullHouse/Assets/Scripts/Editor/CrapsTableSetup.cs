using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Настройки импорта стола для костей. Применяются только при первом импорте.
public sealed class CrapsTableImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CrapsTableSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CrapsTableSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool atlas = assetPath.EndsWith("CrapsTable_Atlas.png");
        bool normal = assetPath.EndsWith("Dice_Normal.png");
        texture.maxTextureSize = atlas ? 2048 : 512;
        if (normal) texture.textureType = TextureImporterType.NormalMap;
        else texture.sRGBTexture = true;
        texture.alphaSource = atlas || normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префабы: Tools → FullHouse → Build Craps Table.
public static class CrapsTableSetup
{
    public const string ModelPath = "Assets/Models/CrapsTable/CrapsTable.fbx";
    public const string TextureFolder = "Assets/Textures/CrapsTable/";
    public const string MaterialFolder = "Assets/Materials/CrapsTable/";
    public const string PrefabFolder = "Assets/Prefabs/CrapsTable/";

    [MenuItem("Tools/FullHouse/Build Craps Table")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CrapsTable_Atlas.png");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Dice_Normal.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || atlas == null || normal == null || shader == null)
        {
            Debug.LogError("Craps Table: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "CrapsTable");
        EnsureFolder("Assets/Prefabs", "CrapsTable");

        var body = LoadMaterial("Body", shader, Color.white, 0f, 0.22f);
        body.SetTexture("_BaseMap", atlas);
        var chrome = LoadMaterial("Chrome", shader, new Color(0.78f, 0.78f, 0.82f), 1f, 0.75f);
        EditorUtility.SetDirty(body);
        EditorUtility.SetDirty(chrome);

        Material red = null;
        foreach (var color in new[] { "Red", "Green", "Blue" })
        {
            var m = LoadMaterial("Dice_" + color, shader, Color.white, 0f, 0.86f);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Dice_" + color + ".png"));
            m.SetTexture("_BumpMap", normal);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            MakeTranslucent(m);
            EditorUtility.SetDirty(m);
            if (color == "Red") red = m;
        }

        var table = new GameObject("CrapsTable");
        AddMesh("Table", table.transform, meshes["Craps_Table"], body);
        AddMesh("Chrome", table.transform, meshes["Craps_Chrome"], chrome);
        Save(table, "CrapsTable");

        var dice = new GameObject("Dice");
        dice.AddComponent<MeshFilter>().sharedMesh = meshes["Dice"];
        dice.AddComponent<MeshRenderer>().sharedMaterial = red;
        Save(dice, "Dice");

        var cup = new GameObject("DiceCup");
        cup.AddComponent<MeshFilter>().sharedMesh = meshes["Dice_Cup"];
        cup.AddComponent<MeshRenderer>().sharedMaterial = body;
        Save(cup, "DiceCup");

        AssetDatabase.SaveAssets();
        Debug.Log("Craps Table: собраны префабы в " + PrefabFolder);
    }

    private static void Save(GameObject go, string name)
    {
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(go);
    }

    private static void AddMesh(string name, Transform parent, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
    }

    private static Material LoadMaterial(string name, Shader shader, Color color, float metallic, float smoothness)
    {
        var path = MaterialFolder + "M_Craps_" + name + ".mat";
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

    // Полупрозрачный пластик: запись глубины включена, чтобы кубики не путались при сортировке.
    private static void MakeTranslucent(Material m)
    {
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_BlendModePreserveSpecular", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.One);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 1f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = (int)RenderQueue.Transparent;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
