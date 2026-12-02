using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Блэкджек «Последняя раздача». Каждая раздача случайная, но всегда решается одним верным ходом:
// верхняя карта шуза помечена (метка на рубашке видна только при зуме).
//  • «Брать»: метка не даёт перебора — у героя 19–21, у дилера 17+ и меньше; «хватит» проигрывает.
//  • «Хватит»: метка даёт перебор — у дилера 13–16, он обязан брать и перебирает; «ещё» проигрывает.
// Тузов, королей и семёрок в раздаче нет (короли и семёрки — сюжетные карты).
// Выигрыш — лоток выдвигается с фишкой (без неё на рулетке не поставить). Проигрыш — новая раздача.
public class BlackjackPuzzle : MonoBehaviour
{
    [Header("Сцена (локальные координаты стола)")]
    public Transform deck;                 // колода в шузе, на её верх кладётся помеченная карта
    public Transform prizeDrawer;          // лоток для фишки (выезжает к игроку)
    public Vector3 drawerOut = new Vector3(0f, 0f, -0.25f);
    public ClickTarget hitButton, standButton, shoeTarget;
    public ClickableNote chip;
    public TMP_FontAsset font;
    public GameObject cardPrefab;          // бланк карты художника (PlayingCard), без него — заглушки

    public Vector3 playerCardsAt = new Vector3(-0.09f, 0.9058f, -0.36f);
    public Vector3 dealerCardsAt = new Vector3(-0.11f, 0.9058f, 0.2f);
    public Vector3 cardStep = new Vector3(0.11f, 0.0007f, 0.012f);
    [Tooltip("Карты на столе крупнее настоящих, чтобы их было видно со стула")]
    public float tableCardScale = 1.5f;

    public bool HitIsCorrect { get; private set; }
    public bool Solved { get; private set; }

    private static readonly int[] Values = { 2, 3, 4, 5, 6, 8, 9, 10 };
    private readonly List<GameObject> cards = new List<GameObject>();
    private GameObject marked;
    private string markedId;
    private List<string> playerIds, dealerIds;
    private bool busy;
    private Vector3 drawerIn;
    private bool chipTaken, chipShown;

    void Start()
    {
        if (prizeDrawer != null) drawerIn = prizeDrawer.localPosition;
        if (chip != null) chip.gameObject.SetActive(false);
        if (hitButton != null) hitButton.onClick = () => Decide(true);
        if (standButton != null) standButton.onClick = () => Decide(false);
        // подсказки про шуз нет — метку на колоде игрок находит сам
        Deal();
    }

    void Update()
    {
        if (chipShown && !chipTaken && chip != null && !chip.gameObject.activeSelf)
        {
            chipTaken = true;
            Sfx.Play("chip_lay", chip);
            if (CasinoRound.Instance != null) CasinoRound.Instance.HasChip = true;
            Hero.Think("hero.bj_chip");
        }
    }

    // Фишку проиграли на рулетке — стол снова раздаёт, фишку можно выиграть заново.
    public void ResetForNewChip()
    {
        StopAllCoroutines();
        Solved = false; busy = false; chipShown = false; chipTaken = false;
        if (prizeDrawer != null) prizeDrawer.localPosition = drawerIn;
        if (chip != null) chip.gameObject.SetActive(false);
        Deal();
    }

    // ---------- раздача: сначала решаем, какой ход верный, потом подбираем карты ----------

    private void Deal()
    {
        foreach (var c in cards) if (c != null) Destroy(c);
        cards.Clear();
        if (marked != null) Destroy(marked);

        HitIsCorrect = Random.value < 0.5f;
        int h = Random.Range(13, 17);   // рука героя 13–16
        int v, d;
        if (HitIsCorrect)
        {
            var opts = new List<int>();
            foreach (var x in Values) if (h + x >= 19 && h + x <= 21) opts.Add(x);
            v = opts[Random.Range(0, opts.Count)];
            d = Random.Range(17, h + v);          // дилер стоит на 17+, но меньше героя
        }
        else
        {
            d = Random.Range(13, 17);
            int lo = Mathf.Max(22 - h, 22 - d);
            var opts = new List<int>();
            foreach (var x in Values) if (x >= lo) opts.Add(x);
            v = opts[Random.Range(0, opts.Count)];
        }

        playerIds = Split(h);
        dealerIds = Split(d);
        markedId = CardFor(v);

        for (int i = 0; i < 2; i++)
        {
            cards.Add(MakeCard(playerIds[i], PlayerSlot(i), true, Random.Range(-10f, 10f)));
            cards.Add(MakeCard(dealerIds[i], DealerSlot(i), i == 0, Random.Range(-4f, 4f)));
        }
        marked = MakeMarked(markedId);
        Debug.Log("[Blackjack] hero=" + h + " dealer=" + d + " top=" + markedId + " correct=" + (HitIsCorrect ? "HIT" : "STAND"));
    }

