using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Лототрон (модель #44). Клик по ручке — барабан крутится, в чашу выпадает шар с номером.
// Клик по шару — он ложится в лунку подставки «Счастливые номера». Три шара на подставке:
// все счастливые (выпуски с королями на афишах) — колпак постамента поднимается, иначе шары
// возвращаются в барабан. Новый поворот ручки возвращает невзятый шар обратно.
public class LotteryPuzzle : MonoBehaviour
{
    [Header("Модель")]
    public Transform drum, crank, gate, tray, ballsInside;
    public GameObject ballPrefab;
    public ClickTarget crankClick;

    [Header("Подставка и приз")]
    public Transform[] cups = new Transform[3];
    public ClickTarget standClick;
    public PrizeDome prize;

    public TMP_FontAsset numberFont;
    public float ballSize = 0.06f;
    [Range(0f, 1f)] public float luckyChance = 0.4f;   // шанс, что выпадет ещё не найденный счастливый

    private readonly List<int> inDrum = new List<int>();
    private readonly List<(GameObject go, int n)> onStand = new List<(GameObject, int)>();
    private GameObject trayBall; private int trayNumber;
    private bool busy, solved, hinted, saidBack;
    private Quaternion gateClosed;
    private int spotIndex = -1;

    static readonly Color[] Colors = { new Color(0.8f, 0.12f, 0.1f), new Color(0.95f, 0.75f, 0.2f), new Color(0.15f, 0.35f, 0.7f), new Color(0.15f, 0.55f, 0.3f), new Color(0.9f, 0.9f, 0.85f) };

    void Start()
    {
        int max = ExitRound.Instance != null ? ExitRound.Instance.maxNumber : 36;
        for (int i = 1; i <= max; i++) inDrum.Add(i);
        if (gate != null) gateClosed = gate.localRotation;
        if (crankClick != null) crankClick.onClick = OnCrank;
        if (standClick != null) standClick.onClick = () => { if (!solved) Hero.Think("hero.lotto_stand"); };
        // шары внутри клетки — для вида, крутятся вместе с ней
        if (ballsInside != null && ballPrefab != null)
            for (int i = 0; i < 16; i++)
            {
                var b = SpawnBall(Random.Range(1, max + 1), ballsInside, false);
                b.transform.localPosition = new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.2f, -0.05f), Random.Range(-0.18f, 0.18f));
                b.transform.localRotation = Random.rotation;
            }
    }

    private GameObject SpawnBall(int n, Transform parent, bool numbered)
    {
        var b = Instantiate(ballPrefab, parent);
        b.name = "Ball_" + n;
        var r = b.GetComponentInChildren<MeshRenderer>();
        if (r != null)
        {
            if (spotIndex < 0)
            {
                spotIndex = 0;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].name.Contains("Spot")) spotIndex = i;
            }
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", Colors[n % Colors.Length]);
            for (int i = 0; i < r.sharedMaterials.Length; i++) if (i != spotIndex) r.SetPropertyBlock(mpb, i);
        }
        if (numbered)
        {
            var go = new GameObject("Number", typeof(RectTransform));
            go.transform.SetParent(b.transform, false);
            go.transform.localPosition = new Vector3(0f, 0f, ballSize * 0.5f + 0.0012f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var t = go.AddComponent<TextMeshPro>();
            if (numberFont != null) t.font = numberFont;
            ((RectTransform)go.transform).sizeDelta = new Vector2(0.04f, 0.03f);
            t.fontSize = 0.18f; t.fontStyle = FontStyles.Bold; t.color = new Color(0.08f, 0.06f, 0.05f);
            t.alignment = TextAlignmentOptions.Center; t.text = n.ToString();
            var col = b.AddComponent<SphereCollider>(); col.radius = ballSize * 0.6f / Mathf.Max(0.0001f, b.transform.lossyScale.x);
            var ct = b.AddComponent<ClickTarget>(); ct.maxDistance = 3f;
            ct.onClick = () => OnBall(b, n);
        }
        return b;
    }

    private void OnCrank()
    {
        if (busy || solved) return;
        if (onStand.Count >= 3) return;
        StartCoroutine(Spin());
    }

    private IEnumerator Spin()
    {
        busy = true;
        if (trayBall != null)
        {
            if (!saidBack) { saidBack = true; Hero.Think("hero.lotto_back"); }
            inDrum.Add(trayNumber); Destroy(trayBall); trayBall = null;
        }
        else if (!hinted) Hero.Think("hero.lotto");
        Sfx.Play("roulette_roll", this, 0.6f);
        float dur = 1.5f; float a = 0f;
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float speed = Mathf.Sin(Mathf.PI * t / dur) * 720f;
            a = speed * Time.deltaTime;
            if (drum != null) drum.Rotate(a, 0f, 0f, Space.Self);
            if (crank != null) crank.Rotate(a, 0f, 0f, Space.Self);
            yield return null;
        }

        // какой шар выпадет: с шансом — ещё не найденный счастливый, иначе любой
        var needed = new List<int>();
        if (ExitRound.Instance != null) foreach (var n in ExitRound.Instance.Lucky) if (inDrum.Contains(n)) needed.Add(n);
        int num = needed.Count > 0 && Random.value < luckyChance ? needed[Random.Range(0, needed.Count)] : inDrum[Random.Range(0, inDrum.Count)];
        inDrum.Remove(num);

        if (gate != null) gate.localRotation = gateClosed * Quaternion.Euler(-60f, 0f, 0f);
        var b = SpawnBall(num, transform, true);
        Vector3 from = gate != null ? gate.position + Vector3.up * 0.03f : tray.position + Vector3.up * 0.1f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { b.transform.position = Vector3.Lerp(from, tray.position, t * t); yield return null; }
        b.transform.position = tray.position;
        b.transform.rotation = Quaternion.LookRotation(transform.forward, Vector3.up);   // номером к герою
        Sfx.Play("ball_drop", this);
        if (gate != null) gate.localRotation = gateClosed;
        trayBall = b; trayNumber = num;
        Hero.Think(() => Loc.F("hero.lotto_ball", num));
        if (!hinted)
        {
            hinted = true;
            var pm = FindAnyObjectByType<PlayerMovement>();
            if (pm != null) pm.ShowHint(Loc.T("hint.lotto"), 6f);
        }
        busy = false;
    }

    private void OnBall(GameObject b, int n)
    {
        if (busy || solved || b != trayBall || onStand.Count >= 3) return;
        StartCoroutine(ToStand(b, n));
    }

    private IEnumerator ToStand(GameObject b, int n)
    {
        busy = true;
        trayBall = null;
        var cup = cups[onStand.Count];
        onStand.Add((b, n));
        var ct = b.GetComponent<ClickTarget>(); if (ct != null) ct.onClick = null;
        Vector3 p0 = b.transform.position, p1 = cup.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            b.transform.position = Vector3.Lerp(p0, p1, s) + Vector3.up * Mathf.Sin(Mathf.PI * s) * 0.35f;
            yield return null;
        }
        b.transform.position = p1;
        b.transform.rotation = Quaternion.LookRotation(cup.forward, Vector3.up);
        Sfx.Play("card_place", b.transform.position);
        busy = false;
        if (onStand.Count == 3) StartCoroutine(Check());
    }

    private IEnumerator Check()
    {
        busy = true;
        Hero.Think("hero.lotto_full");
        yield return new WaitForSeconds(1.4f);
        bool ok = ExitRound.Instance != null;
        foreach (var s in onStand) if (ok && !ExitRound.Instance.IsLucky(s.n)) ok = false;
        if (ok)
        {
            solved = true;
            Sfx.Play2D("win_sax");
            Sfx.Applause();
            RadioBroadcast.React("radio.react_lotto_right");
            Hero.Think("hero.lotto_right");
            if (prize != null) prize.Open();
        }
        else
        {
            Sfx.Play2D("lose_sax");
            RadioBroadcast.React("radio.react_lotto_wrong");
            Hero.Think("hero.lotto_wrong");
            yield return new WaitForSeconds(0.6f);
            foreach (var s in onStand)
            {
                Vector3 p0 = s.go.transform.position, p1 = gate != null ? gate.position : transform.position + Vector3.up;
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.4f) { s.go.transform.position = Vector3.Lerp(p0, p1, t); yield return null; }
                inDrum.Add(s.n); Destroy(s.go);
                Sfx.Play("ball_drop", this, 0.5f);
            }
            onStand.Clear();
        }
        busy = false;
    }
}
