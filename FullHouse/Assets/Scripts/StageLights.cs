using System.Collections;
using UnityEngine;

// «Мотор!»: при старте уровня свет включается рывком с коротким миганием,
// как на съёмочной площадке. Тихий признак шоу.
public class StageLights : MonoBehaviour
{
    public Light[] lights;
    public float delay = 1.2f;

    private float[] intensities;
    private float ambient;

    void Awake()
    {
        intensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            intensities[i] = lights[i].intensity;
            lights[i].intensity = 0f;
        }
        ambient = RenderSettings.ambientIntensity;
        RenderSettings.ambientIntensity = ambient * 0.15f;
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
        RenderSettings.ambientIntensity = ambient * Mathf.Lerp(0.15f, 1f, k);
    }

    void OnDestroy()
    {
        RenderSettings.ambientIntensity = ambient;
    }
}
