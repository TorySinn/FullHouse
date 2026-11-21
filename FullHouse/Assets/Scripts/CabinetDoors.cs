using System.Collections;
using UnityEngine;

// Створки шкафа: плавно распахиваются, когда головоломка решена,
// и включается лампочка внутри.
public class CabinetDoors : MonoBehaviour
{
    public Transform leftHinge;
    public Transform rightHinge;
    public float leftOpenAngle = 105f;
    public float rightOpenAngle = -105f;
    public float openDuration = 1.2f;
    public Light interiorLight;

    private bool opened;

    void Start()
    {
        if (interiorLight != null) interiorLight.enabled = false;
    }

    public void Open()
    {
        if (opened) return;
        opened = true;
        if (interiorLight != null) interiorLight.enabled = true;
        StartCoroutine(Swing());
    }

    private IEnumerator Swing()
    {
        Quaternion l0 = leftHinge.localRotation, r0 = rightHinge.localRotation;
        Quaternion l1 = l0 * Quaternion.Euler(0f, leftOpenAngle, 0f);
        Quaternion r1 = r0 * Quaternion.Euler(0f, rightOpenAngle, 0f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / openDuration;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            leftHinge.localRotation = Quaternion.Slerp(l0, l1, e);
            rightHinge.localRotation = Quaternion.Slerp(r0, r1, e);
            yield return null;
        }
    }
}
