using UnityEngine;

// Записка в мире. Клик по ней (через прицел) забирает её в инвентарь
// и сразу показывает текст.
public class ClickableNote : MonoBehaviour
{
    [Header("Записка")]
    public string noteId = "note";
    public string noteTitleKey = "note.cabinet"; // ключ локализации заголовка (Loc)
    public string noteContentKey = "";           // для сюжетных записок: текст целиком из Loc
    public Texture image;                        // картинка находки в инвентаре (необязательно)

    // Текст строится в момент показа, чтобы менялся вместе с языком.
    private System.Func<string> content = () => "";

    private Camera cam;

    void Awake()
    {
        if (!string.IsNullOrEmpty(noteContentKey))
        {
            string key = noteContentKey;
            content = () => Loc.T(key);
        }
    }

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (cam == null) return;

        if (InteractionInput.WorldClickPressed)
        {
            Ray ray = InteractionInput.GetPointerRay(cam);

            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider.GetComponentInParent<ClickableNote>() == this)
            {
                Collect();
            }
        }
    }

    public void Collect()
    {
        Sfx.Play(GetComponent<PlayingCardView>() != null ? "card_pick" : "paper", this);
        if (NoteInventory.Instance != null)
        {
            // Если это игральная карта — в инвентаре она показывается картой.
            var card = GetComponent<PlayingCardView>();
            string cardId = card != null ? card.cardId : null;
            NoteInventory.Instance.Add(noteId, noteTitleKey, content, cardId, image);
        }
        gameObject.SetActive(false);
    }

    public void SetNoteContent(System.Func<string> builder)
    {
        content = builder ?? (() => "");
    }

    public void SetNoteContent(string text)
    {
        content = () => text;
    }

    public string CurrentContent => content();
}
