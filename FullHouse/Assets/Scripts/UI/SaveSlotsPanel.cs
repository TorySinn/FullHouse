using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Экран выбора ячейки сохранения (как в Hollow Knight): 4 карточки. Пустая — «Новая игра»,
// занятая — комната, карты в руке, дата и крупно — сколько времени сыграно в этой ячейке.
// «Стереть» — с подтверждением. Строится кодом в канвасе меню (MainMenuController).
public class SaveSlotsPanel : MonoBehaviour
{
    public Action<int> OnPick;
    public Action OnBack;

    private static readonly Color Cream = new Color(0.95f, 0.93f, 0.89f);
    private static readonly Color Gold = new Color(1f, 0.84f, 0.59f);
    private static readonly Color Muted = new Color(0.72f, 0.69f, 0.64f);
    private static readonly Color CardBg = new Color(0.07f, 0.065f, 0.06f, 0.82f);
    private static readonly Color CardHover = new Color(0.16f, 0.13f, 0.09f, 0.9f);

    private TMP_FontAsset font;
    private Slot[] slots;

    private class Slot
    {
        public int index;
        public Image bg, icon;
        public bool hovered, used;
        public string scene;
        public TMP_Text number, title, details, timeCaption, time, erase, yes, no;
        public bool confirming;
    }

    public static SaveSlotsPanel Create(Transform canvas, TMP_FontAsset font)
    {
        var go = new GameObject("SaveSlotsPanel", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(90f, -270f); rt.sizeDelta = new Vector2(1180f, 760f);
        var panelImg = go.GetComponent<Image>(); panelImg.color = new Color(0.02f, 0.02f, 0.02f, 0.85f);
        if (MenuArt.I != null) MenuArt.Apply(panelImg, MenuArt.I.slotsPanel);
        var p = go.AddComponent<SaveSlotsPanel>();
        p.font = font;
        p.Build();
        go.SetActive(false);
        return p;
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Refresh();
        Sfx.Play2D("ui_open");
    }

    public void Close()
    {
        gameObject.SetActive(false);
        OnBack?.Invoke();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
    }

    void OnEnable() { Loc.Changed += Refresh; }
    void OnDisable() { Loc.Changed -= Refresh; }

    // ---------- построение ----------
    private void Build()
    {
        Text("Title", transform, "save.title", 54, new Vector2(40, -20), new Vector2(900, 80), Cream, TextAlignmentOptions.Left);
        slots = new Slot[SaveSystem.Slots];
        for (int i = 0; i < slots.Length; i++) slots[i] = BuildSlot(i, -115f - i * 140f);
        var back = Button("Back", transform, new Vector2(40, -680), new Vector2(400, 70), "settings.back", 44, () => { Sfx.Play2D("ui_close"); Close(); });
        back.alignment = TextAlignmentOptions.Left;
    }

    private Slot BuildSlot(int i, float y)
    {
        var s = new Slot { index = i };
        var card = new GameObject("Slot_" + (i + 1), typeof(RectTransform), typeof(Image));
        card.transform.SetParent(transform, false);
        var rt = (RectTransform)card.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(40, y); rt.sizeDelta = new Vector2(1100, 125);
        s.bg = card.GetComponent<Image>(); s.bg.color = CardBg;
        var outline = card.AddComponent<Outline>(); outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0f); outline.effectDistance = new Vector2(2, -2);
        var art = MenuArt.I;
        bool hasArt = art != null && art.slot != null;
        if (hasArt) outline.enabled = false;   // у папки «под лампой» своя золотая кромка
        var hover = card.AddComponent<Hover>();
        hover.onEnter = () =>
        {
            s.hovered = true; Sfx.Play2D("ui_hover");
            if (hasArt) Skin(s); else { s.bg.color = CardHover; outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0.6f); }
        };
        hover.onExit = () =>
        {
            s.hovered = false;
            if (hasArt) Skin(s); else { s.bg.color = CardBg; outline.effectColor = new Color(Gold.r, Gold.g, Gold.b, 0f); }
        };
        var btn = card.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
        btn.onClick.AddListener(() => { if (!s.confirming) { Sfx.Play2D("ui_confirm"); OnPick?.Invoke(i); } });

