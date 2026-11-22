using UnityEngine;

// Лампа на проводе: медленно покачивается, тени в комнате чуть «дышат».
public class HangingLamp : MonoBehaviour
{
    public float swingAngle = 2.2f;   // градусов
    public float swingPeriod = 5.5f;  // секунд

    void Update()
    {
        float t = Time.time * Mathf.PI * 2f / swingPeriod;
        transform.localRotation = Quaternion.Euler(Mathf.Sin(t) * swingAngle, 0f, Mathf.Sin(t * 0.63f + 1.1f) * swingAngle * 0.6f);
    }
}
