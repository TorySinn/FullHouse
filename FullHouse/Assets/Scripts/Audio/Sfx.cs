using System.Collections.Generic;
using UnityEngine;

// Звуки игры. Клипы лежат в Assets/Resources/Audio/<id>/ — в папке один или несколько вариантов,
// играется случайный (так шаги и щелчки не звучат одинаково). Громкость/высота/3D — в таблице Defs.
// Общая громкость — AudioListener.volume из настроек (GameSettings).
// Источники и лицензии звуков — Assets/Resources/Audio/CREDITS.md (всё CC0).
public static class Sfx
{
    private class Def
    {
        public float vol = 1f, pitchVar = 0.06f, minDist = 1.5f, maxDist = 18f;
        public bool ui;           // 2D и играет даже на паузе
        public Def(float v, float pv = 0.06f, float min = 1.5f, float max = 18f, bool ui = false) { vol = v; pitchVar = pv; minDist = min; maxDist = max; this.ui = ui; }
    }

    private static readonly Dictionary<string, Def> Defs = new Dictionary<string, Def>
    {
        // интерфейс
        { "ui_hover", new Def(0.25f, 0.03f, ui: true) }, { "ui_click", new Def(0.5f, 0.03f, ui: true) },
        { "ui_open", new Def(0.45f, 0.02f, ui: true) }, { "ui_close", new Def(0.4f, 0.02f, ui: true) },
        { "ui_tick", new Def(0.45f, 0.05f, ui: true) }, { "ui_error", new Def(0.5f, 0f, ui: true) },
        { "ui_confirm", new Def(0.5f, 0f, ui: true) },
        // общее
        { "paper", new Def(0.6f) }, { "card_pick", new Def(0.7f) }, { "card_place", new Def(0.6f) },
        { "step_concrete", new Def(0.14f, 0.12f, 1f, 8f) }, { "step_carpet", new Def(0.2f, 0.12f, 1f, 8f) }, { "step_hard", new Def(0.13f, 0.12f, 1f, 8f) },
        { "light_on", new Def(0.8f, 0.04f, 3f, 30f) }, { "light_off", new Def(0.7f, 0.04f, 3f, 30f) },
        { "door_creak", new Def(0.7f, 0.05f, 2f, 20f) }, { "door_open", new Def(0.75f, 0.04f, 2f, 20f) }, { "door_locked", new Def(0.6f, 0.06f, 1.5f, 15f) },
        { "latch", new Def(0.6f) }, { "metal_click", new Def(0.3f, 0.04f) }, { "metal_hit", new Def(0.7f) }, { "metal_heavy", new Def(0.8f, 0.04f, 2f, 25f) },
        { "bolt_slide", new Def(0.7f) }, { "wood_knock", new Def(0.6f) }, { "drawer", new Def(0.7f) },
        { "chime", new Def(0.4f, 0.02f, 2f, 30f) }, { "coins", new Def(0.45f) }, { "switch_lever", new Def(0.3f, 0.04f) },
        { "glass", new Def(0.55f) }, { "cloth", new Def(0.45f) }, { "chain", new Def(0.45f, 0.1f) },
        // казино
        { "chips", new Def(0.7f) }, { "chip_lay", new Def(0.7f) }, { "chips_handle", new Def(0.65f) },
        { "card_shuffle", new Def(0.6f, 0.02f) }, { "ball_drop", new Def(0.6f, 0.08f) },
        { "win_sax", new Def(0.3f, 0f, ui: true) }, { "lose_sax", new Def(0.22f, 0f, ui: true) }, { "bong", new Def(0.3f, 0f) },
        // задняя комната
        { "dice_shake", new Def(0.5f) }, { "dice_throw", new Def(0.5f) }, { "die_throw", new Def(0.5f) },
        { "reel_stop", new Def(0.3f, 0.05f) }, { "slot_lever", new Def(0.5f, 0.03f) }, { "jackpot", new Def(0.45f, 0f, 3f, 30f) },
        { "almost", new Def(0.25f, 0f) }, { "burn", new Def(0.3f, 0f, ui: true) }, { "board_beep", new Def(0.15f, 0f, 3f, 25f) },
        { "shutter", new Def(0.4f, 0.03f) }, { "gold_token", new Def(0.35f, 0f, ui: true) },
        // длинные (петли — через Loop / AmbientSound)
        { "siren", new Def(0.3f, 0f, 4f, 40f) }, { "alarm", new Def(0.3f, 0f, 4f, 40f) },
        { "applause", new Def(0.4f, 0f, ui: true) }, { "phone_ring", new Def(0.55f, 0f, 1.5f, 22f) },
        // финал
        { "gun_shot", new Def(0.9f, 0f) }, { "confetti_pop", new Def(0.6f, 0.05f) },
        { "hum_neon", new Def(0.35f, 0f) }, { "room_tone", new Def(0.3f, 0f) },
        { "reel_spin", new Def(0.15f, 0f, 1f, 6f) }, { "roulette_roll", new Def(0.5f, 0f, 1f, 10f) },
        { "clock_tick", new Def(0.45f, 0f, 1f, 9f) }, { "radio_static", new Def(0.12f, 0f, 1f, 8f) },
    };

