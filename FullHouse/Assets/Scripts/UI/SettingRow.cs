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
    }
}
