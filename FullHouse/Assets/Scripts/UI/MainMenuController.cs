using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Главное меню: Играть (ячейки сохранений) / Settings / Exit.
public class MainMenuController : MonoBehaviour
{
    [Header("Сцена первой локации")]
    public string gameSceneName = "Intro";   // катсцена, она сама грузит первую комнату

    [Header("Кнопки")]
    public Button newGameButton;             // «Играть» — открывает ячейки сохранений
    public Button settingsButton;
    public Button exitButton;

    [Header("Окна")]
    public CanvasGroup mainGroup;      // название + кнопки
    public SettingsPanel settingsPanel;

    private SaveSlotsPanel slotsPanel;
    private bool starting;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        newGameButton.onClick.AddListener(OpenSlots);
        settingsButton.onClick.AddListener(OpenSettings);
        exitButton.onClick.AddListener(Exit);

        settingsPanel.OnBack = () => ShowMain(true);
        settingsPanel.gameObject.SetActive(false);

        var label = newGameButton.GetComponentInChildren<TMPro.TMP_Text>();
        slotsPanel = SaveSlotsPanel.Create(settingsPanel.transform.parent, label != null ? label.font : null);
        slotsPanel.OnBack = () => ShowMain(true);
        slotsPanel.OnPick = Play;
        ShowMain(true);
    }

    private void ShowMain(bool show)
    {
        mainGroup.alpha = show ? 1f : 0f;
        mainGroup.interactable = show;
        mainGroup.blocksRaycasts = show;
    }

    private void OpenSettings()
    {
        ShowMain(false);
        settingsPanel.Open();
    }

    private void OpenSlots()
    {
        ShowMain(false);
        slotsPanel.Open();
    }

    // Пустая ячейка — новая игра (катсцена → камера), занятая — комната, где остановились.
    private void Play(int slot)
    {
        if (starting) return;
        starting = true;
        string scene = SaveSystem.Begin(slot, gameSceneName);
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(scene));
        else SceneManager.LoadScene(scene);
    }

    private void Exit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
