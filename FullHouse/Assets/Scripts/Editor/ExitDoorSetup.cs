using System.Linq;
using UnityEditor;
using UnityEngine;

// Import settings for the room 5 exit door (#43). Applied only on first import.
public sealed class ExitDoorImporter : AssetPostprocessor
{
    private void OnPreprocessModel()
    {
        if (assetPath != ExitDoorSetup.ModelPath || !assetImporter.importSettingsMissing) return;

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
        if (!assetPath.StartsWith(ExitDoorSetup.TextureFolder) || !assetImporter.importSettingsMissing) return;

        var texture = (TextureImporter)assetImporter;
        bool data = assetPath.EndsWith("MetallicSmoothness.png");
        texture.maxTextureSize = 2048;
        texture.anisoLevel = 4;
        texture.alphaIsTransparency = false;
        if (assetPath.EndsWith("_Normal.png")) { texture.textureType = TextureImporterType.NormalMap; return; }
        texture.sRGBTexture = !data;
        texture.alphaSource = data ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
    }
}

// Rebuilds the materials and the prefab: Tools → FullHouse → Build Exit Door. See docs/ExitDoor.md.
public static class ExitDoorSetup
{
    public const string ModelPath = "Assets/Models/ExitDoor/ExitDoor.fbx";
    public const string TextureFolder = "Assets/Textures/ExitDoor/";
    public const string MaterialFolder = "Assets/Materials/ExitDoor/";
    public const string PrefabPath = "Assets/Prefabs/ExitDoor/ExitDoor.prefab";
    public static readonly Color LampOn = new Color(1f, 0.72f, 0.35f) * 2.5f;   // _EmissionColor of a lit lamp

    static readonly float[] SlotX = { 0.24f, 0.12f, 0f, -0.12f, -0.24f };     // Slot_1..5, left to right from the corridor

    // pos is in prefab space; children get it minus their parent's.
    static readonly (string mesh, string name, string parent, Vector3 pos, bool lamp)[] Parts =
    {
        ("ExitDoor_Frame", "Frame", null, Vector3.zero, false),
        ("Door", "Door", null, new Vector3(0.6f, 0f, -0.06f), false),
        ("Bolt_L", "Bolt_L", "Door", new Vector3(0.48f, 1.85f, 0.045f), false),
        ("Bolt_R", "Bolt_R", "Door", new Vector3(-0.48f, 1.85f, 0.045f), false),
        ("Lamp_1", "Lamp_1", "Door", new Vector3(0.24f, 1.415f, 0.056f), true),
        ("Lamp_2", "Lamp_2", "Door", new Vector3(0.12f, 1.415f, 0.056f), true),
        ("Lamp_3", "Lamp_3", "Door", new Vector3(0f, 1.415f, 0.056f), true),
        ("Lamp_4", "Lamp_4", "Door", new Vector3(-0.12f, 1.415f, 0.056f), true),
        ("Lamp_5", "Lamp_5", "Door", new Vector3(-0.24f, 1.415f, 0.056f), true),
    };

    [MenuItem("Tools/FullHouse/Build Exit Door")]
    public static void Build()
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var meshes = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Mesh>().ToDictionary(m => m.name);
        Texture2D Tex(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + n + ".png");
        if (shader == null || meshes.Count == 0 || Tex("ExitDoor_BaseColor") == null)
        {
            Debug.LogError("Exit Door: model, textures or URP/Lit not found.");
            return;
        }
        foreach (var f in new[] { "Materials", "Prefabs" })
            if (!AssetDatabase.IsValidFolder("Assets/" + f + "/ExitDoor")) AssetDatabase.CreateFolder("Assets/" + f, "ExitDoor");

        var atlas = Mat("M_ExitDoor", shader);
        atlas.SetColor("_BaseColor", Color.white);
        atlas.SetTexture("_BaseMap", Tex("ExitDoor_BaseColor"));
        atlas.SetTexture("_MetallicGlossMap", Tex("ExitDoor_MetallicSmoothness"));
        atlas.SetFloat("_Smoothness", 1f);
        atlas.SetTexture("_BumpMap", Tex("ExitDoor_Normal"));
        atlas.EnableKeyword("_METALLICSPECGLOSSMAP");
        atlas.EnableKeyword("_NORMALMAP");
        var lamp = Mat("M_ExitDoorLamp", shader);                         // off by default; light one lamp at a time with a MaterialPropertyBlock
        lamp.SetColor("_BaseColor", new Color(0.55f, 0.42f, 0.25f));
        lamp.SetFloat("_Smoothness", 0.9f);
        lamp.SetColor("_EmissionColor", Color.black);
        lamp.EnableKeyword("_EMISSION");
        lamp.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(atlas); EditorUtility.SetDirty(lamp);

        var root = new GameObject("ExitDoor");
        foreach (var p in Parts)
        {
            var go = new GameObject(p.name);
            var parent = p.parent == null ? root.transform : root.transform.Find(p.parent);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = p.pos - (p.parent == null ? Vector3.zero : parent.localPosition);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[p.mesh];
            go.AddComponent<MeshRenderer>().sharedMaterial = p.lamp ? lamp : atlas;
        }
        var door = root.transform.Find("Door");
        for (int i = 0; i < SlotX.Length; i++)                            // empty markers in the slits; local +Z points into the door
        {
            var slot = new GameObject("Slot_" + (i + 1)).transform;
            slot.SetParent(door, false);
            slot.localPosition = new Vector3(SlotX[i], 1.3f, 0.045f) - door.localPosition;
            slot.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Exit Door: built " + PrefabPath);
    }

    static Material Mat(string name, Shader shader)
    {
        var path = MaterialFolder + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
        m.shader = shader;
        return m;
    }
}
