using UnityEngine;

// Мигающий огонёк (например, красный индикатор скрытой камеры).
public class BlinkingLight : MonoBehaviour
{
    public Color color = new Color(1f, 0.08f, 0.05f);
    public float period = 1.6f;   // секунд на цикл
    public float onFraction = 0.35f;

    private Renderer rend;
    private MaterialPropertyBlock mpb;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        mpb = new MaterialPropertyBlock();
    }

    void Update()
    {
        bool on = Mathf.Repeat(Time.time, period) < period * onFraction;
        rend.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", on ? color : color * 0.15f);
        mpb.SetColor("_EmissionColor", on ? color * 3f : Color.black);
        rend.SetPropertyBlock(mpb);
    }
}
