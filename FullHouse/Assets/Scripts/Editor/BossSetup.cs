using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Import settings for the mafia boss and his chair (#41). Applied only on first import.
public sealed class BossImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (!assetImporter.importSettingsMissing) return;
        var model = (ModelImporter)assetImporter;
        if (assetPath == BossSetup.ModelPath)
        {
            model.useFileScale = true;
            model.importAnimation = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.None;
            model.animationType = ModelImporterAnimationType.Generic;      // BossSetup.ConfigureAvatar turns it Humanoid with a T-pose skeleton
            model.optimizeGameObjects = false;
        }
        else if (assetPath == BossSetup.ChairPath)
        {
            model.useFileScale = true;
            model.bakeAxisConversion = true;
            model.animationType = ModelImporterAnimationType.None;
            model.importAnimation = false;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.importNormals = ModelImporterNormals.Import;
            model.importTangents = ModelImporterTangents.CalculateMikk;
        }
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(BossSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;
        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 4;
        texture.alphaIsTransparency = false;
        texture.wrapMode = TextureWrapMode.Clamp;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the avatar, materials and both prefabs: Tools → FullHouse → Build Boss. See docs/Boss.md.
public static class BossSetup
{
    public const string ModelPath = "Assets/Models/Boss/Boss.fbx";
    public const string ChairPath = "Assets/Models/Boss/BossChair.fbx";
    public const string TextureFolder = "Assets/Textures/Boss/";
    public const string MaterialFolder = "Assets/Materials/Boss/";
    public const string PrefabFolder = "Assets/Prefabs/Boss/";
    public const string ControllerPath = "Assets/Models/Boss/Boss.controller";
    public const float SeatHeight = 0.45f;

    [MenuItem("Tools/FullHouse/Build Boss")]
    public static void Build()
    {
        if (!ConfigureAvatar()) return;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        var chairMesh = AssetDatabase.LoadAllAssetsAtPath(ChairPath).OfType<Mesh>().FirstOrDefault();
        if (shader == null || model == null || chairMesh == null || Tex("Boss_Body_BaseColor") == null || Tex("BossChair_BaseColor") == null)
        {
            Debug.LogError("Boss: model, chair, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/Boss")) AssetDatabase.CreateFolder("Assets/" + f, "Boss");

        var body = Material("M_Boss_Body", shader, Tex("Boss_Body_BaseColor"), Tex("Boss_Body_MetallicSmoothness"), null);
        var cloth = Material("M_Boss_Cloth", shader, Tex("Boss_Cloth_BaseColor"), Tex("Boss_Cloth_MetallicSmoothness"), null);
        var chair = Material("M_BossChair", shader, Tex("BossChair_BaseColor"), Tex("BossChair_MetallicSmoothness"), Tex("BossChair_Normal"));

        var boss = Object.Instantiate(model); boss.name = "Boss";
        boss.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterials = new[] { body, cloth };   // FBX submesh order: body, cloth
        foreach (var r in boss.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
        var animator = boss.GetComponent<Animator>() ?? boss.AddComponent<Animator>();
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().First();
        animator.applyRootMotion = false;
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller != null) animator.runtimeAnimatorController = controller;
        OrientGrips(boss.transform);
        PrefabUtility.SaveAsPrefabAsset(boss, PrefabFolder + "Boss.prefab");
        Object.DestroyImmediate(boss);

        var seat = new GameObject("BossChair");
        seat.AddComponent<MeshFilter>().sharedMesh = chairMesh;
        seat.AddComponent<MeshRenderer>().sharedMaterial = chair;
        var col = seat.AddComponent<BoxCollider>(); col.center = new Vector3(0f, 0.6f, 0f); col.size = new Vector3(0.9f, 1.2f, 0.9f);
        PrefabUtility.SaveAsPrefabAsset(seat, PrefabFolder + "BossChair.prefab");
        Object.DestroyImmediate(seat);
        AssetDatabase.SaveAssets();
        Debug.Log("Boss: built " + PrefabFolder + "Boss.prefab and BossChair.prefab");
    }

    // GunGrip: +Z along the barrel (out past the knuckles), +Y the top of the gun (thumb side). CigarGrip: +Z along the cigar, out of the back of the hand; +Y toward the fingertips.
    public static void OrientGrips(Transform root)
    {
        var t = Bones(root);
        Transform hand = t["RightHand"];
        var along = (t["RightMiddleProximal"].position - hand.position).normalized;
        var thumb = Vector3.ProjectOnPlane(t["RightIndexProximal"].position - t["RightLittleProximal"].position, along).normalized;
        t["GunGrip"].rotation = Quaternion.LookRotation(along, thumb);
        var back = Vector3.Cross(along, thumb).normalized;
        if (back.x * hand.position.x < 0) back = -back;                               // at rest the palm faces the thigh, the back of the hand faces out
        t["CigarGrip"].rotation = Quaternion.LookRotation(back, along);              // through the gap between index and middle finger, lit end out of the back of the hand
    }

    public static Dictionary<string, Transform> Bones(Transform root)
    {
        var d = new Dictionary<string, Transform>();
        foreach (var x in root.GetComponentsInChildren<Transform>())
            if (x != root && x.GetComponent<Renderer>() == null && !d.ContainsKey(x.name)) d[x.name] = x;
        return d;
    }

    // The croupier's skeleton stands in an A-pose. Humanoid measures muscles from a T-pose, so the avatar gets its own T-pose skeleton:
    // arms swung out level, hands in line, legs straight down. The mesh keeps its A-pose bind.
    public static bool ConfigureAvatar()
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
        if (importer.animationType != ModelImporterAnimationType.Human || importer.humanDescription.human.Length == 0)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var man = Object.Instantiate(model); man.name = model.name;
            try
            {
                var t = Bones(man.transform);
                var side = t["LeftUpperArm"].position - t["RightUpperArm"].position; side.y = 0f; side.Normalize();
                void Align(Transform b, Transform c, Vector3 dir) => b.rotation = Quaternion.FromToRotation(c.position - b.position, dir) * b.rotation;
                foreach (var (s, dir) in new[] { ("Left", side), ("Right", -side) })
                {
                    Align(t[s + "UpperArm"], t[s + "LowerArm"], dir); Align(t[s + "LowerArm"], t[s + "Hand"], dir); Align(t[s + "Hand"], t[s + "MiddleProximal"], dir);
                    Align(t[s + "UpperLeg"], t[s + "LowerLeg"], Vector3.down); Align(t[s + "LowerLeg"], t[s + "Foot"], Vector3.down);
                }
                Debug.Log("Boss: faces " + Vector3.Cross(Vector3.up, side).ToString("F2") + " (must be +Z)");
                var human = new List<HumanBone>();
                foreach (var hn in HumanTrait.BoneName)
                    if (t.ContainsKey(hn.Replace(" ", "")))
                    {
                        var hb = new HumanBone { boneName = hn.Replace(" ", ""), humanName = hn }; hb.limit.useDefaultValues = true; human.Add(hb);
                    }
                var skeleton = man.GetComponentsInChildren<Transform>().Where(x => x == man.transform || x.GetComponent<Renderer>() == null)
                    .Select(x => new SkeletonBone { name = x.name, position = x.localPosition, rotation = x.localRotation, scale = x.localScale }).ToArray();
                var hd = importer.humanDescription;
                hd.human = human.ToArray(); hd.skeleton = skeleton;
                hd.upperArmTwist = .5f; hd.lowerArmTwist = .5f; hd.upperLegTwist = .5f; hd.lowerLegTwist = .5f;
                hd.armStretch = .05f; hd.legStretch = .05f; hd.feetSpacing = 0f; hd.hasTranslationDoF = false;
                importer.humanDescription = hd;
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            finally { Object.DestroyImmediate(man); }
        }
        var avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
        if (avatar == null || !avatar.isValid || !avatar.isHuman) { Debug.LogError("Boss: the Humanoid avatar did not build."); return false; }
        return true;
    }

    private static Material Material(string name, Shader shader, Texture2D map, Texture2D data, Texture2D normal)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", map);
        m.SetTexture("_MetallicGlossMap", data);
        m.SetFloat("_Smoothness", 1f);
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
        EditorUtility.SetDirty(m);
        return m;
    }
}
