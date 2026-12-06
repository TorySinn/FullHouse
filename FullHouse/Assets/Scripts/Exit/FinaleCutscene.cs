using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Финал (docs/GameDesign.md → «Финал»). Дверь «Выход» открылась (ExitDoorLock → Arm) — за ней тёмная студия,
// горит только «ЭФИР». Герой переступает порог (triggerZ) — свет, аплодисменты, его ведёт к сцене.
// Босс говорит голосом радио, герой кладёт карты на поднос, чек на весь долг, револьвер, щелчок курка —
// темнота — выстрел в темноте — конфетти и аплодисменты. Потом герой «на полу»: стена мониторов крутит повтор,
// титры. В конце ячейка сохранения помечается «Пройдено», загружается меню.
public class FinaleCutscene : MonoBehaviour
{
    [Header("Герой")]
    public float triggerZ = 15.3f;
    public Transform standPoint;             // где герой останавливается (пол)
    public Transform bossHead;               // куда смотрит камера

    [Header("Свет и табло")]
    public Light[] studioLights;
    public Light followSpot;
    public Renderer[] glowRenderers;         // лампочки рамки задника и т.п. — зажигаются со светом
    public GameObject onAir;                 // табличка «ЭФИР» над дверью (с подсветкой)
    public Renderer onAirGlass;              // стекло табло (#52): горит вместе с надписью
    public Color onAirGlow = new Color(2.2f, 0.066f, 0.033f);
    public Renderer applauseGlass;
    public Color applauseGlow = new Color(2.2f, 0.836f, 0.088f);
    public GameObject applauseLabel;         // надпись на табло «АПЛОДИСМЕНТЫ» — мигает
    public Light applauseLight;

    [Header("Босс и реквизит")]
    public FinaleBoss boss;
    public Transform[] traySlots = new Transform[5];
    public GameObject cardTemplate;
    public float cardScale = 1f;
    public Transform check;                  // чек-«приз» на мольберте
    public Light checkSpot;
    public ParticleSystem[] confetti;

    [Header("Мониторы")]
    public Renderer[] screens;               // TV_i/Screen
    public Texture2D[] replays;              // кадры «скрытых камер» из комнат
    public Camera liveCam;                   // студийная камера — живая картинка героя
    public int[] liveScreens = { 5, 6 };

    [Header("Титры")]
    public TMP_FontAsset font;
    public TMP_FontAsset titleFont;
    public string menuScene = "MainMenu";
    public float creditsTime = 26f;

    private bool armed, started, skip;
    private PlayerMovement pm;
    private CameraLookController look;
    private Camera cam;
    private readonly List<float> lightLevels = new List<float>();
    private readonly List<Color> glowColors = new List<Color>();
    private readonly List<AudioSource> loops = new List<AudioSource>();
    private Material[] screenMats;
    private RenderTexture liveRT;

    static readonly int BaseMap = Shader.PropertyToID("_BaseMap"), EmisMap = Shader.PropertyToID("_EmissionMap"),
        EmisColor = Shader.PropertyToID("_EmissionColor"), BaseColor = Shader.PropertyToID("_BaseColor");

