using UnityEditor;
using UnityEditor.SceneManagement;

// В редакторе кнопка Play всегда запускает игру с главного меню,
// какая бы сцена ни была открыта (как в собранной игре).
// Отключить: меню Tools → FullHouse → Play From Main Menu.
[InitializeOnLoad]
public static class PlayFromMainMenu
{
    private const string MenuPath = "Tools/FullHouse/Play From Main Menu";
    private const string PrefKey = "FullHouse.PlayFromMainMenu";
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";

    static PlayFromMainMenu()
    {
        EditorApplication.delayCall += Apply;
    }

    private static bool Enabled
    {
        get => EditorPrefs.GetBool(PrefKey, true);
        set => EditorPrefs.SetBool(PrefKey, value);
    }

    private static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) : null;
    }

    [MenuItem(MenuPath)]
    private static void Toggle()
    {
        Enabled = !Enabled;
        Apply();
    }

    [MenuItem(MenuPath, true)]
    private static bool ToggleValidate()
    {
        Menu.SetChecked(MenuPath, Enabled);
        return true;
    }
}
