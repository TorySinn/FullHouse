using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Пауза в игре. Esc (или P): если открыта панель — закрыть её, иначе пауза.
public class PauseMenu : MonoBehaviour
{
    public string mainMenuSceneName = "MainMenu";

    public GameObject root;            // затемнение + меню паузы
    public CanvasGroup buttonsGroup;   // заголовок + кнопки
    public Button resumeButton;
    public Button settingsButton;
    public Button mainMenuButton;
    public SettingsPanel settingsPanel;

    private bool paused;

    void Awake()
    {
        root.SetActive(false);
        settingsPanel.gameObject.SetActive(false);
        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(OpenSettings);
        mainMenuButton.onClick.AddListener(ToMainMenu);
        settingsPanel.OnBack = () => ShowButtons(true);
        AddRestart();
        Dress();
    }

    // «Начать комнату заново» — копия кнопки «Настройки», только в комнатах (SaveSystem.Rooms).
    // Первый клик спрашивает «Точно?», второй (в течение 3 с) перезапускает комнату с картами, как на входе.
    private Button restartButton;
    private LocalizedText restartLabel;
    private float restartArmedUntil = -1f;

    private void AddRestart()
    {
        if (settingsButton == null || !SaveSystem.IsRoom(SceneManager.GetActiveScene().name)) return;
        var go = Instantiate(settingsButton.gameObject, settingsButton.transform.parent);
        go.name = "Restart";
        go.transform.SetSiblingIndex(mainMenuButton != null ? mainMenuButton.transform.GetSiblingIndex() : go.transform.GetSiblingIndex());
        restartButton = go.GetComponent<Button>();
        restartButton.onClick.RemoveAllListeners();
        restartButton.onClick.AddListener(OnRestart);
        restartLabel = go.GetComponentInChildren<LocalizedText>(true);
        SetRestartKey("pause.restart");
        // без арта меню (старая разметка слева): встать на место «Главного меню», его — ниже
        if (MenuArt.I == null || MenuArt.I.pauseWindow == null)
        {
            var rt = (RectTransform)go.transform; var mm = (RectTransform)mainMenuButton.transform;
            rt.anchoredPosition = mm.anchoredPosition;
            mm.anchoredPosition += new Vector2(0f, -130f);
            foreach (var h in new[] { go.GetComponent<MenuButtonHover>(), mm.GetComponent<MenuButtonHover>() }) if (h != null) h.Rebase();
        }
    }

    private void SetRestartKey(string key)
    {
        if (restartLabel != null) { restartLabel.key = key; restartLabel.Refresh(); }
        else if (restartButton != null) { var t = restartButton.GetComponentInChildren<TMPro.TMP_Text>(); if (t != null) t.text = Loc.T(key); }
    }

    private void OnRestart()
    {
        if (Time.unscaledTime > restartArmedUntil)
        {
            restartArmedUntil = Time.unscaledTime + 3f;
            SetRestartKey("pause.restart_q");
            return;
        }
        restartArmedUntil = -1f;
        SaveSystem.Touch();
        SaveSystem.RestartRoom();
    }

    // Окно паузы — сукно в кожаном борте (#37): заголовок и три кнопки одним блоком по центру окна.
    private void Dress()
    {
        var art = MenuArt.I;
        if (art == null || art.pauseWindow == null || buttonsGroup == null) return;
        var group = buttonsGroup.transform;
        var win = new GameObject("Window", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        win.SetParent(group, false); win.SetAsFirstSibling();
        win.anchorMin = win.anchorMax = win.pivot = new Vector2(0.5f, 0.5f);
        win.anchoredPosition = Vector2.zero; win.sizeDelta = new Vector2(820f, 600f);   // шире: «Начать комнату заново» впритык к борту
        var wi = win.GetComponent<Image>(); MenuArt.Apply(wi, art.pauseWindow); wi.raycastTarget = false;

        var title = group.Find("Title") as RectTransform;
        if (title != null)
        {
            Center(title, restartButton != null ? 165f : 150f, new Vector2(600f, 100f));
            var t = title.GetComponent<TMPro.TMP_Text>();
            if (t != null) { t.alignment = TMPro.TextAlignmentOptions.Center; t.fontSize = 72f; t.enableAutoSizing = false; }
        }
        Button[] buttons = restartButton != null ? new[] { resumeButton, settingsButton, restartButton, mainMenuButton } : new[] { resumeButton, settingsButton, mainMenuButton };
        float top = restartButton != null ? 60f : 30f, step = restartButton != null ? 85f : 90f;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null) continue;
            var rt = (RectTransform)buttons[i].transform;
            Center(rt, top - i * step, new Vector2(660f, 80f));
            var lbl = buttons[i].GetComponentInChildren<TMPro.TMP_Text>();
            if (lbl != null)
            {
                lbl.alignment = TMPro.TextAlignmentOptions.Center; lbl.fontSize = 52f; lbl.enableAutoSizing = true; lbl.fontSizeMax = 52f; lbl.fontSizeMin = 34f;
                lbl.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                var lrt = lbl.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            }
            var h = buttons[i].GetComponent<MenuButtonHover>();
            if (h != null) { h.slide = 0f; h.Rebase(); }
            var u = rt.Find("Underline"); if (u != null) u.gameObject.SetActive(false);
        }
    }

    private static void Center(RectTransform r, float y, Vector2 size)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = new Vector2(0f, y); r.sizeDelta = size;
    }

    void Start()
    {
        InteractionInput.RegisterPanel(root);
    }

    void Update()
    {
        // Панель паузы могли закрыть общим «закрыть всё» — тогда снимаем паузу.
        if (paused && !root.activeSelf) Resume();
        if (restartArmedUntil > 0f && Time.unscaledTime > restartArmedUntil) { restartArmedUntil = -1f; SetRestartKey("pause.restart"); }

        var kb = Keyboard.current;
        if (kb == null) return;
        if (!kb.escapeKey.wasPressedThisFrame && !kb.pKey.wasPressedThisFrame) return;

        if (paused)
        {
            if (settingsPanel.gameObject.activeSelf) settingsPanel.Close();
            else Resume();
        }
        else if (InteractionInput.IsUIOpen)
        {
            InteractionInput.CloseAllPanels();
        }
        else if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
        {
            Pause();
        }
    }

    public void Pause()
    {
        paused = true;
        root.SetActive(true);
        Sfx.Play2D("ui_open");
        AudioListener.pause = true;   // мир замолкает, звуки меню играют (ignoreListenerPause)
        ShowButtons(true);
        settingsPanel.gameObject.SetActive(false);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        paused = false;
        AudioListener.pause = false;
        Sfx.Play2D("ui_close");
        root.SetActive(false);
        settingsPanel.gameObject.SetActive(false);
        Time.timeScale = 1f;
    }

    private void ShowButtons(bool show)
    {
        buttonsGroup.alpha = show ? 1f : 0f;
        buttonsGroup.interactable = show;
        buttonsGroup.blocksRaycasts = show;
    }

    private void OpenSettings()
    {
        ShowButtons(false);
        settingsPanel.Open();
    }

    private void ToMainMenu()
    {
        Time.timeScale = 1f;
        SaveSystem.Touch();   // дописать в ячейку время игры
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(mainMenuSceneName));
        else SceneManager.LoadScene(mainMenuSceneName);
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;   // выход в меню из паузы — звук не должен остаться выключенным
    }
}
