using UnityEngine;
using TMPro;

// Игральная карта в интерфейсе (инвентарь): лицом — ранг в углах и масть в центре,
// или рубашкой вверх, если карта ещё не найдена.
public class UICardView : MonoBehaviour
{
    public GameObject faceRoot;
    public GameObject backRoot;
    public TMP_Text center;
    public TMP_Text[] corners;
    public Color redColor = new Color(0.78f, 0.1f, 0.1f);
    public Color blackColor = new Color(0.08f, 0.08f, 0.09f);

    public void SetCard(string id)
    {
        if (faceRoot != null) faceRoot.SetActive(true);
        if (backRoot != null) backRoot.SetActive(false);
        string suit = Cards.Suit(id);
        Color c = suit == "H" || suit == "D" ? redColor : blackColor;
        if (center != null) center.text = Cards.SuitSprite(suit);
        if (corners != null)
            foreach (var t in corners)
                if (t != null) { t.text = Cards.Rank(id) + "\n<size=80%>" + Cards.SuitSprite(suit) + "</size>"; t.color = c; }
    }

    public void SetHidden()
    {
        if (faceRoot != null) faceRoot.SetActive(false);
        if (backRoot != null) backRoot.SetActive(true);
    }
}
