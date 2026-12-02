using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Настройки игры: хранятся в PlayerPrefs и применяются сразу (как в меню настроек больших игр).
// Графика меняет копию URP-ассета (сам файл в проекте не трогаем), эффекты — через собственный
// глобальный Volume с высоким приоритетом, камера — через GraphicsApplier после загрузки сцены.
public static class GameSettings
{
    // ---------------- значения ----------------
    public enum DisplayModeKind { Fullscreen = 0, Borderless = 1, Windowed = 2 }
    public enum AAKind { Off = 0, FXAA = 1, SMAA = 2, MSAA2 = 3, MSAA4 = 4, MSAA8 = 5 }

    public static readonly int[] FpsOptions = { 30, 60, 75, 90, 120, 144, 165, 240, 0 };          // 0 — без ограничения
    public static readonly float[] RenderScaleOptions = { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f };
    public static readonly int[] FovOptions = { 55, 60, 65, 70, 75, 80, 85, 90, 95, 100 };

    public const int PresetLow = 0, PresetMedium = 1, PresetHigh = 2, PresetUltra = 3, PresetCustom = 4;

    // графика
    public static DisplayModeKind DisplayMode = DisplayModeKind.Borderless;
    public static int ResolutionWidth, ResolutionHeight;   // 0 — родное разрешение монитора
    public static bool VSync = true;
    public static int FpsIndex = 5;                        // 144
    public static int Preset = PresetHigh;
    public static float RenderScale = 1f;
    public static AAKind AntiAliasing = AAKind.MSAA4;
    public static int Shadows = 2;                         // 0 выкл, 1 низкие, 2 средние, 3 высокие
    public static int Textures = 0;                        // 0 высокое, 1 среднее, 2 низкое
    public static bool Anisotropic = true;
    public static bool Bloom = true;
    public static bool FilmGrain = true;
    public static float Brightness = 0f;                   // −1..1
    public static int Fov = 60;
    // звук
    public static float Volume = 1f, MusicVolume = 0.8f, EffectsVolume = 1f, AmbienceVolume = 1f, UIVolume = 0.8f;
    // управление
    public static float Sensitivity = 1f;
    public static bool InvertY = false;
    public static bool ZoomToggle = false;
    // игра / интерфейс
    public static bool SubtitlesOn = true;
    public static int SubtitleSize = 1;                    // 0 мелкие, 1 обычные, 2 крупные
    public static bool HintsOn = true;
    public static bool CrosshairOn = true;
    public static bool ShowFps = false;
    public static GameLanguage Language => Loc.Language;

    public static event System.Action Changed;
    public static event System.Action AudioChanged;

    private static bool loaded;

    // ---------------- загрузка / сохранение ----------------
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Load()
    {
        DisplayMode = (DisplayModeKind)PlayerPrefs.GetInt("set.displayMode", (int)DisplayModeKind.Borderless);
        ResolutionWidth = PlayerPrefs.GetInt("set.resW", 0); ResolutionHeight = PlayerPrefs.GetInt("set.resH", 0);
        VSync = PlayerPrefs.GetInt("set.vsync", 1) == 1;
        FpsIndex = Mathf.Clamp(PlayerPrefs.GetInt("set.fps", 5), 0, FpsOptions.Length - 1);
        Preset = PlayerPrefs.GetInt("set.preset", PresetHigh);
        RenderScale = PlayerPrefs.GetFloat("set.renderScale", 1f);
        AntiAliasing = (AAKind)PlayerPrefs.GetInt("set.aa", (int)AAKind.MSAA4);
        Shadows = PlayerPrefs.GetInt("set.shadows", 2);
        Textures = PlayerPrefs.GetInt("set.textures", 0);
        Anisotropic = PlayerPrefs.GetInt("set.aniso", 1) == 1;
        Bloom = PlayerPrefs.GetInt("set.bloom", 1) == 1;
        FilmGrain = PlayerPrefs.GetInt("set.grain", 1) == 1;
        Brightness = PlayerPrefs.GetFloat("set.brightness", 0f);
        Fov = PlayerPrefs.GetInt("set.fov", 60);
        Volume = PlayerPrefs.GetFloat("settings.volume", 1f);
        MusicVolume = PlayerPrefs.GetFloat("set.vol.music", 0.8f);
        EffectsVolume = PlayerPrefs.GetFloat("set.vol.sfx", 1f);
        AmbienceVolume = PlayerPrefs.GetFloat("set.vol.amb", 1f);
        UIVolume = PlayerPrefs.GetFloat("set.vol.ui", 0.8f);
        Sensitivity = PlayerPrefs.GetFloat("settings.sensitivity", 1f);
        InvertY = PlayerPrefs.GetInt("set.invertY", 0) == 1;
        ZoomToggle = PlayerPrefs.GetInt("set.zoomToggle", 0) == 1;
        SubtitlesOn = PlayerPrefs.GetInt("set.subs", 1) == 1;
        SubtitleSize = PlayerPrefs.GetInt("set.subSize", 1);
        HintsOn = PlayerPrefs.GetInt("set.hints", 1) == 1;
        CrosshairOn = PlayerPrefs.GetInt("set.crosshair", 1) == 1;
        ShowFps = PlayerPrefs.GetInt("set.showFps", 0) == 1;
        Loc.SetLanguage((GameLanguage)PlayerPrefs.GetInt("settings.language", (int)GameLanguage.English));
        loaded = true;
        GraphicsApplier.Ensure();
        ApplyAll();
    }