    private static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();

    public static AudioClip[] Clips(string id)
    {
        if (!cache.TryGetValue(id, out var c)) { c = Resources.LoadAll<AudioClip>("Audio/" + id); cache[id] = c; }
        return c;
    }

    public static AudioClip Pick(string id)
    {
        var c = Clips(id);
        return c.Length == 0 ? null : c[Random.Range(0, c.Length)];
    }

    private static Def D(string id) => Defs.TryGetValue(id, out var d) ? d : new Def(0.6f);

    // Группы громкости из настроек: музыка, окружение, интерфейс, остальное — эффекты.
    public enum Group { Music, Ambience, UI, Effects }
    public static Group GroupOf(string id)
    {
        if (id.StartsWith("music_")) return Group.Music;
        if (id.StartsWith("ui_")) return Group.UI;
        if (id == "room_tone" || id == "hum_neon" || id == "clock_tick" || id == "radio_static" || id == "crowd") return Group.Ambience;
        return Group.Effects;
    }
    public static float GroupVolume(Group g) => g == Group.Music ? GameSettings.MusicVolume : g == Group.Ambience ? GameSettings.AmbienceVolume
                                            : g == Group.UI ? GameSettings.UIVolume : GameSettings.EffectsVolume;

    // Разовый звук. В точке — 3D, без точки — 2D.
    public static AudioSource Play(string id, Vector3? at = null, float volume = 1f, float pitch = 1f)
    {
        var clip = Pick(id);
        if (clip == null) { Debug.LogWarning("[Sfx] нет звука " + id); return null; }
        var d = D(id);
        var go = new GameObject("Sfx_" + id);
        var src = go.AddComponent<AudioSource>();
        Setup(src, d, at.HasValue && !d.ui);
        if (at.HasValue) go.transform.position = at.Value;
        src.clip = clip;
        src.volume = d.vol * volume * GroupVolume(GroupOf(id));
        src.pitch = pitch * (1f + Random.Range(-d.pitchVar, d.pitchVar));
        src.Play();
        Object.Destroy(go, clip.length / Mathf.Max(0.1f, Mathf.Abs(src.pitch)) + 0.2f);
        return src;
    }

    public static AudioSource Play(string id, Component at, float volume = 1f, float pitch = 1f) =>
        Play(id, at != null ? at.transform.position : (Vector3?)null, volume, pitch);

    // 2D — «везде», без точки в мире.
    public static AudioSource Play2D(string id, float volume = 1f, float pitch = 1f) => Play(id, (Vector3?)null, volume, pitch);

    // Петля, привязанная к объекту (или 2D, если parent == null). Останавливать — Destroy(source.gameObject) или Stop.
    public static AudioSource Loop(string id, Transform parent, float volume = 1f, bool randomStart = true)
    {
        var clip = Pick(id);
        if (clip == null) { Debug.LogWarning("[Sfx] нет звука " + id); return null; }
        var d = D(id);
        var go = new GameObject("Loop_" + id);
        if (parent != null) { go.transform.SetParent(parent, false); }
        var src = go.AddComponent<AudioSource>();
        Setup(src, d, parent != null && !d.ui);
        var grp = GroupOf(id);
        src.clip = clip; src.loop = true; src.volume = d.vol * volume * GroupVolume(grp);
        if (randomStart) src.time = Random.Range(0f, clip.length * 0.9f);
        src.Play();
        go.AddComponent<SfxGroupVolume>().Init(src, grp, d.vol * volume);
        return src;
    }

