using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Эффект наведения для текстовых кнопок меню:
// текст отъезжает вправо, теплеет, чуть увеличивается, под ним вырастает линия.
// Работает и мышью, и при выборе с клавиатуры. Не зависит от паузы (unscaled time).
public class MenuButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public TMP_Text label;
    public RectTransform underline;
    public Color normalColor = new Color(0.95f, 0.93f, 0.89f);
    public Color hoverColor = new Color(1f, 0.84f, 0.59f);
    public float slide = 18f;
    public float scale = 1.05f;
    public float speed = 12f;

    private RectTransform rt;
    private Vector2 basePos;

    // Кнопку передвинули кодом (например, вкладки настроек) — запомнить новое место.
    public void Rebase() { if (rt == null) rt = (RectTransform)transform; basePos = rt.anchoredPosition; Apply(t); }
    public void SetNormalColor(Color c) { normalColor = c; Apply(Mathf.SmoothStep(0f, 1f, t)); }
    private bool hovered;
    private float t;

    void Awake()
    {
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
        if (label == null) label = GetComponentInChildren<TMP_Text>();
        Apply(0f);
        var btn = GetComponent<Button>();
        if (btn != null) btn.onClick.AddListener(() => Sfx.Play("ui_click"));
    }

    void OnDisable()
    {
        hovered = false;
        t = 0f;
        Apply(0f);
    }

    void Update()
    {
        float target = hovered ? 1f : 0f;
        if (Mathf.Approximately(t, target)) return;
        t = Mathf.MoveTowards(t, target, Time.unscaledDeltaTime * speed);
        Apply(Mathf.SmoothStep(0f, 1f, t));
    }

    private void Apply(float k)
    {
        if (rt == null) return;
        rt.anchoredPosition = basePos + new Vector2(slide * k, 0f);
        rt.localScale = Vector3.one * Mathf.Lerp(1f, scale, k);
        if (label != null) label.color = Color.Lerp(normalColor, hoverColor, k);
        if (underline != null && label != null)
        {
            float w = label.preferredWidth;
            underline.sizeDelta = new Vector2(w * k, underline.sizeDelta.y);
            var img = underline.GetComponent<Graphic>();
            if (img != null) { var c = hoverColor; c.a = k; img.color = c; }
        }
    }

    public void OnPointerEnter(PointerEventData e) { if (!hovered) Sfx.Play("ui_hover"); hovered = true; }
    public void OnPointerExit(PointerEventData e) { hovered = false; }
    public void OnSelect(BaseEventData e) { hovered = true; }
    public void OnDeselect(BaseEventData e) { hovered = false; }
}