    public static void Save()
    {
        PlayerPrefs.SetInt("set.displayMode", (int)DisplayMode);
        PlayerPrefs.SetInt("set.resW", ResolutionWidth); PlayerPrefs.SetInt("set.resH", ResolutionHeight);
        PlayerPrefs.SetInt("set.vsync", VSync ? 1 : 0);
        PlayerPrefs.SetInt("set.fps", FpsIndex);
        PlayerPrefs.SetInt("set.preset", Preset);
        PlayerPrefs.SetFloat("set.renderScale", RenderScale);
        PlayerPrefs.SetInt("set.aa", (int)AntiAliasing);
        PlayerPrefs.SetInt("set.shadows", Shadows);
        PlayerPrefs.SetInt("set.textures", Textures);
        PlayerPrefs.SetInt("set.aniso", Anisotropic ? 1 : 0);
        PlayerPrefs.SetInt("set.bloom", Bloom ? 1 : 0);
        PlayerPrefs.SetInt("set.grain", FilmGrain ? 1 : 0);
        PlayerPrefs.SetFloat("set.brightness", Brightness);
        PlayerPrefs.SetInt("set.fov", Fov);
        PlayerPrefs.SetFloat("settings.volume", Volume);
        PlayerPrefs.SetFloat("set.vol.music", MusicVolume);
        PlayerPrefs.SetFloat("set.vol.sfx", EffectsVolume);
        PlayerPrefs.SetFloat("set.vol.amb", AmbienceVolume);
        PlayerPrefs.SetFloat("set.vol.ui", UIVolume);
        PlayerPrefs.SetFloat("settings.sensitivity", Sensitivity);
        PlayerPrefs.SetInt("set.invertY", InvertY ? 1 : 0);
        PlayerPrefs.SetInt("set.zoomToggle", ZoomToggle ? 1 : 0);
        PlayerPrefs.SetInt("set.subs", SubtitlesOn ? 1 : 0);
        PlayerPrefs.SetInt("set.subSize", SubtitleSize);
        PlayerPrefs.SetInt("set.hints", HintsOn ? 1 : 0);
        PlayerPrefs.SetInt("set.crosshair", CrosshairOn ? 1 : 0);
        PlayerPrefs.SetInt("set.showFps", ShowFps ? 1 : 0);
        PlayerPrefs.SetInt("settings.language", (int)Loc.Language);
        PlayerPrefs.Save();
    }

    private static void EnsureLoaded() { if (!loaded) Load(); }

    // Вызывать после любой правки полей выше.
    public static void Commit(bool graphics = true)
    {
        EnsureLoaded();
        Save();
        if (graphics) ApplyAll(); else ApplyAudio();
        Changed?.Invoke();
    }

    // ---------------- пресеты графики ----------------
    public static void ApplyPreset(int p)
    {
        Preset = p;
        switch (p)
        {
            case PresetLow: RenderScale = 0.7f; AntiAliasing = AAKind.FXAA; Shadows = 1; Textures = 2; Anisotropic = false; Bloom = false; FilmGrain = false; break;
            case PresetMedium: RenderScale = 0.9f; AntiAliasing = AAKind.SMAA; Shadows = 2; Textures = 1; Anisotropic = true; Bloom = true; FilmGrain = true; break;
            case PresetHigh: RenderScale = 1f; AntiAliasing = AAKind.MSAA4; Shadows = 2; Textures = 0; Anisotropic = true; Bloom = true; FilmGrain = true; break;
            case PresetUltra: RenderScale = 1f; AntiAliasing = AAKind.MSAA8; Shadows = 3; Textures = 0; Anisotropic = true; Bloom = true; FilmGrain = true; break;
        }
    }

