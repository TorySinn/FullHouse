using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Игральная карта в интерфейсе (инвентарь): лицом — ранг в углах и масть в центре,
// или рубашкой вверх, если карта ещё не найдена. Лицо и рубашка — текстуры карт художника
// (PlayingCard_Face / _Back, у королей — портрет вместо большой масти).
public class UICardView : MonoBehaviour
{
    public GameObject faceRoot;
    public GameObject backRoot;
    public TMP_Text center;
    public TMP_Text[] corners;
    public Color redColor = new Color(0.78f, 0.1f, 0.1f);
    public Color blackColor = new Color(0.08f, 0.08f, 0.09f);

    [Header("Текстуры карт художника (необязательно)")]
    public RawImage faceArt;
    public RawImage backArt;
    public Texture faceTexture, backTexture;
    public Texture[] kingTextures = new Texture[4];   // S, H, D, C

    public void SetCard(string id)
    {
        if (faceRoot != null) faceRoot.SetActive(true);
        if (backRoot != null) backRoot.SetActive(false);
        string suit = Cards.Suit(id);
        bool king = Cards.Rank(id) == "K";
        Color c = suit == "H" || suit == "D" ? redColor : blackColor;

        Texture art = faceTexture;
        if (king && kingTextures != null)
        {
            int i = System.Array.IndexOf(Cards.Suits, suit);
            if (i >= 0 && i < kingTextures.Length && kingTextures[i] != null) art = kingTextures[i];
        }
        if (faceArt != null) { faceArt.texture = art; faceArt.enabled = art != null; }

        if (center != null)
        {
            center.text = Cards.SuitSprite(suit);
            center.gameObject.SetActive(!(king && art != faceTexture));   // у короля — портрет
        }
        if (corners != null)
            foreach (var t in corners)
                if (t != null) { t.text = Cards.Rank(id) + "\n<size=80%>" + Cards.SuitSprite(suit) + "</size>"; t.color = c; }
    }

    public void SetHidden()
    {
        if (faceRoot != null) faceRoot.SetActive(false);
        if (backRoot != null) backRoot.SetActive(true);
        if (backArt != null) { backArt.texture = backTexture; backArt.enabled = backTexture != null; }
    }
}
