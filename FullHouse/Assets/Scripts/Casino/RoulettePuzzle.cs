using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Рулетка — финал казино. Нужна фишка из блэкджека: игрок кладёт её на номер (клик по полю)
// и дёргает рычаг крупье. Номер = выигрышный (CasinoRound) — колесо «подкручено», шарик падает
// на него, вспыхивает свет, из ящика стола выезжает K♥. Иначе шарик падает на соседний номер,
// крупье забирает фишку, блэкджек раздаёт заново.
public class RoulettePuzzle : MonoBehaviour
{
    // Порядок ячеек европейского колеса по кругу.
    public static readonly int[] WheelOrder = { 0, 32, 15, 19, 4, 21, 2, 25, 17, 34, 6, 27, 13, 36, 11, 30, 8, 23, 10, 5, 24, 16, 33, 1, 20, 14, 31, 9, 22, 18, 29, 7, 28, 12, 35, 3, 26 };

    [Header("Поле ставок (локально относительно стола)")]
    public Vector3 layoutCenter = new Vector3(-0.45f, 0.932f, 0f);
    public Vector2 layoutSize = new Vector2(2.6f, 0.95f);   // текстура 1024×384
    public TMP_FontAsset font;

    [Header("Колесо")]
    public Transform wheel;              // вращается вокруг своей Y
    public Transform ball;
    public float zeroAngle = 0f;         // угол ячейки «0» на роторе (из заметок к модели, задача #2)
    public float trackRadius = 0.41f, pocketRadius = 0.33f, ballHeight = 1.035f;
    public float spinTime = 6f;

    [Header("Рычаг, ящик, табло")]
    public Transform lever, leverKnob;
    public Vector3 leverPivot = new Vector3(1.95f, 0.92f, 0.65f);
    public ClickTarget leverTarget;
    public Transform cardDrawer;
    public Vector3 drawerOut = new Vector3(0f, 0f, -0.22f);
    public TMP_Text resultBoard;
    public Transform lightsRoot;         // свет зала мигает при выигрыше
    public BlackjackPuzzle blackjack;
    public Material chipMaterial;

    public int Bet { get; private set; } = -1;
    public bool Solved { get; private set; }

    private GameObject betChip;
    private bool spinning;

    void Start()
    {
        BuildCells();
        if (leverTarget != null) leverTarget.onClick = Pull;
        if (resultBoard != null) resultBoard.text = "";
    }

    // ---------- поле ставок: невидимые клетки с номерами ----------

    private Vector3 Texel(float x, float y) =>
        layoutCenter + new Vector3((x / 1024f - 0.5f) * layoutSize.x, 0f, (y / 384f - 0.5f) * layoutSize.y);

    private void BuildCells()
    {
        var root = new GameObject("BetCells").transform;
        root.SetParent(transform, false);
        for (int n = 1; n <= 36; n++)
        {
            int col = (n - 1) / 3, row = (n - 1) % 3;
            Cell(root, n, Texel(96 + col * 72 + 36, 96 + row * 80 + 40), new Vector2(72, 80));
        }
        Cell(root, 0, Texel(56, 216), new Vector2(80, 240));
        // подписи дюжин
        for (int d = 0; d < 3; d++)
            Label(root, (d * 12 + 1) + " - " + (d * 12 + 12), Texel(96 + d * 288 + 144, 56), 0.6f, new Color(1f, 0.82f, 0.4f));
    }

    private void Cell(Transform root, int n, Vector3 pos, Vector2 texels)
    {
        var g = new GameObject("Cell_" + n);
        g.transform.SetParent(root, false);
        g.transform.localPosition = pos + Vector3.up * 0.004f;
        var bc = g.AddComponent<BoxCollider>();
        bc.size = new Vector3(texels.x / 1024f * layoutSize.x, 0.006f, texels.y / 384f * layoutSize.y);
        var ct = g.AddComponent<ClickTarget>();
        int num = n;
        ct.onClick = () => PlaceBet(num);
        var col = n == 0 ? new Color(0.9f, 0.95f, 0.85f) : Color.white;
        Label(g.transform, n.ToString(), Vector3.up * 0.002f, 0.58f, col);
    }

