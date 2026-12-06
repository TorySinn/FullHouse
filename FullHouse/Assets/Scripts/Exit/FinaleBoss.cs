using System.Collections;
using UnityEngine;

// Босс в студии — модель #41 в кресле, двигается клипами художника (Boss.controller):
// Play("Boss_Present" | "Boss_Talk" | "Boss_TakeCards" | "Boss_Idle"), Take() — «Boss_DrawAim»: достаёт револьвер
// из-под полы (в руке с grabTime) и целится в героя. talk 0..1 — челюсть на репликах, cock — курок.
// Если Animator-а с контроллером нет (старая заглушка MrKMan) — рука наводится кодом: aim, nod.
public class FinaleBoss : MonoBehaviour
{
    public Transform revolver;
    public Transform hammer;                 // курок модели (#42): взвести — Euler(−30, 0, 0)
    public Transform target;                 // куда целится (камера героя)
    [Range(0, 1)] public float aim;
    [Range(0, 1)] public float cock;
    [Range(0, 1)] public float nod;          // кивок/жест головой во время реплик (только заглушка)
    [Range(0, 1)] public float talk;         // рот на репликах

    [Header("Модель #41")]
    public Animator anim;
    public Transform gunGrip;                // кость GunGrip: револьвер лежит в ней дочерним, выключен до grabTime
    public Transform jaw;
    public float jawAngle = 11f;
    public float grabTime = 0.9f;            // BossAnimations.GrabTime
    public float aimDrop = 0.12f;            // кисть чуть ниже линии глаз героя — револьвер не закрывает лицо босса

    private Transform rUpArm, rLowArm, rHand, head;
    private Quaternion upRest, lowRest, headRest;
    private Quaternion hammerRest;
    private bool taken;
    private float takeTime;

    public bool Animated => anim != null && anim.runtimeAnimatorController != null;
    public Transform Hand => rHand;

    // середина кулака правой руки (между фалангами) — здесь босс держит карты
    public Vector3 Fist
    {
        get
        {
            if (fist == null || fist.Length == 0) return rHand != null ? rHand.position : transform.position;
            Vector3 c = Vector3.zero; foreach (var t in fist) c += t.position; return c / fist.Length;
        }
    }
    private Transform[] fist;

    void Awake()
    {
        Transform B(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        if (anim == null) anim = GetComponent<Animator>();
        rUpArm = B("RightUpperArm"); rLowArm = B("RightLowerArm"); rHand = B("RightHand"); head = B("Head");
        if (rUpArm != null) upRest = rUpArm.localRotation;
        if (rLowArm != null) lowRest = rLowArm.localRotation;
        if (head != null) headRest = head.localRotation;
        if (hammer != null) hammerRest = hammer.localRotation;
        var fl = new System.Collections.Generic.List<Transform>();
        foreach (var n in new[] { "RightIndexProximal", "RightIndexIntermediate", "RightMiddleProximal", "RightMiddleIntermediate", "RightRingProximal", "RightRingIntermediate" }) { var t = B(n); if (t != null) fl.Add(t); }
        fist = fl.ToArray();
        if (Animated)
        {
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;   // студия скрыта до открытия двери
            if (revolver != null) revolver.gameObject.SetActive(false);
        }
    }

    public void Play(string state, float fade = 0.3f)
    {
        if (Animated && isActiveAndEnabled) anim.CrossFadeInFixedTime(state, fade);
    }

    public void Take()
    {
        taken = true; takeTime = Time.time;
        if (!Animated) return;
        Play("Boss_DrawAim", 0.2f);
        StartCoroutine(Grab());
    }

    private IEnumerator Grab()
    {
        yield return new WaitForSeconds(grabTime);
        if (revolver != null) revolver.gameObject.SetActive(true);
    }

    void LateUpdate()
    {
        if (hammer != null) hammer.localRotation = hammerRest * Quaternion.Euler(-30f * cock, 0f, 0f);
        if (Animated)
        {
            if (jaw != null && talk > 0.001f) jaw.localRotation *= Quaternion.Euler(jawAngle * talk, 0f, 0f);
            // В клипе рука с револьвером поднята выше головы (целится в героя, стоящего в 2.5 м на одном полу).
            // В студии герой дальше и ниже сцены: опускаем руку на линию плечо → камера и доворачиваем кисть,
            // чтобы ствол смотрел точно в героя.
            if (taken && target != null && gunGrip != null && rUpArm != null && rHand != null)
            {
                float w = Mathf.SmoothStep(0f, 1f, (Time.time - takeTime - 1.3f) / 0.5f);
                if (w > 0f)
                {
                    Vector3 s = rUpArm.position;
                    Quaternion q1 = Quaternion.FromToRotation(rHand.position - s, target.position + Vector3.down * aimDrop - s);
                    rUpArm.rotation = Quaternion.Slerp(Quaternion.identity, q1, w) * rUpArm.rotation;
                    Quaternion q2 = Quaternion.FromToRotation(gunGrip.forward, target.position - gunGrip.position);
                    rHand.rotation = Quaternion.Slerp(Quaternion.identity, q2, w) * rHand.rotation;
                }
            }
            return;
        }

        if (rUpArm != null) rUpArm.localRotation = upRest;
        if (rLowArm != null) rLowArm.localRotation = lowRest;
        if (head != null) head.localRotation = headRest;

        // рука вперёд к цели: поворачиваем плечо так, чтобы направление плечо→кисть смотрело на цель
        if (rUpArm != null && rHand != null && aim > 0.001f)
        {
            Vector3 cur = rHand.position - rUpArm.position;
            Vector3 want = (target != null ? target.position : rUpArm.position + transform.forward) - rUpArm.position;
            Quaternion full = Quaternion.FromToRotation(cur, want);
            rUpArm.rotation = Quaternion.Slerp(Quaternion.identity, full, aim) * rUpArm.rotation;
        }
        if (head != null && nod > 0.001f) head.Rotate(transform.right, 8f * nod, Space.World);

        if (revolver != null && taken && rHand != null)
        {
            revolver.position = rHand.position;
            Vector3 dir = target != null ? (target.position - revolver.position).normalized : transform.forward;
            Quaternion aimed = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion low = Quaternion.LookRotation(Vector3.down * 0.7f + transform.forward * 0.3f, transform.forward);
            revolver.rotation = Quaternion.Slerp(low, aimed, aim);
            // ось ствола на 0.085 выше хвата — опускаем, чтобы ствол шёл из кулака
            revolver.position -= revolver.up * 0.05f;
        }
    }
}
