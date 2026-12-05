using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Сохранения «как в Hollow Knight»: 4 ячейки, выбираются в главном меню.
// Автосохранение — при входе в каждую комнату (как скамейка): комната, карты в руке, время игры.
// Загадки внутри комнаты не сохраняются — они и так каждый раз новые (реиграбельность).
// Файлы: <persistentDataPath>/save1.json … save4.json.
public static class SaveSystem
{
    public const int Slots = 4;
    public const string FirstRoom = "SampleScene";
    public static readonly string[] Rooms = { "SampleScene", "Room2_Casino", "Room3_Backroom", "Room4_Apartment", "Room5_Exit" };

    [Serializable]
    public class Data
    {
        public string scene = FirstRoom;
        public string[] cards = new string[0];
        public float playTime;
        public string savedAt = "";     // ISO-дата последнего сохранения
        public bool completed;          // игра пройдена (финал досмотрен)
    }

    // Ячейка текущей игры; −1 — игра запущена не из меню (Tools → Играть с…), тогда ничего не пишем.
    public static int Current { get; private set; } = -1;
    public static float PlayTime;
    private static string currentScene = FirstRoom;
    private static bool completed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Current = -1; PlayTime = 0f; currentScene = FirstRoom; completed = false; roomEntryCards = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        var go = new GameObject("SaveSystemClock") { hideFlags = HideFlags.HideAndDontSave };
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<Clock>();
    }

    public static bool IsRoom(string scene) => Array.IndexOf(Rooms, scene) >= 0;

    private static string PathOf(int slot) => Path.Combine(Application.persistentDataPath, "save" + (slot + 1) + ".json");

    public static Data Load(int slot)
    {
        try
        {
            var p = PathOf(slot);
            if (!File.Exists(p)) return null;
            var d = JsonUtility.FromJson<Data>(File.ReadAllText(p));
            return d != null && IsRoom(d.scene) ? d : null;
        }
        catch (Exception e) { Debug.LogWarning("[Save] не прочитать ячейку " + (slot + 1) + ": " + e.Message); return null; }
    }

    public static void Delete(int slot)
    {
        try { var p = PathOf(slot); if (File.Exists(p)) File.Delete(p); }
        catch (Exception e) { Debug.LogWarning("[Save] не удалить ячейку " + (slot + 1) + ": " + e.Message); }
    }

    // Пустая ячейка — новая игра (катсцена → камера), занятая — продолжение с сохранённой комнаты.
    // Возвращает сцену, которую надо загрузить.
    public static string Begin(int slot, string introScene)
    {
        Current = slot;
        var d = Load(slot);
        if (d == null)
        {
            GameProgress.NewGame();
            PlayTime = 0f;
            currentScene = FirstRoom;
            completed = false;
            Write();                       // ячейка сразу занята: «Камера, 0:00»
            return introScene;
        }
        GameProgress.LoadCards(d.cards);
        PlayTime = d.playTime;
        currentScene = d.scene;
        completed = d.completed;
        return d.scene;
    }

    // ---------- «Начать комнату заново» (пауза) ----------
    // Карты в руке на входе в комнату: при перезапуске карта этой комнаты, если уже взята, возвращается на место.
    private static string[] roomEntryCards;

    public static void SnapshotRoom() { roomEntryCards = GameProgress.CollectedCards.ToArray(); }

    public static void RestartRoom()
    {
        var scene = SceneManager.GetActiveScene().name;
        if (!IsRoom(scene)) return;
        if (roomEntryCards != null) GameProgress.LoadCards(roomEntryCards);
        Time.timeScale = 1f;
        AudioListener.pause = false;
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(scene));
        else SceneManager.LoadScene(scene);
    }

    // Выход в меню / из игры — дописать время, комната та же.
    public static void Touch() { if (Current >= 0) Write(); }

    // Финал досмотрен: ячейка помечается «Пройдено» (продолжение — снова комната «Выход» и финал).
    public static void Complete() { completed = true; if (Current >= 0) Write(); }

    private static void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        if (IsRoom(s.name)) SnapshotRoom();
        if (Current < 0) return;
        if (IsRoom(s.name)) { currentScene = s.name; Write(); }
    }

    private static void Write()
    {
        if (Current < 0) return;
        var d = new Data
        {
            scene = currentScene,
            cards = GameProgress.CollectedCards.ToArray(),
            playTime = PlayTime,
            savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            completed = completed
        };
        try { File.WriteAllText(PathOf(Current), JsonUtility.ToJson(d, true)); }
        catch (Exception e) { Debug.LogWarning("[Save] не записать ячейку " + (Current + 1) + ": " + e.Message); }
    }

    // «1 ч 24 мин» / «12 мин» / «< 1 мин»
    public static string FormatTime(float seconds)
    {
        int m = Mathf.FloorToInt(seconds / 60f);
        if (m < 1) return Loc.T("save.time_lt1");
        return m >= 60 ? Loc.F("save.time_hm", m / 60, m % 60) : Loc.F("save.time_m", m);
    }

    // Считает время игры (не в меню и не на паузе) и сохраняет его при выходе из приложения.
    private class Clock : MonoBehaviour
    {
        void Update()
        {
            if (Current >= 0 && Time.timeScale > 0f && SceneManager.GetActiveScene().name != "MainMenu")
                PlayTime += Time.unscaledDeltaTime;
        }
        void OnApplicationQuit() => Touch();
    }
}
