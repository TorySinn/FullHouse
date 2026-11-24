using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Анимации живого крупье: Tools → FullHouse → Build Croupier Animations.
// Позы задаются здесь кодом (IK рук, наклон корпуса, плечо, скручивание предплечья) и запекаются в клипы.
// Мир клипа: крупье в начале координат лицом вдоль +Z, сукно стола на высоте 0.90, бортик у него на z = 0.30.
public static class CroupierHumanAnimations
{
    public const string ClipFolder = "Assets/Models/CroupierHuman/";
    public const float Felt = 0.90f, Rail = 0.935f, RailZ = 0.30f;
    public const float BladeReach = 1.14f;                // от RakeGrip до середины лопатки
    public const float ContactTime = 1.0f;                // Rake_Collect: лопатка ложится за стопку
    public const float PullEndTime = 2.1f;                // Rake_Collect: стопка подтянута к крупье
    public static readonly Vector3 ChipsStart = new Vector3(0.10f, Felt, 0.85f);
    public static readonly Vector3 ChipsEnd = new Vector3(0.16f, Felt, 0.36f);
    static readonly Vector3 Hero = new Vector3(0f, 1.45f, 1.6f);
    const int Fps = 30;

    [MenuItem("Tools/FullHouse/Build Croupier Animations")]
    public static void Build()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CroupierHumanSetup.PrefabFolder + "CroupierHuman.prefab");
        if (prefab == null) { Debug.LogError("Croupier: нет префаба, сначала Build Croupier Human."); return; }
        var man = Object.Instantiate(prefab); man.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        try
        {
            var p = new Poser(man);
            Save(p, "Idle_Table", 5f, true, t => p.Idle(t));
            Save(p, "Rake_Collect", 3f, false, t => p.Collect(t));
            Save(p, "Watch", 4f, true, t => p.Watch(t));
        }
        finally { Object.DestroyImmediate(man); }
        AssetDatabase.SaveAssets();
        Debug.Log("Croupier: клипы собраны в " + ClipFolder);
    }

    static void Save(Poser p, string name, float length, bool loop, System.Action<float> pose)
    {
        var clip = new AnimationClip { name = name, frameRate = Fps };
        var curves = p.Bones.ToDictionary(b => b, b => new AnimationCurve[4] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() });
        var moved = new[] { p.Hips, p.Grip };                       // the only transforms whose position changes
        var pos = moved.ToDictionary(b => b, b => new AnimationCurve[3] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() });
        int frames = Mathf.RoundToInt(length * Fps);
        for (int f = 0; f <= frames; f++)
        {
            float t = f / (float)Fps;
            p.Reset(); pose(loop ? t % length : t);
            foreach (var b in p.Bones)
            {
                var q = b.localRotation; var c = curves[b];
                c[0].AddKey(t, q.x); c[1].AddKey(t, q.y); c[2].AddKey(t, q.z); c[3].AddKey(t, q.w);
            }
            foreach (var b in moved) { var h = b.localPosition; pos[b][0].AddKey(t, h.x); pos[b][1].AddKey(t, h.y); pos[b][2].AddKey(t, h.z); }
        }
        foreach (var b in p.Bones)
        {
            string path = AnimationUtility.CalculateTransformPath(b, p.Root);
            string[] k = { "x", "y", "z", "w" };
            for (int i = 0; i < 4; i++) clip.SetCurve(path, typeof(Transform), "m_LocalRotation." + k[i], curves[b][i]);
        }
        foreach (var b in moved)
        {
            string hp = AnimationUtility.CalculateTransformPath(b, p.Root);
            clip.SetCurve(hp, typeof(Transform), "m_LocalPosition.x", pos[b][0]); clip.SetCurve(hp, typeof(Transform), "m_LocalPosition.y", pos[b][1]); clip.SetCurve(hp, typeof(Transform), "m_LocalPosition.z", pos[b][2]);
        }
        clip.EnsureQuaternionContinuity();
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop; AnimationUtility.SetAnimationClipSettings(clip, settings);
        string assetPath = ClipFolder + "Croupier_" + name + ".anim";
        var old = AssetDatabase.LoadAssetAtPath<AnimationClip>(assetPath);
        if (old != null) { EditorUtility.CopySerialized(clip, old); EditorUtility.SetDirty(old); }
        else AssetDatabase.CreateAsset(clip, assetPath);
    }

    static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

    public sealed class Poser
    {
        public readonly Transform Root, Hips; public readonly List<Transform> Bones;
        readonly Dictionary<Transform, (Quaternion r, Vector3 p)> rest = new Dictionary<Transform, (Quaternion, Vector3)>();
        readonly Transform head, neck, spine, chest, upperChest, grip;
        public Transform Grip => grip;
        readonly Vector3 headFwd, gripOffset; readonly Quaternion gripLocal;

        public Poser(GameObject man)
        {
            Root = man.transform;
            Bones = Root.GetComponentsInChildren<Transform>().Where(t => t != Root && t.GetComponent<Renderer>() == null && t.GetComponentsInParent<Transform>().Any(a => a.name == "Hips")).ToList();
            foreach (var b in Bones) rest[b] = (b.localRotation, b.localPosition);
            Hips = B("Hips"); head = B("Head"); neck = B("Neck"); spine = B("Spine"); chest = B("Chest"); upperChest = B("UpperChest"); grip = B("RakeGrip", true);
            headFwd = Quaternion.Inverse(head.rotation) * Vector3.forward;
            var hand = B("RightHand"); gripLocal = Quaternion.Inverse(hand.rotation) * grip.rotation; gripOffset = Quaternion.Inverse(hand.rotation) * (grip.position - hand.position);
        }

        Transform B(string n, bool any = false) => (any ? Root.GetComponentsInChildren<Transform>() : Bones.ToArray()).First(t => t.name == n);

        public void Reset() { foreach (var kv in rest) { kv.Key.localRotation = kv.Value.r; kv.Key.localPosition = kv.Value.p; } }

        // ---------- building blocks ----------
        void Lean(float forward, float turn, float side)
        {
            foreach (var (b, w) in new[] { (spine, .3f), (chest, .35f), (upperChest, .35f) })
            {
                b.Rotate(Vector3.up, turn * w, Space.World); b.Rotate(Vector3.right, forward * w, Space.World); b.Rotate(Vector3.forward, -side * w, Space.World);
            }
        }

        void Look(Vector3 target, float weight = 1f)
        {
            foreach (var (b, w) in new[] { (neck, .4f), (head, .6f) })
            {
                var fwd = head.rotation * headFwd;
                var q = Quaternion.FromToRotation(fwd, (target - head.position).normalized);
                b.rotation = Quaternion.Slerp(Quaternion.identity, q, w * weight) * b.rotation;
            }
        }

        // Clavicle follows the reach a little, then a two-bone IK puts the wrist on target with the elbow toward the pole.
        void Arm(string side, Vector3 wrist, Vector3 pole, float shoulderFollow = .22f)
        {
            Transform sh = B(side + "Shoulder"), up = B(side + "UpperArm"), lo = B(side + "LowerArm"), hand = B(side + "Hand");
            var q = Quaternion.FromToRotation(up.position - sh.position, wrist - sh.position);
            q.ToAngleAxis(out float ang, out Vector3 axis); if (ang > 180) ang -= 360;
            sh.rotation = Quaternion.AngleAxis(Mathf.Clamp(ang * shoulderFollow, -18f, 18f), axis) * sh.rotation;
            Vector3 a = up.position, b = lo.position, c = hand.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude;
            float d = Mathf.Clamp((wrist - a).magnitude, Mathf.Abs(l1 - l2) + 1e-3f, l1 + l2 - 1e-3f);
            var dir = (wrist - a).normalized;
            float cosA = (l1 * l1 + d * d - l2 * l2) / (2 * l1 * d);
            var bend = Vector3.ProjectOnPlane(pole - a, dir).normalized;
            var elbow = a + dir * (l1 * cosA) + bend * (l1 * Mathf.Sqrt(Mathf.Max(0, 1 - cosA * cosA)));
            up.rotation = Quaternion.FromToRotation(b - a, elbow - a) * up.rotation;
            lo.rotation = Quaternion.FromToRotation(hand.position - lo.position, wrist - lo.position) * lo.rotation;
        }

        // Sets the hand's world rotation and hands half of the forearm roll to LowerArmTwist so the wrist does not collapse.
        void HandRotation(string side, Quaternion world)
        {
            Transform lo = B(side + "LowerArm"), hand = B(side + "Hand"), twist = B(side + "LowerArmTwist");
            var restLocal = rest[hand].r;
            hand.rotation = world;
            var delta = hand.localRotation * Quaternion.Inverse(restLocal);
            var axis = (Quaternion.Inverse(lo.rotation) * (hand.position - lo.position)).normalized;
            var v = new Vector3(delta.x, delta.y, delta.z); var proj = Vector3.Dot(v, axis) * axis;
            var tw = new Quaternion(proj.x, proj.y, proj.z, delta.w); float m = Mathf.Sqrt(tw.x * tw.x + tw.y * tw.y + tw.z * tw.z + tw.w * tw.w);
            if (m < 1e-5f) return;
            tw = new Quaternion(tw.x / m, tw.y / m, tw.z / m, tw.w / m); tw.ToAngleAxis(out float ang, out Vector3 ax); if (ang > 180) ang -= 360;
            twist.localRotation = Quaternion.AngleAxis(ang * .55f, ax) * rest[twist].r;
        }

        // Right hand holds the rake: palm at `palm`, the blade goes toward `blade`, the blade stays upright (flat on the felt).
        public Vector3 Rake(Vector3 blade, Vector3 palm, Vector3? upHint = null)
        {
            var d = (blade - palm).normalized;
            var gripRot = Quaternion.LookRotation(d, Vector3.ProjectOnPlane(upHint ?? Vector3.up, d));
            var gripPos = blade - d * BladeReach;
            var handRot = gripRot * Quaternion.Inverse(gripLocal);
            var wrist = gripPos - handRot * gripOffset;
            Arm("Right", wrist, B("RightShoulder").position + new Vector3(.55f, -.35f, -.45f));
            HandRotation("Right", handRot);
            return gripPos;
        }

        Vector3 Across(string side) => (B(side + "IndexProximal").position - B(side + "LittleProximal").position).normalized;
        Vector3 Along(string side) => (B(side + "MiddleProximal").position - B(side + "Hand").position).normalized;

        // Left hand flat on the table rail, fingers pointing forward and a little inward.
        void LeftOnRail(Vector3 palmPoint, float curl)
        {
            var hand = B("LeftHand");
            var fwd = new Vector3(.25f, 0, 1).normalized;
            var palmOut = Vector3.Cross(Along("Left"), Across("Left")).normalized;             // side the palm faces
            var down = Vector3.Dot(palmOut, B("Chest").position - hand.position) > 0 ? palmOut : -palmOut;
            var q = Quaternion.LookRotation(fwd, -Vector3.down) * Quaternion.Inverse(Quaternion.LookRotation(Along("Left"), -down));
            var handRot = q * hand.rotation;
            var wrist = palmPoint - fwd * .07f + Vector3.up * .025f;
            Arm("Left", wrist, B("LeftShoulder").position + new Vector3(-.55f, -.3f, -.4f), .12f);
            HandRotation("Left", handRot);
            Curl("Left", curl);
        }

        void Curl(string side, float deg)
        {
            var across = Across(side);
            foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
            {
                B(side + f + "Proximal").Rotate(across, (side == "Left" ? -1 : 1) * deg, Space.World);
                B(side + f + "Intermediate").Rotate(across, (side == "Left" ? -1 : 1) * deg * 1.2f, Space.World);
                B(side + f + "Distal").Rotate(across, (side == "Left" ? -1 : 1) * deg * .8f, Space.World);
            }
        }

        // ---------- clips ----------
        static readonly Vector3 IdleBlade = new Vector3(-0.18f, Felt + .0125f, 0.66f);
        static readonly Vector3 IdlePalm = new Vector3(0.24f, 0.985f, 0.12f);

        Vector3 RakePalm(Vector3 blade, Vector3 aimFrom) => blade - (blade - aimFrom).normalized * (BladeReach - CroupierHumanSetup.RakeChoke);

        public void Idle(float t)
        {
            float w = Mathf.PI * 2f / 5f;
            Hips.localPosition += Hips.parent.InverseTransformVector(new Vector3(.008f * Mathf.Sin(w * t), 0, 0));
            Lean(4f + .8f * Mathf.Sin(w * 2 * t), 2f * Mathf.Sin(w * t), .8f * Mathf.Sin(w * t));
            Look(Hero + new Vector3(.25f * Mathf.Sin(w * t + 1), .05f * Mathf.Sin(w * 2 * t), 0));
            LeftOnRail(new Vector3(-0.24f, Rail + .005f, RailZ + .02f), 12f);
            var blade = IdleBlade + new Vector3(.01f * Mathf.Sin(w * t), 0, 0);
            Rake(blade, RakePalm(blade, IdlePalm));
        }

        public static Vector3 CollectBlade(float t)
        {
            var behind = ChipsStart + new Vector3(0, .0125f, .06f);
            var pulled = ChipsEnd + new Vector3(0, .0125f, .06f);
            if (t < .6f) return Vector3.Lerp(IdleBlade, new Vector3(.06f, Felt + .07f, .80f), Smooth(0, .6f, t));
            if (t < ContactTime) return Vector3.Lerp(new Vector3(.06f, Felt + .07f, .80f), behind, Smooth(.6f, ContactTime, t));
            if (t < PullEndTime) return Vector3.Lerp(behind, pulled, Smooth(ContactTime, PullEndTime, t));
            if (t < 2.45f) return Vector3.Lerp(pulled, pulled + new Vector3(.02f, .05f, -.02f), Smooth(PullEndTime, 2.45f, t));
            return Vector3.Lerp(pulled + new Vector3(.02f, .05f, -.02f), IdleBlade, Smooth(2.45f, 3f, t));
        }

        public void Collect(float t)
        {
            float reach = Smooth(0, ContactTime, t) * (1 - Smooth(1.6f, 3f, t));
            Lean(4f + 16f * reach, -6f * reach, 2f * reach);
            var blade = CollectBlade(t);
            Look(Vector3.Lerp(Hero, blade, .85f * Smooth(.2f, .8f, t) * (1 - Smooth(2.3f, 3f, t))));
            LeftOnRail(new Vector3(-0.24f + .06f * reach, Rail + .005f, RailZ + .02f + .05f * reach), 12f);
            // The palm leads the rake: straight ahead when reaching, swung out to his right while pulling.
            var aim = Vector3.Lerp(IdlePalm, new Vector3(.34f, 1.02f, .30f), Smooth(0, ContactTime, t));
            aim = Vector3.Lerp(aim, new Vector3(.40f, .99f, -.22f), Smooth(ContactTime, PullEndTime, t));
            aim = Vector3.Lerp(aim, IdlePalm, Smooth(2.3f, 3f, t));
            Rake(blade, RakePalm(blade, aim));
        }

        // Closes a hand into a fist the same way CroupierHumanSetup closes the right hand. Call it in the rest pose.
        void Fist(string side)
        {
            var hand = B(side + "Hand"); var middle = B(side + "MiddleProximal");
            var across = (B(side + "LittleProximal").position - B(side + "IndexProximal").position).normalized;
            var toPalm = Vector3.ProjectOnPlane(chest.position - hand.position, across).normalized;
            var along = (middle.position - hand.position).normalized;
            float sign = Vector3.Dot(Quaternion.AngleAxis(30f, across) * along, toPalm) > Vector3.Dot(Quaternion.AngleAxis(-30f, across) * along, toPalm) ? 1f : -1f;
            foreach (var f in new[] { "Index", "Middle", "Ring", "Little" })
            {
                B(side + f + "Proximal").Rotate(across, sign * 58f, Space.World);
                B(side + f + "Intermediate").Rotate(across, sign * 68f, Space.World);
                B(side + f + "Distal").Rotate(across, sign * 42f, Space.World);
            }
            B(side + "ThumbIntermediate").Rotate(across, sign * 24f, Space.World);
            B(side + "ThumbDistal").Rotate(across, sign * 28f, Space.World);
        }

        // Hammer grip on an upright pole: forearm level, thumb on top, the shaft runs through the fist from index to little finger.
        void PoleFist(string side, Vector3 fistCentre, float inward)
        {
            float s = side == "Right" ? 1f : -1f;
            var hand = B(side + "Hand");
            var along0 = Along(side); var across0 = (B(side + "LittleProximal").position - B(side + "IndexProximal").position).normalized;
            var toPalm0 = Vector3.ProjectOnPlane(chest.position - hand.position, across0).normalized;
            var along1 = new Vector3(-s * inward, 0, Mathf.Sqrt(1 - inward * inward));       // fingers point forward and in, round the shaft
            var q = Quaternion.LookRotation(along1, Vector3.down) * Quaternion.Inverse(Quaternion.LookRotation(along0, Vector3.ProjectOnPlane(across0, along0)));
            var handRot = q * hand.rotation;
            var wrist = fistCentre - (q * along0) * .075f - (q * toPalm0) * .022f;
            var pole = B(side + "Shoulder").position + new Vector3(s * .55f, -.4f, -.35f);
            Arm(side, wrist, pole, .1f);
            HandRotation(side, handRot);
            // Move the hand until the hole inside the curled fingers sits on the shaft.
            for (int i = 0; i < 4; i++)
            {
                wrist += fistCentre - FistHole(side);
                Arm(side, wrist, pole, 0f);
                HandRotation(side, handRot);
            }
        }

        // Centre of the circle the curled fingers wrap: knuckle, middle and last joints of the four fingers.
        public Vector3 FistHole(string side)
        {
            Vector3 Mean(string joint) => new[] { "Index", "Middle", "Ring", "Little" }.Aggregate(Vector3.zero, (acc, f) => acc + B(side + f + joint).position) / 4f;
            Vector3 a = Mean("Proximal"), b = Mean("Intermediate"), c = Mean("Distal");
            Vector3 ab = b - a, ac = c - a, n = Vector3.Cross(ab, ac);
            if (n.sqrMagnitude < 1e-10f) return (a + c) / 2f;
            return a + (Vector3.Cross(n, ab) * ac.sqrMagnitude + Vector3.Cross(ac, n) * ab.sqrMagnitude) / (2f * n.sqrMagnitude);
        }

        public void Watch(float t)
        {
            float w = Mathf.PI * 2f / 4f;
            Fist("Left");
            Lean(1.5f + .6f * Mathf.Sin(w * t), 0, 0);
            Look(Hero + new Vector3(.35f * Mathf.Sin(w * t * .5f), 0, 0), .9f);
            // Rake straight up and down in front of him, right fist on the shaft at the belt and the left fist just above it.
            var shaft = new Vector3(0.0f, 0.99f, 0.26f);
            foreach (var side in new[] { "Left", "Right" })                     // thumbs wrap over the fingers instead of pointing up
            {
                var across = (B(side + "LittleProximal").position - B(side + "IndexProximal").position).normalized;
                float sgn = Vector3.Dot(Vector3.Cross(Along(side), across), chest.position - B(side + "Hand").position) > 0 ? 1f : -1f;
                float k = side == "Right" ? 1f : -1f;
                B(side + "ThumbProximal").Rotate(Along(side), sgn * k * 20f, Space.World);
                B(side + "ThumbIntermediate").Rotate(across, 30f, Space.World);
                B(side + "ThumbDistal").Rotate(across, 35f, Space.World);
            }
            PoleFist("Right", shaft, .55f);
            PoleFist("Left", shaft + Vector3.up * .095f, .55f);
            // Only in this clip the rake is set through the fist: RakeGrip (the rake's handle end) sits 0.42 above the right fist.
            grip.SetPositionAndRotation(shaft + Vector3.up * CroupierHumanSetup.RakeChoke, Quaternion.LookRotation(Vector3.down, Vector3.forward));
        }
    }
}
