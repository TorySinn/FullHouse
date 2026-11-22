using System.Linq;
using UnityEditor;
using UnityEngine;

// Настройки импорта фишек казино. Применяются только при первом импорте.
public sealed class CasinoChipsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CasinoChipsSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (assetPath != CasinoChipsSetup.TexturePath || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 1024;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префабы фишек: Tools → FullHouse → Build Casino Chips.
public static class CasinoChipsSetup
{
    public const string ModelPath = "Assets/Models/CasinoChips/CasinoChips.fbx";
    public const string TexturePath = "Assets/Textures/CasinoChips/CasinoChips_Atlas.png";
    public const string MaterialFolder = "Assets/Materials/CasinoChips/";
    public const string PrefabFolder = "Assets/Prefabs/CasinoChips/";

    public static readonly int[] Values = { 1, 5, 25, 100, 500 };
    private static readonly string[] Stacks = { "ChipStack05", "ChipStack10", "ChipStack20" };

    [MenuItem("Tools/FullHouse/Build Casino Chips")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!meshes.ContainsKey("Chip") || atlas == null || shader == null)
        {
            Debug.LogError("Casino Chips: не найдены модель, текстура или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "CasinoChips");
        EnsureFolder("Assets/Prefabs", "CasinoChips");

        for (int i = 0; i < Values.Length; i++)
        {
            // Меш общий: номинал выбирается сдвигом атласа в материале.
            var path = MaterialFolder + "M_Chip_" + Values[i] + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetTexture("_BaseMap", atlas);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetTextureOffset("_BaseMap", new Vector2((i % 3) / 3f, (i / 3) / 3f));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.5f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            Save("Chip_" + Values[i], meshes["Chip"], material);
            foreach (var stack in Stacks)
                Save(stack + "_" + Values[i], meshes[stack], material);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Casino Chips: префабы собраны в " + PrefabFolder);
    }

    private static void Save(string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(go);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
