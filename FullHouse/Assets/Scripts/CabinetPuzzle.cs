using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class CabinetPuzzle : MonoBehaviour
{
    [Header("Связь с полом")]
    public FloorGridGenerator floorGrid;

    [Header("Связь с часами (для текста записки)")]
    public ClockPuzzle clockPuzzle;

    [Header("Настройки кода")]
    public int codeLength = 4;

    [Header("Интерфейс ввода (4 барабана с цифрами)")]
    public TextMeshProUGUI[] digitDisplays;

    [Header("Записка (показывается после решения)")]
    public GameObject noteItemObject; 
    public ClickableNote noteScript;

    [Header("Нацарапанное время для часов (на задней стенке шкафа)")]
    public ScratchedText scratchedTime;

    [Header("Ключ от цепи (появляется в шкафу после решения)")]
    public GameObject chainKeyObject;

    [Header("Что происходит при решении")]
    public GameObject cabinetDoorVisual;
    public CabinetDoors cabinetDoors;   // створки, которые распахиваются
    public GameObject codePanel;        // панель ввода кода — закрывается при решении
    private string symbolForDoor;

    private List<int> generatedCode = new List<int>();
    private int[] currentInput;
    private bool isSolved = false;

    public System.Action<string> OnSolved;

    void Start()
    {
        symbolForDoor = Cards.Draw(); // карта для кода двери, например "8H"

        if (floorGrid != null)
        {
            generatedCode = floorGrid.GenerateFloor();
        }

        currentInput = new int[codeLength];

        UpdateDisplays();

        if (noteItemObject != null)
        {
            noteItemObject.SetActive(false);
        }

        if (chainKeyObject != null)
        {
            chainKeyObject.SetActive(false);
        }
    }

    public void IncreaseDigit(int digitIndex)
    {
        if (isSolved) return;
        currentInput[digitIndex] = (currentInput[digitIndex] + 1) % 10;
        UpdateDisplays();
    }

    public void DecreaseDigit(int digitIndex)
    {
        if (isSolved) return;
        currentInput[digitIndex] = (currentInput[digitIndex] - 1 + 10) % 10;
        UpdateDisplays();
    }

    public void SubmitCode()
    {
        if (isSolved) return;

        bool correct = true;
        for (int i = 0; i < codeLength; i++)
        {
            if (currentInput[i] != generatedCode[i])
            {
                correct = false;
                break;
            }
        }

        if (correct)
        {
            Solve();
        }
        else
        {
            // Неверный код: цифры коротко вспыхивают красным.
            StopAllCoroutines();
            StartCoroutine(FlashWrong());
        }
    }

    private System.Collections.IEnumerator FlashWrong()
    {
        if (digitDisplays == null) yield break;
        var normal = new Color[digitDisplays.Length];
        for (int i = 0; i < digitDisplays.Length; i++) if (digitDisplays[i] != null) normal[i] = digitDisplays[i].color;
        for (int blink = 0; blink < 2; blink++)
        {
            foreach (var d in digitDisplays) if (d != null) d.color = new Color(0.9f, 0.2f, 0.15f);
            yield return new WaitForSecondsRealtime(0.15f);
            for (int i = 0; i < digitDisplays.Length; i++) if (digitDisplays[i] != null) digitDisplays[i].color = normal[i];
            yield return new WaitForSecondsRealtime(0.1f);
        }
    }

    private void Solve()
    {
        isSolved = true;

        if (cabinetDoorVisual != null)
        {
            cabinetDoorVisual.SetActive(true);
        }

        if (codePanel != null)
        {
            codePanel.SetActive(false);
        }

        // Шкаф больше не открывает панель, а его коллайдер не закрывает
        // от прицела ключ и записку внутри.
        var opener = GetComponent<ClickableUIOpener>();
        if (opener != null) opener.enabled = false;
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;

        if (cabinetDoors != null)
        {
            cabinetDoors.Open();
        }

        ShowNote();

        if (chainKeyObject != null)
        {
            chainKeyObject.SetActive(true);
        }

        Hero.Think("hero.cabinet");
        Debug.Log("Шкаф открыт! Карта: " + symbolForDoor);

        OnSolved?.Invoke(symbolForDoor);
    }

    private void ShowNote()
    {
        if (noteItemObject != null)
        {
            noteItemObject.SetActive(true);
            Cards.ShowOn(noteItemObject, symbolForDoor);
        }

        string timeText = clockPuzzle != null ? clockPuzzle.GetFormattedTargetTime() : "??:??";

        if (noteScript != null)
        {
            string symbol = symbolForDoor;
            noteScript.SetNoteContent(() => Cards.BigDisplay(symbol));
        }

        // Время для часов нацарапано на задней стенке шкафа.
        if (scratchedTime != null)
        {
            scratchedTime.SetText(timeText);
        }
    }

    private void UpdateDisplays()
    {
        if (digitDisplays == null) return;

        for (int i = 0; i < digitDisplays.Length && i < currentInput.Length; i++)
        {
            if (digitDisplays[i] != null)
            {
                digitDisplays[i].text = currentInput[i].ToString();
            }
        }
    }
}