    private Vector3 PlayerSlot(int i) => playerCardsAt + cardStep * i;
    private Vector3 DealerSlot(int i) => dealerCardsAt + new Vector3(cardStep.x * i, cardStep.y * i, 0f);

    private static int Value(string id)
    {
        string r = Cards.Rank(id);
        return r == "J" || r == "Q" ? 10 : int.Parse(r);
    }

    private static string CardFor(int value)
    {
        string rank = value == 10 ? new[] { "10", "J", "Q" }[Random.Range(0, 3)] : value.ToString();
        return rank + Cards.Suits[Random.Range(0, 4)];
    }

    private static List<string> Split(int total)
    {
        var pairs = new List<int>();
        foreach (var a in Values)
            if (System.Array.IndexOf(Values, total - a) >= 0) pairs.Add(a);
        int first = pairs[Random.Range(0, pairs.Count)];
        return new List<string> { CardFor(first), CardFor(total - first) };
    }

    // ---------- ход игрока ----------

    private void Decide(bool hit)
    {
        if (busy || Solved) return;
        Sfx.Play("ui_click", this);
        StartCoroutine(Resolve(hit));
    }

    private IEnumerator Resolve(bool hit)
    {
        busy = true;
        // дилер открывает закрытую карту
        var hole = cards[3];
        bool win = hit == HitIsCorrect;
        int h = Value(playerIds[0]) + Value(playerIds[1]);
        int d = Value(dealerIds[0]) + Value(dealerIds[1]);
        int v = Value(markedId);

        if (hit)
        {
            yield return Draw(PlayerSlot(2), Random.Range(-10f, 10f));
            h += v;
        }
        yield return Flip(hole);
        yield return new WaitForSeconds(0.4f);
        if (!hit && d < 17)
        {
            yield return Draw(DealerSlot(2), 0f);
            d += v;
        }
        yield return new WaitForSeconds(0.6f);

        if (win)
        {
            Solved = true;
            Sfx.Play("win_sax"); RadioBroadcast.React("radio.react_blackjack");
            Sfx.Applause();
            Hero.Think(h == 21 ? "hero.bj_win21" : (d > 21 ? "hero.bj_win_stand" : "hero.bj_win"));
            Sfx.Play("drawer", prizeDrawer != null ? prizeDrawer : transform);
            yield return OpenDrawer();
        }
        else
        {
            Sfx.Play("lose_sax");
            Hero.Think(h > 21 ? "hero.bj_bust" : "hero.bj_lose");
            yield return new WaitForSeconds(2.5f);
            Sfx.Play("card_shuffle", this);
            Deal();
            Hero.Think("hero.bj_redeal");
        }
        busy = false;
    }

