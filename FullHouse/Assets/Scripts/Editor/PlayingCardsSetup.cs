using System.Linq;
using UnityEditor;
using UnityEngine;

// Настройки импорта игральных карт. Применяются только при первом импорте.
public sealed class PlayingCardsImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != PlayingCardsSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(PlayingCardsSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        texture.maxTextureSize = assetPath.EndsWith("DeckEdge.png") ? 256 : 1024;
        texture.sRGBTexture = true;
        texture.alphaSource = TextureImporterAlphaSource.None;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 8;
    }
}

// Пересобирает материалы и префабы карт: Tools → FullHouse → Build Playing Cards.
public static class PlayingCardsSetup
{
    public const string ModelPath = "Assets/Models/PlayingCards/PlayingCards.fbx";
    public const string TextureFolder = "Assets/Textures/PlayingCards/";
    public const string MaterialFolder = "Assets/Materials/PlayingCards/";
    public const string PrefabFolder = "Assets/Prefabs/PlayingCards/";

    private static readonly string[] Kings = { "KS", "KH", "KD", "KC" };

    [MenuItem("Tools/FullHouse/Build Playing Cards")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!meshes.ContainsKey("PlayingCard") || !meshes.ContainsKey("PlayingCard_Deck") || shader == null)
        {
            Debug.LogError("Playing Cards: не найдены модель или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "PlayingCards");
        EnsureFolder("Assets/Prefabs", "PlayingCards");

        var face = LoadMaterial("Face", shader, 0.28f);
        var back = LoadMaterial("Back", shader, 0.36f);
        var edge = LoadMaterial("DeckEdge", shader, 0.12f);
        if (face == null || back == null || edge == null) return;

        Save("PlayingCard", meshes["PlayingCard"], face, back);
        foreach (var king in Kings)
        {
            var material = LoadMaterial(king, shader, 0.28f);
            if (material == null) return;
            Save("PlayingCard_" + king, meshes["PlayingCard"], material, back);
        }

        Save("PlayingCard_Deck", meshes["PlayingCard_Deck"], back, edge);
        AssetDatabase.SaveAssets();
        Debug.Log("Playing Cards: префабы собраны в " + PrefabFolder);
    }

    private static Material LoadMaterial(string name, Shader shader, float smoothness)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "PlayingCard_" + name + ".png");
        if (texture == null)
        {
            Debug.LogError("Playing Cards: не найдена текстура " + name);
            return null;
        }

        var path = MaterialFolder + "M_PlayingCard_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetTexture("_BaseMap", texture);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void Save(string name, Mesh mesh, params Material[] materials)
    {
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = materials;
        PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + name + ".prefab");
        Object.DestroyImmediate(go);
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
