using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// The boss's six seated clips (#41): Tools → FullHouse → Build Boss Animations (after Build Boss).
// Poses are set here on the bones (two-bone IK for arms and legs, lean, head look), then read back as Humanoid muscles and baked into clips.
// Clip world: the boss sits in BossChair at the origin facing +Z, the hero's eyes are 2.5 m in front at 1.7 m, the side table is at his right.
public static class BossAnimations
{
    public const string ClipFolder = "Assets/Models/Boss/";
    public static readonly Vector3 HeroEyes = new Vector3(0f, 1.7f, 2.5f);
    public const float TrayX = 0.72f, TrayY = 0.70f, TrayZ = 0.10f;     // where the hand meets the tray / lays the revolver; his right side
    public const float GrabTime = 0.9f, ReleaseTime = 1.7f;               // Boss_DrawAim: revolver in hand; Boss_Lower: revolver let go on the table
    const int Fps = 30;

    [MenuItem("Tools/FullHouse/Build Boss Animations")]
    public static void Build()
    {
        string prefabPath = BossSetup.PrefabFolder + "Boss.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null) { Debug.LogError("Boss: no prefab, run Build Boss first."); return; }
        var man = UnityEngine.Object.Instantiate(prefab); man.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var clips = new List<AnimationClip>();
        try
        {
            var p = new Poser(man);
            clips.Add(Save(p, "Boss_Idle", 4.8f, true, p.Idle));
            clips.Add(Save(p, "Boss_Present", 3.4f, false, p.Present));
            clips.Add(Save(p, "Boss_TakeCards", 5.6f, false, p.TakeCards));
            clips.Add(Save(p, "Boss_Talk", 4f, true, p.Talk));
            clips.Add(Save(p, "Boss_DrawAim", 2.4f, false, p.DrawAim));
            clips.Add(Save(p, "Boss_Lower", 2.8f, false, p.Lower));
        }
        finally { UnityEngine.Object.DestroyImmediate(man); }

        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(BossSetup.ControllerPath) ?? AnimatorController.CreateAnimatorControllerAtPath(BossSetup.ControllerPath);
        var sm = controller.layers[0].stateMachine;
        foreach (var s in sm.states.ToArray()) sm.RemoveState(s.state);
        foreach (var c in clips) { var st = sm.AddState(c.name); st.motion = c; if (c.name == "Boss_Idle") sm.defaultState = st; }
        EditorUtility.SetDirty(controller);
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        root.GetComponent<Animator>().runtimeAnimatorController = controller;
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath); PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
        Debug.Log("Boss: clips built in " + ClipFolder);
    }

    static string CurveName(string muscle)
    {
        var m = Regex.Match(muscle, @"^(Left|Right) (Thumb|Index|Middle|Ring|Little) (.+)$");
        return m.Success ? m.Groups[1].Value + "Hand." + m.Groups[2].Value + "." + m.Groups[3].Value : muscle;
    }

    static AnimationClip Save(Poser p, string name, float length, bool loop, Action<float> pose)
    {
        var names = HumanTrait.MuscleName; int n = names.Length;
        var mc = Enumerable.Range(0, n).Select(_ => new AnimationCurve()).ToArray();
        var rt = Enumerable.Range(0, 3).Select(_ => new AnimationCurve()).ToArray(); var rq = Enumerable.Range(0, 4).Select(_ => new AnimationCurve()).ToArray();
        int frames = Mathf.RoundToInt(length * Fps);
        for (int f = 0; f <= frames; f++)
        {
            float t = f / (float)Fps;
            p.Reset(); pose(loop ? t % length : t);
            var hp = p.Capture();
            for (int i = 0; i < n; i++) mc[i].AddKey(t, hp.muscles[i]);
            rt[0].AddKey(t, hp.bodyPosition.x); rt[1].AddKey(t, hp.bodyPosition.y); rt[2].AddKey(t, hp.bodyPosition.z);
            rq[0].AddKey(t, hp.bodyRotation.x); rq[1].AddKey(t, hp.bodyRotation.y); rq[2].AddKey(t, hp.bodyRotation.z); rq[3].AddKey(t, hp.bodyRotation.w);
        }
        var clip = new AnimationClip { name = name, frameRate = Fps };
        void Set(string prop, AnimationCurve c) => AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), prop), c);
        for (int i = 0; i < n; i++) Set(CurveName(names[i]), mc[i]);
        string[] k = { "x", "y", "z", "w" };
        for (int i = 0; i < 3; i++) Set("RootT." + k[i], rt[i]);
        for (int i = 0; i < 4; i++) Set("RootQ." + k[i], rq[i]);
        var s = AnimationUtility.GetAnimationClipSettings(clip);
        s.loopTime = loop; s.loopBlend = false;
        s.loopBlendOrientation = true; s.loopBlendPositionY = true; s.loopBlendPositionXZ = true;      // seated in place: no root motion
        s.keepOriginalOrientation = true; s.keepOriginalPositionY = true; s.keepOriginalPositionXZ = true;
        AnimationUtility.SetAnimationClipSettings(clip, s);
        string path = ClipFolder + name + ".anim";
        var old = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (old != null) { EditorUtility.CopySerialized(clip, old); EditorUtility.SetDirty(old); return old; }
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

    // One key of an arm: wrist, elbow pole, hand rotation, finger curl (Humanoid "Stretched": 0 relaxed, -1 fist, +.5 open).
    public struct Key { public float t; public Vector3 wrist, pole; public Quaternion hand; public float curl; }

    public sealed class Poser
    {
        public readonly Transform Root, Hips;
        public readonly float R;                                            // +1 when his right is +X
        readonly Dictionary<string, Transform> b;
        readonly Dictionary<Transform, (Quaternion r, Vector3 p)> rest = new Dictionary<Transform, (Quaternion, Vector3)>();
        readonly Dictionary<string, Quaternion> restFoot = new Dictionary<string, Quaternion>();
        readonly Dictionary<string, Quaternion> handFrame = new Dictionary<string, Quaternion>();
        readonly Vector3 headFwd; readonly Quaternion gunLocal;
        readonly HumanPoseHandler handler;
        public readonly Dictionary<string, float> Curl = new Dictionary<string, float>();      // "Left Index" → Stretched value
        HumanPose pose;

        public Poser(GameObject man)
        {
            Root = man.transform; b = BossSetup.Bones(Root);
            foreach (var x in b.Values) rest[x] = (x.localRotation, x.localPosition);
            Hips = b["Hips"];
            R = Mathf.Sign(b["RightUpperArm"].position.x - b["LeftUpperArm"].position.x);
            headFwd = Quaternion.Inverse(b["Head"].rotation) * Vector3.forward;
            foreach (var s in new[] { "Left", "Right" })
            {
                restFoot[s] = b[s + "Foot"].rotation;
                var hand = b[s + "Hand"]; var along = b[s + "MiddleProximal"].position - hand.position;
                var across = b[s + "IndexProximal"].position - b[s + "LittleProximal"].position;
                var palm = Vector3.Cross(along, across).normalized;
                if (Vector3.Dot(palm, new Vector3(-hand.position.x, 0, 0)) < 0) palm = -palm;          // at rest the palms face the thighs
                handFrame[s] = Quaternion.Inverse(hand.rotation) * Quaternion.LookRotation(along, -palm);
            }
            gunLocal = Quaternion.Inverse(b["RightHand"].rotation) * b["GunGrip"].rotation;
            handler = new HumanPoseHandler(man.GetComponent<Animator>().avatar, Root);
        }

        public void Reset()
        {
            foreach (var kv in rest) { kv.Key.localRotation = kv.Value.r; kv.Key.localPosition = kv.Value.p; }
            Curl.Clear();
            foreach (var s in new[] { "Left", "Right" }) foreach (var f in new[] { "Thumb", "Index", "Middle", "Ring", "Little" }) Curl[s + " " + f] = -.25f;
        }

        public HumanPose Capture()
        {
            handler.GetHumanPose(ref pose);
            var names = HumanTrait.MuscleName;
            for (int i = 0; i < names.Length; i++)
                foreach (var kv in Curl)
                    if (names[i].StartsWith(kv.Key + " ") && names[i].EndsWith("Stretched")) pose.muscles[i] = kv.Value;
            return pose;
        }

        // ---------- building blocks ----------
        Vector3 Side(float x, float y, float z, string s) => new Vector3((s == "Right" ? R : -R) * x, y, z);

        void Lean(float forward, float turn, float side)
        {
            foreach (var (x, w) in new[] { (b["Spine"], .3f), (b["Chest"], .35f), (b["UpperChest"], .35f) })
            {
                x.Rotate(Vector3.up, turn * R * w, Space.World); x.Rotate(Vector3.right, forward * w, Space.World); x.Rotate(Vector3.forward, -side * R * w, Space.World);
            }
        }

        void Look(Vector3 target, float weight = 1f)
        {
            foreach (var (x, w) in new[] { (b["Neck"], .4f), (b["Head"], .6f) })
            {
                var fwd = b["Head"].rotation * headFwd;
                var q = Quaternion.FromToRotation(fwd, (target - b["Head"].position).normalized);
                x.rotation = Quaternion.Slerp(Quaternion.identity, q, w * weight) * x.rotation;
            }
        }

        void Limb(Transform up, Transform lo, Transform end, Vector3 target, Vector3 pole)
        {
            Vector3 a = up.position, m = lo.position, c = end.position;
            float l1 = (m - a).magnitude, l2 = (c - m).magnitude;
            float d = Mathf.Clamp((target - a).magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            var dir = (target - a).normalized;
            float cosA = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d);
            var bend = Vector3.ProjectOnPlane(pole - a, dir).normalized;
            var knee = a + dir * (l1 * cosA) + bend * (l1 * Mathf.Sqrt(Mathf.Max(0, 1 - cosA * cosA)));
            up.rotation = Quaternion.FromToRotation(m - a, knee - a) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(end.position - lo.position, target - lo.position) * lo.rotation;
        }

        void Arm(string s, Vector3 wrist, Vector3 pole)
        {
            Transform sh = b[s + "Shoulder"];
            var q = Quaternion.FromToRotation(b[s + "UpperArm"].position - sh.position, wrist - sh.position);
            q.ToAngleAxis(out float ang, out Vector3 axis); if (ang > 180) ang -= 360;
            sh.rotation = Quaternion.AngleAxis(Mathf.Clamp(ang * .2f, -15f, 15f), axis) * sh.rotation;
            Limb(b[s + "UpperArm"], b[s + "LowerArm"], b[s + "Hand"], wrist, pole);
        }

        // World rotation for a hand whose fingers point along `fingers` with the palm facing `palm`.
        public Quaternion HandRot(string s, Vector3 fingers, Vector3 palm) => Quaternion.LookRotation(fingers, -palm) * Quaternion.Inverse(handFrame[s]);
        // World rotation for the right hand so the revolver (on GunGrip) points along `aim`, its top toward `up`.
        public Quaternion GunRot(Vector3 aim, Vector3 up) => Quaternion.LookRotation(aim, up) * Quaternion.Inverse(gunLocal);

        void Fingers(string s, float curl, float thumb = float.NaN)
        {
            foreach (var f in new[] { "Index", "Middle", "Ring", "Little" }) Curl[s + " " + f] = curl;
            Curl[s + " Thumb"] = float.IsNaN(thumb) ? curl * .6f : thumb;
        }

        void Play(string s, Key[] keys, float t)
        {
            int i = 0; while (i < keys.Length - 2 && t > keys[i + 1].t) i++;
            var a = keys[i]; var c = keys[Mathf.Min(i + 1, keys.Length - 1)];
            float u = a.t == c.t ? 0f : Smooth(a.t, c.t, t);
            Arm(s, Vector3.Lerp(a.wrist, c.wrist, u), Vector3.Lerp(a.pole, c.pole, u));
            b[s + "Hand"].rotation = Quaternion.Slerp(a.hand, c.hand, u);
            Fingers(s, Mathf.Lerp(a.curl, c.curl, u));
        }

        // ---------- the seat ----------
        Key RestKey(string s, float t) => new Key
        {
            t = t, wrist = Side(.37f, .715f, .23f, s), pole = Side(.75f, .45f, -.55f, s),
            hand = HandRot(s, new Vector3(-(s == "Right" ? R : -R) * .15f, -.3f, 1f), new Vector3(0f, -1f, 0f)), curl = -.3f
        };

        void Seat(float t, float lean = -6f, float turn = 0f, float side = 0f, float look = .65f, Vector3? lookAt = null)
        {
            Hips.position = new Vector3(0f, BossSetup.SeatHeight + .095f, -.12f);
            Lean(lean + .5f * Mathf.Sin(t * Mathf.PI * 2f / 4.8f), turn, side);
            // Right leg crossed over the left knee, its foot hanging; the left foot flat on the floor.
            Limb(b["LeftUpperLeg"], b["LeftLowerLeg"], b["LeftFoot"], Side(.11f, .085f, .36f, "Left"), Side(.12f, .5f, 1.6f, "Left"));
            b["LeftFoot"].rotation = restFoot["Left"];
            Limb(b["RightUpperLeg"], b["RightLowerLeg"], b["RightFoot"], Side(-.07f, .31f, .47f, "Right"), Side(.05f, 1.4f, 1.3f, "Right"));
            b["RightFoot"].rotation = Quaternion.AngleAxis(28f, Vector3.right) * restFoot["Right"];
            Look(lookAt ?? HeroEyes + new Vector3(.06f * Mathf.Sin(t * 1.1f), 0f, 0f), look);
        }

        void Rest(string s, float t) { var k = RestKey(s, t); Play(s, new[] { k, k }, t); }

        // ---------- clips ----------
        public void Idle(float t)
        {
            Seat(t);
            Rest("Right", t); Rest("Left", t);
            // The left hand's fingers drum on the armrest: little, ring, middle, index, twice every 2.4 s.
            float c = t % 2.4f;
            string[] order = { "Little", "Ring", "Middle", "Index" };
            for (int i = 0; i < 4; i++)
            {
                float tap = 0f;
                foreach (float start in new[] { .2f, 1.4f }) tap = Mathf.Max(tap, Mathf.Sin(Mathf.Clamp01((c - start - i * .11f) / .22f) * Mathf.PI));
                Curl["Left " + order[i]] = -.1f + .35f * tap;
            }
        }

        public void Present(float t)
        {
            float up = Smooth(.15f, 1.0f, t) * (1f - Smooth(2.5f, 3.4f, t));
            Seat(t, Mathf.Lerp(-6f, 2f, up), 0f, 0f, .85f, HeroEyes + new Vector3(0f, .25f * up, 0f));
            foreach (var s in new[] { "Left", "Right" })
            {
                float x = s == "Right" ? R : -R;
                var open = new Key { t = 1f, wrist = Side(.56f, 1.02f, .40f, s), pole = Side(.55f, .3f, -.25f, s), hand = HandRot(s, new Vector3(x * .7f, .15f, .7f), new Vector3(0f, 1f, .25f)), curl = .25f };
                Play(s, new[] { RestKey(s, 0f), open }, up);
            }
        }

        public void TakeCards(float t)
        {
            float reach = Smooth(.2f, 1.3f, t) * (1f - Smooth(1.5f, 2.5f, t)) + Smooth(3.8f, 4.7f, t) * (1f - Smooth(4.9f, 5.6f, t));
            Seat(t, -6f + 12f * reach, 16f * reach, 10f * reach, .85f, Vector3.Lerp(HeroEyes, new Vector3(R * TrayX, TrayY, TrayZ), .7f * reach));
            Rest("Left", t);
            var tray = new Vector3(R * TrayX, TrayY + .03f, TrayZ);
            var trayHand = HandRot("Right", new Vector3(R * .4f, -.6f, .7f), new Vector3(0f, -1f, 0f));
            var show = HandRot("Right", new Vector3(-R * .25f, 1f, .1f), new Vector3(0f, .1f, 1f));
            Play("Right", new[]
            {
                RestKey("Right", 0f),
                new Key { t = 1.25f, wrist = tray, pole = new Vector3(R * .9f, .9f, -.4f), hand = trayHand, curl = .1f },
                new Key { t = 1.5f, wrist = tray, pole = new Vector3(R * .9f, .9f, -.4f), hand = trayHand, curl = -.75f },
                new Key { t = 2.5f, wrist = new Vector3(R * .16f, 1.13f, .42f), pole = new Vector3(R * .7f, .7f, -.2f), hand = show, curl = -.75f },
                new Key { t = 3.8f, wrist = new Vector3(R * .15f, 1.15f, .44f), pole = new Vector3(R * .7f, .7f, -.2f), hand = show, curl = -.75f },
                new Key { t = 4.7f, wrist = tray, pole = new Vector3(R * .9f, .9f, -.4f), hand = trayHand, curl = -.75f },
                new Key { t = 4.95f, wrist = tray, pole = new Vector3(R * .9f, .9f, -.4f), hand = trayHand, curl = .1f },
                RestKey("Right", 5.6f),
            }, t);
            if (t > 2.5f && t < 3.8f) b["RightHand"].Rotate(Vector3.forward, 6f * Mathf.Sin((t - 2.5f) * 4f), Space.World);   // the fan turns a little in the light
        }

        public void Talk(float t)
        {
            Seat(t, -4f + 2f * Mathf.Sin(t * 1.6f), 3f * Mathf.Sin(t * .8f), 0f, .85f, HeroEyes + new Vector3(0f, .05f * Mathf.Sin(t * 3.1f), 0f));
            Rest("Left", t);
            var palmUp = HandRot("Right", new Vector3(-R * .3f, .1f, 1f), new Vector3(R * -.3f, 1f, .2f));
            var point = HandRot("Right", new Vector3(-R * .2f, -.1f, 1f), new Vector3(0f, -1f, .1f));
            Play("Right", new[]
            {
                RestKey("Right", 0f),
                new Key { t = .7f, wrist = new Vector3(R * .25f, .98f, .36f), pole = new Vector3(R * .8f, .5f, -.3f), hand = palmUp, curl = .1f },
                new Key { t = 1.3f, wrist = new Vector3(R * .30f, 1.04f, .42f), pole = new Vector3(R * .8f, .5f, -.3f), hand = palmUp, curl = .2f },
                new Key { t = 1.9f, wrist = new Vector3(R * .24f, .97f, .35f), pole = new Vector3(R * .8f, .5f, -.3f), hand = palmUp, curl = .05f },
                new Key { t = 2.6f, wrist = new Vector3(R * .22f, 1.0f, .40f), pole = new Vector3(R * .8f, .5f, -.3f), hand = point, curl = -.5f },
                new Key { t = 3.1f, wrist = new Vector3(R * .23f, .96f, .38f), pole = new Vector3(R * .8f, .5f, -.3f), hand = point, curl = -.5f },
                RestKey("Right", 4f),
            }, t);
        }

        Key AimKey(float t)
        {
            var shoulder = new Vector3(R * .2f, 1.40f, -.08f);
            var aim = (HeroEyes - shoulder).normalized;
            return new Key { t = t, wrist = shoulder + aim * .52f, pole = new Vector3(R * .6f, .6f, -.2f), hand = GunRot(aim, Vector3.up), curl = -.85f };
        }

        public void DrawAim(float t)
        {
            float lean = Smooth(.1f, .7f, t) * (1f - Smooth(.9f, 1.5f, t));
            Seat(t, -6f + 8f * lean + 4f * Smooth(1f, 1.6f, t), -8f * lean, 0f, 1f);
            Rest("Left", t);
            var inside = HandRot("Right", new Vector3(-R, .15f, .2f), new Vector3(0f, 0f, -1f));         // reaching under the left side of the jacket
            Play("Right", new[]
            {
                RestKey("Right", 0f),
                new Key { t = .65f, wrist = new Vector3(-R * .02f, 1.13f, .17f), pole = new Vector3(R * .5f, .8f, -.3f), hand = inside, curl = 0f },
                new Key { t = GrabTime, wrist = new Vector3(-R * .02f, 1.12f, .18f), pole = new Vector3(R * .5f, .8f, -.3f), hand = inside, curl = -.85f },
                AimKey(1.55f), AimKey(2.4f),
            }, t);
            Curl["Right Index"] = t > 1.3f ? -.35f : Curl["Right Index"];                        // finger onto the trigger
        }

        public void Lower(float t)
        {
            float turn = Smooth(.3f, 1.2f, t) * (1f - Smooth(1.9f, 2.6f, t));
            Seat(t, -2f + 10f * turn - 4f * Smooth(2f, 2.8f, t), 14f * turn, 8f * turn, .9f, Vector3.Lerp(HeroEyes, new Vector3(R * TrayX, TrayY, TrayZ), .5f * turn));
            Rest("Left", t);
            var onTable = GunRot(Vector3.forward, new Vector3(-R, 0f, 0f));                         // the revolver lies on its side
            var table = new Vector3(R * TrayX, TrayY - .03f, TrayZ + .04f);
            var aim = AimKey(0f); aim.curl = -.85f;
            Play("Right", new[]
            {
                aim,
                new Key { t = 1.3f, wrist = table, pole = new Vector3(R * .9f, .9f, -.4f), hand = onTable, curl = -.85f },
                new Key { t = ReleaseTime, wrist = table + new Vector3(0f, .01f, 0f), pole = new Vector3(R * .9f, .9f, -.4f), hand = onTable, curl = .1f },
                RestKey("Right", 2.8f),
            }, t);
            if (t < 1.0f) Curl["Right Index"] = -.35f;
        }
    }
}
