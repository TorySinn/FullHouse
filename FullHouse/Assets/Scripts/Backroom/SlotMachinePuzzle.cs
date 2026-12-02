using System.Collections;
using UnityEngine;

// «Однорукий бандит». Клик по автомату с жетоном — рычаг, барабаны крутятся (каждый следующий быстрее).
// Каждый следующий клик останавливает очередной барабан слева направо — на том символе, что сейчас в окне.
// Тайминг честный, без подгонки. Джекпот — только на автомате с номером грани утяжелённого кубика
// и только комбинацией с табло: лоток выезжает с открыткой «Спасибо за участие!» и K♦.
public class SlotMachinePuzzle : MonoBehaviour
{
    public int number = 1;
    public Transform[] reels = new Transform[3];   // слева направо (Reel_1..3)
    public Transform lever;
    public Transform spinButton;
    public Transform payoutTray;
    public Renderer bulbs;
    public ClickTarget target;
    public GameObject thankYouCard;                // в лотке, выключена
    public GameObject prizeCardPrefab;             // PlayingCard_KD
    public string prizeCard = "KD";
    public float[] revPerSecond = { 0.3f, 0.36f, 0.42f };   // оборотов в секунду; 8 символов на оборот

    private float[] angle = new float[3];
    private bool[] spinning = new bool[3];
    private int nextStop = -1;                     // −1 — автомат стоит
    private bool busy;
    private bool paidOut;
    private Material bulbMat;
    private Color bulbBase;
    private static bool stopHintShown;
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    public bool Spinning => nextStop >= 0;
    private AudioSource spinLoop;
    public int[] Shown { get; } = new int[3];

    void Start()
    {
        for (int i = 0; i < 3; i++)
        {
            Shown[i] = Random.Range(0, BackroomRound.SymbolCount);
            angle[i] = Shown[i] * 45f;
            Apply(i);
        }
        if (target != null) { target.maxDistance = 2.6f; target.onClick = OnClick; }
        if (bulbs != null)
        {
            bulbMat = bulbs.material;
            bulbBase = bulbMat.HasProperty(Emission) ? bulbMat.GetColor(Emission) : Color.white;
        }
    }

    void Update()
    {
        for (int i = 0; i < 3; i++)
        {
            if (!spinning[i]) continue;
            angle[i] = Mathf.Repeat(angle[i] + revPerSecond[i] * 360f * Time.deltaTime, 360f);
            Apply(i);
        }
    }

    private void Apply(int i)
    {
        if (reels[i] != null) reels[i].localRotation = Quaternion.Euler(angle[i], 0f, 0f);
    }

    public void OnClick()
    {
        if (busy) return;
        var round = BackroomRound.Instance;
        if (paidOut) { Hero.Think("hero.slot_paid"); return; }
        if (round != null && round.Won) { Hero.Think("hero.slot_enough"); return; }

        if (nextStop >= 0) { StopNext(); return; }

        if (round != null && !round.UseToken()) { Hero.Think("hero.slot_notokens"); TokenSupply.Instance?.OnOutOfTokens(); return; }
        StartCoroutine(Pull());
    }

