using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum GlassType { Highball, Rocks, Martini, Wine, Flute, Coupe, Shot, Mug }
public enum Garnish { None, Olive, Lemon, Cherry, Umbrella, Mint, Ice, Straw }

[System.Serializable]
public class BarDrink
{
    public string key;          // Loc: "drink.<key>"
    public GlassType glass;
    public Garnish garnish;
    public BarDrink(string key, GlassType glass, Garnish garnish) { this.key = key; this.glass = glass; this.garnish = garnish; }
}

// Загадка бара «Что я пил в ту ночь?». Каждое прохождение: на стойке 3–4 случайных бокала,
// цены в меню случайные, и сумма цен выпитого равна выигрышному номеру рулетки (CasinoRound).
// Бокал опознаётся по форме и украшению; клик по бокалу — мысль героя с его описанием.
public class BarPuzzle : MonoBehaviour
{
    [Header("Меню (каждая пара бокал+украшение — одна)")]
    public List<BarDrink> menu = new List<BarDrink>
    {
        new BarDrink("martini",     GlassType.Martini, Garnish.Olive),
        new BarDrink("cosmo",       GlassType.Martini, Garnish.Lemon),
        new BarDrink("oldfashioned",GlassType.Rocks,   Garnish.Cherry),
        new BarDrink("whisky",      GlassType.Rocks,   Garnish.Ice),
        new BarDrink("mojito",      GlassType.Highball,Garnish.Mint),
        new BarDrink("lagoon",      GlassType.Highball,Garnish.Umbrella),
        new BarDrink("gintonic",    GlassType.Highball,Garnish.Lemon),
        new BarDrink("longisland",  GlassType.Highball,Garnish.Straw),
        new BarDrink("champagne",   GlassType.Flute,   Garnish.None),
        new BarDrink("wine",        GlassType.Wine,    Garnish.None),
        new BarDrink("tequila",     GlassType.Shot,    Garnish.Lemon),
        new BarDrink("manhattan",   GlassType.Coupe,   Garnish.Cherry),
        new BarDrink("daiquiri",    GlassType.Coupe,   Garnish.Lemon),
        new BarDrink("beer",        GlassType.Mug,     Garnish.None),
    };
    public Vector2Int priceRange = new Vector2Int(2, 15);

    [Header("Сцена")]
    public Transform glassesRoot;           // бокалы ставятся в ряд вдоль локальной Z
    public float spacing = 0.3f;
    public ClickableNote menuNote;
    public ClickableNote billNote;
    public Material glassMaterial;

    [Header("Модели художника (необязательно, индекс = GlassType / Garnish)")]
    public GameObject[] glassPrefabs;
    public GameObject[] garnishPrefabs;
    public GameObject[] lipstickPrefabs;    // индекс = GlassType
    public GameObject liquidPrefab;

    private static Color DrinkColor(string key)
    {
        switch (key)
        {
            case "wine":        return new Color(0.32f, 0.02f, 0.05f, 0.85f);
            case "cosmo":       return new Color(0.85f, 0.25f, 0.4f, 0.7f);
            case "lagoon":      return new Color(0.1f, 0.45f, 0.85f, 0.7f);
            case "mojito":      return new Color(0.75f, 0.9f, 0.6f, 0.45f);
            case "beer":        return new Color(0.85f, 0.6f, 0.15f, 0.8f);
            case "champagne":   return new Color(0.95f, 0.85f, 0.5f, 0.55f);
            case "longisland":  return new Color(0.45f, 0.22f, 0.08f, 0.8f);
            case "oldfashioned":
            case "manhattan":   return new Color(0.55f, 0.2f, 0.06f, 0.8f);
            case "tequila":     return new Color(0.95f, 0.8f, 0.45f, 0.6f);
            default:            return new Color(0.9f, 0.92f, 0.85f, 0.35f);   // мартини, джин, дайкири
        }
    }

    public int Answer { get; private set; }
    public int[] Prices { get; private set; }
    public List<int> Ordered { get; private set; } = new List<int>();
    public int TableNumber { get; private set; }

    void Start()
    {
        Answer = CasinoRound.Instance != null ? CasinoRound.Instance.WinningNumber : Random.Range(7, 37);
        Generate();
        BuildGlasses();

        if (menuNote != null) menuNote.SetNoteContent(MenuText);
        if (billNote != null) billNote.SetNoteContent(() => Loc.F("note.bill.text", TableNumber, Ordered.Count));
    }

