using UnityEngine;

// Рычаг на стене. Рукоять вверх — включён, вниз — выключен.
public class LightSwitch : MonoBehaviour
{
    public bool isOn = true;

    [Header("Модель рычага")]
    public Transform leverPivot;        // вращается вокруг локальной оси X
    public float onAngle = -40f;        // рукоять вверх
    public float offAngle = 40f;        // рукоять вниз
    public float leverSpeed = 14f;

    [Header("Лампочка над рычагом")]
    public Renderer lamp;
    public Color onColor = new Color(1f, 0.7f, 0.12f);
    public Color offColor = new Color(0.08f, 0.08f, 0.08f);
    public float glow = 1.2f;

    private MaterialPropertyBlock mpb;

    public void SetState(bool state)
    {
        isOn = state;
        UpdateVisual(true);
    }

    public void Flip()
    {
        isOn = !isOn;
        UpdateVisual(false);
    }

    void Update()
    {
        if (leverPivot == null) return;
        Quaternion target = Quaternion.Euler(isOn ? onAngle : offAngle, 0f, 0f);
        leverPivot.localRotation = Quaternion.Slerp(leverPivot.localRotation, target, Time.deltaTime * leverSpeed);
    }

    // Пластина с рычагом распахивается на петле (левый край, если смотреть на стену),
    // открывая тайник в стене.
    public void SwingOpen(float angle = 105f, float duration = 0.8f)
    {
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        Sfx.Play("door_creak", this, 0.7f, 1.3f);
        StartCoroutine(SwingRoutine(angle, duration));
    }

    private System.Collections.IEnumerator SwingRoutine(float angle, float duration)
    {
        Vector3 hinge = transform.position + transform.right * 0.25f;
        float done = 0f;
        while (done < angle)
        {
            float step = Mathf.Min(angle - done, angle * Time.deltaTime / duration);
            transform.RotateAround(hinge, Vector3.up, step);
            done += step;
            yield return null;
        }
    }

    private void UpdateVisual(bool instant)
    {
        if (leverPivot != null && instant)
        {
            leverPivot.localRotation = Quaternion.Euler(isOn ? onAngle : offAngle, 0f, 0f);
        }

        if (lamp != null)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            lamp.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", isOn ? onColor : offColor);
            mpb.SetColor("_EmissionColor", isOn ? onColor * glow : Color.black);
            lamp.SetPropertyBlock(mpb);
        }
    }
}
