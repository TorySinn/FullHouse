using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Сейф в шкафу (#32). Нужен отцовский ключ (из тайника) и код из пяти штампов «РЕКВИЗИТ».
// С ключом клик открывает окно кода (5 барабанов, колёсико / стрелки, «Открыть»). Неверно — окно
// остаётся, цифры мигают. Верно — дверца открывается, внутри 7♣ и записка прошлого участника.
public class HomeSafe : MonoBehaviour
{
    public Transform door;
    public Vector3 doorOpenEuler = new Vector3(0f, 100f, 0f);
    public Transform dial;
    public GameObject[] insideItems;          // карта и записка — включаются при открытии
    public Collider clickCollider;
    public Canvas canvas;                     // где строить окно кода
    public float maxDistance = 3f;

    private GameObject panel;
    private TMP_Text[] digitTexts;
    private TMP_Text wrongText;
    private RectTransform plate;
    private int[] input;
    private bool open, keyUsed;
    private Camera cam;

    void Start()
    {
        foreach (var g in insideItems) if (g != null) g.SetActive(false);
    }

    void Update()
    {
        if (open || !InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(InteractionInput.GetPointerRay(cam), out RaycastHit hit, maxDistance) && hit.collider.transform.IsChildOf(transform))
            Click();
    }

    void Click()
    {
        if (!HomeRound.Has("father_key")) { Sfx.Play("door_locked", this, 0.6f); Hero.Think("hero.safe_nokey"); return; }
        if (!keyUsed) { keyUsed = true; Sfx.Play("metal_click", this); Hero.Think("hero.safe_key"); }
        if (panel == null) Build();
        panel.SetActive(true);
        Sfx.Play2D("ui_open");
    }

    private int Length => HomeRound.Instance != null ? HomeRound.Instance.Fakes.Count : 5;

    public void Step(int i, int d)
    {
        input[i] = (input[i] + d + 10) % 10;
        digitTexts[i].text = input[i].ToString();
        Sfx.Play2D("ui_tick");
        if (dial != null) dial.Rotate(0f, 0f, 36f * d, Space.Self);
    }

    public void Submit()
    {
        var code = HomeRound.Instance != null ? HomeRound.Instance.CodeDigits : new int[0];
        bool ok = code.Length == input.Length;
        for (int i = 0; ok && i < input.Length; i++) ok = input[i] == code[i];
        if (!ok) { Sfx.Play2D("ui_error"); StopAllCoroutines(); StartCoroutine(Wrong()); return; }
        panel.SetActive(false);
        StartCoroutine(Open());
    }

    private IEnumerator Wrong()
    {
        wrongText.gameObject.SetActive(true);
        Vector2 b = plate.anchoredPosition;
        for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
        {
            bool red = Mathf.Repeat(t, 0.2f) < 0.12f;
            foreach (var d in digitTexts) d.color = red ? new Color(0.9f, 0.2f, 0.15f) : Color.white;
            plate.anchoredPosition = b + new Vector2(Mathf.Sin(t * 70f) * 10f * (1f - t / 0.45f), 0f);
            yield return null;
        }
        foreach (var d in digitTexts) d.color = Color.white;
        plate.anchoredPosition = b;
        yield return new WaitForSecondsRealtime(0.9f);
        wrongText.gameObject.SetActive(false);
    }

    private IEnumerator Open()
    {
        open = true;
        Sfx.Play("bolt_slide", this);
        yield return new WaitForSeconds(0.4f);
        Sfx.Play("door_creak", this);
        if (clickCollider != null) clickCollider.enabled = false;
        foreach (var g in insideItems) if (g != null) g.SetActive(true);
        if (door != null)
        {
            Quaternion r0 = door.localRotation, r1 = r0 * Quaternion.Euler(doorOpenEuler);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f) { door.localRotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0, 1, t)); yield return null; }
            door.localRotation = r1;
        }
        Sfx.Applause();
        Hero.Think("hero.safe_open");
        RadioBroadcast.React("radio.react_safe");
    }

    // ---------- окно кода (строится кодом в игровом Canvas) ----------
    private void Build()
    {
        input = new int[Length];
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        TMP_FontAsset font = null;
        foreach (var t in canvas.GetComponentsInChildren<TMP_Text>(true)) { font = t.font; break; }

        panel = new GameObject("SafeCodePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        var prt = (RectTransform)panel.transform; prt.anchorMin = Vector2.zero; prt.anchorMax = Vector2.one; prt.offsetMin = prt.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        InteractionInput.RegisterPanel(panel);

        plate = Rect("Plate", panel.transform, new Vector2(150 * input.Length + 120, 560), Vector2.zero, new Color(0.11f, 0.1f, 0.09f, 0.97f));
        var frame = Rect("Frame", plate, plate.sizeDelta - new Vector2(16, 16), Vector2.zero, new Color(0, 0, 0, 0));
        frame.gameObject.AddComponent<Outline>().effectColor = new Color(0.75f, 0.6f, 0.35f, 0.8f);
        Text("Title", plate, "safe.title", 54, new Vector2(0, 205), new Vector2(900, 80), new Color(1f, 0.84f, 0.59f));

        digitTexts = new TMP_Text[input.Length];
        float x0 = -(input.Length - 1) * 75f;
        for (int i = 0; i < input.Length; i++)
        {
            int idx = i;
            var col = Rect("Wheel_" + i, plate, new Vector2(120, 190), new Vector2(x0 + i * 150f, 10), new Color(0.85f, 0.82f, 0.74f, 0.12f));
            col.gameObject.AddComponent<SafeWheelScroll>().Init(this, idx);
            digitTexts[i] = Text("Digit", col, null, 110, Vector2.zero, new Vector2(120, 190), Color.white);
            digitTexts[i].text = "0";
            Button(col, "▲", new Vector2(0, 135), () => Step(idx, 1));
            Button(col, "▼", new Vector2(0, -135), () => Step(idx, -1));
        }
        Button(plate, Loc.T("safe.open"), new Vector2(0, -225), Submit, 300);
        wrongText = Text("Wrong", plate, "cab.wrong", 40, new Vector2(0, -170), new Vector2(600, 60), new Color(0.95f, 0.3f, 0.25f));
        wrongText.gameObject.SetActive(false);
        Text("Hint", plate, "safe.hint", 26, new Vector2(0, 160), new Vector2(900, 40), new Color(0.8f, 0.78f, 0.72f, 0.7f));

        RectTransform Rect(string n, Transform p, Vector2 size, Vector2 pos, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.sizeDelta = size; rt.anchoredPosition = pos;
            go.GetComponent<Image>().color = c; return rt;
        }
        TMP_Text Text(string n, Transform p, string key, float size, Vector2 pos, Vector2 box, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.sizeDelta = box; rt.anchoredPosition = pos;
            var t = go.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
            t.fontSize = size; t.color = c; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false;
            if (key != null) { t.text = Loc.T(key); go.AddComponent<LocalizedText>().key = key; }
            return t;
        }
        Button Button(Transform p, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick, float w = 110)
        {
            var rt = Rect("Btn", p, new Vector2(w, 70), pos, new Color(0.3f, 0.24f, 0.16f, 0.9f));
            var b = rt.gameObject.AddComponent<Button>(); b.onClick.AddListener(onClick);
            var t = Text("Label", rt, null, 40, Vector2.zero, new Vector2(w, 70), new Color(1f, 0.9f, 0.7f)); t.text = label;
            return b;
        }
    }
}

// Колёсико мыши над барабаном сейфа.
public class SafeWheelScroll : MonoBehaviour, IScrollHandler
{
    private HomeSafe safe; private int index;
    public void Init(HomeSafe s, int i) { safe = s; index = i; }
    public void OnScroll(PointerEventData e) { if (e.scrollDelta.y != 0) safe.Step(index, e.scrollDelta.y > 0 ? 1 : -1); }
}
