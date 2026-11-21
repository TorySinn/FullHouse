using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class DoorCodeManager : MonoBehaviour
{
    [Header("Головоломки, дающие символы")]
    public CabinetPuzzle cabinetPuzzle;
    public ClockPuzzle clockPuzzle;
    public LightsOutPuzzle lightsOutPuzzle;

    private Dictionary<string, char> collectedSymbols = new Dictionary<string, char>();

    [Header("UI индикатор прогресса (не обязательно)")]
    public TextMeshProUGUI progressText;

    void Start()
    {
        if (cabinetPuzzle != null)
        {
            cabinetPuzzle.OnSolved += (symbol) => OnSymbolReceived("cabinet", symbol);
        }

        if (clockPuzzle != null)
        {
            clockPuzzle.OnSolved += (symbol) => OnSymbolReceived("clock", symbol);
        }

        if (lightsOutPuzzle != null)
        {
            lightsOutPuzzle.OnSolved += (symbol) => OnSymbolReceived("lights", symbol);
        }

        UpdateProgressText();
    }

    private void OnSymbolReceived(string source, string symbol)
    {
        if (symbol.Length == 0) return;

        collectedSymbols[source] = symbol[0];
        Debug.Log("Получен символ от " + source + ": " + symbol);

        UpdateProgressText();
    }

    private void UpdateProgressText()
    {
        if (progressText != null)
        {
            progressText.text = "Собрано символов: " + collectedSymbols.Count + " / 3";
        }
    }

    public Dictionary<string, char> GetCollectedSymbols()
    {
        return collectedSymbols;
    }

    public bool AllSymbolsCollected()
    {
        return collectedSymbols.Count >= 3;
    }
}