using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// «Шулерские кости»: 5 кубиков, один утяжелён — выпадает своей гранью примерно в половине бросков.
// Эта грань — номер автомата. Клик по кубику — бросить его, клик по стаканчику — бросить все.
// Результаты остаются отметками на сукне в столбике за каждым кубиком (последние maxMarks).
// Кубики не катаются физикой: результат выбирается заранее, полёт и кувырки — анимация.
public class DicePuzzle : MonoBehaviour
{
    public Transform[] dice;              // 5 штук, дети стола
    public Transform cup;
    [Range(0f, 1f)] public float weightedChance = 0.6f;

    [Header("Раскладка (локально, в координатах стола)")]
    public float feltY = 0.835f;          // центр кубика на сукне
    public Vector2 landMinXZ = new Vector2(0.30f, -0.34f);
    public Vector2 landMaxXZ = new Vector2(0.95f, 0.34f);
    public float wallX = 1.04f;           // отбойная стенка
    public float marksTopZ = 0.22f;
    public int maxMarks = 8;
    public float markSize = 0.6f;
    public Material backing;              // тёмная полоска под отметками (если нет табло)

    [Header("Табло истории бросков (если задано — отметки на нём, а не на сукне)")]
    public Transform historyBoard;        // корень табло (модель JackpotBoard), смотрит вдоль +Z
    public TMP_FontAsset historyFont;
    public Material historyMaterial;      // светящийся материал шрифта
    public Material historyBarMaterial;   // цветная полоска над столбцом (unlit)
    public float historyColumnStep = 0.3f;
    public float historyTopY = 0.2f;
    public TMP_FontAsset markFont;
    public Color markColor = new Color(1f, 0.93f, 0.72f, 0.9f);

    private Vector3[] homePos;
    private Quaternion[] homeRot;
    private readonly List<int>[] history = new List<int>[5];
    private TextMeshPro[] marks;
    private bool busy;
    private int rolls;
    private bool noticed;

    private static readonly (int value, Vector3 axis)[] Faces =
    {
        (1, Vector3.up), (6, Vector3.down), (2, Vector3.forward),
        (5, Vector3.back), (3, Vector3.right), (4, Vector3.left),
    };

    public static int TopFace(Transform die)
    {
        int top = 1; float best = -2f;
        foreach (var (value, axis) in Faces)
        {
            float dot = Vector3.Dot(die.rotation * axis, Vector3.up);
            if (dot > best) { best = dot; top = value; }
        }
        return top;
    }

    void Start()
    {
        int n = dice.Length;
        homePos = new Vector3[n]; homeRot = new Quaternion[n]; marks = new TextMeshPro[n];
        for (int i = 0; i < n; i++)
        {
            homePos[i] = dice[i].localPosition;
            homeRot[i] = dice[i].localRotation;
            history[i] = new List<int>();
            int k = i;
            var t = dice[i].GetComponent<ClickTarget>();
            if (t == null) t = dice[i].gameObject.AddComponent<ClickTarget>();
            t.maxDistance = 3f;
            t.onClick = () => Throw(new[] { k });
            marks[i] = MakeMarks(i);
        }
        if (cup != null)
        {
            var t = cup.GetComponent<ClickTarget>();
            if (t == null) t = cup.gameObject.AddComponent<ClickTarget>();
            t.maxDistance = 3f;
            var all = new int[n]; for (int i = 0; i < n; i++) all[i] = i;
            t.onClick = () => Throw(all);
        }
    }

    private Color DieColor(int i)
    {
        var dm = dice[i].GetComponent<Renderer>() != null ? dice[i].GetComponent<Renderer>().sharedMaterial : null;
        Color dc = dm != null && dm.HasProperty("_BaseColor") ? dm.GetColor("_BaseColor") : markColor;
        if (dm != null) dc = DieTint(dm.name, dc);
        return dc;
    }