    void Start()
    {
        pm = FindAnyObjectByType<PlayerMovement>();
        cam = Camera.main;
        look = cam != null ? cam.GetComponent<CameraLookController>() : null;
        if (boss != null && boss.target == null && cam != null) boss.target = cam.transform;
        foreach (var l in studioLights) { lightLevels.Add(l != null ? l.intensity : 0f); if (l != null) l.enabled = false; }
        if (followSpot != null) followSpot.enabled = false;
        if (checkSpot != null) checkSpot.enabled = false;
        if (applauseLight != null) applauseLight.enabled = false;
        foreach (var r in glowRenderers)
        {
            if (r == null) { glowColors.Add(Color.black); continue; }
            glowColors.Add(r.sharedMaterial.GetColor(EmisColor));
            Glow(r, Color.black);
        }
        OnAir(false);
        Applause(false);
        if (liveCam != null) liveCam.enabled = false;
        screenMats = new Material[screens != null ? screens.Length : 0];
        for (int i = 0; i < screenMats.Length; i++) if (screens[i] != null) screenMats[i] = screens[i].material;
        if (check != null) check.gameObject.SetActive(true);
        // Пока дверь «Выход» закрыта, студию не видно, а рисовать её — почти миллион треугольников и 16 зрителей
        // со скиннингом. Прячем рендеры до Reveal (дверь начинает открываться).
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.enabled) { r.enabled = false; hidden.Add(r); }
    }

    private readonly List<Renderer> hidden = new List<Renderer>();

    public void Reveal()
    {
        foreach (var r in hidden) if (r != null) r.enabled = true;
        hidden.Clear();
    }

    void OnDestroy()
    {
        if (liveRT != null) liveRT.Release();
    }

    // Дверь «Выход» открылась.
    public void Arm()
    {
        if (armed) return;
        armed = true;
        Reveal();
        OnAir(true);
        Sfx.Play("light_on", onAir != null ? onAir.transform.position : transform.position, 0.6f);
        // на мониторах — помехи: тусклые кадры
        for (int i = 0; i < screenMats.Length; i++) Show(i, Replay(i), 0.25f);
        StartCoroutine(SayLater("hero.studio_dark", 2.2f));
    }

    private IEnumerator SayLater(string key, float t) { yield return new WaitForSeconds(t); if (!started) Hero.Think(key); }

    void Update()
    {
        if (started)
        {
            var k = Keyboard.current;
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) skip = true;
            return;
        }
        if (!armed || pm == null) return;
        if (pm.transform.position.z > triggerZ) { started = true; StartCoroutine(Run()); }
    }

    // ---------------- сам финал ----------------
    private IEnumerator Run()
    {
        skip = false;
        pm.isFrozen = true;
        // радио замолкает: в финале говорит сам босс, чужие реплики в очереди сбили бы субтитры
        if (RadioBroadcast.Instance != null) { RadioBroadcast.Instance.StopAllCoroutines(); RadioBroadcast.Instance.enabled = false; }
        Subtitles.Clear();
        if (look != null) { if (look.crosshair != null) look.crosshair.SetActive(false); look.enabled = false; }
        Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        var cc = pm.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
        var pause = FindAnyObjectByType<PauseMenu>(); if (pause != null) pause.enabled = false;

        // «Мотор!» — студия вспыхивает
        Sfx.Play2D("light_on", 1f, 0.8f);
        float[] seq = { 0.6f, 0f, 1f, 0.3f, 1f };
        float[] wait = { 0.1f, 0.25f, 0.08f, 0.12f, 0f };
        for (int s = 0; s < seq.Length; s++) { SetLights(seq[s]); yield return new WaitForSeconds(wait[s]); }
        if (followSpot != null) followSpot.enabled = true;
        for (int i = 0; i < screenMats.Length; i++) Show(i, Replay(i), 1f);
        StartLive();
        var crowd = Sfx.Loop("crowd", null, 0.7f); if (crowd != null) loops.Add(crowd);
        var clap = Sfx.Loop("applause", null, 2.2f); if (clap != null) loops.Add(clap);
        var blink = StartCoroutine(BlinkApplause());
        Hero.Think("hero.finale_lights");

        // героя ведёт к сцене, взгляд — на кресло
        yield return WalkTo(standPoint.position, 3.6f);
        yield return new WaitForSeconds(0.6f);
        StopCoroutine(blink); Applause(false);
        yield return FadeLoops(0.25f, 1.5f);

        yield return Line("speaker.radio", "finale.host_1", true, "Boss_Present");
        yield return Think("hero.finale_voice");
        yield return Line("speaker.boss", "finale.boss_1", true, "Boss_Talk");
        yield return Line("speaker.boss", "finale.boss_2", false);
        boss.Play("Boss_Idle", 0.5f);
        yield return LayCards();
        // босс молча берёт карты с подноса, показывает залу (аплодисменты) и кладёт обратно — потом говорит
        Sfx.Applause();
        yield return BossShowsCards();
        yield return Line("speaker.boss", "finale.boss_3", true, "Boss_Talk");
        boss.Play("Boss_Idle", 0.5f);
        yield return Think("hero.finale_debt");

        // чек на весь долг
        if (checkSpot != null) { checkSpot.enabled = true; Sfx.Play("light_on", checkSpot.transform.position, 0.6f); }
        Sfx.Applause();
        StartCoroutine(LookAtFor(check != null ? check.position : bossHead.position, 1.0f));
        yield return Line("speaker.boss", "finale.boss_4", true, "Boss_Talk");
        yield return LookAtFor(bossHead.position, 0.8f);

        // револьвер
        boss.Play("Boss_Idle", 0.5f);
        yield return FadeLoops(0f, 1.2f);
        boss.Take();
        Sfx.Play("cloth", boss.transform.position);
        StartCoroutine(Aim(1.4f));
        yield return Line("speaker.boss", "finale.boss_5", false);
        yield return Think("hero.finale_gun");
        StartCoroutine(Zoom(cam.fieldOfView * 0.7f, 3f));
        yield return Line("speaker.boss", "finale.boss_6", false);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f) { boss.cock = t; yield return null; }
        boss.cock = 1f;
        Sfx.Play("metal_click", boss.transform.position, 1.6f, 0.7f);
        yield return new WaitForSeconds(0.7f);

        // темнота. Выстрел уже в темноте.
        Blackout();
        yield return new WaitForSeconds(1.5f);
        Sfx.Play2D("gun_shot");
        yield return new WaitForSeconds(2.2f);
        Sfx.Play2D("confetti_pop");
        var clap2 = Sfx.Loop("applause", null, 2.5f); if (clap2 != null) loops.Add(clap2);
        yield return new WaitForSeconds(0.8f);
        yield return Line("speaker.boss", "finale.boss_7", false);

        // повтор на мониторах — глазами героя с пола
        yield return Aftermath();
    }

    // Реплика босса. Ждём, пока она появится на экране (предыдущая могла ещё висеть), в этот момент босс начинает
    // жест anim, и держим ход катсцены, пока реплика не уйдёт — действие и субтитр всегда совпадают.
    private IEnumerator Line(string speaker, string key, bool nod, string anim = null)
    {
        Subtitles.Say(speaker, key);
        bool live = Subtitles.Instance != null;
        for (float wait = 0f; live && wait < 8f && !Subtitles.IsCurrent(key); wait += Time.deltaTime) yield return null;
        if (anim != null && boss != null) boss.Play(anim);
        float fallback = LineTime(key);
        for (float t = 0f; live ? Subtitles.IsCurrent(key) : t < fallback; t += Time.deltaTime)
        {
            float dur = live ? t + Subtitles.Remaining : fallback;
            if (boss != null)
            {
                if (nod) boss.nod = Mathf.Abs(Mathf.Sin(t * 3.1f)) * 0.8f;
                // рот: слоги ~5 в секунду, к концу реплики закрывается
                boss.talk = t < dur - 0.6f ? Mathf.Clamp01(0.25f + 0.75f * Mathf.Abs(Mathf.Sin(t * 15f)) * Mathf.PerlinNoise(t * 3f, 0.5f) * 1.6f) : 0f;
            }
            yield return null;
        }
        if (boss != null) { boss.nod = 0f; boss.talk = 0f; }
    }

    private IEnumerator Think(string key)
    {
        Hero.Think(key);
        if (Subtitles.Instance == null) { yield return new WaitForSeconds(LineTime(key)); yield break; }
        for (float wait = 0f; wait < 8f && !Subtitles.IsCurrent(key); wait += Time.deltaTime) yield return null;
        while (Subtitles.IsCurrent(key)) yield return null;
    }

    private static float LineTime(string key) => Mathf.Max(2.4f, Loc.T(key).Length * 0.058f) + 0.5f;

    private IEnumerator WalkTo(Vector3 to, float time)
    {
        Vector3 from = pm.transform.position; to.y = from.y;
        Quaternion r0 = cam.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            pm.transform.position = Vector3.Lerp(from, to, s);
            Vector3 bob = Vector3.up * Mathf.Sin(t * time * 9f) * 0.015f * (1f - Mathf.Abs(2f * s - 1f));
            cam.transform.position += bob;
            Quaternion want = Quaternion.LookRotation(bossHead.position - cam.transform.position, Vector3.up);
            cam.transform.rotation = Quaternion.Slerp(r0, want, Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.6f)));
            yield return null;
        }
    }

    private IEnumerator LookAtFor(Vector3 p, float time)
    {
        Quaternion r0 = cam.transform.rotation, r1 = Quaternion.LookRotation(p - cam.transform.position, Vector3.up);
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { cam.transform.rotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
    }

    private IEnumerator Zoom(float fov, float time)
    {
        float f0 = cam.fieldOfView;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { cam.fieldOfView = Mathf.Lerp(f0, fov, Mathf.SmoothStep(0f, 1f, t)); yield return null; }
    }

    private IEnumerator Aim(float time)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / time) { boss.aim = Mathf.SmoothStep(0f, 1f, t); yield return null; }
        boss.aim = 1f;
    }

    // Пять карт из руки героя ложатся веером на поднос.
    private IEnumerator LayCards()
    {
        string[] ids = { "KS", "KH", "KD", "7C", "7H" };
        for (int i = 0; i < ids.Length && i < traySlots.Length; i++)
        {
            if (cardTemplate == null || traySlots[i] == null) break;
            var c = Instantiate(cardTemplate);
            c.SetActive(true);
            foreach (var cp in c.GetComponentsInChildren<CardPickup>()) Destroy(cp);
            foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
            c.transform.localScale = Vector3.one * cardScale;
            var view = c.GetComponentInChildren<PlayingCardView>(); if (view != null) view.SetCard(ids[i]);
            Vector3 p0 = cam.transform.position + cam.transform.forward * 0.45f - cam.transform.up * 0.3f;
            Quaternion q0 = Quaternion.LookRotation(cam.transform.up, -cam.transform.forward);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                c.transform.position = Vector3.Lerp(p0, traySlots[i].position, s) + Vector3.up * Mathf.Sin(Mathf.PI * s) * 0.25f;
                c.transform.rotation = Quaternion.Slerp(q0, traySlots[i].rotation, s);
                yield return null;
            }
            c.transform.SetPositionAndRotation(traySlots[i].position, traySlots[i].rotation);
            laid.Add(c.transform); laidSlots.Add(traySlots[i]);
            Sfx.Play("card_place", c.transform.position);
            yield return new WaitForSeconds(0.15f);
        }
        yield return new WaitForSeconds(0.5f);
    }

    private readonly List<Transform> laid = new List<Transform>(), laidSlots = new List<Transform>();

    // Клип Boss_TakeCards: 0–1.5 с рука тянется к подносу, 2.5–3.8 держит карты у плеча лицом к герою,
    // к 4.7 кладёт обратно. Карты едут за кистью и разворачиваются веером к камере.
    private IEnumerator BossShowsCards()
    {
        if (!boss.Animated || boss.Hand == null || laid.Count == 0) yield break;
        boss.Play("Boss_TakeCards", 0.25f);
        const float grab = 1.5f, put = 4.7f, end = 5.6f;
        Vector3 hand0 = Vector3.zero; bool inHand = false;
        for (float t = 0f; t < end; t += Time.deltaTime)
        {
            if (t >= grab && t < put)
            {
                if (!inHand) { inHand = true; hand0 = boss.Hand.position; Sfx.Play("card_place", hand0); }
                // карты собираются в веер за 0.35 с: низ веера зажат в кулаке, лица — к герою
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Min(t - grab, put - t) / 0.35f);
                Vector3 hp = boss.Hand.position, fist = boss.Fist;
                Vector3 d = (cam.transform.position - fist).normalized;
                for (int i = 0; i < laid.Count; i++)
                {
                    float k = i - (laid.Count - 1) * 0.5f;
                    Quaternion fan = Quaternion.AngleAxis(k * 17f, d) * Quaternion.LookRotation(Vector3.up, d);
                    Vector3 fp = fist + fan * Vector3.forward * 0.05f * cardScale + d * (0.012f + i * 0.0012f);
                    Vector3 carried = laidSlots[i].position + (hp - hand0);
                    laid[i].SetPositionAndRotation(Vector3.Lerp(carried, fp, w), Quaternion.Slerp(laidSlots[i].rotation, fan, w));
                }
            }
            else if (inHand)
            {
                inHand = false; Sfx.Play("card_place", laidSlots[0].position);
                for (int i = 0; i < laid.Count; i++) laid[i].SetPositionAndRotation(laidSlots[i].position, laidSlots[i].rotation);
            }
            yield return null;
        }
    }

    private IEnumerator BlinkApplause()
    {
        bool on = false;
        while (true)
        {
            on = !on;
            Applause(on);
            yield return new WaitForSeconds(on ? 0.45f : 0.25f);
        }
    }

    private IEnumerator FadeLoops(float k, float time)
    {
        var v0 = new List<float>(); foreach (var l in loops) v0.Add(l != null ? l.volume : 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            for (int i = 0; i < loops.Count; i++) if (loops[i] != null) loops[i].volume = Mathf.Lerp(v0[i], v0[i] * k, t);
            yield return null;
        }
        if (k <= 0f) { foreach (var l in loops) if (l != null) Destroy(l.gameObject); loops.Clear(); }
    }

    private void Blackout()
    {
        SetLights(0f);
        if (followSpot != null) followSpot.enabled = false;
        if (checkSpot != null) checkSpot.enabled = false;
        OnAir(false);
        for (int i = 0; i < screenMats.Length; i++) Show(i, null, 0f);
        if (liveCam != null) liveCam.enabled = false;
        foreach (var a in FindObjectsByType<AmbientSound>(FindObjectsSortMode.None)) a.gameObject.SetActive(false);
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(true);
        Sfx.Play2D("light_off", 0.8f);
    }

    // Герой на полу. Стена мониторов крутит лучшие моменты, падает конфетти, идут титры.
    private IEnumerator Aftermath()
    {
        yield return new WaitForSeconds(1.2f);
        // «эфирная» камера крупно берёт стену мониторов; стена — слева, справа место под титры
        cam.fieldOfView = 55f;
        Vector3 wall = screens != null && screens.Length > 0 && screens[0] != null ? Center() : bossHead.position;
        pm.enabled = false;                    // иначе PlayerMovement вернёт камеру на высоту глаз
        cam.transform.SetParent(null, true);
        Vector3 eye = wall + new Vector3(0.2f, -0.15f, -3.1f);
        cam.transform.position = eye;
        cam.transform.rotation = Quaternion.LookRotation(wall + Vector3.right * 1.05f - eye, Vector3.up);
        if (boss != null) boss.gameObject.SetActive(false);
        for (int i = 0; i < screenMats.Length; i++) Show(i, Replay(i), 1.5f);
        Applause(true);
        foreach (var p in confetti) if (p != null) { p.gameObject.SetActive(true); p.Play(); }
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(false);
        StartCoroutine(CycleReplays());
        StartCoroutine(Blur());

        var music = Sfx.Loop("music_ragtime", null, 0.8f, false);
        yield return Credits();
        SaveSystem.Complete();
        if (music != null) StartCoroutine(FadeOut(music, 1.2f));
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(menuScene));
        else SceneManager.LoadScene(menuScene);
    }

    private IEnumerator FadeOut(AudioSource s, float time)
    {
        float v0 = s.volume;
        for (float t = 0f; t < 1f && s != null; t += Time.deltaTime / time) { s.volume = v0 * (1f - t); yield return null; }
    }

    // камера чуть плывёт, как с рук
    private IEnumerator Blur()
    {
        Quaternion r0 = cam.transform.rotation;
        for (float t = 0f; ; t += Time.deltaTime)
        {
            cam.transform.rotation = r0 * Quaternion.Euler(Mathf.Sin(t * 0.7f) * 0.4f, Mathf.Sin(t * 0.43f) * 0.6f, Mathf.Sin(t * 0.31f) * 0.3f);
            yield return null;
        }
    }

    private IEnumerator CycleReplays()
    {
        int shift = 0;
        while (true)
        {
            yield return new WaitForSeconds(1.6f);
            shift++;
            int i = Random.Range(0, screenMats.Length);
            Show(i, Replay(i + shift * 5), 1.5f);
            Sfx.Play("board_beep", screens[i].transform.position, 0.3f);
        }
    }

    private Vector3 Center()
    {
        Vector3 c = Vector3.zero; int n = 0;
        foreach (var s in screens) if (s != null) { c += s.bounds.center; n++; }
        return n > 0 ? c / n : bossHead.position;
    }

    private IEnumerator Credits()
    {
        var canvasGo = new GameObject("Credits", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
        var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;

        // затемнение справа — на нём титры
        var shade = new GameObject("Shade", typeof(RectTransform), typeof(Image)); shade.transform.SetParent(canvasGo.transform, false);
        var srt = (RectTransform)shade.transform; srt.anchorMin = new Vector2(0.58f, 0f); srt.anchorMax = Vector2.one; srt.offsetMin = srt.offsetMax = Vector2.zero;
        var shadeImg = shade.GetComponent<Image>(); shadeImg.color = new Color(0f, 0f, 0f, 0f);

        var roll = new GameObject("Roll", typeof(RectTransform)); roll.transform.SetParent(shade.transform, false);
        var rrt = (RectTransform)roll.transform; rrt.anchorMin = rrt.anchorMax = new Vector2(0.5f, 0f); rrt.pivot = new Vector2(0.5f, 1f); rrt.sizeDelta = new Vector2(700, 10);

        float y = 0f;
        TextMeshProUGUI Add(string text, float size, Color c, FontStyles st, TMP_FontAsset f, float gap)
        {
            var go = new GameObject("Line", typeof(RectTransform)); go.transform.SetParent(roll.transform, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
            var t = go.AddComponent<TextMeshProUGUI>(); if (f != null) t.font = f;
            t.text = text; t.fontSize = size; t.color = c; t.fontStyle = st; t.alignment = TextAlignmentOptions.Top; t.raycastTarget = false;
            rt.sizeDelta = new Vector2(700, 10);
            t.ForceMeshUpdate();
            float h = t.preferredHeight; rt.sizeDelta = new Vector2(700, h);
            rt.anchoredPosition = new Vector2(0f, -y); y += h + gap;
            return t;
        }
        var gold = new Color(1f, 0.82f, 0.45f); var cream = new Color(0.95f, 0.9f, 0.8f);
        Add(Loc.T("credits.title"), 92, gold, FontStyles.Bold, titleFont != null ? titleFont : font, 10);
        Add(Loc.T("credits.season"), 36, cream, FontStyles.Italic, font, 120);
        Add(Loc.T("credits.body"), 34, cream, FontStyles.Normal, font, 140);
        Add(Loc.T("credits.thanks"), 48, gold, FontStyles.Bold, font, 0);
        rrt.sizeDelta = new Vector2(700, y);

        float startY = 0f, endY = 1080f + y * 0.5f + 540f;   // последняя строка останавливается у центра
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2f) { shadeImg.color = new Color(0f, 0f, 0f, 0.55f * t); yield return null; }
        skip = false;
        for (float t = 0f; t < creditsTime && !skip; t += Time.deltaTime)
        {
            rrt.anchoredPosition = new Vector2(0f, Mathf.Lerp(startY, Mathf.Min(endY, 540f + y), t / creditsTime));
            yield return null;
        }
        if (!skip) for (float t = 0f; t < 3f && !skip; t += Time.deltaTime) yield return null;
    }

    // ---------------- помощники ----------------
    private void SetLights(float k)
    {
        for (int i = 0; i < studioLights.Length; i++)
        {
            var l = studioLights[i]; if (l == null) continue;
            l.enabled = k > 0.01f; l.intensity = lightLevels[i] * k;
        }
        for (int i = 0; i < glowRenderers.Length; i++) if (glowRenderers[i] != null) Glow(glowRenderers[i], glowColors[i] * k);
    }

    private void OnAir(bool on)
    {
        if (onAir != null) onAir.SetActive(on);
        if (onAirGlass != null) Glow(onAirGlass, on ? onAirGlow : Color.black);
    }

    private void Applause(bool on)
    {
        if (applauseLabel != null) applauseLabel.SetActive(on);
        if (applauseLight != null) applauseLight.enabled = on;
        if (applauseGlass != null) Glow(applauseGlass, on ? applauseGlow : Color.black);
    }

    private static void Glow(Renderer r, Color c)
    {
        var mpb = new MaterialPropertyBlock(); r.GetPropertyBlock(mpb); mpb.SetColor(EmisColor, c); r.SetPropertyBlock(mpb);
    }

    private Texture Replay(int i) => replays != null && replays.Length > 0 ? replays[((i % replays.Length) + replays.Length) % replays.Length] : null;

    private void Show(int i, Texture tex, float bright)
    {
        if (i < 0 || i >= screenMats.Length || screenMats[i] == null) return;
        var m = screenMats[i];
        if (tex != null) { m.SetTexture(BaseMap, tex); m.SetTexture(EmisMap, tex); }
        m.SetColor(BaseColor, tex != null ? Color.white : Color.black);
        m.EnableKeyword("_EMISSION");
        m.SetColor(EmisColor, tex != null ? Color.white * bright : Color.black);
    }

    private void StartLive()
    {
        if (liveCam == null) return;
        if (liveRT == null) { liveRT = new RenderTexture(320, 240, 16); liveRT.Create(); }
        liveCam.targetTexture = liveRT;
        liveCam.enabled = true;
        foreach (int i in liveScreens) Show(i, liveRT, 1.1f);
    }

    // для проверки из редактора
    public void DebugStart() { Arm(); if (!started) { started = true; StartCoroutine(Run()); } }
}
