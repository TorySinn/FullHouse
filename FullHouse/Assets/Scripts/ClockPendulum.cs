using UnityEngine;

// Маятник часов: качается, пока часы не выставлены верно, потом плавно замирает.
public class ClockPendulum : MonoBehaviour
{
    public float amplitude = 10f; // градусов в каждую сторону
    public float period = 2f;     // секунд на полный цикл

    private bool stopped;

    void Update()
    {
        if (stopped)
        {
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.identity, Time.deltaTime * 2f);
            return;
        }

        float angle = amplitude * Mathf.Sin(Time.time * Mathf.PI * 2f / period);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    public void Stop()
    {
        stopped = true;
    }
}
