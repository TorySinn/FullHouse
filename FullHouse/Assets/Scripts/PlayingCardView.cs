using UnityEngine;
using TMPro;

// Внешний вид игральной карты в мире: ранг в углах и масть в центре.
// Карта может меняться в игре (карты загадок случайные) — вызывайте SetCard.
public class PlayingCardView : MonoBehaviour
{
    public string cardId = "";
    public TMP_Text center;
    public TMP_Text[] corners;
    public Color redColor = new Color(0.78f, 0.1f, 0.1f);
    public Color blackColor = new Color(0.08f, 0.08f, 0.09f);

    void Awake()
    {
        if (!string.IsNullOrEmpty(cardId)) SetCard(cardId);
    }

    public void SetCard(string id)
    {
        cardId = id;
        string suit = Cards.Suit(id);
        Color c = suit == "H" || suit == "D" ? redColor : blackColor;
        if (center != null) center.text = Cards.SuitSprite(suit);
        if (corners != null)
            foreach (var t in corners)
                if (t != null) { t.text = Cards.Rank(id); t.color = c; }
    }
}
