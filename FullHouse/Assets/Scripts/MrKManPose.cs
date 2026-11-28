using UnityEngine;

// Поза человека господина К. (модель художника, docs/MrKMan.md): шаг и «держит под руку».
// Кости поворачиваются вокруг осей самого человека поверх исходной позы (как в заметках модели).
public class MrKManPose : MonoBehaviour
{
    [Range(0, 1)] public float walk;          // 0 — стоит, 1 — идёт
    public float walkPhase;                    // фаза шага, радианы
    [HideInInspector] public int lastStep = int.MinValue;   // для звука шагов в катсцене
    [Range(0, 1)] public float grabLeft;       // левая рука «держит под руку»
    [Range(0, 1)] public float grabRight;

    private Transform lUpLeg, rUpLeg, lLowLeg, rLowLeg, lUpArm, rUpArm, lLowArm, rLowArm;
    private Transform[] bones;
    private Quaternion[] rest;

    void Awake()
    {
        Transform B(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        lUpLeg = B("LeftUpperLeg"); rUpLeg = B("RightUpperLeg"); lLowLeg = B("LeftLowerLeg"); rLowLeg = B("RightLowerLeg");
        lUpArm = B("LeftUpperArm"); rUpArm = B("RightUpperArm"); lLowArm = B("LeftLowerArm"); rLowArm = B("RightLowerArm");
        bones = new[] { lUpLeg, rUpLeg, lLowLeg, rLowLeg, lUpArm, rUpArm, lLowArm, rLowArm };
        rest = new Quaternion[bones.Length];
        for (int i = 0; i < bones.Length; i++) if (bones[i] != null) rest[i] = bones[i].localRotation;
    }

    void LateUpdate()
    {
        if (bones == null) return;
        for (int i = 0; i < bones.Length; i++) if (bones[i] != null) bones[i].localRotation = rest[i];
        var axis = transform.right;
        void R(Transform t, float a) { if (t != null && Mathf.Abs(a) > 0.01f) t.Rotate(axis, a, Space.World); }

        float s = Mathf.Sin(walkPhase) * walk;
        R(lUpLeg, -24f * s); R(rUpLeg, 24f * s);
        R(lLowLeg, 19f * Mathf.Max(0f, -Mathf.Sin(walkPhase + 0.6f)) * walk);
        R(rLowLeg, 19f * Mathf.Max(0f, Mathf.Sin(walkPhase + 0.6f)) * walk);
        // руки при ходьбе слегка в противофазе ногам
        R(lUpArm, 10f * s * (1f - grabLeft) - 34f * grabLeft);
        R(rUpArm, -10f * s * (1f - grabRight) - 34f * grabRight);
        R(lLowArm, -72f * grabLeft);
        R(rLowArm, -72f * grabRight);
    }
}
