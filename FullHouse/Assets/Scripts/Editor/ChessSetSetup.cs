using System.Linq;
using UnityEditor;
using UnityEngine;

// Настройки импорта шахматных фигур. Применяются только при первом импорте.
public sealed class ChessSetImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ChessSetSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ChessSetSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 1024;
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 4;
    }
}

// Пересобирает материалы и префабы фигур: Tools → FullHouse → Build Chess Set.
public static class ChessSetSetup
{
    public const string ModelPath = "Assets/Models/ChessSet/ChessSet.fbx";
    public const string TextureFolder = "Assets/Textures/ChessSet/";
    public const string MaterialFolder = "Assets/Materials/ChessSet/";
    public const string PrefabFolder = "Assets/Prefabs/ChessSet/";
    public static readonly string[] Pieces = { "Pawn", "Rook", "Knight", "Bishop", "Queen", "King" };

    [MenuItem("Tools/FullHouse/Build Chess Set")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        var white = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "ChessSet_White.png");
        var black = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "ChessSet_Black.png");
        var data = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "ChessSet_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || white == null || black == null || data == null || shader == null)
        {
            Debug.LogError("Chess Set: не найдены модель, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "ChessSet");
        EnsureFolder("Assets/Prefabs", "ChessSet");

        // Оба материала с одной развёрткой: FloorGridGenerator просто подменяет sharedMaterial.
        var whiteMat = LoadMaterial("White", shader, white, data);
        LoadMaterial("Black", shader, black, data);

        foreach (var name in Pieces)
        {
            var piece = new GameObject(name);
            piece.AddComponent<MeshFilter>().sharedMesh = meshes[name];
            piece.AddComponent<MeshRenderer>().sharedMaterial = whiteMat;
            PrefabUtility.SaveAsPrefabAsset(piece, PrefabFolder + name + ".prefab");
            Object.DestroyImmediate(piece);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("Chess Set: собраны префабы в " + PrefabFolder);
    }

    private static Material LoadMaterial(string name, Shader shader, Texture2D map, Texture2D data)
    {
        var path = MaterialFolder + "M_Chess_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }

        material.shader = shader;
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", map);
        material.SetTexture("_MetallicGlossMap", data);
        material.SetFloat("_Metallic", 0f);
        material.SetFloat("_Smoothness", 1f);
        material.SetFloat("_SmoothnessTextureChannel", 0f);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }
}
