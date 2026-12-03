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
    }

    void Start()
    {
        InteractionInput.RegisterPanel(root);
    }

    void Update()
    {
        // Панель паузы могли закрыть общим «закрыть всё» — тогда снимаем паузу.
        if (paused && !root.activeSelf) Resume();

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