        s.number = Text("Number", card.transform, null, 76, new Vector2(22, -10), new Vector2(80, 105), Gold, TextAlignmentOptions.Center);
        s.number.text = (i + 1).ToString();
        // фото комнаты на скрепке (#36): скрепка выходит над папкой, название сдвинуто вправо
        float tx = 120f;
        if (hasArt)
        {
            var ic = new GameObject("RoomIcon", typeof(RectTransform), typeof(Image)); ic.transform.SetParent(card.transform, false);
            var irt = (RectTransform)ic.transform; irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, 1f);
            irt.anchoredPosition = new Vector2(104, -8); irt.sizeDelta = new Vector2(118, 118);
            s.icon = ic.GetComponent<Image>(); s.icon.raycastTarget = false; s.icon.preserveAspect = true;
            tx = 236f;
        }
        s.title = Text("Room", card.transform, null, 44, new Vector2(tx, -12), new Vector2(740 - tx, 60), Cream, TextAlignmentOptions.Left);
        // до колонки времени («12 ч 34 мин» справа) — раньше русская строка упиралась в неё
        s.details = Text("Details", card.transform, null, 26, new Vector2(tx + 2, -72), new Vector2(722 - tx, 40), Muted, TextAlignmentOptions.Left);
        s.details.enableAutoSizing = true; s.details.fontSizeMax = 26f; s.details.fontSizeMin = 17f;
        s.timeCaption = Text("TimeCaption", card.transform, "save.played", 24, new Vector2(760, -16), new Vector2(200, 32), Muted, TextAlignmentOptions.Right);
        s.time = Text("Time", card.transform, null, 40, new Vector2(700, -48), new Vector2(260, 56), Gold, TextAlignmentOptions.Right);
        s.erase = Button("Erase", card.transform, new Vector2(975, -40), new Vector2(115, 45), "save.erase", 26, () => { s.confirming = true; Sfx.Play2D("ui_click"); Show(s); });
        s.yes = Button("Yes", card.transform, new Vector2(800, -38), new Vector2(130, 50), "save.yes", 34, () => { SaveSystem.Delete(s.index); s.confirming = false; Sfx.Play2D("ui_error"); Show(s); });
        s.no = Button("No", card.transform, new Vector2(950, -38), new Vector2(130, 50), "save.no", 34, () => { s.confirming = false; Sfx.Play2D("ui_close"); Show(s); });
        return s;
    }

    // ---------- содержимое ----------
    private void Refresh()
    {
        if (slots == null) return;
        foreach (var s in slots) { s.confirming = false; Show(s); }
    }

    private void Show(Slot s)
    {
        var d = SaveSystem.Load(s.index);
        bool used = d != null;
        s.title.color = used ? Cream : Muted;
        if (s.confirming)
        {
            s.title.text = Loc.F("save.erase_q", s.index + 1);
            s.details.text = Loc.T("save.erase_warn");
        }
        else if (!used)
        {
            s.title.text = Loc.T("save.empty");
            s.details.text = Loc.T("save.empty_hint");
        }
        else
        {
            s.title.text = d.completed ? Loc.T("save.completed") : Loc.T("save.room_" + d.scene);
            string cards = d.cards != null && d.cards.Length > 0 ? string.Join(" ", Array.ConvertAll(d.cards, Cards.Display)) : Loc.T("save.no_cards");
            string when = DateTime.TryParse(d.savedAt, out var dt) ? dt.ToString("dd.MM.yy HH:mm") : d.savedAt;
            s.details.text = Loc.F("save.details", cards, when);
        }
        s.time.text = used ? SaveSystem.FormatTime(d.playTime) : "";
        s.timeCaption.gameObject.SetActive(used && !s.confirming);
        s.time.gameObject.SetActive(used && !s.confirming);
        s.used = used;
        s.scene = used ? d.scene : null;
        Skin(s);
        s.erase.transform.parent.gameObject.SetActive(used && !s.confirming);
        s.yes.transform.parent.gameObject.SetActive(s.confirming);
        s.no.transform.parent.gameObject.SetActive(s.confirming);
    }

    // Папка: занятая / пустая, обычная / под лампой; фото комнаты — только у занятой.
    private void Skin(Slot s)
    {
        var art = MenuArt.I;
        if (art == null || art.slot == null) return;
        Sprite spr = s.used ? (s.hovered ? art.slotHover : art.slot) : (s.hovered ? art.slotEmptyHover : art.slotEmpty);
        MenuArt.Apply(s.bg, spr != null ? spr : art.slot);
        if (s.icon != null)
        {
            int r = s.scene != null ? Array.IndexOf(SaveSystem.Rooms, s.scene) : -1;
            var ic = r >= 0 && art.roomIcons != null && r < art.roomIcons.Length ? art.roomIcons[r] : null;
            s.icon.sprite = ic;
            s.icon.gameObject.SetActive(ic != null && !s.confirming);
        }
    }

    // ---------- помощники ----------
    private TMP_Text Text(string n, Transform p, string key, float size, Vector2 pos, Vector2 box, Color c, TextAlignmentOptions align)
    {
        var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos; rt.sizeDelta = box;
        var t = go.AddComponent<TextMeshProUGUI>(); if (font != null) t.font = font;
        t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Ellipsis;
        if (key != null) { t.text = Loc.T(key); go.AddComponent<LocalizedText>().key = key; }
        return t;
    }

    // Текстовая кнопка в стиле меню (MenuButtonHover: отъезд, тёплый цвет, подчёркивание).
    private TMP_Text Button(string n, Transform p, Vector2 pos, Vector2 size, string key, float fontSize, Action onClick)
    {
        var go = new GameObject(n, typeof(RectTransform), typeof(Image)); go.transform.SetParent(p, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0, 0, 0, 0);   // ловит клики
        var label = Text("Label", go.transform, key, fontSize, Vector2.zero, size, Cream, TextAlignmentOptions.Center);
        var line = new GameObject("Underline", typeof(RectTransform), typeof(Image)); line.transform.SetParent(go.transform, false);
        var lrt = (RectTransform)line.transform; lrt.anchorMin = lrt.anchorMax = lrt.pivot = Vector2.zero; lrt.anchoredPosition = new Vector2(2, 4); lrt.sizeDelta = new Vector2(0, 3);
        line.GetComponent<Image>().color = new Color(Gold.r, Gold.g, Gold.b, 0f);
        var h = go.AddComponent<MenuButtonHover>(); h.label = label; h.underline = lrt; h.slide = 6f;
        var b = go.AddComponent<UnityEngine.UI.Button>(); b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => onClick());
        return label;
    }

    private class Hover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action onEnter, onExit;
        public void OnPointerEnter(PointerEventData e) => onEnter?.Invoke();
        public void OnPointerExit(PointerEventData e) => onExit?.Invoke();
        void OnDisable() => onExit?.Invoke();
    }
}