    public static void ResetToDefaults()
    {
        DisplayMode = DisplayModeKind.Borderless; ResolutionWidth = ResolutionHeight = 0; VSync = true; FpsIndex = 5;
        ApplyPreset(PresetHigh); Brightness = 0f; Fov = 60;
        Volume = 1f; MusicVolume = 0.8f; EffectsVolume = 1f; AmbienceVolume = 1f; UIVolume = 0.8f;
        Sensitivity = 1f; InvertY = false; ZoomToggle = false;
        SubtitlesOn = true; SubtitleSize = 1; HintsOn = true; CrosshairOn = true; ShowFps = false;
        Commit();
    }

    // ---------------- применение ----------------
    private static UniversalRenderPipelineAsset original, runtimeAsset;

    public static void ApplyAll()
    {
        ApplyAudio();
        ApplyScreen();
        QualitySettings.vSyncCount = VSync ? 1 : 0;
        Application.targetFrameRate = VSync ? -1 : (FpsOptions[FpsIndex] > 0 ? FpsOptions[FpsIndex] : -1);
        QualitySettings.globalTextureMipmapLimit = Mathf.Clamp(Textures, 0, 2);
        QualitySettings.anisotropicFiltering = Anisotropic ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable;
        ApplyPipeline();
        GraphicsApplier.Ensure()?.ApplyScene();
    }

    private static void ApplyAudio()
    {
        AudioListener.volume = Volume;
        AudioChanged?.Invoke();
    }

    private static void ApplyScreen()
    {
#if !UNITY_EDITOR
        var native = Screen.currentResolution;
        int w = ResolutionWidth > 0 ? ResolutionWidth : native.width, h = ResolutionHeight > 0 ? ResolutionHeight : native.height;
        var mode = DisplayMode == DisplayModeKind.Fullscreen ? FullScreenMode.ExclusiveFullScreen
                 : DisplayMode == DisplayModeKind.Borderless ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        if (DisplayMode == DisplayModeKind.Borderless) { w = native.width; h = native.height; }
        if (Screen.width != w || Screen.height != h || Screen.fullScreenMode != mode) Screen.SetResolution(w, h, mode);
#endif
    }

    // Список разрешений монитора без повторов (по убыванию).
    public static List<Vector2Int> Resolutions()
    {
        var list = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().OrderByDescending(v => v.x * 10000 + v.y).ToList();
        var native = new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
        if (!list.Contains(native)) list.Insert(0, native);
        return list;
    }

    private static void ApplyPipeline()
    {
        // копия URP-ассета: меняем её, а не файл проекта
        var current = QualitySettings.renderPipeline as UniversalRenderPipelineAsset ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
        if (current == null) return;
        if (runtimeAsset == null || current != runtimeAsset)
        {
            original = current;
            runtimeAsset = Object.Instantiate(current); runtimeAsset.name = current.name + " (runtime)";
            QualitySettings.renderPipeline = runtimeAsset;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= RestoreOnExit;
            UnityEditor.EditorApplication.playModeStateChanged += RestoreOnExit;
#endif
        }
        var a = runtimeAsset;
        a.renderScale = Mathf.Clamp(RenderScale, 0.5f, 1f);
        a.upscalingFilter = UpscalingFilterSelection.FSR;
        a.msaaSampleCount = AntiAliasing == AAKind.MSAA2 ? 2 : AntiAliasing == AAKind.MSAA4 ? 4 : AntiAliasing == AAKind.MSAA8 ? 8 : 1;
        bool on = Shadows > 0;
        Field(a, "m_MainLightShadowsSupported", on);
        Field(a, "m_AdditionalLightShadowsSupported", on);
        Field(a, "m_SoftShadowsSupported", Shadows >= 2);
        switch (Shadows)
        {
            case 0: a.shadowDistance = 0f; break;
            case 1: a.shadowDistance = 15f; a.shadowCascadeCount = 1; a.mainLightShadowmapResolution = 1024; a.additionalLightsShadowmapResolution = 1024; break;
            case 2: a.shadowDistance = 30f; a.shadowCascadeCount = 2; a.mainLightShadowmapResolution = 2048; a.additionalLightsShadowmapResolution = 2048; break;
            default: a.shadowDistance = 50f; a.shadowCascadeCount = 4; a.mainLightShadowmapResolution = 4096; a.additionalLightsShadowmapResolution = 4096; break;
        }
    }

