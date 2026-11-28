using System.Collections;
using UnityEngine;

// Табло «Джекпот дня»: бегущие огни, а раз в ~interval секунд на долю секунды вместо надписи
// мелькают три символа выигрышной комбинации (картинки с ленты барабана).
public class JackpotBoardFlash : MonoBehaviour
{
    public Renderer display;              // тёмная панель табло (её материал — шаблон для символов)
    public Renderer title;                // надпись «ДЖЕКПОТ ДНЯ»
    public Transform bulbsRoot;
    public Texture symbolAtlas;           // текстура ленты барабана
    public Rect[] symbolUV = new Rect[8]; // область каждого символа на атласе (считается при сборке сцены)
    public float symbolRoll = 0f;         // поворот картинки, если лента на атласе лежит боком
    public float symbolSize = 0.5f;
    public float symbolGap = 0.68f;
    public float interval = 20f;
    public float alertTime = 1.2f;        // огни часто мигают перед показом
    public float showTime = 1.2f;
    public Light boardLight;
    public Color frameColor = new Color(1f, 0.25f, 0.85f);
    public float firstDelay = 8f;
    public Color bulbColor = new Color(1f, 0.72f, 0.32f);

    private Renderer[] bulbs;
    private bool[] dead;
    private Renderer[] symbols;
    public bool oneAtATime = true;
    private readonly System.Collections.Generic.List<int> queue = new System.Collections.Generic.List<int>();
    public int LastShownSlot { get; private set; } = -1;
    private Renderer[] frames = new Renderer[3];
    private MaterialPropertyBlock block;
    private bool showing;
    private bool seenByHero;
    private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

    public int TimesShown { get; private set; }
    public bool Showing => showing;

    void Start()
    {
        block = new MaterialPropertyBlock();
        if (bulbsRoot != null)
        {
            bulbs = bulbsRoot.GetComponentsInChildren<Renderer>();
            dead = new bool[bulbs.Length];
            for (int i = 0; i < bulbs.Length; i++)
                dead[i] = bulbs[i].sharedMaterial != null && bulbs[i].sharedMaterial.name.Contains("Dead");
        }
        BuildSymbols();
        StartCoroutine(Loop());
    }

