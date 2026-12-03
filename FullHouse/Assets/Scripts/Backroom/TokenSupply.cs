using System.Collections;
using UnityEngine;

// Жетоны: стаканчик у автомата №4 (герой с ним «проснулся»), горстка в лотке кассы и жетоны,
// рассыпанные по полу. Всего в комнате totalTokens обычных (20) — касса больше не доливает.
// Автоматы берут только золотые «К»: размен в окошке кассы — exchangeCost обычных за один «К»,
// сколько угодно раз, пока хватает. Один «К» — один рычаг, то есть 20 жетонов = 4 попытки.
// Сирена сжигает всё. Кончилось и разменять нечего — мысль героя и подсказка «Начать комнату заново» (пауза).
public class TokenSupply : MonoBehaviour
{
    public static TokenSupply Instance { get; private set; }

    public ClickTarget cup;               // стаканчик
    public GameObject cupTokens;          // горка жетонов в стаканчике
    public int cupAmount = 5;
    public ClickTarget[] boothTokens;     // жетоны в лотке кассы (любой клик — забрать все)
    public int boothAmount = 3;
    public ClickTarget[] floorTokens;     // рассыпанные по полу, по одному
    public int totalTokens = 20;          // всего обычных жетонов в комнате; лишние с пола убираются при старте
    public Transform shutter;             // шторка окошка кассы (поднимается на 0.35 по Y)

    [Header("Размен на жетон «К»")]
    public ClickTarget window;            // окошко кассы
    public int exchangeCost = 5;
    public ClickTarget goldToken;         // в лотке кассы, выключен до размена

    private bool cupTaken;
    private bool boothAvailable = true;
    private bool exchanging;
    private bool goldInTray;              // золотой жетон выдан и ждёт в лотке
    private bool firstGold = true;
    private bool floorLineSaid;
    private bool outSaid;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (cup != null) { cup.maxDistance = 3f; cup.onClick = TakeCup; }
        foreach (var t in boothTokens) if (t != null) { t.maxDistance = 3f; t.onClick = TakeBooth; }
        if (floorTokens != null)
        {
            // ровно totalTokens на всю комнату: лишние жетоны с пола убираем (с конца списка)
            int floor = 0;
            foreach (var t in floorTokens) if (t != null && t.gameObject.activeSelf) floor++;
            int extra = cupAmount + boothAmount + floor - totalTokens;
            for (int i = floorTokens.Length - 1; i >= 0 && extra > 0; i--)
                if (floorTokens[i] != null && floorTokens[i].gameObject.activeSelf) { floorTokens[i].gameObject.SetActive(false); extra--; }
            foreach (var t in floorTokens)
                if (t != null) { var tok = t; tok.maxDistance = 3f; tok.onClick = () => TakeFloor(tok); }
        }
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
        BackroomRound.Instance?.AddTokens(boothAmount); Sfx.Play("coins", boothTokens.Length > 0 ? boothTokens[0] : null);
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
        if (goldInTray) { Hero.Think("hero.exchange_take"); return; }
        if (round.Tokens < exchangeCost)
        {
            if (!CheckOut()) Hero.Think(() => Loc.F("hero.exchange_need", exchangeCost, round.Tokens));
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
        round.AddKToken(); Sfx.Play("gold_token"); Sfx.Play("coins", goldToken, 0.6f, 1.4f);
        goldToken.gameObject.SetActive(false); goldInTray = false;
        if (firstGold)
        {
            firstGold = false;
            if (NoteInventory.Instance != null)
                NoteInventory.Instance.Add("ktoken", "note.ktoken", () => Loc.T("note.ktoken.text"));
            Hero.Think("hero.ktoken"); RadioBroadcast.React("radio.react_ktoken");
            round.RaiseRating(87);
        }
        else Hero.Think("hero.ktoken_more");
    }

    // Сколько обычных жетонов ещё можно набрать: в кармане + стаканчик + лоток + пол.
    public int Remaining()
    {
        var round = BackroomRound.Instance;
        int n = round != null ? round.Tokens : 0;
        if (!cupTaken) n += cupAmount;
        if (boothAvailable) n += boothAmount;
        if (floorTokens != null) foreach (var t in floorTokens) if (t != null && t.gameObject.activeInHierarchy) n++;
        return n;
    }

    // Попытки кончились (ни «К», ни золотого в лотке, ни 5 обычных на размен)? Тогда — мысль и подсказка
    // про «Начать комнату заново». Возвращает true, если кончились.
    public bool CheckOut()
    {
        var round = BackroomRound.Instance;
        if (round == null || round.Won || round.KTokens > 0 || goldInTray || exchanging) return false;
        if (Remaining() >= exchangeCost) return false;
        if (!outSaid) { outSaid = true; Hero.Think("hero.tokens_out"); }
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null) player.ShowHint(Loc.T("hint.restart_room"), 6f);
        return true;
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
}
