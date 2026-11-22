using UnityEngine;
using System.Collections.Generic;
using TMPro;

// Собирает карты, которые дают загадки комнаты, — из них складывается код двери.
public class DoorCodeManager : MonoBehaviour
{
    [Header("Головоломки, дающие карты")]
    public CabinetPuzzle cabinetPuzzle;
    public ClockPuzzle clockPuzzle;
    public LightsOutPuzzle lightsOutPuzzle;

    // источник ("cabinet", "clock", "lights") -> карта ("8H")
    private Dictionary<string, string> collectedCards = new Dictionary<string, string>();

    [Header("UI индикатор прогресса (не обязательно)")]
    public TextMeshProUGUI progressText;

    void Awake()
    {
        // Новая комната — новая «колода»: карты загадок не повторяются.
        Cards.ResetDeck();
    }

    void Start()
    {
        if (cabinetPuzzle != null) cabinetPuzzle.OnSolved += (card) => OnCardReceived("cabinet", card);
        if (clockPuzzle != null) clockPuzzle.OnSolved += (card) => OnCardReceived("clock", card);
        if (lightsOutPuzzle != null) lightsOutPuzzle.OnSolved += (card) => OnCardReceived("lights", card);

        UpdateProgressText();
    }

    private void OnCardReceived(string source, string card)
    {
        if (string.IsNullOrEmpty(card)) return;

        collectedCards[source] = card;
        Debug.Log("Получена карта от " + source + ": " + card);

        UpdateProgressText();
    }

    private void UpdateProgressText()
    {
        if (progressText != null)
        {
            progressText.text = collectedCards.Count + " / 3";
        }
    }

    public Dictionary<string, string> GetCollectedSymbols()
    {
        return collectedCards;
    }

    public bool AllSymbolsCollected()
    {
        return collectedCards.Count >= 3;
    }
}
