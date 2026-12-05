using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Комната 5 «Выход»: при старте выбирает три счастливых номера (выпуски с королём на афише)
// и раздаёт афишам номера и карты. Остальные афиши — дамы, валеты, тузы с «чужими» номерами.
public class ExitRound : MonoBehaviour
{
    public static ExitRound Instance { get; private set; }

    public ExitPoster[] posters;
    public int maxNumber = 36;
    public int[] forceLucky;                 // для отладки

    public List<int> Lucky { get; } = new List<int>();

    void Awake()
    {
        Instance = this;
        var pool = new List<int>();
        for (int i = 1; i <= maxNumber; i++) pool.Add(i);
        if (forceLucky != null && forceLucky.Length == 3) Lucky.AddRange(forceLucky);
        else for (int k = 0; k < 3; k++) { int i = Random.Range(0, pool.Count); Lucky.Add(pool[i]); pool.RemoveAt(i); }
        foreach (var n in Lucky) pool.Remove(n);

        // три короля — три масти, остальные афиши — не короли
        var kings = new List<string> { "KS", "KH", "KD" };
        var others = new List<string> { "QC", "JH", "AS", "QD", "JS", "AH" };
        var order = new List<ExitPoster>(posters);
        for (int i = order.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (order[i], order[j]) = (order[j], order[i]); }
        for (int i = 0; i < order.Count; i++)
        {
            if (order[i] == null) continue;
            if (i < 3) order[i].Setup(kings[i], Lucky[i], true);
            else
            {
                int p = Random.Range(0, pool.Count); int n = pool[p]; pool.RemoveAt(p);
                order[i].Setup(others[(i - 3) % others.Count], n, false);
            }
        }
        Debug.Log("[Room5] счастливые номера: " + string.Join(", ", Lucky));
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1.6f);
        Hero.Think("hero.room5_wake");
        Hero.Think("hero.room5_wake2");
    }

    public bool IsLucky(int n) => Lucky.Contains(n);

    private int postersSeen;
    public void PosterSeen()
    {
        postersSeen++;
        if (postersSeen == posters.Length) Hero.Think("hero.posters_all");
    }
}