    // Столбик на табло «история бросков» (стойка у края стола). Столбцы слева направо — как кубики.
    private TextMeshPro MakeBoardColumn(int i)
    {
        int n = dice.Length;
        // у табло, как у автоматов, +X — слева для зрителя
        float x = ((n - 1) * 0.5f - i) * historyColumnStep;
        Color dc = DieColor(i);

        var bar = GameObject.CreatePrimitive(PrimitiveType.Quad);
        bar.name = "HistoryBar_" + (i + 1);
        Destroy(bar.GetComponent<Collider>());
        bar.transform.SetParent(historyBoard, false);
        bar.transform.localPosition = new Vector3(x, historyTopY + 0.03f, 0.076f);
        bar.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        bar.transform.localScale = new Vector3(historyColumnStep * 0.6f, 0.022f, 1f);
        var br = bar.GetComponent<Renderer>();
        if (historyBarMaterial != null)
        {
            var m = new Material(historyBarMaterial);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", dc * 1.6f);
            br.sharedMaterial = m;
        }
        br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var go = new GameObject("History_" + (i + 1));
        go.transform.SetParent(historyBoard, false);
        var tmp = go.AddComponent<TextMeshPro>();
        if (historyFont != null) tmp.font = historyFont;
        if (historyMaterial != null) tmp.fontSharedMaterial = historyMaterial;
        tmp.fontSize = markSize;
        tmp.color = dc;
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.lineSpacing = 22f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        var rt = tmp.rectTransform;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(historyColumnStep, 0.6f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localPosition = new Vector3(x, historyTopY, 0.077f);
        tmp.text = "";
        return tmp;
    }

    private TextMeshPro MakeMarks(int i)
    {
        if (historyBoard != null) return MakeBoardColumn(i);
        float feltTop = feltY - 0.015f;
        // тёмная полоска под столбиком — цифры читаются поверх пёстрой разметки сукна
        if (backing != null)
        {
            var strip = GameObject.CreatePrimitive(PrimitiveType.Quad);
            strip.name = "MarksStrip_" + (i + 1);
            Destroy(strip.GetComponent<Collider>());
            strip.transform.SetParent(transform, false);
            float len = maxMarks * markSize * 0.105f + 0.03f;
            strip.transform.localPosition = new Vector3(homePos[i].x, feltTop + 0.0006f, marksTopZ + 0.015f - len / 2f);
            strip.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            strip.transform.localScale = new Vector3(0.1f, len, 1f);
            var sr = strip.GetComponent<Renderer>();
            sr.sharedMaterial = backing;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var go = new GameObject("Marks_" + (i + 1));
        go.transform.SetParent(transform, false);
        var tmp = go.AddComponent<TextMeshPro>();
        if (markFont != null) tmp.font = markFont;
        tmp.fontSize = markSize;
        // цвет цифр — как у своего кубика, светлее
        var dm = dice[i].GetComponent<Renderer>() != null ? dice[i].GetComponent<Renderer>().sharedMaterial : null;
        Color dc = dm != null && dm.HasProperty("_BaseColor") ? dm.GetColor("_BaseColor") : markColor;
        if (dm != null && dm.mainTexture is Texture2D) dc = DieTint(dm.name, dc);
        tmp.color = Color.Lerp(dc, Color.white, 0.45f);
        tmp.alignment = TextAlignmentOptions.Top;
        tmp.lineSpacing = -20f;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        var rt = tmp.rectTransform;
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0.12f, 0.7f);
        // лежит на сукне, верх строк — от игрока, читается со стороны −Z
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localPosition = new Vector3(homePos[i].x, feltTop + 0.0012f, marksTopZ);
        tmp.text = "";
        return tmp;
    }

    // Кубики художника окрашены текстурой — цвет берём по имени материала.
    private static Color DieTint(string matName, Color fallback)
    {
        if (matName.Contains("Red")) return new Color(1f, 0.3f, 0.35f);
        if (matName.Contains("Green")) return new Color(0.3f, 1f, 0.45f);
        if (matName.Contains("Blue")) return new Color(0.35f, 0.55f, 1f);
        return fallback;
    }

    private void Throw(int[] which)
    {
        if (busy || (BackroomRound.Instance != null && BackroomRound.Instance.Won)) return;
        StartCoroutine(ThrowRoutine(which));
    }

    private int RollValue(int die)
    {
        var round = BackroomRound.Instance;
        if (round != null && die == round.WeightedDie)
        {
            int face = round.Machine;
            // На табло утяжелённый всегда выделяется: его грань — не меньше половины видимых отметок
            // (из 6 — минимум 3, у честных — максимум 2). Без этого в ~18 % моментов он неотличим от честных.
            var wh = history[die];
            int window = Mathf.Min(maxMarks, wh.Count + 1), need = (window + 1) / 2, have = 0;
            for (int k = wh.Count - (window - 1); k < wh.Count; k++) if (k >= 0 && wh[k] == face) have++;
            if (have < need) return face;
            if (Random.value < weightedChance) return face;
            int r = Random.Range(1, 6);           // одна из пяти других граней
            return r >= face ? r + 1 : r;
        }
        // Честные кубики не «залипают»: одно число — не больше 2 раз среди видимых отметок,
        // иначе случайно выходит второй «утяжелённый» и непонятно, какой автомат брать.
        var h = history[die];
        for (int attempt = 0; attempt < 20; attempt++)
        {
            int v = Random.Range(1, 7);
            int recent = 0;
            for (int k = Mathf.Max(0, h.Count - (maxMarks - 1)); k < h.Count; k++) if (h[k] == v) recent++;
            if (recent < 2) return v;
        }
        return Random.Range(1, 7);
    }

    private IEnumerator ThrowRoutine(int[] which)
    {
        busy = true;
        if (rolls == 0) Hero.Think("hero.dice_first");
        if (cup != null && which.Length > 1) { Sfx.Play("dice_shake", cup); yield return Shake(cup, 0.45f); }
        else if (which.Length == 1) Sfx.Play("cloth", dice[which[0]], 0.4f, 1.6f);   // кубик взяли в руку

        // места приземления — сетка без наложений
        var slots = new List<Vector2>();
        for (int gx = 0; gx < 3; gx++)
            for (int gz = 0; gz < 3; gz++)
                slots.Add(new Vector2(Mathf.Lerp(landMinXZ.x, landMaxXZ.x, (gx + 0.5f) / 3f), Mathf.Lerp(landMinXZ.y, landMaxXZ.y, (gz + 0.5f) / 3f)));
        for (int s = 0; s < slots.Count; s++) { int r = Random.Range(s, slots.Count); (slots[s], slots[r]) = (slots[r], slots[s]); }

        float dur = 1.05f;
        var results = new int[which.Length];
        var from = new Vector3[which.Length]; var to = new Vector3[which.Length];
        var finalRot = new Quaternion[which.Length]; var spinAxis = new Vector3[which.Length]; var spins = new float[which.Length];
        for (int j = 0; j < which.Length; j++)
        {
            int d = which[j];
            results[j] = RollValue(d);
            from[j] = dice[d].localPosition;
            var jitter = new Vector2(Random.Range(-0.05f, 0.05f), Random.Range(-0.04f, 0.04f));
            var xz = slots[j % slots.Count] + jitter;
            to[j] = new Vector3(xz.x, feltY, xz.y);
            Vector3 axis = Vector3.up;
            foreach (var f in Faces) if (f.value == results[j]) axis = f.axis;
            finalRot[j] = Quaternion.AngleAxis(Random.Range(0f, 360f), Vector3.up) * Quaternion.FromToRotation(axis, Vector3.up);
            spinAxis[j] = Random.onUnitSphere;
            spins[j] = Random.Range(720f, 1080f);
        }

        Sfx.Play(which.Length > 1 ? "dice_throw" : "die_throw", transform.TransformPoint(new Vector3(0.6f, feltY, 0f)));
        for (float t = 0f; t < dur; t += Time.deltaTime)
        {
            float u = t / dur;
            for (int j = 0; j < which.Length; j++)
            {
                var die = dice[which[j]];
                // летит к стенке, отскакивает и прыгает к месту
                Vector3 wall = new Vector3(wallX - 0.03f, feltY, Mathf.Lerp(from[j].z, to[j].z, 0.6f));
                Vector3 p;
                if (u < 0.45f)
                {
                    float a = u / 0.45f;
                    p = Vector3.Lerp(from[j], wall, a);
                    p.y = Mathf.Lerp(from[j].y, feltY, a) + Mathf.Sin(a * Mathf.PI) * 0.22f;
                }
                else
                {
                    float a = (u - 0.45f) / 0.55f;
                    p = Vector3.Lerp(wall, to[j], 1f - (1f - a) * (1f - a));
                    p.y = feltY + Mathf.Abs(Mathf.Sin(a * Mathf.PI * 2f)) * 0.05f * (1f - a);
                }
                die.localPosition = p;
                float left = (1f - u) * (1f - u);
                die.localRotation = Quaternion.AngleAxis(spins[j] * left, spinAxis[j]) * finalRot[j];
            }
            yield return null;
        }
        for (int j = 0; j < which.Length; j++) { dice[which[j]].localPosition = to[j]; dice[which[j]].localRotation = finalRot[j]; }

        for (int j = 0; j < which.Length; j++) AddMark(which[j], results[j]);
        rolls++;

        yield return new WaitForSeconds(1.3f);

        // обратно на свои места, верхней гранью вверх
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            float a = Mathf.SmoothStep(0f, 1f, t / 0.45f);
            for (int j = 0; j < which.Length; j++)
                dice[which[j]].localPosition = Vector3.Lerp(to[j], new Vector3(homePos[which[j]].x, feltY, homePos[which[j]].z), a);
            yield return null;
        }
        for (int j = 0; j < which.Length; j++) dice[which[j]].localPosition = new Vector3(homePos[which[j]].x, feltY, homePos[which[j]].z);

        CheckNotice();
        busy = false;
    }

