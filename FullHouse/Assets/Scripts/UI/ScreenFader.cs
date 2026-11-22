using System.Collections;
using UnityEngine;

// Затемнение экрана: плавно проявляет сцену при загрузке и затемняет перед переходом.
public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance { get; private set; }

    public CanvasGroup group;
    public float duration = 0.8f;
    public bool fadeInOnStart = true;

    void Awake()
    {
        Instance = this;
        if (group != null)
        {
            group.alpha = fadeInOnStart ? 1f : 0f;
            group.blocksRaycasts = fadeInOnStart;
        }
    }

    void Start()
    {
        if (fadeInOnStart) StartCoroutine(Fade(1f, 0f, null));
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void FadeOut(System.Action done)
    {
        StopAllCoroutines();
        StartCoroutine(Fade(group.alpha, 1f, done));
    }

    public void FadeIn(System.Action done = null)
    {
        StopAllCoroutines();
        StartCoroutine(Fade(group.alpha, 0f, done));
    }

    // Мгновенно: true — чёрный экран, false — сцена видна.
    public void SetBlack(bool black)
    {
        StopAllCoroutines();
        group.alpha = black ? 1f : 0f;
        group.blocksRaycasts = black;
    }

    private IEnumerator Fade(float from, float to, System.Action done)
    {
        group.blocksRaycasts = true;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        group.alpha = to;
        group.blocksRaycasts = to > 0.5f;
        done?.Invoke();
    }
}