    private static void Setup(AudioSource s, Def d, bool spatial)
    {
        s.playOnAwake = false;
        s.spatialBlend = spatial ? 1f : 0f;
        s.rolloffMode = AudioRolloffMode.Logarithmic;
        s.minDistance = d.minDist; s.maxDistance = d.maxDist;
        s.dopplerLevel = 0f;
        s.ignoreListenerPause = d.ui;
    }

    // Пробный звук для настроек: слышно, как изменилась громкость группы (играет и на паузе).
    public static void Preview(Group g)
    {
        string id = g == Group.Music ? "chime" : g == Group.Ambience ? "clock_tick" : g == Group.UI ? "ui_tick" : "chip_lay";
        var clip = Pick(id);
        if (clip == null) return;
        var go = new GameObject("Sfx_preview");
        var src = go.AddComponent<AudioSource>();
        src.playOnAwake = false; src.spatialBlend = 0f; src.ignoreListenerPause = true;
        src.clip = clip; src.volume = D(id).vol * GroupVolume(g);
        src.Play();
        Object.Destroy(go, Mathf.Min(clip.length, 1.5f) + 0.2f);
    }

    // Аплодисменты «за стеной» после решённой загадки (признак шоу): с каждой комнатой громче и ближе.
    public static void Applause()
    {
        int room = GameProgress.CollectedCards.Count;           // 0 — камера, 1 — казино, 2 — задняя комната…
        float vol = Mathf.Lerp(0.07f, 0.4f, room / 4f);
        float cutoff = Mathf.Lerp(700f, 5000f, room / 4f);     // в первой комнате — как дождь за стеной
        var src = Loop("applause", null, vol / D("applause").vol, true);
        if (src == null) return;
        var lp = src.gameObject.AddComponent<AudioLowPassFilter>(); lp.cutoffFrequency = cutoff;
        src.gameObject.AddComponent<FadeAndDie>().Run(src, 1.2f, 2.5f + room, 2.5f);
    }
}

// Плавно поднять громкость, подержать и убрать, потом удалить объект.
public class FadeAndDie : MonoBehaviour
{
    private AudioSource src; private float fadeIn, hold, fadeOut, target, t;
    public void Run(AudioSource s, float fIn, float h, float fOut) { src = s; fadeIn = fIn; hold = h; fadeOut = fOut; target = s.volume; s.volume = 0f; }
    void Update()
    {
        if (src == null) return;
        t += Time.unscaledDeltaTime;
        if (t < fadeIn) src.volume = target * t / fadeIn;
        else if (t < fadeIn + hold) src.volume = target;
        else if (t < fadeIn + hold + fadeOut) src.volume = target * (1f - (t - fadeIn - hold) / fadeOut);
        else Destroy(gameObject);
    }
}

// Петля помнит, в какой группе громкости она играет: при смене ползунка в настройках
// громкость пересчитывается на лету (с учётом затуханий, которые меняют её сами).
public class SfxGroupVolume : MonoBehaviour
{
    private AudioSource src; private Sfx.Group group; private float applied = 1f, raw = 1f;
    public void Init(AudioSource s, Sfx.Group g, float baseVolume) { src = s; group = g; applied = Sfx.GroupVolume(g); raw = baseVolume; }
    public float Full => raw * applied;      // полная громкость петли при нынешних настройках
    void OnEnable() { GameSettings.AudioChanged += Refresh; }
    void OnDisable() { GameSettings.AudioChanged -= Refresh; }
    private void Refresh()
    {
        if (src == null) return;
        float now = Sfx.GroupVolume(group);
        // Обычно просто масштабируем — так сохраняются затухания, которые меняют громкость сами.
        // От нуля масштабировать нечего: ставим исходную громкость петли (раньше после «0 %» музыка и фон
        // оставались немыми до перезагрузки комнаты).
        src.volume = applied > 0.001f ? src.volume * now / applied : raw * now;
        applied = now;
    }
}
