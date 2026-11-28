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
        // Включается, когда герой уже приоткрыл глаза (см. WakeUpEffect), чтобы «Мотор!» было видно.
        yield return new WaitForSeconds(delay);
        // щелчок — вспышка — темнота — неуверенное мигание — полный свет (~1 с)
        Sfx.Play("light_on");
        Set(0.45f); yield return new WaitForSeconds(0.12f);
        Set(0f); yield return new WaitForSeconds(0.32f);
        Set(0.85f); yield return new WaitForSeconds(0.09f);
        Set(0.25f); yield return new WaitForSeconds(0.14f);
        Set(0.7f); yield return new WaitForSeconds(0.07f);
        Set(0.1f); yield return new WaitForSeconds(0.2f);
        Set(1f);
    }

    // Для затемнения при переходе: 0 — всё погасло (лампочки тоже), 1 — полный свет.
    public void SetLevel(float k) => Set(k);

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
