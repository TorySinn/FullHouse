using System.Collections.Generic;
using UnityEngine;

// Игральные карты. Внутри карта — короткий код: ранг + масть (S♠ H♥ D♦ C♣), например "KS", "10H".
// Для показа игроку масть рисуется спрайтом TextMeshPro: <sprite name="suit_S">.
public static class Cards
{
    public static readonly string[] Ranks = { "A", "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K" };
    public static readonly string[] Suits = { "S", "H", "D", "C" };

    // Короли и семёрки — сюжетные карты (фулл-хаус K-K-K-7-7), в кодах загадок не выпадают.
    private static readonly HashSet<string> excludedRanks = new HashSet<string> { "K", "7" };
    private static readonly HashSet<string> used = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => used.Clear();

    // Новая «колода» для комнаты: карты в кодах не повторяются.
    public static void ResetDeck() => used.Clear();

    public static string Draw()
    {
        for (int attempt = 0; attempt < 200; attempt++)
        {
            string rank = Ranks[Random.Range(0, Ranks.Length)];
            if (excludedRanks.Contains(rank)) continue;
            string id = rank + Suits[Random.Range(0, Suits.Length)];
            if (used.Add(id)) return id;
        }
        return "AS";
    }

    public static string Rank(string id) => string.IsNullOrEmpty(id) ? "" : id.Substring(0, id.Length - 1);
    public static string Suit(string id) => string.IsNullOrEmpty(id) ? "" : id.Substring(id.Length - 1);

    public static string SuitSprite(string suit) => "<sprite name=\"suit_" + suit + "\">";

    // Текст для игрока: «K♠» (масть — спрайт).
    public static string Display(string id) => Rank(id) + SuitSprite(Suit(id));

    // Крупно — для окна инвентаря.
    public static string BigDisplay(string id) => "<size=300%>" + Display(id) + "</size>";

    // Показать карту на объекте с PlayingCardView (карты загадок случайные).
    public static void ShowOn(GameObject obj, string id)
    {
        if (obj == null) return;
        var view = obj.GetComponent<PlayingCardView>();
        if (view != null) view.SetCard(id);
    }
}

// Прогресс игрока по всей игре: собранные сюжетные карты (одна за комнату).
public static class GameProgress
{
    public static readonly List<string> CollectedCards = new List<string>();
    public static event System.Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { CollectedCards.Clear(); Changed = null; }

    public static void NewGame()
    {
        CollectedCards.Clear();
        Changed?.Invoke();
    }

    // Загрузка сохранения: карты в руке — как в ячейке.
    public static void LoadCards(IEnumerable<string> cards)
    {
        CollectedCards.Clear();
        if (cards != null) foreach (var c in cards) if (!string.IsNullOrEmpty(c) && !CollectedCards.Contains(c)) CollectedCards.Add(c);
        Changed?.Invoke();
    }

    public static bool HasCard(string id) => CollectedCards.Contains(id);

    public static void AddCard(string id)
    {
        if (CollectedCards.Contains(id)) return;
        CollectedCards.Add(id);
        Changed?.Invoke();
    }
}
