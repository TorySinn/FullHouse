using UnityEngine;

// Настройки игры: хранятся в PlayerPrefs и применяются сразу.
public static class GameSettings
{
    private const string KeySensitivity = "settings.sensitivity";
    private const string KeyVolume = "settings.volume";
    private const string KeyFullscreen = "settings.fullscreen";
    private const string KeyQuality = "settings.quality";
    private const string KeyLanguage = "settings.language";

    public static float Sensitivity { get; private set; } = 1f;   // множитель, 0.2..3
    public static float Volume { get; private set; } = 1f;        // 0..1
    public static bool Fullscreen { get; private set; } = true;
    public static int Quality { get; private set; }
    public static GameLanguage Language => Loc.Language;

    private static bool loaded;

    // Загружается автоматически при старте игры, до загрузки первой сцены.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Load()
    {
        Sensitivity = PlayerPrefs.GetFloat(KeySensitivity, 1f);
        Volume = PlayerPrefs.GetFloat(KeyVolume, 1f);
        Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, Screen.fullScreen ? 1 : 0) == 1;
        Quality = PlayerPrefs.GetInt(KeyQuality, QualitySettings.GetQualityLevel());
        Loc.SetLanguage((GameLanguage)PlayerPrefs.GetInt(KeyLanguage, (int)GameLanguage.English));
        loaded = true;
        ApplyAll();
    }

    private static void EnsureLoaded()
    {
        if (!loaded) Load();
    }

    private static void ApplyAll()
    {
        AudioListener.volume = Volume;
        if (QualitySettings.GetQualityLevel() != Quality && Quality >= 0 && Quality < QualitySettings.names.Length)
            QualitySettings.SetQualityLevel(Quality, true);
#if !UNITY_EDITOR
        ApplyScreen(Fullscreen);
#endif
    }

    // Полный экран — всегда в родном разрешении монитора (иначе картинка мыльная и «пиксельная»);
    // окно — 3/4 от экрана.
    private static void ApplyScreen(bool full)
    {
#if !UNITY_EDITOR
        var native = Screen.currentResolution;
        if (full) Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
        else Screen.SetResolution(native.width * 3 / 4, native.height * 3 / 4, FullScreenMode.Windowed);
#endif
    }

    public static void SetSensitivity(float value)
    {
        EnsureLoaded();
        Sensitivity = Mathf.Clamp(value, 0.2f, 3f);
        PlayerPrefs.SetFloat(KeySensitivity, Sensitivity);
        PlayerPrefs.Save();
    }

    public static void SetVolume(float value)
    {
        EnsureLoaded();
        Volume = Mathf.Clamp01(value);
        AudioListener.volume = Volume;
        PlayerPrefs.SetFloat(KeyVolume, Volume);
        PlayerPrefs.Save();
    }

    public static void SetFullscreen(bool value)
    {
        EnsureLoaded();
        Fullscreen = value;
        ApplyScreen(value);
        PlayerPrefs.SetInt(KeyFullscreen, value ? 1 : 0);
        PlayerPrefs.Save();
    }

    public static void SetQuality(int level)
    {
        EnsureLoaded();
        Quality = Mathf.Clamp(level, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(Quality, true);
        PlayerPrefs.SetInt(KeyQuality, Quality);
        PlayerPrefs.Save();
    }

    public static void SetLanguage(GameLanguage language)
    {
        EnsureLoaded();
        Loc.SetLanguage(language);
        PlayerPrefs.SetInt(KeyLanguage, (int)language);
        PlayerPrefs.Save();
    }
}