    // У URP часть настроек теней только для чтения — ставим во внутреннее поле копии ассета.
    private static void Field(object o, string name, bool value)
    {
        var f = o.GetType().GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f != null) f.SetValue(o, value);
    }

#if UNITY_EDITOR
    private static void RestoreOnExit(UnityEditor.PlayModeStateChange s)
    {
        if (s != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
        if (original != null) QualitySettings.renderPipeline = original;
        runtimeAsset = null;
        UnityEditor.EditorApplication.playModeStateChanged -= RestoreOnExit;
    }
#endif

    // ---------------- совместимость со старым кодом ----------------
    public static void SetSensitivity(float v) { Sensitivity = Mathf.Clamp(v, 0.1f, 3f); Commit(false); }
    public static void SetVolume(float v) { Volume = Mathf.Clamp01(v); Commit(false); }
    public static void SetLanguage(GameLanguage language) { Loc.SetLanguage(language); Commit(false); }
}

// Живёт всю игру: применяет к камере и сцене то, что нельзя задать глобально
// (сглаживание FXAA/SMAA, поле зрения, яркость, отключение блума и зерна), рисует счётчик FPS.
public class GraphicsApplier : MonoBehaviour
{
    private static GraphicsApplier instance;
    private Volume overrideVolume;
    private VolumeProfile profile;
    private Bloom bloom; private FilmGrain grain; private ColorAdjustments color;
    private float fpsSmooth;
    private GUIStyle fpsStyle;

    public static GraphicsApplier Ensure()
    {
        if (instance != null) return instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("[GraphicsApplier]");
        Object.DontDestroyOnLoad(go);
        instance = go.AddComponent<GraphicsApplier>();
        return instance;
    }

    void Awake()
    {
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        bloom = profile.Add<Bloom>(); grain = profile.Add<FilmGrain>(); color = profile.Add<ColorAdjustments>();
        overrideVolume = gameObject.AddComponent<Volume>();
        overrideVolume.isGlobal = true; overrideVolume.priority = 1000; overrideVolume.sharedProfile = profile;
        SceneManager.sceneLoaded += (s, m) => ApplyScene();
    }

    public void ApplyScene()
    {
        // сглаживание и поле зрения — на камерах сцены
        foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            var data = cam.GetComponent<UniversalAdditionalCameraData>();
            if (data != null && cam.targetTexture == null)
            {
                data.antialiasing = GameSettings.AntiAliasing == GameSettings.AAKind.FXAA ? AntialiasingMode.FastApproximateAntialiasing
                                  : GameSettings.AntiAliasing == GameSettings.AAKind.SMAA ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            var look = cam.GetComponent<CameraLookController>();
            if (look != null) look.SetBaseFov(GameSettings.Fov);
        }
        // эффекты: выключение — через нулевую силу поверх сцены
        bloom.intensity.overrideState = !GameSettings.Bloom; bloom.intensity.value = 0f;
        grain.intensity.overrideState = !GameSettings.FilmGrain; grain.intensity.value = 0f;
        // яркость — добавка к экспозиции сцены
        float baseExposure = 0f;
        foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
        {
            if (v == overrideVolume || v.sharedProfile == null || !v.isGlobal) continue;
            if (v.sharedProfile.TryGet<ColorAdjustments>(out var ca) && ca.postExposure.overrideState) baseExposure = ca.postExposure.value;
        }
        color.postExposure.overrideState = Mathf.Abs(GameSettings.Brightness) > 0.001f;
        color.postExposure.value = baseExposure + GameSettings.Brightness * 0.8f;
    }

    void Update()
    {
        if (GameSettings.ShowFps) fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
    }

    void OnGUI()
    {
        if (!GameSettings.ShowFps) return;
        if (fpsStyle == null) { fpsStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 45f), fontStyle = FontStyle.Bold }; fpsStyle.normal.textColor = new Color(0.9f, 1f, 0.6f); }
        GUI.Label(new Rect(12, 8, 200, 40), Mathf.RoundToInt(fpsSmooth) + " FPS", fpsStyle);
    }
}