    private IEnumerator Pull()
    {
        busy = true;
        Sfx.Play("coins", transform.position + Vector3.up * 1.05f, 0.4f, 1.3f);   // жетон в щель
        Sfx.Play("slot_lever", lever != null ? lever : transform);
        // рычаг вниз и обратно
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            if (lever != null) lever.localRotation = Quaternion.Euler(Mathf.Sin(t / 0.5f * Mathf.PI) * 50f, 0f, 0f);
            if (t > 0.2f) for (int i = 0; i < 3; i++) spinning[i] = true;
            yield return null;
        }
        if (lever != null) lever.localRotation = Quaternion.identity;
        for (int i = 0; i < 3; i++) spinning[i] = true;
        if (spinLoop == null) spinLoop = Sfx.Loop("reel_spin", reels[1] != null ? reels[1] : transform, 1f);
        nextStop = 0;
        busy = false;
        if (!stopHintShown)
        {
            stopHintShown = true;
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player != null) player.ShowHint(Loc.T("hint.slot_stop"), 5f);
        }
    }

    private void StopNext()
    {
        int i = nextStop;
        // символ, который сейчас ближе всего к линии выигрыша
        int idx = Mathf.RoundToInt(angle[i] / 45f) % BackroomRound.SymbolCount;
        spinning[i] = false;
        StartCoroutine(Settle(i, idx));
        if (spinButton != null) StartCoroutine(PressButton());
        Sfx.Play("reel_stop", reels[i] != null ? reels[i] : transform);
        nextStop++;
        if (spinLoop != null) spinLoop.volume *= 0.65f;   // меньше барабанов — тише стрёкот
        if (nextStop >= 3)
        {
            nextStop = -1;
            if (spinLoop != null) { Destroy(spinLoop.gameObject); spinLoop = null; }
            StartCoroutine(Evaluate());
        }
    }

    private IEnumerator Settle(int i, int idx)
    {
        Shown[i] = idx;
        float from = angle[i], to = idx * 45f;
        if (to < from - 180f) to += 360f;
        for (float t = 0f; t < 0.09f; t += Time.deltaTime)
        {
            angle[i] = Mathf.Lerp(from, to, t / 0.09f); Apply(i);
            yield return null;
        }
        angle[i] = Mathf.Repeat(to, 360f); Apply(i);
    }

    private IEnumerator PressButton()
    {
        var p = spinButton.localPosition;
        spinButton.localPosition = p + new Vector3(0f, 0f, -0.01f);
        yield return new WaitForSeconds(0.12f);
        spinButton.localPosition = p;
    }

    private IEnumerator Evaluate()
    {
        busy = true;
        yield return new WaitForSeconds(0.5f);
        var round = BackroomRound.Instance;
        bool combo = round != null && Shown[0] == round.Combo[0] && Shown[1] == round.Combo[1] && Shown[2] == round.Combo[2];
        if (combo && round.Machine == number && round.HasKToken)
        {
            yield return Win();
        }
        else if (combo && round.Machine == number)
        {
            // «почти»: лампочки вспыхивают и гаснут — автомат ждал другой жетон
            for (int k = 0; k < 4; k++)
            {
                if (bulbMat != null) bulbMat.SetColor(Emission, k % 2 == 0 ? bulbBase * 3f : bulbBase * 0.05f);
                yield return new WaitForSeconds(0.12f);
            }
            if (bulbMat != null) bulbMat.SetColor(Emission, bulbBase);
            Sfx.Play("almost", transform.position + Vector3.up * 1.3f);
            Hero.Think("hero.slot_almost");
            busy = false;
            if (round.Tokens == 0) TokenSupply.Instance?.OnOutOfTokens();
        }
        else if (combo)
        {
            yield return Siren();
            busy = false;
            TokenSupply.Instance?.OnOutOfTokens();
        }
        else
        {
            if (Shown[0] == Shown[1] && Shown[1] == Shown[2]) Hero.Think("hero.slot_three");
            else if (Shown[0] == Shown[1] && Shown[1] == Shown[2]) Hero.Think("hero.slot_three");
            else Hero.Think(Random.value < 0.5f ? "hero.slot_lose1" : "hero.slot_lose2");
            busy = false;
            if (round != null && round.Tokens == 0) TokenSupply.Instance?.OnOutOfTokens();
        }
    }

    // Комбинация с табло на чужом автомате: сирена, весь свет гаснет, мигает только этот автомат красным,
    // жетоны сгорают. (Звук сирены — когда в проекте появится аудио.)
    private IEnumerator Siren()
    {
        var round = BackroomRound.Instance;
        var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
        var saved = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) { saved[i] = lights[i].intensity; lights[i].intensity = 0f; }
        Color amb = RenderSettings.ambientLight;
        RenderSettings.ambientLight = amb * 0.15f;

        var red = new GameObject("SirenLight").AddComponent<Light>();
        red.type = LightType.Point; red.color = new Color(1f, 0.05f, 0.05f); red.range = 6f; red.shadows = LightShadows.None;
        red.transform.position = transform.position + transform.forward * 0.6f + Vector3.up * 2.2f;
        Hero.Think("hero.slot_siren"); RadioBroadcast.React("radio.react_siren");
        Sfx.Play("light_off");
        var siren = Sfx.Loop("siren", transform, 1f, false);
        for (float t = 0f; t < 5f; t += Time.deltaTime)
        {
            float on = Mathf.Sin(t * 12f) > 0f ? 1f : 0f;
            red.intensity = 6f * on;
            if (bulbMat != null) bulbMat.SetColor(Emission, new Color(1f, 0.05f, 0.05f) * 4f * on);
            yield return null;
        }
        Destroy(red.gameObject);
        if (siren != null) Destroy(siren.gameObject);
        Sfx.Play("light_on");
        Sfx.Play("burn");
        if (bulbMat != null) bulbMat.SetColor(Emission, bulbBase);
        for (int i = 0; i < lights.Length; i++) if (lights[i] != null) lights[i].intensity = saved[i];
        RenderSettings.ambientLight = amb;
        if (round != null) round.BurnTokens();
        Hero.Think("hero.slot_burned");
    }

    private IEnumerator Win()
    {
        var round = BackroomRound.Instance;
        round.Won = true;
        paidOut = true;
        // коробка автомата больше не ловит клики — иначе не взять открытку и карту из лотка (ходить сквозь неё всё так же нельзя)
        if (target != null) target.gameObject.layer = 2;
        Sfx.Play("jackpot", transform.position + Vector3.up * 1.3f);
        Sfx.Applause();
        // лампочки мигают
        for (int k = 0; k < 14; k++)
        {
            if (bulbMat != null) bulbMat.SetColor(Emission, k % 2 == 0 ? bulbBase * 4f : bulbBase * 0.1f);
            yield return new WaitForSeconds(0.11f);
        }
        if (bulbMat != null) bulbMat.SetColor(Emission, bulbBase);
        Hero.Think("hero.slot_jackpot"); RadioBroadcast.React("radio.react_jackpot");
        Sfx.Play("drawer", payoutTray != null ? payoutTray : transform);

        // лоток выезжает, в нём открытка и K♦
        if (payoutTray != null)
        {
            Vector3 p0 = payoutTray.localPosition;
            bool shown = false;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime)
            {
                payoutTray.localPosition = p0 + new Vector3(0f, 0f, 0.12f * Mathf.SmoothStep(0f, 1f, t / 0.9f));
                if (!shown && t > 0.15f) { shown = true; ShowPrize(); }
                yield return null;
            }
            payoutTray.localPosition = p0 + new Vector3(0f, 0f, 0.12f);
            if (!shown) ShowPrize();
        }
        round.RaiseRating(91);
        busy = false;
    }

    private void ShowPrize()
    {
        if (thankYouCard != null)
        {
            thankYouCard.SetActive(true);
            // открытка стоит у задней стенки лотка, надписью к игроку
            thankYouCard.transform.localPosition = new Vector3(0f, 0.046f, 0.03f);
            thankYouCard.transform.localRotation = Quaternion.Euler(60f, 0f, 0f) * Quaternion.Euler(0f, 180f, 0f);
            // надпись была выключена вместе с открыткой — пересобрать её сразу
            foreach (var t in thankYouCard.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                var lt = t.GetComponent<LocalizedText>();
                if (lt != null) lt.Refresh();
                t.transform.localPosition = new Vector3(0f, 0.006f, 0f);   // над изогнутой поверхностью открытки
                t.ForceMeshUpdate();
            }
        }
        if (prizeCardPrefab != null && payoutTray != null)
        {
            var c = Instantiate(prizeCardPrefab, payoutTray, false);
            c.name = "PrizeCard_" + prizeCard;
            // карта стоит, прислонившись к задней стенке лотка, лицом к игроку
            c.transform.localPosition = new Vector3(0f, 0.0075f, 0.10f);   // K♦ лежит перед открыткой, поперёк лотка
            c.transform.localRotation = Quaternion.Euler(0f, 270f, 0f);
            var view = c.GetComponentInChildren<PlayingCardView>();
            if (view != null) view.SetCard(prizeCard);
            if (c.GetComponentInChildren<Collider>() == null)
            {
                var bc = c.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.08f, 0.02f, 0.1f);
                bc.center = new Vector3(0f, 0.005f, 0f);
            }
            var pick = c.AddComponent<CardPickup>();
            pick.cardId = prizeCard;
            pick.heroLineKey = "hero.room3_card";
            pick.player = FindAnyObjectByType<PlayerMovement>();
        }
    }
}
