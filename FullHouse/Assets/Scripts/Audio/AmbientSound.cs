using System.Collections;
using UnityEngine;

// Фоновый звук или музыка сцены (петля): гул неона, тиканье часов, джукбокс, пластинка в казино.
// spatial — звучит из этой точки (джукбокс, часы), иначе 2D фоном по всей комнате.
public class AmbientSound : MonoBehaviour
{
    public string id = "room_tone";
    [Range(0f, 2f)] public float volume = 1f;
    public bool spatial = true;
    public float minDistance = 0f, maxDistance = 0f;   // 0 — как в Sfx
    public float delay = 0f;
    public float fadeIn = 2f;
    public bool randomStart = true;
    [Tooltip("> 0 — срезать верха (звук «из старого радио» или «за стеной»), Гц")]
    public float lowPass = 0f;
    [Tooltip("> 0 — срезать низы (тонкий звук динамика), Гц")]
    public float highPass = 0f;

    public AudioSource Source { get; private set; }

    IEnumerator Start()
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        Source = Sfx.Loop(id, spatial ? transform : null, volume, randomStart);
        if (Source == null) yield break;
        if (!spatial) Source.transform.SetParent(transform, false);
        if (minDistance > 0f) Source.minDistance = minDistance;
        if (maxDistance > 0f) Source.maxDistance = maxDistance;
        if (lowPass > 0f) Source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = lowPass;
        if (highPass > 0f) Source.gameObject.AddComponent<AudioHighPassFilter>().cutoffFrequency = highPass;
        // громкость берём каждый кадр заново: настройки могли поменять, пока звук нарастает
        var group = Source.GetComponent<SfxGroupVolume>();
        for (float t = 0f; t < fadeIn; t += Time.deltaTime) { if (Source == null) yield break; Source.volume = group.Full * t / fadeIn; yield return null; }
        if (Source != null) Source.volume = group.Full;
    }

    public void FadeOut(float time = 1f) { if (isActiveAndEnabled) StartCoroutine(Fade(time)); }

    private IEnumerator Fade(float time)
    {
        if (Source == null) yield break;
        float v0 = Source.volume;
        for (float t = 0f; t < time; t += Time.deltaTime) { if (Source == null) yield break; Source.volume = v0 * (1f - t / time); yield return null; }
        if (Source != null) Source.Stop();
    }
}
