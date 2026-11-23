using System.Linq;
using UnityEditor;
using UnityEngine;

// Настройки импорта мелкого реквизита комнаты 3. Применяются только при первом импорте.
public sealed class Room3PropsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != Room3PropsSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(Room3PropsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = 1024;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префабы: Tools → FullHouse → Build Room 3 Props.
public static class Room3PropsSetup
{
    public const string ModelPath = "Assets/Models/Room3Props/Room3Props.fbx";
    public const string TextureFolder = "Assets/Textures/Room3Props/";
    public const string MaterialFolder = "Assets/Materials/Room3Props/";
    public const string PrefabFolder = "Assets/Prefabs/Room3Props/";

    [MenuItem("Tools/FullHouse/Build Room 3 Props")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Room3Props_Atlas.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || atlas == null || shader == null)
        {
            Debug.LogError("Room 3 Props: не найдены модель, атлас или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "Room3Props");
        EnsureFolder("Assets/Prefabs", "Room3Props");

        var cupMat = LoadMaterial("Cup", shader, atlas, 0f, 0.62f);
        var brass = LoadMaterial("Brass", shader, atlas, 0.9f, 0.62f);
        var cardMat = LoadMaterial("Card", shader, atlas, 0f, 0.8f);
        var paper = LoadMaterial("Paper", shader, atlas, 0f, 0.12f);

        var cup = Single("TokenCup", meshes["Props_Cup"], cupMat);
        var heap = new GameObject("Tokens");
        heap.transform.SetParent(cup.transform, false);
        heap.AddComponent<MeshFilter>().sharedMesh = meshes["Props_Heap"];
        heap.AddComponent<MeshRenderer>().sharedMaterial = brass;
        Save(cup);

        Save(Single("Token", meshes["Props_Token"], brass));
        Save(Single("ThankYouCard", meshes["Props_Card"], cardMat));
        Save(Single("Waybill", meshes["Props_Waybill"], paper));

        AssetDatabase.SaveAssets();
        Debug.Log("Room 3 Props: собраны префабы в " + PrefabFolder);
    }

    private static GameObject Single(string name, Mesh mesh, Material material)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go;
    }

    private static void Save(GameObject go)
    {
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + go.name + ".prefab");
        Object.DestroyImmediate(go);
    }

    private static Material LoadMaterial(string name, Shader shader, Texture2D map, float metallic, float smoothness)
    {
        var path = MaterialFolder + "M_Room3_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetTexture("_BaseMap", map);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", metallic);
        material.SetFloat("_Smoothness", smoothness);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
