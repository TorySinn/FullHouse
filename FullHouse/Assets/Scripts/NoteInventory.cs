using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

// Инвентарь записок. Подобранная записка попадает сюда и сразу показывается.
// Tab открывает/закрывает окно, Esc тоже закрывает (через PauseMenu).
public class NoteInventory : MonoBehaviour
{
    public static NoteInventory Instance { get; private set; }

    [Header("Сколько записок всего в локации")]
    public int totalNotes = 3;

    [Header("UI")]
    public GameObject panel;
    public TMP_Text counterText;
    public Button[] slots;
    public TMP_Text[] slotLabels;
    public TMP_Text titleText;
    public TMP_Text bodyText;
    public ScrollRect bodyScroll;        // длинные записки (меню коктейлей) листаются колёсиком
    public TMP_Text cardsText;          // подпись «Карты в руке:»
    public int handSize = 5;            // фулл-хаус — пять карт
    public UICardView bigCard;          // крупная карта, если выбранная находка — карта
    public UICardView[] handCards;      // маленькие карты «в руке»; ненайденные — рубашкой вверх

    [Header("Цвета слотов")]
    public Color slotNormal = new Color(0.16f, 0.13f, 0.09f, 1f);
    public Color slotSelected = new Color(0.36f, 0.28f, 0.17f, 1f);
    public Color slotEmpty = new Color(0.10f, 0.09f, 0.08f, 1f);

    private class Entry { public string id, titleKey, cardId; public System.Func<string> content; public Texture image; }
    public RawImage noteImage;           // картинка находки (например, фишки) над текстом
    private readonly List<Entry> entries = new List<Entry>();
    private int selected = -1;

    void Awake()
    {
        Instance = this;
        if (panel != null) panel.SetActive(false);
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].onClick.AddListener(() => Select(index));
        }
        Refresh();
    }

    void OnEnable() { Loc.Changed += OnLanguageChanged; GameProgress.Changed += OnLanguageChanged; }
    void OnDisable() { Loc.Changed -= OnLanguageChanged; GameProgress.Changed -= OnLanguageChanged; }

    void Start()
    {
        InteractionInput.RegisterPanel(panel);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.tabKey.wasPressedThisFrame) return;

        if (panel.activeSelf) { panel.SetActive(false); Sfx.Play("paper"); }
        else if (!InteractionInput.IsUIOpen) Open(selected >= 0 ? selected : entries.Count - 1);
    }

    public int Count => entries.Count;

    // cardId — если находка является игральной картой (показывается картой, а не текстом).
    public void Add(string id, string titleKey, System.Func<string> content, string cardId = null, Texture image = null)
    {
        int index = entries.FindIndex(e => e.id == id);
        if (index < 0)
        {
            entries.Add(new Entry { id = id, titleKey = titleKey, content = content, cardId = cardId, image = image });
            index = entries.Count - 1;
        }
        else
        {
            entries[index].content = content;
            entries[index].cardId = cardId;
            entries[index].image = image;
        }
        Refresh();
        Open(index);
    }

    // Убрать находку (например, фишку, которую забрал крупье).
    public void Remove(string id)
    {
        int index = entries.FindIndex(e => e.id == id);
        if (index < 0) return;
        entries.RemoveAt(index);
        if (selected >= entries.Count) selected = entries.Count - 1;
        Refresh();
    }

    public bool Has(string id) => entries.Exists(e => e.id == id);

    public void Open(int index)
    {
        InteractionInput.CloseAllPanels(); // закрыть другие панели (например, код шкафа)
        if (!panel.activeSelf) Sfx.Play("paper");
        panel.SetActive(true);
        Select(index);
    }

    public void Select(int index)
    {
        selected = index >= 0 && index < entries.Count ? index : -1;
        Refresh();
        if (bodyScroll != null)
        {
            Canvas.ForceUpdateCanvases();
            bodyScroll.verticalNormalizedPosition = 1f;   // новая записка — с начала
        }
    }

    private void OnLanguageChanged() => Refresh();

    private void Refresh()
    {
        if (counterText != null) counterText.text = Loc.F("inv.counter", entries.Count, totalNotes);

        if (cardsText != null) cardsText.text = Loc.T("inv.cards");
        if (handCards != null)
        {
            for (int i = 0; i < handCards.Length; i++)
            {
                if (handCards[i] == null) continue;
                if (i < GameProgress.CollectedCards.Count) handCards[i].SetCard(GameProgress.CollectedCards[i]);
                else handCards[i].SetHidden();
            }
        }

        string selectedCard = selected >= 0 ? entries[selected].cardId : null;
        if (bigCard != null)
        {
            bigCard.gameObject.SetActive(!string.IsNullOrEmpty(selectedCard));
            if (!string.IsNullOrEmpty(selectedCard)) bigCard.SetCard(selectedCard);
        }

        if (noteImage != null)
        {
            var tex = selected >= 0 && string.IsNullOrEmpty(selectedCard) ? entries[selected].image : null;
            noteImage.texture = tex;
            var holder = noteImage.transform.parent != null && noteImage.transform.parent.name == "NoteImage"
                ? noteImage.transform.parent.gameObject : noteImage.gameObject;
            holder.SetActive(tex != null);
        }

        if (titleText != null && bodyText != null)
        {
            if (selected >= 0)
            {
                titleText.text = Loc.T(entries[selected].titleKey);
                bodyText.text = string.IsNullOrEmpty(selectedCard) ? entries[selected].content() : "";
            }
            else
            {
                titleText.text = entries.Count == 0 ? Loc.T("inv.empty") : "";
                bodyText.text = "";
            }
        }

        for (int i = 0; i < slots.Length; i++)
        {
            bool has = i < entries.Count;
            // строк ровно столько, сколько находок в комнате — лишние пустые «???» не путают игрока
            slots[i].gameObject.SetActive(i < Mathf.Max(totalNotes, entries.Count));
            slots[i].interactable = has;
            if (i < slotLabels.Length && slotLabels[i] != null)
            {
                slotLabels[i].text = has ? Loc.T(entries[i].titleKey) : "???";
                slotLabels[i].color = has ? new Color(0.95f, 0.9f, 0.8f) : new Color(0.45f, 0.42f, 0.38f);
            }
            var img = slots[i].targetGraphic as Image;
            if (img != null) img.color = !has ? slotEmpty : (i == selected ? slotSelected : slotNormal);
        }
    }
}
