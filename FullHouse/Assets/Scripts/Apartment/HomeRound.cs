using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

// Комната 4 — однушка героя. Розыгрыш при старте (реиграбельность):
// • из кандидатов (FakeProp) выбираются 5 подделок, каждой — номер штампа 1..5 и цифра 0..9;
//   код сейфа = цифры по порядку номеров;
// • тайник детства (HomeStash): телевизор / ковёр / бачок — в нём отцовский ключ;
//   где именно — написано в школьном дневнике (HomeDiary), на дневник наводит звонок «мамы» (HomePhone).
// Дальше: ключ + код → сейф (HomeSafe) → 7♣; кочерга → стена ванной (HomeBreakWall) → павильон → «ВЫХОД».
public class HomeRound : MonoBehaviour
{
    public static HomeRound Instance { get; private set; }

    [Header("Подделки")]
    public FakeProp[] candidates;
    public int fakeCount = 5;

    [Header("Тайник детства")]
    public HomeStash[] stashes;
    public ClickableNote fatherKey;          // отцовский ключ (выключен, пока не найден)
    public int forceStash = -1;              // отладка: индекс тайника

    [Header("«Солнце» мигает, как прожектор")]
    public Light sun;
    public Light[] windowGlows;
    public Vector2 flickerInterval = new Vector2(70f, 110f);

    public readonly List<FakeProp> Fakes = new List<FakeProp>();
    public HomeStash Stash { get; private set; }
    public int FoundCount { get; private set; }
    public bool StashKnown { get; private set; }   // прочитал дневник — знает, где тайник
    public bool CallDone { get; set; }

    public const string StampNoteId = "stamps";

    void Awake()
    {
        Instance = this;

        // подделки
        var pool = new List<FakeProp>(candidates);
        pool.RemoveAll(c => c == null);
        for (int i = pool.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (pool[i], pool[j]) = (pool[j], pool[i]); }
        int n = Mathf.Min(fakeCount, pool.Count);
        for (int i = 0; i < pool.Count; i++)
        {
            if (i < n) { pool[i].SetFake(true, i + 1, Random.Range(0, 10)); Fakes.Add(pool[i]); }
            else pool[i].SetFake(false, 0, 0);
        }
        Fakes.Sort((a, b) => a.Stamp.CompareTo(b.Stamp));

        // тайник
        if (stashes != null && stashes.Length > 0)
        {
            int s = forceStash >= 0 && forceStash < stashes.Length ? forceStash : Random.Range(0, stashes.Length);
            Stash = stashes[s];
            if (fatherKey != null)
            {
                fatherKey.gameObject.SetActive(false);
                Stash.PlaceKey(fatherKey);
            }
        }
        Debug.Log("[Room4] код сейфа " + Code + ", тайник " + (Stash != null ? Stash.id : "-"));
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    private bool keyReported, pokerReported;

    void Start()
    {
        if (sun != null) StartCoroutine(SunFlicker());
    }

    void Update()
    {
        if (!keyReported && Has("father_key")) { keyReported = true; OnKeyFound(); }
        if (!pokerReported && Has("poker")) { pokerReported = true; Hero.Think("hero.poker_take"); }
        if (!exitHints && GameProgress.HasCard("7C")) { exitHints = true; StartCoroutine(ExitHints()); }
    }

    private bool exitHints;

    // Карта 7♣ у героя, а выхода не видно (входная дверь — муляж). Ведём его к стене ванной: мысль, потом
    // стук из-за стены — и так, пока стена не пробита; со второго раза мысль прямо называет кочергу.
    private IEnumerator ExitHints()
    {
        var wall = FindAnyObjectByType<HomeBreakWall>();
        if (wall == null) yield break;
        yield return new WaitForSeconds(5f);
        if (wall.Broken) yield break;
        Hero.Think("hero.home_card");
        yield return new WaitForSeconds(7f);
        for (int n = 0; !wall.Broken; n++)
        {
            yield return wall.KnockFromBehind();
            if (wall.Broken) yield break;
            Hero.Think(n == 0 ? "hero.home_noise" : Has("poker") ? "hero.home_noise_poker" : "hero.home_noise_nopoker");
            yield return new WaitForSeconds(n == 0 ? 20f : 30f);
        }
    }

    public string Code
    {
        get { var sb = new StringBuilder(); foreach (var f in Fakes) sb.Append(f.Digit); return sb.ToString(); }
    }

    public int[] CodeDigits
    {
        get { var d = new int[Fakes.Count]; for (int i = 0; i < d.Length; i++) d[i] = Fakes[i].Digit; return d; }
    }

    public static bool Has(string itemId) => NoteInventory.Instance != null && NoteInventory.Instance.Has(itemId);

    public void OnFakeFound(FakeProp f)
    {
        FoundCount++;
        Sfx.Applause();
        RadioBroadcast.React("radio.react_fake_" + Mathf.Clamp(FoundCount, 1, 5));
        if (NoteInventory.Instance != null) NoteInventory.Instance.Add(StampNoteId, "note.stamps", StampNote);
        if (FoundCount == Fakes.Count) Hero.Think("hero.stamps_all");
    }

    private string StampNote()
    {
        var sb = new StringBuilder(Loc.T("note.stamps_head")).Append("\n\n");
        foreach (var f in Fakes)
            sb.Append(f.Found ? Loc.F("note.stamps_line", f.Stamp, Fakes.Count, f.Digit, Loc.T(f.nameKey))
                              : Loc.F("note.stamps_missing", f.Stamp, Fakes.Count)).Append('\n');
        if (FoundCount == Fakes.Count) sb.Append('\n').Append(Loc.T("note.stamps_done"));
        return sb.ToString();
    }

    public void OnDiaryRead()
    {
        if (StashKnown) return;
        StashKnown = true;
    }

    public void OnKeyFound()
    {
        RadioBroadcast.React("radio.react_fatherkey");
    }

    // Раз в 1–2 минуты «солнце» за окном мигает, как прожектор на съёмочной площадке.
    private IEnumerator SunFlicker()
    {
        float sunBase = sun.intensity;
        var glowBase = new float[windowGlows != null ? windowGlows.Length : 0];
        for (int i = 0; i < glowBase.Length; i++) if (windowGlows[i] != null) glowBase[i] = windowGlows[i].intensity;
        bool first = true;
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(flickerInterval.x, flickerInterval.y));
            float[] pattern = { 0.15f, 1f, 0.1f, 0.6f, 0.05f, 1f };
            foreach (var k in pattern)
            {
                sun.intensity = sunBase * k;
                for (int i = 0; i < glowBase.Length; i++) if (windowGlows[i] != null) windowGlows[i].intensity = glowBase[i] * k;
                yield return new WaitForSeconds(Random.Range(0.05f, 0.14f));
            }
            sun.intensity = sunBase;
            for (int i = 0; i < glowBase.Length; i++) if (windowGlows[i] != null) windowGlows[i].intensity = glowBase[i];
            Sfx.Play("light_off", sun.transform.position, 0.3f, 1.3f);
            if (first) { Hero.Think("hero.sun_flicker"); first = false; }
        }
    }
}
