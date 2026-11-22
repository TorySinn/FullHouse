using System.Collections;
using UnityEngine;

// «Мотор!»: при старте уровня свет включается рывком с коротким миганием,
// как на съёмочной площадке. Тихий признак шоу.
public class StageLights : MonoBehaviour
{
    public Light[] lights;
    public Renderer[] glowRenderers;   // светящиеся лампочки — гаснут и зажигаются вместе со светом
    public Color[] glowColors;
    public float delay = 1.2f;

    private float[] intensities;
    private Color ambient;
    private MaterialPropertyBlock mpb;

    void Awake()
    {
        intensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            intensities[i] = lights[i].intensity;
        }
        ambient = RenderSettings.ambientLight;
        Set(0f);
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(delay);
        // щелчок — вспышка — пауза — полный свет
        Set(0.35f); yield return new WaitForSeconds(0.07f);
        Set(0f); yield return new WaitForSeconds(0.12f);
        Set(0.8f); yield return new WaitForSeconds(0.05f);
        Set(0.2f); yield return new WaitForSeconds(0.08f);
        Set(1f);
    }

    private void Set(float k)
    {
        for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = intensities[i] * k;
        RenderSettings.ambientLight = ambient * Mathf.Lerp(0.3f, 1f, k);
        if (glowRenderers == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        for (int i = 0; i < glowRenderers.Length; i++)
        {
            var r = glowRenderers[i]; if (r == null) continue;
            Color c = glowColors != null && i < glowColors.Length ? glowColors[i] : Color.white;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", c * k);
            mpb.SetColor("_BaseColor", Color.Lerp(new Color(0.2f, 0.18f, 0.15f), c.linear.maxColorComponent > 1f ? c / c.maxColorComponent : c, k));
            r.SetPropertyBlock(mpb);
        }
    }

    void OnDestroy()
    {
        RenderSettings.ambientLight = ambient;
    }
}
