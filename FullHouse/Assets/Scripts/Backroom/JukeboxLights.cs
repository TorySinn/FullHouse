using UnityEngine;

// Подсветка музыкального автомата (Jukebox, docs/Room3Decor.md): трубка по арке медленно переливается
// розовым → фиолетовым → голубым. Цвет — через MaterialPropertyBlock (_EmissionColor).
public class JukeboxLights : MonoBehaviour
{
    public Renderer lights;
    public Color[] colors = { new Color(1f, 0.2f, 0.7f), new Color(0.6f, 0.25f, 1f), new Color(0.25f, 0.8f, 1f) };
    public float period = 6f;
    public float intensity = 3f;

    private MaterialPropertyBlock mpb;
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    void Update()
    {
        if (lights == null || colors.Length == 0) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        float t = Mathf.Repeat(Time.time / period, 1f) * colors.Length;
        int i = (int)t;
        Color c = Color.Lerp(colors[i % colors.Length], colors[(i + 1) % colors.Length], t - i);
        float pulse = 0.85f + 0.15f * Mathf.Sin(Time.time * 2.4f);
        lights.GetPropertyBlock(mpb);
        mpb.SetColor(Emission, c * intensity * pulse);
        lights.SetPropertyBlock(mpb);
    }
}
