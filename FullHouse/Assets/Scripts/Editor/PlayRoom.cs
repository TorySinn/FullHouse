using UnityEditor;
using UnityEditor.SceneManagement;

// Быстрый запуск с нужной комнаты (для проверки): меню Tools → FullHouse → Играть с…
// Один клик — Play сразу с выбранной сцены. Карты предыдущих комнат выдаются автоматически.
// После выхода из Play кнопка Play снова запускает игру с главного меню, как обычно.
[InitializeOnLoad]
public static class PlayRoom
{
    private const string Key = "FullHouse.PlayRoomCards";

    static PlayRoom()
    {
        EditorApplication.playModeStateChanged += OnState;
    }

    [MenuItem("Tools/FullHouse/Играть с... Катсцены", false, 1)]
    private static void Intro() => Play("Assets/Scenes/Intro.unity", "");

    [MenuItem("Tools/FullHouse/Играть с... Комнаты 1 (камера)", false, 2)]
    private static void Room1() => Play("Assets/Scenes/SampleScene.unity", "");

    [MenuItem("Tools/FullHouse/Играть с... Комнаты 2 (казино)", false, 3)]
    private static void Room2() => Play("Assets/Scenes/Room2_Casino.unity", "KS");

    [MenuItem("Tools/FullHouse/Играть с... Комнаты 3 (задняя комната)", false, 4)]
    private static void Room3() => Play("Assets/Scenes/Room3_Backroom.unity", "KS,KH");

    [MenuItem("Tools/FullHouse/Играть с... Комнаты 4 (квартира)", false, 5)]
    private static void Room4() => Play("Assets/Scenes/Room4_Apartment.unity", "KS,KH,KD");

    [MenuItem("Tools/FullHouse/Играть с... Комнаты 5 (выход)", false, 6)]
    private static void Room5() => Play("Assets/Scenes/Room5_Exit.unity", "KS,KH,KD,7C");

    private static void Play(string scenePath, string cards)
    {
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        SessionState.SetString(Key, cards);
        EditorApplication.isPlaying = true;
    }

    private static void OnState(PlayModeStateChange s)
    {
        if (s == PlayModeStateChange.EnteredPlayMode)
        {
            var cards = SessionState.GetString(Key, "");
            foreach (var c in cards.Split(','))
                if (!string.IsNullOrEmpty(c)) GameProgress.AddCard(c);
            SaveSystem.SnapshotRoom();   // «Начать комнату заново» вернёт именно эти карты
            SessionState.EraseString(Key);
        }
        else if (s == PlayModeStateChange.EnteredEditMode)
        {
            // вернуть обычный запуск с меню (или как настроено в Play From Main Menu)
            bool fromMenu = EditorPrefs.GetBool("FullHouse.PlayFromMainMenu", true);
            EditorSceneManager.playModeStartScene = fromMenu ? AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/MainMenu.unity") : null;
        }
    }
}