    // Помеченная карта уходит из шуза на стол лицом вверх; в шузе появляется новая (уже без смысла).
    private IEnumerator Draw(Vector3 slot, float yaw)
    {
        var from = transform.InverseTransformPoint(marked.transform.position);
        Destroy(marked);
        var c = MakeCard(markedId, from, true, yaw, 1f);
        cards.Add(c);
        Sfx.Play("card_place", c.transform);
        var to = slot;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)
        {
            c.transform.localScale = Vector3.one * Mathf.Lerp(1f, tableCardScale, t);
            c.transform.localPosition = Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.06f;
            yield return null;
        }
        c.transform.localPosition = to;
        c.transform.localScale = Vector3.one * tableCardScale;
        markedId = CardFor(Values[Random.Range(0, Values.Length)]);
        marked = MakeMarked(markedId);
    }

    private IEnumerator Flip(GameObject c)
    {
        var start = c.transform.localRotation;
        var end = start * Quaternion.Euler(0, 0, 180f);
        Sfx.Play("card_pick", c.transform);
        var p = c.transform.localPosition;
        for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
        {
            c.transform.localRotation = Quaternion.Slerp(start, end, t);
            c.transform.localPosition = p + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.04f;
            yield return null;
        }
        c.transform.localRotation = end;
        c.transform.localPosition = p;
    }

    private IEnumerator OpenDrawer()
    {
        if (prizeDrawer == null) yield break;
        var a = drawerIn; var b = drawerIn + drawerOut;
        for (float t = 0; t < 1f; t += Time.deltaTime / 1.2f)
        {
            prizeDrawer.localPosition = Vector3.Lerp(a, b, Mathf.SmoothStep(0, 1, t));
            yield return null;
        }
        prizeDrawer.localPosition = b;
        if (chip != null) { chip.gameObject.SetActive(true); chipShown = true; }
    }

    // ---------- карты-заглушки (до модели художника, задача #10) ----------

    private static Material backMat, faceMat;

    private GameObject MakeCard(string id, Vector3 localPos, bool faceUp, float yaw, float scale = -1f)
    {
        if (backMat == null)
        {
            backMat = NewMat(new Color(0.45f, 0.05f, 0.07f));
            faceMat = NewMat(new Color(0.95f, 0.93f, 0.86f));
        }
        GameObject root;
        string suit = Cards.Suit(id);
        var col = suit == "H" || suit == "D" ? new Color(0.78f, 0.1f, 0.1f) : new Color(0.08f, 0.08f, 0.09f);
        if (cardPrefab != null)
        {
            // модель художника: ранг и масть в углах, большая масть в центре (docs/PlayingCards.md)
            root = Instantiate(cardPrefab, transform, false);
            root.name = "Card_" + id;
            string corner = Cards.Rank(id) + "\n<size=80%>" + Cards.SuitSprite(suit) + "</size>";
            Label(root.transform, corner, FacePoint(0.088f, 0.885f), 0.085f, col);
            var br = Label(root.transform, corner, FacePoint(0.912f, 0.115f), 0.085f, col);
            br.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
            Label(root.transform, Cards.SuitSprite(suit), FacePoint(0.5f, 0.5f), 0.27f, col);
        }
        else
        {
            root = new GameObject("Card_" + id);
            root.transform.SetParent(transform, false);
            Box(root.transform, "Back", new Vector3(0, -0.00015f, 0), new Vector3(0.063f, 0.0003f, 0.088f), backMat);
            Box(root.transform, "Face", new Vector3(0, 0.00015f, 0), new Vector3(0.062f, 0.0003f, 0.087f), faceMat);
            Label(root.transform, Cards.Rank(id), new Vector3(-0.018f, 0.00035f, 0.029f), 0.24f, col);
            Label(root.transform, Cards.SuitSprite(suit), new Vector3(0, 0.00035f, -0.006f), 0.5f, col);
        }
        root.transform.localPosition = localPos;
        root.transform.localRotation = Quaternion.Euler(0, yaw, faceUp ? 0 : 180f);
        root.transform.localScale = Vector3.one * (scale > 0f ? scale : tableCardScale);
        return root;
    }

    private static Vector3 FacePoint(float u, float v) => new Vector3((u - 0.5f) * 0.063f, 0.00018f, (v - 0.5f) * 0.088f);

    // Верхняя карта в шузе рубашкой вверх; в углу рубашки — крошечная процарапанная метка ранга.
    private GameObject MakeMarked(string id)
    {
        if (deck == null) return new GameObject("Marked");
        var root = MakeCard(id, Vector3.zero, false, 0f, 1f);   // в шузе — настоящего размера
        root.name = "MarkedTopCard";
        root.transform.SetParent(deck.parent, false);
        var deckR = deck.GetComponentInChildren<Renderer>();
        float top = deckR != null ? deckR.bounds.max.y : deck.position.y + deck.lossyScale.y * 0.5f;
        root.transform.position = new Vector3(deck.position.x, top + 0.0003f, deck.position.z);
        root.transform.rotation = deck.rotation * Quaternion.Euler(0, 0, 180f);
        // метка — на рубашке (после переворота рубашка сверху): ставим текст поверх неё
        var mark = Label(root.transform, Cards.Rank(id), new Vector3(0.015f, -0.0004f, 0.026f), 0.2f, new Color(0.95f, 0.85f, 0.55f));
        mark.transform.localRotation = Quaternion.Euler(-90f, 0f, 180f);
        return root;
    }

    private static Material NewMat(Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", 0.35f);
        return m;
    }

    private static void Box(Transform p, string n, Vector3 pos, Vector3 scale, Material m)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private GameObject Label(Transform p, string text, Vector3 pos, float size, Color c)
    {
        var g = new GameObject("Text");
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        var t = g.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = c;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.rectTransform.sizeDelta = new Vector2(0.06f, 0.04f);
        t.lineSpacing = -25f;
        return g;
    }
}
