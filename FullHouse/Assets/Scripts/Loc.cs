using System.Collections.Generic;

// Простая локализация: английский и русский.
// Язык выбирается в настройках и сохраняется (см. GameSettings).
public enum GameLanguage { English = 0, Russian = 1 }

public static class Loc
{
    public static GameLanguage Language { get; private set; } = GameLanguage.English;
    public static event System.Action Changed;

    // ключ -> { английский, русский }
    private static readonly Dictionary<string, string[]> table = new Dictionary<string, string[]>
    {
        // Главное меню
        { "menu.new_game",      new[] { "New game", "Новая игра" } },
        { "menu.settings",      new[] { "Settings", "Настройки" } },
        { "menu.exit",          new[] { "Exit", "Выход" } },
        // Пауза
        { "pause.title",        new[] { "Paused", "Пауза" } },
        { "pause.resume",       new[] { "Resume", "Продолжить" } },
        { "pause.main_menu",    new[] { "Main menu", "Главное меню" } },
        // Настройки
        { "settings.title",       new[] { "Settings", "Настройки" } },
        { "settings.sensitivity", new[] { "Mouse sensitivity", "Чувствительность мыши" } },
        { "settings.volume",      new[] { "Volume", "Громкость" } },
        { "settings.fullscreen",  new[] { "Fullscreen", "Полный экран" } },
        { "settings.quality",     new[] { "Graphics", "Графика" } },
        { "settings.language",    new[] { "Language", "Язык" } },
        { "settings.back",        new[] { "Back", "Назад" } },
        { "quality.low",          new[] { "Low", "Низкая" } },
        { "quality.high",         new[] { "High", "Высокая" } },
        { "common.on",           new[] { "On", "Вкл" } },
        { "common.off",           new[] { "Off", "Выкл" } },
        // Подсказки в игре
        { "hint.chained",       new[] { "Your leg is chained. You need a key…", "Нога прикована цепью. Нужен ключ…" } },
        { "hint.freed",         new[] { "The chain is off! You can walk now (WASD).", "Цепь снята! Теперь можно ходить (WASD)." } },
        { "hint.door_opened",   new[] { "The lock clicks — the door is open!", "Замок щёлкнул — дверь открыта!" } },
        { "hint.level_done",    new[] { "Location complete!", "Локация пройдена!" } },
        // Инвентарь записок
        { "inv.title",          new[] { "Notes", "Записки" } },
        { "inv.counter",        new[] { "Notes: {0} / {1}   [Tab]", "Записки: {0} / {1}   [Tab]" } },
        { "inv.empty",          new[] { "No notes yet", "Записок пока нет" } },
        { "inv.footer",         new[] { "Tab or Esc — close", "Tab или Esc — закрыть" } },
        // Записки
        { "note.cabinet",       new[] { "Note from the cabinet", "Записка из шкафа" } },
        { "note.lights",        new[] { "Note from behind the lever", "Записка из-за рычага" } },
        { "note.clock",         new[] { "Note from the clock", "Записка из часов" } },
        { "note.symbol",        new[] { "Symbol: {0}", "Символ: {0}" } },
        { "note.time",          new[] { "Time: {0}", "Время: {0}" } },
    };

    public static string T(string key)
    {
        if (string.IsNullOrEmpty(key)) return "";
        if (table.TryGetValue(key, out var v)) return v[(int)Language];
        return key;
    }

    public static string F(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    public static void SetLanguage(GameLanguage language)
    {
        if (Language == language) return;
        Language = language;
        Changed?.Invoke();
    }

    public static string LanguageName(GameLanguage language)
    {
        return language == GameLanguage.Russian ? "Русский" : "English";
    }
}
