using TMPro;
using UnityEngine;

// Афиша шоу «Фулл-хаус» в коридоре: название, карта крупно и номер выпуска.
// Текст создаётся при старте (TMP из редактора теряет смещение при сохранении сцены).
// Клик — мысль героя о карте и номере. Где король — счастливый номер.
public class ExitPoster : MonoBehaviour
{
    public Transform face;                    // центр поля афиши, +Z — от стены
    public Vector2 size = new Vector2(0.56f, 0.86f);
    public TMP_FontAsset font;
    public Color ink = new Color(0.96f, 0.86f, 0.55f);

    public string Card { get; private set; }
    public int Number { get; private set; }
    public bool IsKing { get; private set; }

    private TextMeshPro title, big, issue, tagLine;
    private bool seen;

    public void Setup(string card, int number, bool king)
    {
        Card = card; Number = number; IsKing = king;
        if (title == null)
        {
            // у каждой строки своя полоса внутри поля; шрифт уменьшается под ширину (русские строки длиннее)
            title = Make("Title", new Vector2(0f, size.y * 0.37f), new Vector2(size.x * 0.84f, size.y * 0.13f), 0.9f, FontStyles.Bold);
            big = Make("Card", new Vector2(0f, size.y * 0.06f), new Vector2(size.x * 0.84f, size.y * 0.4f), 3.2f, FontStyles.Bold);
            issue = Make("Issue", new Vector2(0f, -size.y * 0.25f), new Vector2(size.x * 0.84f, size.y * 0.11f), 0.75f, FontStyles.Bold);
            tagLine = Make("Tag", new Vector2(0f, -size.y * 0.39f), new Vector2(size.x * 0.84f, size.y * 0.08f), 0.45f, FontStyles.Italic);
            Loc.Changed += Refresh;
        }
        Refresh();
        var ct = GetComponentInChildren<ClickTarget>();
        if (ct != null) ct.onClick = OnClick;
    }

    void OnDestroy() { Loc.Changed -= Refresh; }

    private TextMeshPro Make(string n, Vector2 at, Vector2 box, float fs, FontStyles st)
    {
        var go = new GameObject(n, typeof(RectTransform));
        go.transform.SetParent(face != null ? face : transform, false);
        go.transform.localPosition = new Vector3(at.x, at.y, 0.004f);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // лицом от стены
        var t = go.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        ((RectTransform)go.transform).sizeDelta = box;
        t.fontSize = fs; t.fontStyle = st; t.color = ink;
        t.enableAutoSizing = true; t.fontSizeMax = fs; t.fontSizeMin = fs * 0.25f;
        t.alignment = TextAlignmentOptions.Center; t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private void Refresh()
    {
        if (title == null) return;
        title.text = Loc.T("exit.poster_title");
        big.text = Cards.Display(Card);
        issue.text = Loc.F("exit.poster_issue", Number);
        tagLine.text = Loc.T("exit.poster_tag");
    }

    private void OnClick()
    {
        Hero.Think(() => Loc.F(IsKing ? "hero.poster_king" : "hero.poster_other", Cards.Display(Card), Number));
        if (!seen) { seen = true; if (ExitRound.Instance != null) ExitRound.Instance.PosterSeen(); }
    }
}
