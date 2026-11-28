using UnityEngine;

// Камера наблюдения (модель художника SecurityCamera, docs/ShowProps.md): головка Head плавно
// поворачивается за героем — признак шоу. Объектив смотрит вдоль +Z головки.
public class CameraTracker : MonoBehaviour
{
    public Transform head;
    public Transform target;              // по умолчанию — главная камера (глаза героя)
    public float speed = 40f;             // град/с
    public float maxYaw = 80f;
    public float minPitch = -10f, maxPitch = 70f;

    private Quaternion rest;

    void Start()
    {
        if (head != null) rest = head.localRotation;
    }

    void LateUpdate()
    {
        if (head == null) return;
        if (target == null && Camera.main != null) target = Camera.main.transform;
        if (target == null) return;
        // направление на героя в координатах родителя головки
        var parent = head.parent != null ? head.parent : transform;
        Vector3 d = parent.InverseTransformDirection(target.position - head.position);
        Vector3 restFwd = rest * Vector3.forward;
        float yaw = Mathf.Clamp(Vector3.SignedAngle(Vector3.ProjectOnPlane(restFwd, Vector3.up), Vector3.ProjectOnPlane(d, Vector3.up), Vector3.up), -maxYaw, maxYaw);
        float pitch = Mathf.Clamp(Mathf.Atan2(-d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, minPitch, maxPitch);
        var want = Quaternion.Euler(0f, yaw, 0f) * rest * Quaternion.Euler(pitch, 0f, 0f);
        head.localRotation = Quaternion.RotateTowards(head.localRotation, want, speed * Time.deltaTime);
    }
}
