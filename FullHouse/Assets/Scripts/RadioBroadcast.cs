using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Радио «Удача»: бодрый ведущий, «реклама спонсоров» и как будто случайные комментарии
// о том, что делает герой. Игрок думает, что это просто радио; в финале у босса тот же голос.
public class RadioBroadcast : MonoBehaviour
{
    public const string Speaker = "speaker.radio";

    [Header("Эфир")]
    public float firstDelay = 9f;
    public string[] introKeys = { "radio.intro_1", "radio.intro_2" };
    public string[] fillerKeys = { "radio.ad_loans", "radio.ad_casino", "radio.tip_watched", "radio.music" };
    public Vector2 fillerInterval = new Vector2(70f, 110f);

    [Header("Реакции на успехи игрока")]
    public CabinetPuzzle cabinet;
    public LightsOutPuzzle lights;
    public ClockPuzzle clock;

    [Header("Лампочка «в эфире» (мигает во время реплики)")]
    public Renderer onAirLamp;

    private readonly List<string> fillerPool = new List<string>();
    private MaterialPropertyBlock mpb;

    public static RadioBroadcast Instance { get; private set; }
    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Реакция ведущего на то, что сделал герой (загадки казино и задней комнаты зовут это сами).
    public static void React(string key)
    {
        if (Instance != null && Instance.isActiveAndEnabled) Subtitles.Say(Speaker, key);
    }

    void Start()
    {
        if (cabinet != null) cabinet.OnSolved += _ => Subtitles.Say(Speaker, "radio.react_cabinet");
        if (lights != null) lights.OnSolved += _ => Subtitles.Say(Speaker, "radio.react_lights");
        if (clock != null) clock.OnSolved += _ => Subtitles.Say(Speaker, "radio.react_clock");
        StartCoroutine(Broadcast());
    }

    private IEnumerator Broadcast()
    {
        yield return new WaitForSeconds(firstDelay);
        foreach (var k in introKeys) Subtitles.Say(Speaker, k);

        while (true)
        {
            yield return new WaitForSeconds(Random.Range(fillerInterval.x, fillerInterval.y));
            if (fillerPool.Count == 0) fillerPool.AddRange(fillerKeys);
            int i = Random.Range(0, fillerPool.Count);
            Subtitles.Say(Speaker, fillerPool[i]);
            fillerPool.RemoveAt(i);
        }
    }

    void Update()
    {
        if (onAirLamp == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        // Лампа слегка пульсирует — радио «живое».
        float k = 0.6f + 0.4f * Mathf.Sin(Time.time * 3f);
        Color c = new Color(1f, 0.55f, 0.15f);
        onAirLamp.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", c);
        mpb.SetColor("_EmissionColor", c * (1.5f * k));
        onAirLamp.SetPropertyBlock(mpb);
    }
}
