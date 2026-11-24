using System.Collections;
using UnityEngine;

// Жетоны: стаканчик у автомата №4 (герой с ним «проснулся») и горстка в лотке кассы.
// Когда жетоны кончаются, касса молча выдаёт новые — шторка поднимается и опускается.
public class TokenSupply : MonoBehaviour
{
    public static TokenSupply Instance { get; private set; }

    public ClickTarget cup;               // стаканчик
    public GameObject cupTokens;          // горка жетонов в стаканчике
    public int cupAmount = 5;
    public ClickTarget[] boothTokens;     // жетоны в лотке кассы (любой клик — забрать все)
    public int boothAmount = 3;
    public Transform shutter;             // шторка окошка кассы (поднимается на 0.35 по Y)

    private bool cupTaken;
    private bool boothAvailable = true;
    private bool refilling;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        if (cup != null) { cup.maxDistance = 3f; cup.onClick = TakeCup; }
        foreach (var t in boothTokens) if (t != null) { t.maxDistance = 3f; t.onClick = TakeBooth; }
    }

    private void TakeCup()
    {
        if (cupTaken) { Hero.Think("hero.tokens_cup_empty"); return; }
        cupTaken = true;
        if (cupTokens != null) cupTokens.SetActive(false);
        BackroomRound.Instance?.AddTokens(cupAmount);
        Hero.Think("hero.tokens_cup");
    }

    private void TakeBooth()
    {
        if (!boothAvailable) return;
        boothAvailable = false;
        foreach (var t in boothTokens) if (t != null) t.gameObject.SetActive(false);
        BackroomRound.Instance?.AddTokens(boothAmount);
        Hero.Think("hero.tokens_booth");
    }

    // Жетоны кончились: если в стаканчике ещё есть — подсказка, иначе касса выдаёт новые.
    public void OnOutOfTokens()
    {
        if (!cupTaken || boothAvailable || refilling) return;
        StartCoroutine(Refill());
    }

    private IEnumerator Refill()
    {
        refilling = true;
        yield return new WaitForSeconds(2.5f);
        Vector3 p0 = shutter != null ? shutter.localPosition : Vector3.zero;
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            if (shutter != null) shutter.localPosition = p0 + Vector3.up * 0.35f * (t / 0.6f);
            yield return null;
        }
        foreach (var t in boothTokens) if (t != null) t.gameObject.SetActive(true);
        boothAvailable = true;
        yield return new WaitForSeconds(0.8f);
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            if (shutter != null) shutter.localPosition = p0 + Vector3.up * 0.35f * (1f - t / 0.6f);
            yield return null;
        }
        if (shutter != null) shutter.localPosition = p0;
        Hero.Think("hero.tokens_refill");
        refilling = false;
    }
}
