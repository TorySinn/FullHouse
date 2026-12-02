using System.Collections;
using TMPro;
using UnityEngine;

// Рулетка — финал казино. Нужна фишка из блэкджека: игрок кладёт её на номер (клик по полю)
// и дёргает рычаг крупье. Номер = выигрышный (CasinoRound) — колесо «подкручено», шарик падает
// на него, вспыхивает свет, из ящика стола выезжает K♥. Иначе шарик падает на соседний номер,
// крупье забирает фишку, блэкджек раздаёт заново.
// Геометрия — по модели художника (docs/RouletteTable.md, docs/RouletteWheel.md).
public class RoulettePuzzle : MonoBehaviour
{
    // Порядок ячеек европейского колеса: по часовой стрелке (сверху), «0» на +Z ротора.
    public static readonly int[] WheelOrder = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };
    public const float Step = 360f / 37f;

    [Header("Поле ставок (локально относительно стола)")]
    public float layoutHeight = 0.9012f;

    [Header("Колесо (префаб RouletteWheel)")]
    public Transform wheelRoot;          // неподвижная чаша; в её координатах летает шарик
    public Transform rotor;              // крутится вокруг локальной Y, «+» — по часовой
    public Transform ball;
    public float trackRadius = 0.494f, trackHeight = 0.101f;
    public float pocketRadius = 0.368f, pocketHeight = 0.057f;
    public float spinTime = 6f;

    [Header("Рычаг, ящик, табло")]
    public Transform lever;              // поворот вокруг локальной X: 0 → −35°
    public ClickTarget leverTarget;
    public Transform cardDrawer;         // выезжает по локальной Z на −0.3
    public Vector3 drawerOut = new Vector3(0f, 0f, -0.3f);
    public TMP_Text resultBoard;
    public Transform lightsRoot;         // свет зала мигает при выигрыше
    public BlackjackPuzzle blackjack;
    public Material chipMaterial;
    public GameObject betChipPrefab;     // фишка художника (Chip_5), без неё — цилиндр-заглушка

    public int Bet { get; private set; } = -1;
    public bool Solved { get; private set; }

    private GameObject betChip;
    private bool spinning;
    private Quaternion leverRest;

    void Start()
    {
        BuildCells();
        if (lever != null) leverRest = lever.localRotation;
        if (leverTarget != null) leverTarget.onClick = Pull;
        if (resultBoard != null) resultBoard.text = "";
        if (ball != null) ball.localPosition = BallPos(0f, trackRadius, trackHeight);
    }

    // ---------- поле ставок: невидимые клетки поверх разметки ----------

    private static Vector2 NumberCell(int n)
    {
        int column = (n - 1) / 3, row = (n - 1) % 3;
        return new Vector2(-1.56f + 0.18f * (column + 0.5f), -0.095f + 0.19f * (row + 0.5f));
    }

    private void BuildCells()
    {
        var root = new GameObject("BetCells").transform;
        root.SetParent(transform, false);
        for (int n = 1; n <= 36; n++) Cell(root, n, NumberCell(n), new Vector2(0.18f, 0.19f));
        Cell(root, 0, new Vector2(-1.65f, 0.19f), new Vector2(0.18f, 0.57f));
    }

    private void Cell(Transform root, int n, Vector2 xz, Vector2 size)
    {
        var g = new GameObject("Cell_" + n);
        g.transform.SetParent(root, false);
        g.transform.localPosition = new Vector3(xz.x, layoutHeight + 0.003f, xz.y);
        var bc = g.AddComponent<BoxCollider>();
        bc.size = new Vector3(size.x, 0.006f, size.y);
        var ct = g.AddComponent<ClickTarget>();
        int num = n;
        ct.onClick = () => PlaceBet(num);
    }

    // ---------- ставка ----------

    private bool HasChip => CasinoRound.Instance != null && CasinoRound.Instance.HasChip;

    private void PlaceBet(int n)
    {
        if (spinning || Solved) return;
        if (!HasChip) { Hero.Think("hero.rl_nochip"); return; }
        Bet = n;
        if (betChip == null)
        {
            if (betChipPrefab != null)
            {
                betChip = Instantiate(betChipPrefab, transform, false);   // pivot — центр низа
                foreach (var c in betChip.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            else
            {
                betChip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(betChip.GetComponent<Collider>());
                betChip.transform.SetParent(transform, false);
                betChip.transform.localScale = new Vector3(0.039f, 0.0017f, 0.039f);
                if (chipMaterial != null) betChip.GetComponent<MeshRenderer>().sharedMaterial = chipMaterial;
            }
            betChip.name = "BetChip";
        }
        var cell = transform.Find("BetCells/Cell_" + n);
        var pos = cell.localPosition + new Vector3(0.02f, 0f, -0.02f);
        pos.y = betChipPrefab != null ? layoutHeight : layoutHeight + 0.0017f;
        betChip.transform.localPosition = pos;
        Sfx.Play("chip_lay", betChip.transform);
        Hero.Think(() => Loc.F("hero.rl_bet", n));
    }

    // ---------- рычаг и колесо ----------

    private void Pull()
    {
        if (spinning || Solved) return;
        if (!HasChip) { Hero.Think("hero.rl_nochip"); return; }
        if (Bet < 0) { Hero.Think("hero.rl_nobet"); return; }
        StartCoroutine(Spin());
    }

    // Шарик в координатах чаши: угол β от +Z по часовой стрелке (как у ротора).
    private static Vector3 BallPos(float betaDeg, float r, float h)
    {
        float b = betaDeg * Mathf.Deg2Rad;
        return new Vector3(Mathf.Sin(b) * r, h, Mathf.Cos(b) * r);
    }

    private IEnumerator Spin()
    {
        spinning = true;
        yield return PullLever();

        int target = CasinoRound.Instance != null ? CasinoRound.Instance.WinningNumber : Bet;
        bool win = Bet == target;
        int result = win ? target : Neighbor(Bet);
        if (resultBoard != null) resultBoard.text = "";

        // ротор: W(t) = W0 + w0 t − ½ k t², к концу останавливается
        float T = spinTime, w0 = 2f * 360f / T * 1.5f, k = w0 / T;
        float W0 = rotor != null ? rotor.localEulerAngles.y : 0f;
        float pocket = System.Array.IndexOf(WheelOrder, result) * Step;
        float lockAt = T * 0.7f;
        // шарик летит навстречу ротору и к lockAt оказывается ровно над своей ячейкой
        float b0 = 900f, kb = b0 / (T * 1.1f);
        float betaLock = W0 + w0 * lockAt - 0.5f * k * lockAt * lockAt + pocket;
        float B0 = betaLock + (b0 * lockAt - 0.5f * kb * lockAt * lockAt);

        // шарик шуршит по дорожке, замедляясь; подпрыгивает по ячейкам и замирает
        var roll = Sfx.Loop("roulette_roll", ball != null ? ball : transform, 1f, false);
        float rollVol = roll != null ? roll.volume : 0f;
        int bounces = 0;
        for (float t = 0; t < T; t += Time.deltaTime)
        {
            if (roll != null)
            {
                float s = t < lockAt ? 1f - 0.6f * t / lockAt : 0f;
                roll.volume = rollVol * s; roll.pitch = 0.7f + 0.5f * s;
            }
            if (bounces < 4 && t > lockAt - 0.8f + bounces * 0.22f) { bounces++; Sfx.Play("ball_drop", ball != null ? ball.position : transform.position, 1f - bounces * 0.18f, 1.2f); }
            float W = W0 + w0 * t - 0.5f * k * t * t;
            if (rotor != null) rotor.localEulerAngles = new Vector3(0, W, 0);
            float beta, r, h;
            if (t < lockAt)
            {
                beta = B0 - (b0 * t - 0.5f * kb * t * t);
                float drop = Mathf.InverseLerp(lockAt - 0.8f, lockAt, t);
                r = Mathf.Lerp(trackRadius, pocketRadius, drop);
                h = Mathf.Lerp(trackHeight, pocketHeight, drop) + (drop > 0f && drop < 1f ? Mathf.Abs(Mathf.Sin(t * 25f)) * 0.012f : 0f);
            }
            else
            {
                float wob = Mathf.Sin((t - lockAt) * 40f) * 4f * Mathf.Exp(-(t - lockAt) * 4f);
                beta = W + pocket + wob;
                r = pocketRadius; h = pocketHeight;
            }
            if (ball != null) ball.localPosition = BallPos(beta, r, h);
            yield return null;
        }
        if (roll != null) Destroy(roll.gameObject);
        if (rotor != null) rotor.localEulerAngles = new Vector3(0, W0 + w0 * T - 0.5f * k * T * T, 0);
        if (ball != null) ball.localPosition = BallPos(rotor.localEulerAngles.y + pocket, pocketRadius, pocketHeight);

        bool red = CasinoRound.IsRed(result);
        if (resultBoard != null)
            resultBoard.text = "<color=" + (result == 0 ? "#2fbf5a" : red ? "#e0302a" : "#f2f2f2") + ">" + result + "</color>";
        yield return new WaitForSeconds(0.8f);

        if (win) yield return Win();
        else Lose(result);
        spinning = false;
    }

    // Номер, в ячейке которого сейчас шарик (для проверки).
    public int BallNumber()
    {
        if (ball == null || rotor == null) return -1;
        var p = ball.localPosition;
        float beta = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg;
        int idx = Mathf.RoundToInt(Mathf.Repeat(beta - rotor.localEulerAngles.y, 360f) / Step) % 37;
        return WheelOrder[idx];
    }

    // Ячейка рядом с поставленной (не она и не выигрышная).
    private int Neighbor(int bet)
    {
        int win = CasinoRound.Instance != null ? CasinoRound.Instance.WinningNumber : -1;
        int i = System.Array.IndexOf(WheelOrder, bet);
        for (int step = 1; step < 37; step++)
        {
            int n = WheelOrder[(i + (Random.value < 0.5f ? step : 37 - step)) % 37];
            if (n != bet && n != win) return n;
        }
        return 0;
    }

    private IEnumerator PullLever()
    {
        if (lever == null) yield break;
        Sfx.Play("slot_lever", lever);
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.6f)
        {
            float a = Mathf.Sin(t * Mathf.PI) * -35f;
            lever.localRotation = leverRest * Quaternion.Euler(a, 0f, 0f);
            yield return null;
        }
        lever.localRotation = leverRest;
    }

    private IEnumerator Win()
    {
        Solved = true;
        if (betChip != null) Destroy(betChip);
        Sfx.Play("win_sax"); RadioBroadcast.React("radio.react_roulette");
        Sfx.Applause();
        Hero.Think("hero.rl_win");
        StartCoroutine(FlashLights());
        yield return new WaitForSeconds(1.2f);
        if (cardDrawer != null)
        {
            Sfx.Play("drawer", cardDrawer);
            var a = cardDrawer.localPosition; var b = a + drawerOut;
            for (float t = 0; t < 1f; t += Time.deltaTime / 1.4f)
            {
                cardDrawer.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t));
                yield return null;
            }
            var card = cardDrawer.GetComponentInChildren<CardPickup>(true);
            if (card != null) card.gameObject.SetActive(true);
        }
    }

    private void Lose(int result)
    {
        Bet = -1;
        if (betChip != null) { Sfx.Play("chips_handle", betChip.transform); Destroy(betChip); }
        Sfx.Play("lose_sax");
        if (CasinoRound.Instance != null) CasinoRound.Instance.HasChip = false;
        if (NoteInventory.Instance != null) NoteInventory.Instance.Remove("casino_chip");
        Hero.Think(() => Loc.F("hero.rl_lose", result));
        if (blackjack != null) blackjack.ResetForNewChip();
    }

    private IEnumerator FlashLights()
    {
        if (lightsRoot == null) yield break;
        var lights = lightsRoot.GetComponentsInChildren<Light>();
        var baseI = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) baseI[i] = lights[i].intensity;
        for (int k = 0; k < 8; k++)
        {
            for (int i = 0; i < lights.Length; i++) lights[i].intensity = baseI[i] * (k % 2 == 0 ? 2.5f : 0.3f);
            yield return new WaitForSeconds(0.18f);
        }
        for (int i = 0; i < lights.Length; i++) lights[i].intensity = baseI[i];
    }
}
