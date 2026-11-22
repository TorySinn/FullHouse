using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// Главное меню: New game / Settings / Exit.
public class MainMenuController : MonoBehaviour
{
    [Header("Сцена первой локации")]
    public string gameSceneName = "Intro";   // катсцена, она сама грузит первую комнату

    [Header("Кнопки")]
    public Button newGameButton;
    public Button settingsButton;
    public Button exitButton;

    [Header("Окна")]
    public CanvasGroup mainGroup;      // название + кнопки
    public SettingsPanel settingsPanel;

    private bool starting;

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        newGameButton.onClick.AddListener(NewGame);
        settingsButton.onClick.AddListener(OpenSettings);
        exitButton.onClick.AddListener(Exit);

        settingsPanel.OnBack = () => ShowMain(true);
        settingsPanel.gameObject.SetActive(false);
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

    private void NewGame()
    {
        if (starting) return;
        starting = true;
        GameProgress.NewGame(); // новая игра — карты в руке сбрасываются
        // Меню → катсцена Intro (IntroCutscene) → первая комната.
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(gameSceneName));
        else SceneManager.LoadScene(gameSceneName);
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