    private void Label(Transform p, string text, Vector3 pos, float size, Color c)
    {
        var g = new GameObject("Num");
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var t = g.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        t.text = text; t.fontSize = size; t.color = c; t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(0.3f, 0.08f);
        // тёмная обводка — цифры читаются и на светлом сукне под лампой
        t.outlineWidth = 0.28f;
        t.outlineColor = new Color32(10, 12, 8, 255);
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
            betChip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            betChip.name = "BetChip";
            Destroy(betChip.GetComponent<Collider>());
            betChip.transform.SetParent(transform, false);
            betChip.transform.localScale = new Vector3(0.039f, 0.0017f, 0.039f);
            if (chipMaterial != null) betChip.GetComponent<MeshRenderer>().sharedMaterial = chipMaterial;
        }
        var cell = transform.Find("BetCells/Cell_" + n);
        betChip.transform.localPosition = cell.localPosition + new Vector3(0.012f, 0.004f, -0.012f);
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

    private IEnumerator Spin()
    {
        spinning = true;
        yield return PullLever();

        int target = CasinoRound.Instance != null ? CasinoRound.Instance.WinningNumber : Bet;
        bool win = Bet == target;
        int result = win ? target : Neighbor(Bet);
        if (resultBoard != null) resultBoard.text = "";

        // колесо: W(t) = w0 t − ½ k t², останавливается к концу
        float T = spinTime, w0 = 2f * 360f / T * 1.5f, k = w0 / T;
        float W0 = wheel != null ? wheel.localEulerAngles.y : 0f;
        float pa = PocketAngle(result);
        float lockAt = T * 0.7f;
        // шарик летит навстречу и к lockAt попадает в свою ячейку
        float b0 = 900f, kb = b0 / (T * 1.1f);
        float lockPhi = pa - (W0 + w0 * lockAt - 0.5f * k * lockAt * lockAt);
        float B0 = lockPhi - (b0 * lockAt - 0.5f * kb * lockAt * lockAt);
        Vector3 c = wheel != null ? wheel.localPosition : Vector3.zero;

        for (float t = 0; t < T; t += Time.deltaTime)
        {
            float W = W0 + w0 * t - 0.5f * k * t * t;
            if (wheel != null) wheel.localEulerAngles = new Vector3(0, W, 0);
            float phi, r;
            if (t < lockAt)
            {
                phi = B0 + b0 * t - 0.5f * kb * t * t;
                r = Mathf.Lerp(trackRadius, pocketRadius, Mathf.InverseLerp(lockAt - 0.8f, lockAt, t));
            }
            else
            {
                float wob = Mathf.Sin((t - lockAt) * 40f) * 6f * Mathf.Exp(-(t - lockAt) * 4f);
                phi = pa - W + wob;
                r = pocketRadius;
            }
            float rad = phi * Mathf.Deg2Rad;
            float hop = t > lockAt - 0.8f && t < lockAt ? Mathf.Abs(Mathf.Sin(t * 25f)) * 0.015f : 0f;
            if (ball != null) ball.localPosition = c + new Vector3(Mathf.Cos(rad) * r, ballHeight - c.y + hop, Mathf.Sin(rad) * r);
            yield return null;
        }

        bool red = CasinoRound.IsRed(result);
        if (resultBoard != null)
            resultBoard.text = "<color=" + (result == 0 ? "#2fbf5a" : red ? "#e0302a" : "#f2f2f2") + ">" + result + "</color>";
        yield return new WaitForSeconds(0.8f);

        if (win) yield return Win();
        else Lose(result);
        spinning = false;
    }

    // Угол ячейки на роторе (математический, от +X к +Z).
    private float PocketAngle(int n) => zeroAngle + System.Array.IndexOf(WheelOrder, n) * 360f / 37f;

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
        var pivot = transform.TransformPoint(leverPivot);
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.5f)
        {
            float sign = t < 0.5f ? 1f : -1f;
            float step = 35f * 2f * Time.deltaTime / 0.5f * sign;
            if (lever != null) lever.RotateAround(pivot, transform.forward, step);
            if (leverKnob != null) leverKnob.RotateAround(pivot, transform.forward, step);
            yield return null;
        }
    }

    private IEnumerator Win()
    {
        Solved = true;
        if (betChip != null) Destroy(betChip);
        Hero.Think("hero.rl_win");
        StartCoroutine(FlashLights());
        yield return new WaitForSeconds(1.2f);
        if (cardDrawer != null)
        {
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
        if (betChip != null) Destroy(betChip);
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
