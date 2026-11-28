using UnityEngine;

// Сюжетная карта комнаты (K♠, K♥, …). Клик по ней — карта уходит в руку героя.
public class CardPickup : MonoBehaviour
{
    public string cardId = "KS";
    public string heroLineKey = "hero.card";
    public PlayerMovement player;

    private Camera cam;

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (cam == null || !InteractionInput.WorldClickPressed) return;

        Ray ray = InteractionInput.GetPointerRay(cam);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider.transform.IsChildOf(transform))
        {
            PickUp();
        }
    }

    public void PickUp()
    {
        Sfx.Play("card_pick", this);
        Sfx.Play2D("chime", 0.35f, 1.5f);
        GameProgress.AddCard(cardId);
        if (player != null) player.ShowHint(Loc.F("hint.card_found", Cards.Display(cardId)), 4f);
        Hero.Think(heroLineKey);
        gameObject.SetActive(false);
    }
}