    // Сначала ответ, потом улики: выбираем напитки и раскладываем цены так, чтобы сумма = Answer.
    private void Generate()
    {
        int k = Answer < 12 ? 3 : Random.Range(3, 5);
        k = Mathf.Min(k, menu.Count);

        var idx = new List<int>();
        for (int i = 0; i < menu.Count; i++) idx.Add(i);
        for (int i = idx.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (idx[i], idx[j]) = (idx[j], idx[i]); }
        Ordered = idx.GetRange(0, k);

        Prices = new int[menu.Count];
        for (int i = 0; i < Prices.Length; i++) Prices[i] = Random.Range(priceRange.x, priceRange.y + 1);

        int[] parts = SplitSum(Answer, k, priceRange.x, priceRange.y);
        for (int i = 0; i < k; i++) Prices[Ordered[i]] = parts[i];

        do TableNumber = Random.Range(1, 31); while (TableNumber == Answer);
        Debug.Log("[Bar] answer=" + Answer + " drinks=" + string.Join(" + ", Ordered.ConvertAll(i => menu[i].key + "(" + Prices[i] + ")")));
    }

    private static int[] SplitSum(int total, int k, int lo, int hi)
    {
        var p = new int[k];
        for (int attempt = 0; attempt < 2000; attempt++)
        {
            int sum = 0;
            for (int i = 0; i < k - 1; i++) { p[i] = Random.Range(lo, hi + 1); sum += p[i]; }
            p[k - 1] = total - sum;
            if (p[k - 1] >= lo && p[k - 1] <= hi) return p;
        }
        // запасной вариант — почти поровну
        int rest = total;
        for (int i = 0; i < k; i++) { p[i] = rest / (k - i); rest -= p[i]; }
        return p;
    }

