using UnityEngine;

// Манекен-крупье медленно поворачивает голову за героем; в глазах — камеры с красным диодом.
// Пока герой на него не смотрит, голова поворачивается быстрее — заметно только краем глаза.
// Кость головы поворачивается вокруг мировой вертикали поверх своей позы (оси костей из Blender
// не совпадают с осями Unity).
public class MannequinWatch : MonoBehaviour
{
    public Transform head;
    public Transform player;
    public float maxYaw = 75f;
    public float speedSeen = 8f, speedUnseen = 60f;   // град/с

    [Header("Глаза-камеры (слот 1 — диод)")]
    public Renderer[] eyes;
    public Color ledOn = new Color(1f, 0.04f, 0.025f) * 4f;
    public Color ledOff = new Color(0.02f, 0.001f, 0.001f);
    public float blinkPeriod = 2.2f;

    private Camera cam;
    private float yaw;
    private Quaternion headRest;
    private MaterialPropertyBlock block;

    void Start()
    {
        if (head != null) headRest = head.localRotation;
        block = new MaterialPropertyBlock();
    }

    void LateUpdate()
    {
        if (head == null) return;
        if (player == null) { var pm = FindAnyObjectByType<PlayerMovement>(); if (pm != null) player = pm.transform; }
        if (cam == null) cam = Camera.main;
        if (player == null || cam == null) return;

        Vector3 to = transform.InverseTransformPoint(player.position);
        float want = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);

        Vector3 vp = cam.WorldToViewportPoint(head.position);
        bool seen = vp.z > 0 && vp.x > 0.15f && vp.x < 0.85f && vp.y > 0.1f && vp.y < 0.9f;
        yaw = Mathf.MoveTowards(yaw, want, (seen ? speedSeen : speedUnseen) * Time.deltaTime);

        head.localRotation = headRest;
        head.Rotate(transform.up, yaw, Space.World);

        // диод «идёт запись»: горит, коротко гаснет раз в blinkPeriod
        if (eyes != null && eyes.Length > 0)
        {
            bool on = Mathf.Repeat(Time.time, blinkPeriod) > 0.12f;
            foreach (var e in eyes)
            {
                if (e == null || e.sharedMaterials.Length < 2) continue;
                e.GetPropertyBlock(block, 1);
                block.SetColor("_EmissionColor", on ? ledOn : ledOff);
                e.SetPropertyBlock(block, 1);
            }
        }
    }
}
