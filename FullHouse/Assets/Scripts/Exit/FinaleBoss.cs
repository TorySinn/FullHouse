using UnityEngine;

// Босс в студии. Пока модели #41 нет — это человек господина К. (MrKMan) в контровом свете.
// aim 0..1 — правая рука поднимается и наводит револьвер на цель (камеру героя).
// Револьвер лежит на столике, пока босс его не взял (Take).
public class FinaleBoss : MonoBehaviour
{
    public Transform revolver;
    public Transform hammer;                 // курок модели (#42): взвести — Euler(−30, 0, 0)
    public Transform target;                 // куда целится (камера героя)
    [Range(0, 1)] public float aim;
    [Range(0, 1)] public float cock;
    [Range(0, 1)] public float nod;          // кивок/жест головой во время реплик

    private Transform rUpArm, rLowArm, rHand, head;
    private Quaternion upRest, lowRest, headRest;
    private Quaternion hammerRest;
    private bool taken;

    void Awake()
    {
        Transform B(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
        rUpArm = B("RightUpperArm"); rLowArm = B("RightLowerArm"); rHand = B("RightHand"); head = B("Head");
        if (rUpArm != null) upRest = rUpArm.localRotation;
        if (rLowArm != null) lowRest = rLowArm.localRotation;
        if (head != null) headRest = head.localRotation;
        if (hammer != null) hammerRest = hammer.localRotation;
    }

    public void Take() { taken = true; }

    void LateUpdate()
    {
        if (rUpArm != null) rUpArm.localRotation = upRest;
        if (rLowArm != null) rLowArm.localRotation = lowRest;
        if (head != null) head.localRotation = headRest;

        // рука вперёд к цели: поворачиваем плечо так, чтобы направление плечо→кисть смотрело на цель
        if (rUpArm != null && rHand != null && aim > 0.001f)
        {
            if (rLowArm != null) rLowArm.localRotation = lowRest;   // прямая рука
            Vector3 cur = rHand.position - rUpArm.position;
            Vector3 want = (target != null ? target.position : rUpArm.position + transform.forward) - rUpArm.position;
            Quaternion full = Quaternion.FromToRotation(cur, want);
            rUpArm.rotation = Quaternion.Slerp(Quaternion.identity, full, aim) * rUpArm.rotation;
        }
        if (head != null && nod > 0.001f) head.Rotate(transform.right, 8f * nod, Space.World);

        if (revolver != null && taken && rHand != null)
        {
            revolver.position = rHand.position + transform.up * 0.0f;
            Vector3 dir = target != null ? (target.position - revolver.position).normalized : transform.forward;
            Quaternion aimed = Quaternion.LookRotation(dir, Vector3.up);
            Quaternion low = Quaternion.LookRotation(Vector3.down * 0.7f + transform.forward * 0.3f, transform.forward);
            revolver.rotation = Quaternion.Slerp(low, aimed, aim);
            // ось ствола на 0.085 выше хвата — опускаем, чтобы ствол шёл из кулака
            revolver.position -= revolver.up * 0.05f;
        }
        if (hammer != null) hammer.localRotation = hammerRest * Quaternion.Euler(-30f * cock, 0f, 0f);
    }
}
