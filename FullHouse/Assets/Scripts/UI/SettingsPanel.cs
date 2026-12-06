using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Окно настроек: общее для главного меню и паузы. Строится кодом из шаблона строки (первая строка в префабе):
// вкладки «Графика / Звук / Управление / Игра», прокрутка колёсиком, «Сбросить» и «Назад».
public class SettingsPanel : MonoBehaviour
{
    public Button backButton;
    public System.Action OnBack;

    const float W = 1500f, H = 940f, Pad = 60f, RowH = 64f, RowScale = 0.76f;

    private readonly List<GameObject> pages = new List<GameObject>();
    private readonly List<TMP_Text> tabLabels = new List<TMP_Text>();
    private readonly List<Image> tabImages = new List<Image>();
    private ScrollRect scroll;
    private int tab;
    private bool built;

    void Awake()
    {
        if (backButton != null) backButton.onClick.AddListener(Close);
        Build();
    }

    public void Open()
    {
        gameObject.SetActive(true);
        ShowTab(tab);
    }

    public void Close()
    {
        gameObject.SetActive(false);
        OnBack?.Invoke();
    }

    // ---------------- разметка ----------------
    private void Build()
    {
        if (built) return; built = true;
        var rt = (RectTransform)transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -10f); rt.sizeDelta = new Vector2(W, H);
        var bg = GetComponent<Image>(); if (bg != null) { bg.color = new Color(0.035f, 0.03f, 0.028f, 1f); bg.sprite = null; }
        // затемнение всего экрана за панелью — меню и игра под настройками не мешают читать
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        dim.SetParent(transform, false); dim.SetAsFirstSibling();
        dim.anchorMin = dim.anchorMax = dim.pivot = new Vector2(0.5f, 0.5f); dim.sizeDelta = new Vector2(8000f, 8000f);
        var dimImg = dim.GetComponent<Image>(); dimImg.color = new Color(0f, 0f, 0f, 0.82f); dimImg.raycastTarget = true;
        var plate = new GameObject("Plate", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        plate.SetParent(transform, false); plate.SetSiblingIndex(1);
        plate.anchorMin = Vector2.zero; plate.anchorMax = Vector2.one; plate.offsetMin = plate.offsetMax = Vector2.zero;
        plate.GetComponent<Image>().color = new Color(0.045f, 0.038f, 0.034f, 1f);
        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Outline), typeof(Image)).GetComponent<RectTransform>();
        frame.SetParent(transform, false); frame.SetSiblingIndex(2);
        frame.anchorMin = Vector2.zero; frame.anchorMax = Vector2.one; frame.offsetMin = new Vector2(6, 6); frame.offsetMax = new Vector2(-6, -6);
        var fi = frame.GetComponent<Image>(); fi.color = new Color(0, 0, 0, 0); var ol = frame.GetComponent<Outline>(); ol.effectColor = new Color(0.85f, 0.68f, 0.4f, 0.35f); ol.effectDistance = new Vector2(2, 2);
        // сукно в кожаном борте (#37): фон на 40 px больше панели с каждой стороны, Plate и Frame не нужны
        var art = MenuArt.I;
        if (art != null && art.settingsWindow != null)
        {
            if (bg != null) bg.color = new Color(0, 0, 0, 0);
            plate.offsetMin = new Vector2(-40f, -40f); plate.offsetMax = new Vector2(40f, 40f);
            MenuArt.Apply(plate.GetComponent<Image>(), art.settingsWindow);
            plate.name = "Window";
            frame.gameObject.SetActive(false);
        }

        SettingRow template = null;
        var oldRows = new List<GameObject>();
        foreach (Transform c in transform) { var r = c.GetComponent<SettingRow>(); if (r != null) { if (template == null) template = r; else oldRows.Add(c.gameObject); } }
        foreach (var o in oldRows) Destroy(o);
        if (template == null || backButton == null) { Debug.LogWarning("[Settings] нет шаблона строки"); return; }
        template.gameObject.SetActive(false);

        var title = transform.Find("Title") as RectTransform;
        if (title != null) Place(title, Pad, -24f);

        // вкладки — копии кнопки «Назад»
        string[] tabKeys = { "set.tab.graphics", "set.tab.audio", "set.tab.controls", "set.tab.game" };
        for (int i = 0; i < tabKeys.Length; i++)
        {
            int k = i;
            var b = Instantiate(backButton.gameObject, transform); b.name = "Tab_" + i;
            var brt = (RectTransform)b.transform; brt.sizeDelta = new Vector2(320f, 70f);
            Place(brt, Pad + i * 340f, -118f);
            var btn = b.GetComponent<Button>(); btn.onClick.RemoveAllListeners(); btn.onClick.AddListener(() => ShowTab(k));
            var lbl = b.GetComponentInChildren<TMP_Text>(); SetKey(lbl, tabKeys[i]); lbl.fontSizeMax = Mathf.Min(lbl.fontSize, 46f); lbl.enableAutoSizing = true; lbl.fontSizeMin = 20f;
            tabLabels.Add(lbl);
            if (art != null && art.tab != null)
            {
                var timg = b.GetComponent<Image>(); if (timg == null) timg = b.AddComponent<Image>();
                MenuArt.Apply(timg, art.tab); timg.raycastTarget = true;
                var h = b.GetComponent<MenuButtonHover>(); if (h != null) { h.slide = 0f; h.scale = 1.03f; }
                var u = b.transform.Find("Underline"); if (u != null) u.gameObject.SetActive(false);
                lbl.alignment = TextAlignmentOptions.Center;
                var lrt = lbl.rectTransform; lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = new Vector2(16, 4); lrt.offsetMax = new Vector2(-16, -4);
                tabImages.Add(timg);
            }
        }
        // разделитель под вкладками
        var line = new GameObject("TabLine", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        line.SetParent(transform, false); line.sizeDelta = new Vector2(W - 2 * Pad, 2f); Place(line, Pad, -196f);
        line.GetComponent<Image>().color = new Color(0.85f, 0.7f, 0.45f, 0.35f);
        if (art != null && art.divider != null) { line.sizeDelta = new Vector2(W - 2 * Pad, 6f); Place(line, Pad, -194f); MenuArt.Apply(line.GetComponent<Image>(), art.divider); }

        // область со строками и прокруткой
        var vp = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect)).GetComponent<RectTransform>();
        vp.SetParent(transform, false); vp.sizeDelta = new Vector2(W - 2 * Pad, H - 210f - 120f); Place(vp, Pad, -210f);
        vp.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);
        scroll = vp.GetComponent<ScrollRect>();
        scroll.horizontal = false; scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f; scroll.inertia = false; scroll.viewport = vp;
        // полоса прокрутки
        var sb = new GameObject("Scrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar)).GetComponent<RectTransform>();
        sb.SetParent(transform, false); sb.sizeDelta = new Vector2(8f, vp.sizeDelta.y); Place(sb, W - Pad + 16f, -210f);
        sb.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.06f);
        var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        handle.SetParent(sb, false); handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.offsetMin = handle.offsetMax = Vector2.zero;
        handle.GetComponent<Image>().color = new Color(0.9f, 0.75f, 0.45f, 0.6f);
        var bar = sb.GetComponent<Scrollbar>(); bar.handleRect = handle; bar.direction = Scrollbar.Direction.BottomToTop; bar.targetGraphic = handle.GetComponent<Image>();
        scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        // кнопки внизу: «Назад» слева, «Сбросить» справа
        var backRt = (RectTransform)backButton.transform; Place(backRt, Pad, -(H - 100f));
        var reset = Instantiate(backButton.gameObject, transform); reset.name = "Reset";
        var resetRt = (RectTransform)reset.transform; Place(resetRt, W - Pad - resetRt.sizeDelta.x, -(H - 100f));
        var rb = reset.GetComponent<Button>(); rb.onClick.RemoveAllListeners(); rb.onClick.AddListener(() => { GameSettings.ResetToDefaults(); });
        var rl = reset.GetComponentInChildren<TMP_Text>(); SetKey(rl, "set.reset"); rl.alignment = TextAlignmentOptions.Right;

        BuildPages(template);
        ShowTab(0);
    }

    private static void Place(RectTransform r, float x, float y)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0f, 1f); r.anchoredPosition = new Vector2(x, y);
        var hover = r.GetComponent<MenuButtonHover>(); if (hover != null) hover.Rebase();   // эффект наведения двигает кнопку от этой точки
    }

    private static void SetKey(TMP_Text t, string key)
    {
        if (t == null) return;
        var lt = t.GetComponent<LocalizedText>();
        if (lt != null) { lt.key = key; lt.Refresh(); } else t.text = Loc.T(key);
    }

    private void ShowTab(int i)
    {
        tab = i;
        for (int p = 0; p < pages.Count; p++) pages[p].SetActive(p == i);
        for (int p = 0; p < tabLabels.Count; p++)
        {
            var c = p == i ? new Color(1f, 0.8f, 0.42f) : new Color(0.62f, 0.6f, 0.56f);
            var hover = tabLabels[p].GetComponentInParent<MenuButtonHover>();
            if (hover != null) hover.SetNormalColor(c); else tabLabels[p].color = c;
        }
        var art = MenuArt.I;
        if (art != null)
            for (int p = 0; p < tabImages.Count; p++) MenuArt.Apply(tabImages[p], p == i ? art.tabSelected : art.tab);
        if (scroll != null && i < pages.Count)
        {
            scroll.content = (RectTransform)pages[i].transform;
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    // ---------------- строки ----------------
    private SettingRow templateRow;
    private RectTransform page;
    private int rowIndex;

    private void NewPage(string name)
    {
        var g = new GameObject(name, typeof(RectTransform)); g.transform.SetParent(scroll.viewport, false);
        page = (RectTransform)g.transform; page.anchorMin = page.anchorMax = new Vector2(0f, 1f); page.pivot = new Vector2(0f, 1f);
        page.anchoredPosition = Vector2.zero; rowIndex = 0;
        pages.Add(g);
    }

    private void Row(string key, System.Func<string> get, System.Action<int> change, bool graphics = true, System.Func<bool> enabled = null)
    {
        var g = Instantiate(templateRow.gameObject, page); g.SetActive(true); g.name = "Row_" + key;
        var r = (RectTransform)g.transform; Place(r, 20f, -rowIndex * RowH); r.localScale = Vector3.one * RowScale;
        var row = g.GetComponent<SettingRow>();
        Widen(row);
        row.Setup(key, get, d => { change(d); GameSettings.Commit(graphics); }, enabled);
        rowIndex++;
        page.sizeDelta = new Vector2(W - 2 * Pad, rowIndex * RowH + 10f);
    }

    // В шаблоне строки колонка названий узкая (длинные русские «Вертикальная синхронизация» налезали на стрелки),
    // а правая половина окна пустая: значение со стрелками уезжает вправо, название получает всю ширину до них.
    const float ValueShift = 540f, ValueExtra = 120f;
    private static void Widen(SettingRow row)
    {
        var lbl = row.label != null ? row.label : row.transform.Find("Label")?.GetComponent<TMP_Text>();
        void Move(Component c, float dx)
        {
            if (c == null) return;
            ((RectTransform)c.transform).anchoredPosition += new Vector2(dx, 0f);
            var h = c.GetComponent<MenuButtonHover>(); if (h != null) h.Rebase();   // иначе эффект наведения вернёт стрелку назад
        }
        Move(row.left, ValueShift);
        Move(row.value, ValueShift + ValueExtra * 0.5f);
        Move(row.right, ValueShift + ValueExtra);
        if (row.value != null)
        {
            var v = row.value.rectTransform; v.sizeDelta += new Vector2(ValueExtra, 0f);
            row.value.enableAutoSizing = true; row.value.fontSizeMax = row.value.fontSize; row.value.fontSizeMin = row.value.fontSize * 0.7f;
            row.value.textWrappingMode = TextWrappingModes.NoWrap;
        }
        if (lbl != null)
        {
            lbl.rectTransform.sizeDelta += new Vector2(ValueShift, 0f);
            lbl.enableAutoSizing = true; lbl.fontSizeMax = lbl.fontSize; lbl.fontSizeMin = lbl.fontSize * 0.7f;
            lbl.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private static string L(string k) => Loc.T(k);
    private static string OnOff(bool b) => L(b ? "common.on" : "common.off");
    private static int Cycle(int v, int n, int d) => ((v + d) % n + n) % n;
    private static int Step(int v, int n, int d) => Mathf.Clamp(v + d, 0, n - 1);
    private static string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
    private static float StepF(float v, float step, float min, float max, int d) => Mathf.Clamp(Mathf.Round((v + d * step) / step) * step, min, max);
    private static void Custom() { GameSettings.Preset = GameSettings.PresetCustom; }

    private void BuildPages(SettingRow tpl)
    {
        templateRow = tpl;
        string[] levels = { "set.level.low", "set.level.medium", "set.level.high", "set.level.ultra" };

        // --- Графика ---
        NewPage("Page_Graphics");
        Row("set.displayMode", () => L(new[] { "set.mode.fullscreen", "set.mode.borderless", "set.mode.windowed" }[(int)GameSettings.DisplayMode]),
            d => GameSettings.DisplayMode = (GameSettings.DisplayModeKind)Cycle((int)GameSettings.DisplayMode, 3, d));
        Row("set.resolution", () =>
            {
                var list = GameSettings.Resolutions(); var cur = CurrentRes(list);
                return cur.x + " × " + cur.y;
            },
            d =>
            {
                var list = GameSettings.Resolutions(); int i = list.IndexOf(CurrentRes(list));
                var n = list[Mathf.Clamp(i - d, 0, list.Count - 1)];   // «вправо» — больше
                GameSettings.ResolutionWidth = n.x; GameSettings.ResolutionHeight = n.y;
            }, true, () => GameSettings.DisplayMode != GameSettings.DisplayModeKind.Borderless);
        Row("set.vsync", () => OnOff(GameSettings.VSync), d => GameSettings.VSync = !GameSettings.VSync);
        Row("set.fps", () => GameSettings.FpsOptions[GameSettings.FpsIndex] > 0 ? GameSettings.FpsOptions[GameSettings.FpsIndex].ToString() : L("set.unlimited"),
            d => GameSettings.FpsIndex = Step(GameSettings.FpsIndex, GameSettings.FpsOptions.Length, d), true, () => !GameSettings.VSync);
        Row("set.preset", () => GameSettings.Preset == GameSettings.PresetCustom ? L("set.preset.custom") : L(levels[GameSettings.Preset]),
            d => GameSettings.ApplyPreset(GameSettings.Preset == GameSettings.PresetCustom ? (d > 0 ? GameSettings.PresetHigh : GameSettings.PresetMedium) : Step(GameSettings.Preset, 4, d)));
        Row("set.renderScale", () => Pct(GameSettings.RenderScale),
            d => { int i = System.Array.IndexOf(GameSettings.RenderScaleOptions, GameSettings.RenderScale); if (i < 0) i = 5; GameSettings.RenderScale = GameSettings.RenderScaleOptions[Step(i, GameSettings.RenderScaleOptions.Length, d)]; Custom(); });
        Row("set.aa", () => new[] { L("common.off"), "FXAA", "SMAA", "MSAA 2x", "MSAA 4x", "MSAA 8x" }[(int)GameSettings.AntiAliasing],
            d => { GameSettings.AntiAliasing = (GameSettings.AAKind)Step((int)GameSettings.AntiAliasing, 6, d); Custom(); });
        Row("set.shadows", () => GameSettings.Shadows == 0 ? L("common.off") : L(levels[GameSettings.Shadows - 1]),
            d => { GameSettings.Shadows = Step(GameSettings.Shadows, 4, d); Custom(); });
        Row("set.textures", () => L(new[] { "set.level.high", "set.level.medium", "set.level.low" }[GameSettings.Textures]),
            d => { GameSettings.Textures = Step(GameSettings.Textures, 3, -d); Custom(); });
        Row("set.aniso", () => OnOff(GameSettings.Anisotropic), d => { GameSettings.Anisotropic = !GameSettings.Anisotropic; Custom(); });
        Row("set.bloom", () => OnOff(GameSettings.Bloom), d => { GameSettings.Bloom = !GameSettings.Bloom; Custom(); });
        Row("set.grain", () => OnOff(GameSettings.FilmGrain), d => { GameSettings.FilmGrain = !GameSettings.FilmGrain; Custom(); });
        Row("set.brightness", () => (GameSettings.Brightness > 0.001f ? "+" : "") + Mathf.RoundToInt(GameSettings.Brightness * 100f) + "%",
            d => GameSettings.Brightness = StepF(GameSettings.Brightness, 0.1f, -1f, 1f, d));
        Row("set.fov", () => GameSettings.Fov + "°",
            d => { int i = System.Array.IndexOf(GameSettings.FovOptions, GameSettings.Fov); if (i < 0) i = 1; GameSettings.Fov = GameSettings.FovOptions[Step(i, GameSettings.FovOptions.Length, d)]; });

        // --- Звук ---
        NewPage("Page_Audio");
        Row("set.vol.master", () => Pct(GameSettings.Volume), d => GameSettings.Volume = StepF(GameSettings.Volume, 0.05f, 0f, 1f, d), false);
        Row("set.vol.music", () => Pct(GameSettings.MusicVolume), d => { GameSettings.MusicVolume = StepF(GameSettings.MusicVolume, 0.05f, 0f, 1f, d); Sfx.Preview(Sfx.Group.Music); }, false);
        Row("set.vol.sfx", () => Pct(GameSettings.EffectsVolume), d => { GameSettings.EffectsVolume = StepF(GameSettings.EffectsVolume, 0.05f, 0f, 1f, d); Sfx.Preview(Sfx.Group.Effects); }, false);
        Row("set.vol.amb", () => Pct(GameSettings.AmbienceVolume), d => { GameSettings.AmbienceVolume = StepF(GameSettings.AmbienceVolume, 0.05f, 0f, 1f, d); Sfx.Preview(Sfx.Group.Ambience); }, false);
        Row("set.vol.ui", () => Pct(GameSettings.UIVolume), d => { GameSettings.UIVolume = StepF(GameSettings.UIVolume, 0.05f, 0f, 1f, d); Sfx.Preview(Sfx.Group.UI); }, false);

        // --- Управление ---
        NewPage("Page_Controls");
        Row("settings.sensitivity", () => GameSettings.Sensitivity.ToString("0.00"), d => GameSettings.Sensitivity = StepF(GameSettings.Sensitivity, 0.05f, 0.1f, 3f, d), false);
        Row("set.invertY", () => OnOff(GameSettings.InvertY), d => GameSettings.InvertY = !GameSettings.InvertY, false);
        Row("set.zoom", () => L(GameSettings.ZoomToggle ? "set.zoom.toggle" : "set.zoom.hold"), d => GameSettings.ZoomToggle = !GameSettings.ZoomToggle, false);

        // --- Игра ---
        NewPage("Page_Game");
        Row("settings.language", () => Loc.LanguageName(Loc.Language),
            d => { int n = System.Enum.GetValues(typeof(GameLanguage)).Length; Loc.SetLanguage((GameLanguage)Cycle((int)Loc.Language, n, d)); }, false);
        Row("set.subs", () => OnOff(GameSettings.SubtitlesOn), d => GameSettings.SubtitlesOn = !GameSettings.SubtitlesOn, false);
        Row("set.subSize", () => L(new[] { "set.size.small", "set.size.normal", "set.size.large" }[GameSettings.SubtitleSize]),
            d => GameSettings.SubtitleSize = Step(GameSettings.SubtitleSize, 3, d), false, () => GameSettings.SubtitlesOn);
        Row("set.hints", () => OnOff(GameSettings.HintsOn), d => GameSettings.HintsOn = !GameSettings.HintsOn, false);
        Row("set.crosshair", () => OnOff(GameSettings.CrosshairOn), d => GameSettings.CrosshairOn = !GameSettings.CrosshairOn, false);
        Row("set.showFps", () => OnOff(GameSettings.ShowFps), d => GameSettings.ShowFps = !GameSettings.ShowFps, false);
    }

    private static Vector2Int CurrentRes(List<Vector2Int> list)
    {
        if (GameSettings.ResolutionWidth > 0)
        {
            var want = new Vector2Int(GameSettings.ResolutionWidth, GameSettings.ResolutionHeight);
            if (list.Contains(want)) return want;
        }
        return new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
    }
}
