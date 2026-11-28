using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Переход между комнатами как смена декораций шоу: когда герой берёт карту комнаты,
// свет гаснет — сначала ближайший к герою, потом весь, — и в темноте грузится следующая комната.
public class ShowBlackout : MonoBehaviour
{
    public string requiredCard = "KS";
    public string nextScene = "Room2_Casino";
    public float delayAfterCard = 2.4f;    // герой успевает подумать про карту
    public float darkHold = 1.4f;          // полная темнота перед загрузкой
    public StageLights stageLights;        // гасит и лампочки-эмиссивы

    [Tooltip("true — затемнение сразу, как только у героя карта; false — ждать Begin() (например, вход в кассу)")]
    public bool startOnCard = true;

    private bool started;

    void Update()
    {
        if (startOnCard && !started && GameProgress.HasCard(requiredCard)) Begin();
    }

    public void Begin(float delay = -1f)
    {
        if (started) return;
        started = true;
        if (delay >= 0f) delayAfterCard = delay;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        var player = FindAnyObjectByType<PlayerMovement>();
        yield return new WaitForSeconds(delayAfterCard);
        if (player != null) player.isChained = true;     // смотреть можно, идти — нет

        var lights = new List<Light>(FindObjectsByType<Light>(FindObjectsInactive.Exclude));
        lights.RemoveAll(l => !l.enabled || l.intensity <= 0f);
        var baseI = new Dictionary<Light, float>();
        foreach (var l in lights) baseI[l] = l.intensity;
        Color ambient = RenderSettings.ambientLight;

        // 1) щелчок — гаснет ближайший к герою свет (прожектор над картой)
        Vector3 p = player != null ? player.transform.position : Vector3.zero;
        lights.Sort((a, b) => Vector3.Distance(a.transform.position, p).CompareTo(Vector3.Distance(b.transform.position, p)));
        if (lights.Count > 0) { Sfx.Play("light_off", lights[0].transform.position); lights[0].intensity = 0f; lights.RemoveAt(0); }
        // вся музыка и фоны комнаты стихают
        foreach (var a in FindObjectsByType<AmbientSound>(FindObjectsInactive.Exclude)) a.FadeOut(1.5f);
        yield return new WaitForSeconds(0.7f);
        Sfx.Play2D("light_off", 1f, 0.8f);

        // 2) остальной свет мигает и гаснет
        float[] seq = { 0.4f, 1f, 0.15f, 0.7f, 0.05f, 0.3f, 0f };
        float[] wait = { 0.08f, 0.12f, 0.1f, 0.06f, 0.18f, 0.07f, 0f };
        for (int s = 0; s < seq.Length; s++)
        {
            foreach (var l in lights) l.intensity = baseI[l] * seq[s];
            RenderSettings.ambientLight = ambient * seq[s];
            if (stageLights != null) stageLights.SetLevel(seq[s]);
            yield return new WaitForSeconds(wait[s]);
        }

        yield return new WaitForSeconds(0.6f);
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(true);
        yield return new WaitForSeconds(darkHold);
        SceneManager.LoadScene(nextScene);
    }
}