    private string MenuText()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < menu.Count; i++)
        {
            var d = menu[i];
            sb.Append(Loc.F("bar.menu_line", Loc.T("drink." + d.key), Describe(d, false), Prices[i]));
            sb.Append('\n');
        }
        return sb.ToString();
    }

    // «коктейльный бокал-конус, оливка»
    public static string Describe(BarDrink d, bool capital)
    {
        string s = Loc.T("glass." + d.glass);
        if (d.garnish != Garnish.None) s += ", " + Loc.T("garnish." + d.garnish);
        if (capital && s.Length > 0) s = char.ToUpper(s[0]) + s.Substring(1);
        return s;
    }

    // ---------- бокалы на стойке ----------

    private void BuildGlasses()
    {
        if (glassesRoot == null) return;
        for (int i = glassesRoot.childCount - 1; i >= 0; i--) Destroy(glassesRoot.GetChild(i).gameObject);
        int lipstickOn = Random.Range(0, Ordered.Count);

        for (int i = 0; i < Ordered.Count; i++)
        {
            var d = menu[Ordered[i]];
            var go = new GameObject("Glass_" + d.key);
            go.transform.SetParent(glassesRoot, false);
            go.transform.localPosition = new Vector3(Random.Range(-0.04f, 0.04f), 0f, (i - (Ordered.Count - 1) * 0.5f) * spacing);
            go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

            float rimY, rimR;
            var glassPrefab = Pick(glassPrefabs, (int)d.glass);
            if (glassPrefab != null)
            {
                // модель художника: украшения — в точки крепления (docs/BarGlasses.md)
                var glass = Instantiate(glassPrefab, go.transform, false);
                Profile(d.glass, out rimY, out rimR);
                var gp = d.garnish != Garnish.None ? Pick(garnishPrefabs, (int)d.garnish) : null;
                if (gp != null)
                {
                    var anchor = glass.transform.Find(d.garnish == Garnish.Lemon ? "Anchor_Rim" : "Anchor_Inside");
                    Instantiate(gp, anchor != null ? anchor : glass.transform, false);
                }
                // остатки напитка той ночи
                var liquidAnchor = glass.transform.Find("Anchor_Liquid");
                if (liquidPrefab != null && liquidAnchor != null && d.garnish != Garnish.Ice)
                {
                    var disc = Instantiate(liquidPrefab, liquidAnchor, false);
                    var block = new MaterialPropertyBlock();
                    block.SetColor("_BaseColor", DrinkColor(d.key));
                    foreach (var r in disc.GetComponentsInChildren<MeshRenderer>()) r.SetPropertyBlock(block);
                }
                // след помады — на одном бокале за прохождение (кто-то пил с героем?)
                if (i == lipstickOn) { var lp = Pick(lipstickPrefabs, (int)d.glass); if (lp != null) Instantiate(lp, glass.transform, false); }
                foreach (var c in glass.GetComponentsInChildren<Collider>()) Destroy(c);
            }
            else
            {
                BuildPlaceholderGlass(go.transform, d.glass, out rimY, out rimR);
                if (d.garnish != Garnish.None) BuildPlaceholderGarnish(go.transform, d.garnish, rimY, rimR);
            }

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0, rimY * 0.5f, 0);
            col.size = new Vector3(rimR * 2.4f + 0.02f, rimY + 0.02f, rimR * 2.4f + 0.02f);
            var bg = go.AddComponent<BarGlass>();
            bg.drink = d;
        }
    }

    private static GameObject Pick(GameObject[] arr, int i) => arr != null && i < arr.Length ? arr[i] : null;

    // Силуэт бокала (r, y) снизу вверх, метры.
    private static Vector2[] ProfilePoints(GlassType t)
    {
        switch (t)
        {
            case GlassType.Highball: return new[] { V(0, 0), V(.035f, 0), V(.035f, .15f) };
            case GlassType.Rocks:    return new[] { V(0, 0), V(.044f, 0), V(.046f, .09f) };
            case GlassType.Martini:  return new[] { V(0, 0), V(.035f, 0), V(.035f, .004f), V(.005f, .01f), V(.005f, .1f), V(.062f, .17f) };
            case GlassType.Wine:     return new[] { V(0, 0), V(.035f, 0), V(.035f, .004f), V(.004f, .01f), V(.004f, .09f), V(.03f, .11f), V(.043f, .145f), V(.035f, .2f) };
            case GlassType.Flute:    return new[] { V(0, 0), V(.03f, 0), V(.03f, .004f), V(.004f, .01f), V(.004f, .09f), V(.02f, .12f), V(.026f, .23f) };
            case GlassType.Coupe:    return new[] { V(0, 0), V(.035f, 0), V(.035f, .004f), V(.004f, .01f), V(.004f, .1f), V(.04f, .112f), V(.057f, .14f) };
            case GlassType.Shot:     return new[] { V(0, 0), V(.02f, 0), V(.024f, .06f) };
            default:                 return new[] { V(0, 0), V(.04f, 0), V(.04f, .15f) };   // Mug
        }
    }
    private static Vector2 V(float r, float y) => new Vector2(r, y);

    private static void Profile(GlassType t, out float rimY, out float rimR)
    {
        var p = ProfilePoints(t);
        rimY = p[p.Length - 1].y; rimR = p[p.Length - 1].x;
    }

    private void BuildPlaceholderGlass(Transform parent, GlassType t, out float rimY, out float rimR)
    {
        var pts = ProfilePoints(t);
        Profile(t, out rimY, out rimR);
        var go = new GameObject("Glass");
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = Lathe(pts, 28);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = glassMaterial;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        if (t == GlassType.Mug)   // ручка
        {
            var h = Prim(PrimitiveType.Cube, parent, new Vector3(rimR + 0.02f, rimY * 0.5f, 0), new Vector3(0.012f, rimY * 0.6f, 0.012f), glassMaterial);
            Prim(PrimitiveType.Cube, parent, new Vector3(rimR + 0.01f, rimY * 0.78f, 0), new Vector3(0.025f, 0.012f, 0.012f), glassMaterial);
            Prim(PrimitiveType.Cube, parent, new Vector3(rimR + 0.01f, rimY * 0.22f, 0), new Vector3(0.025f, 0.012f, 0.012f), glassMaterial);
        }
    }

    // Токарный меш: профиль вращается вокруг Y. Стекло видно и изнутри, поэтому внутренняя сторона —
    // отдельные вершины с перевёрнутыми нормалями (если делить вершины между сторонами, нормали
    // взаимно гасятся до нуля — получаются NaN, чёрные точки и огромное свечение).
    private static Mesh Lathe(Vector2[] pts, int seg)
    {
        var outer = new List<Vector3>();
        var normals = new List<Vector3>();
        int n = pts.Length;
        for (int s = 0; s <= seg; s++)
        {
            float a = s * Mathf.PI * 2f / seg;
            float c = Mathf.Cos(a), sn = Mathf.Sin(a);
            for (int i = 0; i < n; i++)
            {
                var p = pts[i];
                outer.Add(new Vector3(p.x * c, p.y, p.x * sn));
                // нормаль профиля: перпендикуляр к касательной (r, y) → (dy, −dr), повёрнутый вокруг Y
                Vector2 prev = pts[Mathf.Max(i - 1, 0)], next = pts[Mathf.Min(i + 1, n - 1)];
                Vector2 tan = (next - prev).normalized;
                Vector2 nr = new Vector2(tan.y, -tan.x);
                if (p.x < 1e-4f || nr.sqrMagnitude < 1e-6f) nr = new Vector2(0f, -1f);   // центр донышка
                normals.Add(new Vector3(nr.x * c, nr.y, nr.x * sn).normalized);
            }
        }
        int count = outer.Count;
        var verts = new List<Vector3>(outer); verts.AddRange(outer);
        var norms = new List<Vector3>(normals); foreach (var v in normals) norms.Add(-v);
        var tris = new List<int>();
        for (int s = 0; s < seg; s++)
            for (int i = 0; i < n - 1; i++)
            {
                int a = s * n + i, b = (s + 1) * n + i;
                tris.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                tris.AddRange(new[] { count + a, count + b, count + a + 1, count + b, count + b + 1, count + a + 1 });
            }
        var m = new Mesh { name = "GlassLathe" };
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    private static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
    private static Material Mat(Color c, float smooth = 0.5f)
    {
        if (mats.TryGetValue(c, out var m) && m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        mats[c] = m;
        return m;
    }

    private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default)
    {
        var g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.transform.localEulerAngles = euler;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    private void BuildPlaceholderGarnish(Transform p, Garnish g, float rimY, float rimR)
    {
        var stick = Mat(new Color(0.85f, 0.75f, 0.55f));
        switch (g)
        {
            case Garnish.Olive:
                Prim(PrimitiveType.Cylinder, p, new Vector3(0.01f, rimY - 0.01f, 0), new Vector3(0.003f, 0.05f, 0.003f), stick, new Vector3(0, 0, 25));
                Prim(PrimitiveType.Sphere, p, new Vector3(0.0f, rimY - 0.04f, 0), new Vector3(0.018f, 0.022f, 0.018f), Mat(new Color(0.35f, 0.5f, 0.1f), 0.8f));
                break;
            case Garnish.Lemon:
                Prim(PrimitiveType.Cylinder, p, new Vector3(rimR, rimY, 0), new Vector3(0.045f, 0.003f, 0.045f), Mat(new Color(1f, 0.85f, 0.15f), 0.6f), new Vector3(0, 0, 90));
                break;
            case Garnish.Cherry:
                Prim(PrimitiveType.Sphere, p, new Vector3(rimR * 0.4f, rimY - 0.005f, 0), Vector3.one * 0.022f, Mat(new Color(0.7f, 0.02f, 0.05f), 0.9f));
                Prim(PrimitiveType.Cylinder, p, new Vector3(rimR * 0.4f + 0.004f, rimY + 0.017f, 0), new Vector3(0.002f, 0.014f, 0.002f), Mat(new Color(0.3f, 0.4f, 0.1f)), new Vector3(0, 0, -15));
                break;
            case Garnish.Umbrella:
                Prim(PrimitiveType.Cylinder, p, new Vector3(rimR * 0.5f, rimY + 0.01f, 0), new Vector3(0.003f, 0.06f, 0.003f), stick, new Vector3(0, 0, -20));
                Prim(PrimitiveType.Sphere, p, new Vector3(rimR * 0.5f + 0.02f, rimY + 0.065f, 0), new Vector3(0.08f, 0.02f, 0.08f), Mat(new Color(0.95f, 0.3f, 0.55f)), new Vector3(0, 0, -20));
                break;
            case Garnish.Mint:
                var mint = Mat(new Color(0.15f, 0.6f, 0.2f));
                for (int i = 0; i < 4; i++)
                    Prim(PrimitiveType.Sphere, p, new Vector3(Mathf.Cos(i * 1.6f) * 0.012f, rimY + 0.005f + i * 0.004f, Mathf.Sin(i * 1.6f) * 0.012f), new Vector3(0.025f, 0.006f, 0.016f), mint, new Vector3(20, i * 50, 0));
                break;
            case Garnish.Ice:
                var ice = Mat(new Color(0.85f, 0.95f, 1f), 0.95f);
                for (int i = 0; i < 3; i++)
                    Prim(PrimitiveType.Cube, p, new Vector3((i - 1) * 0.018f, 0.015f + (i % 2) * 0.012f, (i % 2) * 0.01f), Vector3.one * 0.022f, ice, new Vector3(i * 20, i * 35, i * 10));
                break;
            case Garnish.Straw:
                Prim(PrimitiveType.Cylinder, p, new Vector3(rimR * 0.3f, rimY * 0.7f, 0), new Vector3(0.006f, rimY * 0.5f, 0.006f), Mat(new Color(0.9f, 0.1f, 0.1f)), new Vector3(0, 0, -12));
                break;
        }
    }
}
