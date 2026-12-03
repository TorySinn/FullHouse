using System.Collections;
using UnityEngine;

// Жетоны: стаканчик у автомата №4 (герой с ним «проснулся»), горстка в лотке кассы и жетоны,
// рассыпанные по полу. Когда жетоны кончаются, касса молча выдаёт новые — шторка поднимается.
// Размен: клик по окошку кассы с exchangeCost жетонами — шторка поднимается, в лотке золотой
// жетон «К». Только с ним автомат платит джекпот (SlotMachinePuzzle).
// Тупика нет: пока жетона «К» нет, касса доливает в лоток столько, чтобы хватило на размен, — и когда жетоны
// кончились, и когда герой стучит в окошко, а взять больше негде (сгорели после сирены, пол подобран).
public class TokenSupply : MonoBehaviour
{
    public static TokenSupply Instance { get; private set; }

    public ClickTarget cup;               // стаканчик
    public GameObject cupTokens;          // горка жетонов в стаканчике
    public int cupAmount = 5;
    public ClickTarget[] boothTokens;     // жетоны в лотке кассы (любой клик — забрать все)
    public int boothAmount = 3;
    public ClickTarget[] floorTokens;     // рассыпанные по полу, по одному
    public Transform shutter;             // шторка окошка кассы (поднимается на 0.35 по Y)

    [Header("Размен на жетон «К»")]
    public ClickTarget window;            // окошко кассы
    public int exchangeCost = 5;
    public ClickTarget goldToken;         // в лотке кассы, выключен до размена

    private bool cupTaken;
    private bool boothAvailable = true;
    private bool refilling;
    private bool exchanging;
    private bool goldInTray;              // золотой жетон выдан и ждёт в лотке
    private int boothNext;                // сколько жетонов лежит в лотке сейчас
    private bool floorLineSaid;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (cup != null) { cup.maxDistance = 3f; cup.onClick = TakeCup; }
        foreach (var t in boothTokens) if (t != null) { t.maxDistance = 3f; t.onClick = TakeBooth; }
        if (floorTokens != null)
            foreach (var t in floorTokens)
                if (t != null) { var tok = t; tok.maxDistance = 3f; tok.onClick = () => TakeFloor(tok); }
        if (window != null) { window.maxDistance = 3f; window.onClick = Exchange; }
        if (goldToken != null) { goldToken.maxDistance = 3f; goldToken.onClick = TakeGold; goldToken.gameObject.SetActive(false); }
    }

    private void TakeCup()
    {
        if (cupTaken) { Hero.Think("hero.tokens_cup_empty"); return; }
        cupTaken = true;
        if (cupTokens != null) cupTokens.SetActive(false);
        BackroomRound.Instance?.AddTokens(cupAmount); Sfx.Play("coins", cup);
        Hero.Think("hero.tokens_cup");
    }

    private void TakeBooth()
    {
        if (!boothAvailable) return;
        boothAvailable = false;
        foreach (var t in boothTokens) if (t != null) t.gameObject.SetActive(false);
        BackroomRound.Instance?.AddTokens(boothNext > 0 ? boothNext : boothAmount); Sfx.Play("coins", boothTokens.Length > 0 ? boothTokens[0] : null);
        Hero.Think("hero.tokens_booth");
    }

    private void TakeFloor(ClickTarget t)
    {
        t.gameObject.SetActive(false);
        BackroomRound.Instance?.AddTokens(1); Sfx.Play("chip_lay", t, 0.8f, 1.3f);
        if (!floorLineSaid) { floorLineSaid = true; Hero.Think("hero.tokens_floor"); }
    }

    private void Exchange()
    {
        var round = BackroomRound.Instance;
        if (round == null || exchanging) return;
        if (round.HasKToken) { Hero.Think("hero.exchange_done"); return; }
        if (goldInTray) { Hero.Think("hero.exchange_take"); return; }
        if (round.Tokens < exchangeCost)
        {
            Hero.Think(() => Loc.F("hero.exchange_need", exchangeCost, round.Tokens));
            // взять больше негде (стаканчик и лоток пусты, на полу ничего) — касса сама добавит до размена
            if (NoSourcesLeft() && !refilling) StartCoroutine(Refill());
            return;
        }
        StartCoroutine(ExchangeRoutine());
    }

    private IEnumerator ExchangeRoutine()
    {
        exchanging = true;
        var round = BackroomRound.Instance;
        for (int i = 0; i < exchangeCost; i++) round.UseToken();
        Hero.Think("hero.exchange_in"); Sfx.Play("coins", window, 1f, 0.9f);
        yield return new WaitForSeconds(1.2f);
        yield return MoveShutter(true);
        if (goldToken != null) goldToken.gameObject.SetActive(true);
        goldInTray = true;
        yield return new WaitForSeconds(0.8f);
        yield return MoveShutter(false);
        exchanging = false;
    }

    private void TakeGold()
    {
        var round = BackroomRound.Instance;
        if (round == null) return;
        round.HasKToken = true; Sfx.Play("gold_token"); Sfx.Play("coins", goldToken, 0.6f, 1.4f);
        goldToken.gameObject.SetActive(false); goldInTray = false;
        if (NoteInventory.Instance != null)
            NoteInventory.Instance.Add("ktoken", "note.ktoken", () => Loc.T("note.ktoken.text"));
        Hero.Think("hero.ktoken"); RadioBroadcast.React("radio.react_ktoken");
        round.RaiseRating(87);
    }

    // Обычных жетонов больше негде взять: стаканчик забран, лоток пуст, на полу ни одного.
    private bool NoSourcesLeft()
    {
        if (!cupTaken || boothAvailable) return false;
        if (floorTokens != null) foreach (var t in floorTokens) if (t != null && t.gameObject.activeInHierarchy) return false;
        return true;
    }

    // Жетоны кончились: если в стаканчике ещё есть — подсказка, иначе касса выдаёт новые.
    public void OnOutOfTokens()
    {
        if (!cupTaken || boothAvailable || refilling) return;
        StartCoroutine(Refill());
    }

    private IEnumerator MoveShutter(bool up)
    {
        if (shutter == null) yield break;
        Sfx.Play("shutter", shutter);
        float baseY = shutterBaseY ?? shutter.localPosition.y;
        shutterBaseY = baseY;
        var p = shutter.localPosition;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            float a = up ? t / 0.6f : 1f - t / 0.6f;
            shutter.localPosition = new Vector3(p.x, baseY + 0.35f * a, p.z);
            yield return null;
        }
        shutter.localPosition = new Vector3(p.x, baseY + (up ? 0.35f : 0f), p.z);
    }
    private float? shutterBaseY;

    private IEnumerator Refill()
    {
        refilling = true;
        yield return new WaitForSeconds(2.5f);
        while (exchanging) yield return null;
        yield return MoveShutter(true);
        // пока нет жетона «К» — в лотке ровно столько, чтобы хватило на размен (иначе тупик)
        var round = BackroomRound.Instance;
        int have = round != null ? round.Tokens : 0;
        boothNext = round != null && !round.HasKToken ? Mathf.Max(boothAmount, exchangeCost - have) : boothAmount;
        foreach (var t in boothTokens) if (t != null) t.gameObject.SetActive(true);
        boothAvailable = true;
        yield return new WaitForSeconds(0.8f);
        yield return MoveShutter(false);
        Hero.Think("hero.tokens_refill");
        refilling = false;
    }
}
