using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Субтитры: реплики радио «Удача» и мысли героя (пока нет озвучки — только текст).
// Реплики идут по очереди; текст берётся из Loc по ключу при показе, поэтому меняется вместе с языком.
public class Subtitles : MonoBehaviour
{
    public static Subtitles Instance { get; private set; }

    public TMP_Text text;
    public float baseSeconds = 2.2f;     // минимум на реплику
    public float secondsPerChar = 0.055f;
    public Color radioColor = new Color(1f, 0.84f, 0.59f);

    private struct Line { public string speakerKey; public string key; public System.Func<string> build; public int frame; }
    private readonly Queue<Line> queue = new Queue<Line>();
    private Line? current;
    private float hideAt;

    void Awake()
    {
        Instance = this;
        if (text != null) text.text = "";
    }

    private float baseFontSize = -1f;
    void OnEnable() { Loc.Changed += Render; GameSettings.Changed += Render; }
    void OnDisable() { Loc.Changed -= Render; GameSettings.Changed -= Render; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Ничего не показано и ничего не ждёт — радио пускает «филлер» только тогда.
    public static bool Idle => Instance == null || (!Instance.current.HasValue && Instance.queue.Count == 0);

    // Катсцены ждут саму реплику на экране, а не считают её длину заново (иначе действия уезжают от субтитров).
    public static bool IsCurrent(string lineKey) => Instance != null && Instance.current.HasValue && Instance.current.Value.key == lineKey;
    public static float Remaining => Instance != null && Instance.current.HasValue ? Instance.hideAt - Time.time : 0f;
    public static void Clear()
    {
        if (Instance == null) return;
        Instance.queue.Clear(); Instance.current = null; Instance.hideAt = 0f; Instance.Render();
    }

    // speakerKey == null — мысль героя (курсив без подписи).
    public static void Say(string speakerKey, string lineKey)
    {
        if (Instance == null || string.IsNullOrEmpty(lineKey)) return;
        Instance.Add(new Line { speakerKey = speakerKey, key = lineKey });
    }

    // Реплика, собранная кодом (например, со случайными числами загадки). Строится при показе.
    public static void SayBuilt(string speakerKey, System.Func<string> build)
    {
        if (Instance == null || build == null) return;
        Instance.Add(new Line { speakerKey = speakerKey, build = build });
    }

    // Мысль героя — ответ на действие игрока, она не ждёт в очереди: старая невысказанная мысль выбрасывается,
    // новая идёт следующей, а текущая реплика (если уже повисела) обрывается. Одинаковые реплики не копятся.
    private void Add(Line l)
    {
        if (l.key != null)
        {
            if (current.HasValue && current.Value.key == l.key && current.Value.speakerKey == l.speakerKey) return;
            foreach (var q in queue) if (q.key == l.key && q.speakerKey == l.speakerKey) return;
        }
        l.frame = Time.frameCount;
        if (l.speakerKey != null) { queue.Enqueue(l); return; }

        // мысли этого же кадра — одна серия (напр. «муляж!» + номер штампа), их порядок сохраняем;
        // мысли из прошлых кадров, которые ещё не успели показать, уже устарели
        var all = new List<Line>(queue);
        var series = all.FindAll(q => q.speakerKey == null && q.frame == l.frame);
        var radio = all.FindAll(q => q.speakerKey != null);
        queue.Clear();
        foreach (var q in series) queue.Enqueue(q);
        queue.Enqueue(l);
        foreach (var q in radio) queue.Enqueue(q);
        if (series.Count == 0 && current.HasValue && current.Value.frame != l.frame && Time.time - shownAt > MinShow)
            hideAt = Mathf.Min(hideAt, Time.time + 0.15f);
    }

    private const float MinShow = 1.2f;   // столько реплика висит, прежде чем её можно оборвать
    private float shownAt;

    private static string Body(Line l) => l.build != null ? l.build() : Loc.T(l.key);

    void Update()
    {
        if (current.HasValue && Time.time < hideAt) return;

        if (queue.Count > 0)
        {
            current = queue.Dequeue();
            shownAt = Time.time;
            Render();
            hideAt = Time.time + baseSeconds + Body(current.Value).Length * secondsPerChar;
        }
        else if (current.HasValue)
        {
            current = null;
            Render();
        }
    }

    private void Render()
    {
        if (text == null) return;
        if (!current.HasValue || !GameSettings.SubtitlesOn) { text.text = ""; return; }
        if (baseFontSize < 0f) baseFontSize = text.fontSize;
        text.fontSize = baseFontSize * (GameSettings.SubtitleSize == 0 ? 0.8f : GameSettings.SubtitleSize == 2 ? 1.3f : 1f);

        var line = current.Value;
        string body = Body(line);
        if (string.IsNullOrEmpty(line.speakerKey))
        {
            text.text = "<i>" + body + "</i>";
        }
        else
        {
            text.text = "<color=#" + ColorUtility.ToHtmlStringRGB(radioColor) + ">" + Loc.T(line.speakerKey) + ":</color> " + body;
        }
    }
}

// Мысли героя — короткий вызов из любого скрипта.
public static class Hero
{
    public static void Think(string lineKey) => Subtitles.Say(null, lineKey);
    public static void Think(System.Func<string> build) => Subtitles.SayBuilt(null, build);
}
