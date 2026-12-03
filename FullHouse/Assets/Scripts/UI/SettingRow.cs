using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Строка настроек вида «Название   ‹ значение ›». Стрелки (и колёсико над строкой) меняют значение.
// Что показывать и как менять — задаёт SettingsPanel через Setup.
public class SettingRow : MonoBehaviour
{
    public Button left;
    public Button right;
    public TMP_Text value;
    public TMP_Text label;

    private System.Func<string> getter;
    private System.Action<int> change;
    private System.Func<bool> enabledIf;

    public void Setup(string labelKey, System.Func<string> get, System.Action<int> onChange, System.Func<bool> enabled = null)
    {
        getter = get; change = onChange; enabledIf = enabled;
        if (label == null) label = transform.Find("Label")?.GetComponent<TMP_Text>();
        var lt = label != null ? label.GetComponent<LocalizedText>() : null;
        if (lt != null) { lt.key = labelKey; lt.Refresh(); } else if (label != null) label.text = Loc.T(labelKey);
        Refresh();
    }

    void Awake()
    {
        if (left != null) left.onClick.AddListener(() => Change(-1));
        if (right != null) right.onClick.AddListener(() => Change(1));
        var art = MenuArt.I;
        if (art != null) { Chip(left, art.arrowLeft, art.arrowLeftHover); Chip(right, art.arrowRight, art.arrowRightHover); }
    }

    // Стрелка — красная фишка (#37); под мышью — с золотой стрелкой.
    private static void Chip(Button b, Sprite normal, Sprite hover)
    {
        if (b == null || normal == null) return;
        // на самой кнопке висит текст «‹ ›» — второй Graphic туда не добавить, фишка — дочерний объект
        Image img = null;
        var t = b.GetComponent<TMP_Text>();
        if (t != null)
        {
            t.text = ""; t.raycastTarget = true;   // текст пустой, но ловит клики по всей кнопке
            var go = new GameObject("Chip", typeof(RectTransform), typeof(Image)); go.transform.SetParent(b.transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img = go.GetComponent<Image>();
        }
        else { img = b.GetComponent<Image>(); if (img == null) img = b.gameObject.AddComponent<Image>(); }
        img.sprite = normal; img.color = Color.white; img.type = Image.Type.Simple; img.preserveAspect = true; img.raycastTarget = true;
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        var st = new SpriteState { highlightedSprite = hover, pressedSprite = hover, selectedSprite = normal, disabledSprite = normal };
        b.spriteState = st;
    }

    void OnEnable()
    {
        Loc.Changed += Refresh;
        GameSettings.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
        GameSettings.Changed -= Refresh;
    }

    private void Change(int dir)
    {
        if (change == null || (enabledIf != null && !enabledIf())) return;
        change(dir);
        Refresh();
    }

    public void Refresh()
    {
        if (value == null || getter == null) return;
        bool on = enabledIf == null || enabledIf();
        value.text = on ? getter() : "—";
        var c = value.color; c.a = on ? 1f : 0.35f; value.color = c;
        if (label != null) { var lc = label.color; lc.a = on ? 1f : 0.45f; label.color = lc; }
        if (left != null) left.interactable = on;
        if (right != null) right.interactable = on;
        var art = MenuArt.I;
        if (art != null && art.arrowLeft != null)
            foreach (var b in new[] { left, right })
                if (b != null && b.targetGraphic != null) b.targetGraphic.color = new Color(1f, 1f, 1f, on ? 1f : 0.35f);
    }
}
