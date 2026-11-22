using UnityEngine;
using UnityEngine.Rendering;

// Пробуждение в начале уровня: веки приоткрываются, моргают и открываются,
// картинка сначала мутная и бесцветная, голова опущена и поднимается.
// Пока герой просыпается, осматриваться и двигаться нельзя.
public class WakeUpEffect : MonoBehaviour
{
    public RectTransform topLid;
    public RectTransform bottomLid;
    public Volume blurVolume;               // размытие/обесцвечивание; вес плавно уходит в 0
    public CameraLookController look;
    public PlayerMovement movement;
    public Transform head;                  // камера игрока

    [Header("Голова в начале")]
    public float startPitch = 52f;          // смотрит вниз
    public float startRoll = 9f;            // слегка завалена набок

    private AnimationCurve open, headUp, blur;
    private float t;
    private bool done;

    public float Duration => 6.2f;

    void Awake()
    {
        // Кривые: насколько открыты глаза (0 — закрыты, 1 — открыты).
        // Свет «Мотор!» включается на 3.0 с (StageLights.delay) — глаза в это время приоткрыты.
        open = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(1.0f, 0f),
            new Keyframe(1.45f, 0.2f), new Keyframe(1.8f, 0.18f),     // приоткрыл — темнота
            new Keyframe(2.0f, 0f), new Keyframe(2.3f, 0f),           // зажмурился
            new Keyframe(2.8f, 0.5f), new Keyframe(4.3f, 0.52f),      // открыл — и тут вспыхивает свет
            new Keyframe(4.42f, 0.05f), new Keyframe(4.55f, 0.1f),    // моргнул от света
            new Keyframe(5.3f, 1f));                                   // открыл
        headUp = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(3.2f, 0.08f), new Keyframe(6.0f, 1f));
        blur = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(3.0f, 0.85f), new Keyframe(6.0f, 0f));
        foreach (var c in new[] { open, headUp, blur })
            for (int i = 0; i < c.keys.Length; i++) c.SmoothTangents(i, 0f);

        if (look != null) look.enabled = false;       // его Start ещё не выполнялся — подхватит итоговый поворот
        if (movement != null) movement.enabled = false;
        ApplyAt(0f);
    }

    void Update()
    {
        if (done) return;
        t += Time.deltaTime;
        ApplyAt(t);
        if (t >= Duration) Finish();
    }

    // Состояние эффекта в момент времени (публично — удобно для проверки).
    public void ApplyAt(float time)
    {
        float o = Mathf.Clamp01(open.Evaluate(time));
        SetLid(topLid, true, o);
        SetLid(bottomLid, false, o);
        if (blurVolume != null) blurVolume.weight = Mathf.Clamp01(blur.Evaluate(time));
        if (head != null)
        {
            float k = Mathf.Clamp01(headUp.Evaluate(time));
            head.localRotation = Quaternion.Euler(Mathf.Lerp(startPitch, 0f, k), 0f, Mathf.Lerp(startRoll, 0f, k));
        }
    }

    private static void SetLid(RectTransform lid, bool top, float openness)
    {
        if (lid == null) return;
        float h = 0.56f * (1f - openness);    // доля экрана, которую закрывает веко (с запасом на мягкий край)
        if (top) { lid.anchorMin = new Vector2(0f, 1f - h); lid.anchorMax = new Vector2(1f, 1f); }
        else { lid.anchorMin = new Vector2(0f, 0f); lid.anchorMax = new Vector2(1f, h); }
        lid.offsetMin = lid.offsetMax = Vector2.zero;
    }

    private void Finish()
    {
        done = true;
        ApplyAt(Duration);
        if (head != null) head.localRotation = Quaternion.identity;
        if (blurVolume != null) blurVolume.weight = 0f;
        if (topLid != null) topLid.gameObject.SetActive(false);
        if (bottomLid != null) bottomLid.gameObject.SetActive(false);
        if (look != null) look.enabled = true;
        if (movement != null) movement.enabled = true;
    }
}
