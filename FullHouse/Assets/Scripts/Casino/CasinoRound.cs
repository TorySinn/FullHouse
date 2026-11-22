using UnityEngine;

// Розыгрыш казино на одно прохождение: при старте комнаты выбирается выигрышный номер рулетки,
// и все загадки зала раскладывают свои улики от него (бар, кадр с камеры, рулетка).
[DefaultExecutionOrder(-100)]
public class CasinoRound : MonoBehaviour
{
    public static CasinoRound Instance { get; private set; }

    [Tooltip("Диапазон номера. Снизу не меньше 7: в баре сумма 3–4 цен, каждая от 2.")]
    public int minNumber = 7;
    public int maxNumber = 36;
    [Tooltip("Для отладки: > 0 — номер фиксирован.")]
    public int forceNumber = 0;

    public int WinningNumber { get; private set; }
    public bool HasChip { get; set; }          // фишка из блэкджека — без неё на рулетке не поставить

    // Красные номера европейской рулетки.
    private static readonly int[] Reds = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };

    public static bool IsRed(int n) => System.Array.IndexOf(Reds, n) >= 0;
    public static int Dozen(int n) => n <= 0 ? 0 : (n - 1) / 12 + 1;   // 1, 2, 3

    void Awake()
    {
        Instance = this;
        WinningNumber = forceNumber > 0 ? forceNumber : Random.Range(minNumber, maxNumber + 1);
        Debug.Log("[Casino] winning number = " + WinningNumber);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
