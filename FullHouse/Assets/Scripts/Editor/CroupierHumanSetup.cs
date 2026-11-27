using UnityEditor;
using UnityEngine;

// Настройки импорта живого крупье и лопатки. Применяются только при первом импорте.
public sealed class CroupierHumanImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        bool human = assetPath == CroupierHumanSetup.ModelPath;
        if ((!human && assetPath != CroupierHumanSetup.RakeModelPath) || !assetImporter.importSettingsMissing) return;

        var model = (ModelImporter)assetImporter;
        model.useFileScale = true;
        model.importAnimation = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        model.importNormals = ModelImporterNormals.Import;
        model.importTangents = ModelImporterTangents.None;
        // Generic: Humanoid выкручивает это тело, потому что его A-поза не совпадает с T-позой аватара.
        model.animationType = human ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
        if (human)
        {
            model.optimizeGameObjects = false;
        }
        else
        {
            model.bakeAxisConversion = true;
        }
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(CroupierHumanSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.anisoLevel = 4;
    }
}

// Пересобирает материалы и префабы: Tools → FullHouse → Build Croupier Human.
public static class CroupierHumanSetup
{
    public const string ModelPath = "Assets/Models/CroupierHuman/CroupierHuman.fbx";
    public const string RakeModelPath = "Assets/Models/CroupierHuman/CroupierRake.fbx";
    public const string TextureFolder = "Assets/Textures/CroupierHuman/";
    public const string MaterialFolder = "Assets/Materials/CroupierHuman/";
    public const string PrefabFolder = "Assets/Prefabs/CroupierHuman/";
    public const float RakeChoke = 0.42f;

    [MenuItem("Tools/FullHouse/Build Croupier Human")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var rakeModel = AssetDatabase.LoadAssetAtPath<GameObject>(RakeModelPath);
        var baseMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CroupierHuman_BaseColor.png");
        var dataMap = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "CroupierHuman_MetallicSmoothness.png");
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (model == null || rakeModel == null || baseMap == null || dataMap == null || shader == null)
        {
            Debug.LogError("Croupier Human: не найдены модели, текстуры или шейдер URP/Lit.");
            return;
        }

        EnsureFolder("Assets/Materials", "CroupierHuman");
        EnsureFolder("Assets/Prefabs", "CroupierHuman");

        var skin = LoadMaterial("Body", shader, Color.white, 0f, 1f);
        skin.SetTexture("_BaseMap", baseMap);
        skin.SetTexture("_MetallicGlossMap", dataMap);
        skin.SetFloat("_SmoothnessTextureChannel", 0f);
        skin.EnableKeyword("_METALLICSPECGLOSSMAP");
        var wood = LoadMaterial("RakeWood", shader, new Color(0.36f, 0.22f, 0.13f), 0f, 0.6f);
        var brass = LoadMaterial("RakeBrass", shader, new Color(0.9f, 0.76f, 0.46f), 1f, 0.68f);
        foreach (var m in new[] { skin, wood, brass }) EditorUtility.SetDirty(m);

        var human = Object.Instantiate(model);
        human.name = "CroupierHuman";
        foreach (var r in human.GetComponentsInChildren<SkinnedMeshRenderer>()) r.sharedMaterial = skin;

        // Точка в правой ладони: лопатка ставится сюда дочерним объектом с нулевым смещением.
        var hand = Bone(human, "RightHand");
        var finger = Bone(human, "RightMiddleProximal");
        var grip = new GameObject("RakeGrip").transform;
        grip.SetParent(hand, false);
        // Шест лежит наискосок через ладонь и выходит со стороны указательного пальца.
        var along = (finger.position - hand.position).normalized;
        var toIndex = (Bone(human, "RightIndexProximal").position - Bone(human, "RightLittleProximal").position).normalized;
        var toPalm = Vector3.ProjectOnPlane(Bone(human, "Chest").position - hand.position, toIndex).normalized;
        grip.SetPositionAndRotation(Vector3.Lerp(hand.position, finger.position, 0.7f) + toPalm * 0.024f,
            Quaternion.LookRotation(along + toIndex * 0.75f, Vector3.forward));
        // Крупье держит лопатку не за самый конец: рукоять выходит за кулак на RakeChoke, до лопатки остаётся ~0.72 м.
        grip.position -= grip.forward * RakeChoke;
        CloseRightHand(human, hand, finger);
        PrefabUtility.SaveAsPrefabAsset(human, PrefabFolder + "CroupierHuman.prefab");
        Object.DestroyImmediate(human);

        var rake = new GameObject("CroupierRake");
        foreach (var f in rakeModel.GetComponentsInChildren<MeshFilter>())
        {
            var part = new GameObject(f.name == "Rake_Pole" ? "Pole" : "Blade");
            part.transform.SetParent(rake.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = f.name == "Rake_Pole" ? wood : brass;
        }
        PrefabUtility.SaveAsPrefabAsset(rake, PrefabFolder + "CroupierRake.prefab");
        Object.DestroyImmediate(rake);

        AssetDatabase.SaveAssets();
        Debug.Log("Croupier Human: собраны префабы в " + PrefabFolder);
    }

    private static Transform Bone(GameObject root, string name)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == name) return t;
        throw new System.InvalidOperationException("Croupier Human: нет кости " + name);
    }

    // Правая рука всегда держит лопатку, поэтому кулак сразу сохранён в префабе.
    private static void CloseRightHand(GameObject human, Transform hand, Transform middle)
    {
        var across = (Bone(human, "RightLittleProximal").position - Bone(human, "RightIndexProximal").position).normalized;
        var toPalm = Vector3.ProjectOnPlane(Bone(human, "Chest").position - hand.position, across).normalized;
        var along = (middle.position - hand.position).normalized;
        float sign = Vector3.Dot(Quaternion.AngleAxis(30f, across) * along, toPalm) > Vector3.Dot(Quaternion.AngleAxis(-30f, across) * along, toPalm) ? 1f : -1f;
        foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
        {
            Bone(human, "Right" + f + "Proximal").Rotate(across, sign * 58f, Space.World);
            Bone(human, "Right" + f + "Intermediate").Rotate(across, sign * 68f, Space.World);
            Bone(human, "Right" + f + "Distal").Rotate(across, sign * 42f, Space.World);
        }
        Bone(human, "RightThumbIntermediate").Rotate(across, sign * 24f, Space.World);
        Bone(human, "RightThumbDistal").Rotate(across, sign * 28f, Space.World);
    }

    private static Material LoadMaterial(string name, Shader shader, Color color, float metallic, float smoothness)
    {
        var path = MaterialFolder + "M_Croupier_" + name + ".mat";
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
