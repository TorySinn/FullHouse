using UnityEngine;

// Розыгрыш задней комнаты на одно прохождение (docs/GameDesign.md → «Комната 3»):
// номер автомата (1–6) = грань утяжелённого кубика, комбинация из трёх символов — на табло джекпота.
// Здесь же жетоны героя и «рейтинг участника».
[DefaultExecutionOrder(-100)]
public class BackroomRound : MonoBehaviour
{
    public static BackroomRound Instance { get; private set; }

    // Символы барабанов в порядке модели (docs/SlotMachine.md): индекс → угол 45°·индекс.
    public static readonly string[] SymbolKeys =
        { "slot.sym_7", "slot.sym_bar", "slot.sym_cherry", "slot.sym_bell", "slot.sym_lemon", "slot.sym_clover", "slot.sym_diamond", "slot.sym_crown" };
    public const int SymbolCount = 8;

    [Header("Отладка (0 / -1 / пусто — случайно)")]
    public int forceMachine = 0;
    public int forceDie = -1;
    public string forceCombo = "";        // например "3,3,6"

    [Header("Жетоны и рейтинг")]
    public int startRating = 82;

    public int Machine { get; private set; }          // 1–6
    public int WeightedDie { get; private set; }      // 0–4
    public int[] Combo { get; private set; } = new int[3];
    public int Tokens { get; private set; }
    public int Rating { get; private set; }
    public bool Won { get; set; }
    public int KTokens { get; private set; }  // золотые «К» из размена: автомат берёт только их, один за рычаг
    public bool HasKToken => KTokens > 0;

    // Сирена за ложный джекпот — все жетоны сгорают, и обычные, и золотые.
    public void BurnTokens() { Tokens = 0; KTokens = 0; ShowTokens(); }

    public void AddKToken() { KTokens++; ShowTokens(); }

    public bool UseKToken()
    {
        if (KTokens <= 0) return false;
        KTokens--;
        ShowTokens();
        return true;
    }

    public event System.Action RatingChanged;

    void Awake()
    {
        Instance = this;
        Machine = forceMachine > 0 ? Mathf.Clamp(forceMachine, 1, 6) : Random.Range(1, 7);
        WeightedDie = forceDie >= 0 ? Mathf.Clamp(forceDie, 0, 4) : Random.Range(0, 5);

        bool forced = false;
        if (!string.IsNullOrEmpty(forceCombo))
        {
            var p = forceCombo.Split(',');
            if (p.Length == 3 && int.TryParse(p[0], out int a) && int.TryParse(p[1], out int b) && int.TryParse(p[2], out int c))
            { Combo = new[] { a % 8, b % 8, c % 8 }; forced = true; }
        }
        if (!forced)
        {
            // Три символа, не все одинаковые — так комбинацию не угадать «на всякий случай» тремя семёрками.
            do { for (int i = 0; i < 3; i++) Combo[i] = Random.Range(0, SymbolCount); }
            while (Combo[0] == Combo[1] && Combo[1] == Combo[2]);
        }
        Rating = startRating;
        Debug.Log($"[Backroom] machine = {Machine}, weighted die = {WeightedDie + 1}, combo = {Combo[0]},{Combo[1]},{Combo[2]}");
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public static string SymbolName(int index) => Loc.T(SymbolKeys[((index % 8) + 8) % 8]);

    public void AddTokens(int n)
    {
        Tokens += n;
        ShowTokens();
    }

    public bool UseToken()
    {
        if (Tokens <= 0) return false;
        Tokens--;
        ShowTokens();
        return true;
    }

    private void ShowTokens()
    {
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null) player.ShowHint(Loc.F("hint.tokens", Tokens, KTokens), 2.5f);
    }

    public void RaiseRating(int to)
    {
        if (to <= Rating) return;
        Rating = to;
        RatingChanged?.Invoke();
    }
}