    private IEnumerator Shake(Transform t, float time)
    {
        var p0 = t.localPosition; var r0 = t.localRotation;
        for (float e = 0f; e < time; e += Time.deltaTime)
        {
            t.localPosition = p0 + new Vector3(Mathf.Sin(e * 60f) * 0.015f, 0.08f * Mathf.Sin(e / time * Mathf.PI), 0f);
            t.localRotation = r0 * Quaternion.Euler(0f, 0f, Mathf.Sin(e * 45f) * 12f);
            yield return null;
        }
        t.localPosition = p0; t.localRotation = r0;
    }

    private void AddMark(int die, int value)
    {
        var h = history[die];
        h.Add(value);
        if (h.Count > maxMarks) h.RemoveAt(0);
        // последний бросок — внизу и белым, остальные цветом кубика
        var sb = new System.Text.StringBuilder();
        for (int k = 0; k < h.Count; k++)
        {
            if (k > 0) sb.Append('\n');
            if (k == h.Count - 1 && historyBoard != null) sb.Append("<color=#FFFFFF>").Append(h[k]).Append("</color>");
            else sb.Append(h[k]);
        }
        marks[die].text = sb.ToString();
    }

    // После нескольких бросков герой замечает, что кости «нечестные» (но не говорит какой кубик).
    private void CheckNotice()
    {
        var round = BackroomRound.Instance;
        if (noticed || round == null) return;
        var h = history[round.WeightedDie];
        int same = 0; foreach (var v in h) if (v == round.Machine) same++;
        if (h.Count >= 6 && same >= 3)
        {
            noticed = true;
            Hero.Think("hero.dice_notice"); RadioBroadcast.React("radio.react_dice");
            Sfx.Applause();
            round.RaiseRating(85);
        }
    }

    public IReadOnlyList<int> History(int die) => history[die];
}