    private void BuildSymbols()
    {
        var round = BackroomRound.Instance;
        symbols = new Renderer[3];
        for (int i = 0; i < 3; i++)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "JackpotSymbol_" + (i + 1);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(transform, false);
            // табло смотрит вдоль +Z, квад — вдоль −Z: разворот на 180°. Слева направо = барабаны 1→3.
            // у табло, как у автомата, +X — слева для зрителя: барабан 1 (левый) — на +X
            q.transform.localPosition = new Vector3((1 - i) * symbolGap, 0f, 0.078f);
            q.transform.localRotation = Quaternion.Euler(0f, 180f, symbolRoll);
            q.transform.localScale = new Vector3(symbolSize, symbolSize, 1f);
            var r = q.GetComponent<Renderer>();
            var m = display != null ? new Material(display.sharedMaterial) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            int s = round != null ? round.Combo[i] : i;
            m.mainTexture = symbolAtlas;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", symbolAtlas);
            var uv = symbolUV != null && symbolUV.Length > s ? symbolUV[s] : new Rect(0, 0, 1, 1);
            m.mainTextureScale = uv.size; m.mainTextureOffset = uv.position;
            if (m.HasProperty("_BaseMap")) { m.SetTextureScale("_BaseMap", uv.size); m.SetTextureOffset("_BaseMap", uv.position); }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.enabled = false;
            symbols[i] = r;

            // светящаяся рамка за символом — неоновая, как всё в зале
            var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
            f.name = "JackpotFrame_" + (i + 1);
            Destroy(f.GetComponent<Collider>());
            f.transform.SetParent(transform, false);
            f.transform.localPosition = new Vector3((1 - i) * symbolGap, 0f, 0.0765f);
            f.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            f.transform.localScale = new Vector3(symbolSize + 0.07f, symbolSize + 0.07f, 1f);
            var fr = f.GetComponent<Renderer>();
            var fm = display != null ? new Material(display.sharedMaterial) : new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            fm.mainTexture = null;
            if (fm.HasProperty("_BaseMap")) fm.SetTexture("_BaseMap", null);
            if (fm.HasProperty("_BaseColor")) fm.SetColor("_BaseColor", frameColor);
            fm.color = frameColor;
            fr.sharedMaterial = fm;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fr.enabled = false;
            frames[i] = fr;
        }
    }

    private IEnumerator Loop()
    {
        float next = Time.time + firstDelay + Random.Range(0f, 4f);
        int step = 0;
        while (true)
        {
            if (!showing)
            {
                SetBulbs(i => (i + step) % 4 == 0 ? 1f : 0.15f);
                step++;
            }
            if (Time.time >= next)
            {
                yield return Show();
                next = Time.time + interval + Random.Range(-3f, 3f);
            }
            yield return new WaitForSeconds(0.12f);
        }
    }

    // Показать комбинацию (вызывается и из отладки). Сначала табло «зовёт»: огни часто мигают,
    // подсветка вспыхивает — чтобы игрок успел повернуться; потом символы в светящихся рамках.
    public IEnumerator Show()
    {
        showing = true;
        float baseLight = boardLight != null ? boardLight.intensity : 0f;
        Sfx.Play("board_beep", transform.position, 1f, 1f); Sfx.Play("board_beep", transform.position, 0.8f, 1.25f);
        for (float t = 0f; t < alertTime; t += 0.09f)
        {
            bool on = Mathf.FloorToInt(t / 0.09f) % 2 == 0;
            SetBulbs(i => on ? 1.8f : 0f);
            if (boardLight != null) boardLight.intensity = baseLight * (on ? 2.2f : 0.6f);
            yield return new WaitForSeconds(0.09f);
        }
        if (boardLight != null) boardLight.intensity = baseLight * 1.8f;
        SetBulbs(i => 1.8f);
        if (title != null) title.enabled = false;
        // За один показ — один символ на своём месте; остальные рамки тусклые и пустые.
        // Места идут в случайном порядке, каждые три показа — все три символа.
        if (oneAtATime)
        {
            if (queue.Count == 0)
            {
                queue.AddRange(new[] { 0, 1, 2 });
                for (int i = 0; i < 3; i++) { int r = Random.Range(i, 3); (queue[i], queue[r]) = (queue[r], queue[i]); }
            }
            LastShownSlot = queue[0]; queue.RemoveAt(0);
            for (int i = 0; i < 3; i++)
            {
                symbols[i].enabled = i == LastShownSlot;
                if (frames[i] != null)
                {
                    frames[i].enabled = true;
                    frames[i].sharedMaterial.SetColor("_BaseColor", i == LastShownSlot ? frameColor : frameColor * 0.18f);
                }
            }
        }
        else
        {
            foreach (var s in symbols) s.enabled = true;
            foreach (var f in frames) if (f != null) f.enabled = true;
        }
        TimesShown++;
        // первый раз, когда герой смотрит на табло во время показа, — подсказка, что это и есть комбинация
        var cam = Camera.main;
        if (!seenByHero && cam != null && Vector3.Dot(cam.transform.forward, (transform.position - cam.transform.position).normalized) > 0.8f)
        { seenByHero = true; Hero.Think("hero.jackpot_seen"); }
        yield return ShowSymbolsOnly();
        if (boardLight != null) boardLight.intensity = baseLight;
        showing = false;
    }

    private IEnumerator ShowSymbolsOnly()
    {
        yield return new WaitForSeconds(showTime);
        foreach (var s in symbols) s.enabled = false;
        foreach (var f in frames) if (f != null) f.enabled = false;
        if (title != null) title.enabled = true;
    }

    // Для скриншотов: символы сразу, без предупреждения.
    public void ShowNow()
    {
        if (title != null) title.enabled = false;
        foreach (var s in symbols) s.enabled = true;
        foreach (var f in frames) if (f != null) f.enabled = true;
        SetBulbs(i => 1.8f);
    }

    private void SetBulbs(System.Func<int, float> level)
    {
        if (bulbs == null) return;
        for (int i = 0; i < bulbs.Length; i++)
        {
            if (dead[i]) continue;
            block.SetColor(Emission, bulbColor * (1.8f * level(i)));
            bulbs[i].SetPropertyBlock(block);
        }
    }
}
