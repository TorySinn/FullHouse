using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Строка настроек вида «Название   ‹ значение ›». Стрелки меняют значение.
public enum SettingKind { Sensitivity, Volume, Fullscreen, Quality, Language }

public class SettingRow : MonoBehaviour
{
    public SettingKind kind;
    public Button left;
    public Button right;
    public TMP_Text value;

    void Awake()
    {
        if (left != null) left.onClick.AddListener(() => Change(-1));
        if (right != null) right.onClick.AddListener(() => Change(1));
    }

    void OnEnable()
    {
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        Loc.Changed -= Refresh;
    }

    private void Change(int dir)
    {
        switch (kind)
        {
            case SettingKind.Sensitivity:
                GameSettings.SetSensitivity(Mathf.Round((GameSettings.Sensitivity + dir * 0.1f) * 10f) / 10f);
                break;
            case SettingKind.Volume:
                GameSettings.SetVolume(Mathf.Round((GameSettings.Volume + dir * 0.1f) * 10f) / 10f);
                break;
            case SettingKind.Fullscreen:
                GameSettings.SetFullscreen(!GameSettings.Fullscreen);
                break;
            case SettingKind.Quality:
                int n = QualitySettings.names.Length;
                GameSettings.SetQuality(((GameSettings.Quality + dir) % n + n) % n);
                break;
            case SettingKind.Language:
                int count = System.Enum.GetValues(typeof(GameLanguage)).Length;
                GameSettings.SetLanguage((GameLanguage)((((int)Loc.Language + dir) % count + count) % count));
                break;
        }
        Refresh();
    }

    // Внутренние имена уровней качества из шаблона URP («Mobile», «PC») игроку непонятны —
    // показываем их как «Низкая» / «Высокая».
    private static string QualityLabel(int level)
    {
        level = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
        string name = QualitySettings.names[level];
        if (name == "Mobile") return Loc.T("quality.low");
        if (name == "PC") return Loc.T("quality.high");
        return name;
    }

    public void Refresh()
    {
        if (value == null) return;
        switch (kind)
        {
            case SettingKind.Sensitivity: value.text = GameSettings.Sensitivity.ToString("0.0"); break;
            case SettingKind.Volume: value.text = Mathf.RoundToInt(GameSettings.Volume * 100f) + "%"; break;
            case SettingKind.Fullscreen: value.text = Loc.T(GameSettings.Fullscreen ? "common.on" : "common.off"); break;
            case SettingKind.Quality: value.text = QualityLabel(GameSettings.Quality); break;
            case SettingKind.Language: value.text = Loc.LanguageName(Loc.Language); break;
        }
    }
}
