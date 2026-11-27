using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the cell wardrobe (#20). Applied only on first import.
public sealed class CabinetImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != CabinetSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(CabinetSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 8;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the material and prefab: Tools → FullHouse → Build Cabinet.
// Root = centre of the carcass bottom, front along +Z. Door_L / Door_R stand on their hinge lines (CabinetDoors turns them around local Y:
// Door_L +105°, Door_R −105°). CodeLock is a child of Door_R, pivot on its top back edge.
public static class CabinetSetup
{
    public const string ModelPath = "Assets/Models/Cabinet/Cabinet.fbx";
    public const string TextureFolder = "Assets/Textures/Cabinet/";
    public const string MaterialPath = "Assets/Materials/Cabinet/M_Cabinet.mat";
    public const string PrefabPath = "Assets/Prefabs/Cabinet/Cabinet.prefab";

    public static readonly Vector3 DoorLHinge = new Vector3(1.0f, 0f, 0.385f);
    public static readonly Vector3 DoorRHinge = new Vector3(-1.0f, 0f, 0.385f);
    public static readonly Vector3 LockPivot = new Vector3(-0.02f, 1.74f, 0.405f);

    [MenuItem("Tools/FullHouse/Build Cabinet")]
    public static void Build()
    {
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "Cabinet_" + n + ".png");
        var baseMap = Tex("BaseColor"); var data = Tex("MetallicSmoothness"); var normal = Tex("Normal");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (meshes.Count == 0 || baseMap == null || data == null || normal == null || shader == null)
        {
            Debug.LogError("Cabinet: model, textures or URP/Lit not found.");
            return;
        }

        if (!AssetDatabase.IsValidFolder("Assets/Materials/Cabinet")) AssetDatabase.CreateFolder("Assets/Materials", "Cabinet");
        if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Cabinet")) AssetDatabase.CreateFolder("Assets/Prefabs", "Cabinet");

        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, MaterialPath); }
        material.shader = shader;
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", baseMap);
        material.SetTexture("_MetallicGlossMap", data);
        material.SetFloat("_Smoothness", 1f);
        material.SetTexture("_BumpMap", normal);
        material.EnableKeyword("_METALLICSPECGLOSSMAP");
        material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material);

        var root = new GameObject("Cabinet");
        AddMesh("Body", root.transform, meshes["Body"], material, Vector3.zero);
        AddMesh("Door_L", root.transform, meshes["Door_L"], material, DoorLHinge);
        var doorR = AddMesh("Door_R", root.transform, meshes["Door_R"], material, DoorRHinge);
        AddMesh("CodeLock", doorR, meshes["CodeLock"], material, LockPivot - DoorRHinge);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Cabinet: built " + PrefabPath);
    }

    private static Transform AddMesh(string name, Transform parent, Mesh mesh, Material material, Vector3 localPosition)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        return go.transform;
    }
}
