using UnityEngine;
using UnityEngine.EventSystems;

// Барабан с цифрой в окне кода шкафа: крутится колёсиком мыши.
public class DigitWheel : MonoBehaviour, IScrollHandler
{
    public CabinetPuzzle puzzle;
    public int index;

    public void OnScroll(PointerEventData e)
    {
        if (puzzle == null) return;
        if (e.scrollDelta.y > 0) puzzle.IncreaseDigit(index);
        else if (e.scrollDelta.y < 0) puzzle.DecreaseDigit(index);
    }
}
