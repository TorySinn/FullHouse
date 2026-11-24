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
    public float showTime = 0.5f;
    public float firstDelay = 8f;
    public Color bulbColor = new Color(1f, 0.72f, 0.32f);

    private Renderer[] bulbs;
    private bool[] dead;
    private Renderer[] symbols;
    private MaterialPropertyBlock block;
    private bool showing;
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
            q.transform.localPosition = new Vector3((i - 1) * symbolGap, 0f, 0.078f);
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

    // Показать комбинацию (вызывается и из отладки).
    public IEnumerator Show()
    {
        showing = true;
        SetBulbs(i => 1.6f);
        if (title != null) title.enabled = false;
        foreach (var s in symbols) s.enabled = true;
        TimesShown++;
        yield return new WaitForSeconds(showTime);
        foreach (var s in symbols) s.enabled = false;
        if (title != null) title.enabled = true;
        showing = false;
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
