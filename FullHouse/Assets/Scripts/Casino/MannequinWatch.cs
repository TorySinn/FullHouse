using UnityEngine;

// Манекен-крупье медленно поворачивает голову за героем (в глазах — камеры).
// Пока герой на него не смотрит, голова поворачивается быстрее — заметно только краем глаза.
public class MannequinWatch : MonoBehaviour
{
    public Transform head;
    public Transform player;
    public float maxYaw = 75f;
    public float speedSeen = 8f, speedUnseen = 60f;   // град/с

    private Camera cam;
    private float yaw;

    void Update()
    {
        if (head == null) return;
        if (player == null) { var pm = FindAnyObjectByType<PlayerMovement>(); if (pm != null) player = pm.transform; }
        if (cam == null) cam = Camera.main;
        if (player == null || cam == null) return;

        Vector3 to = head.parent.InverseTransformPoint(player.position);
        float want = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -maxYaw, maxYaw);

        Vector3 vp = cam.WorldToViewportPoint(head.position);
        bool seen = vp.z > 0 && vp.x > 0.15f && vp.x < 0.85f && vp.y > 0.1f && vp.y < 0.9f;
        yaw = Mathf.MoveTowards(yaw, want, (seen ? speedSeen : speedUnseen) * Time.deltaTime);
        head.localEulerAngles = new Vector3(0f, yaw, 0f);
    }
}
