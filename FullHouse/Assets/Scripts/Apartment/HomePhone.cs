using System.Collections;
using UnityEngine;

// Телефон в прихожей. Когда герой нашёл пару подделок (или просто походил пару минут), телефон
// звонит. Клик по нему — трубка поднимается, «мама» (голос чужой, на фоне смех зала):
// «Ты всё ещё прячешь сокровища там же, где в детстве?» — герой вспоминает про школьный дневник.
// Не ответил — замолкает и через минуту звонит снова.
public class HomePhone : MonoBehaviour
{
    public FakeProp prop;                 // настоящий/бутафорский телефон — клик идёт через него
    public float ringAfterSeconds = 150f;
    public int ringAfterFakes = 2;
    public float minDelay = 40f;          // не раньше, чем радио отговорит вступление
    public float ringDuration = 35f;
    public float retryDelay = 60f;
    public string[] momLines = { "phone.mom_1", "phone.mom_2", "phone.mom_3", "phone.mom_4" };

    private AudioSource ring;
    private bool ringing, answered;
    private float startTime;

    void Start()
    {
        startTime = Time.time;
        if (prop != null) prop.clickOverride = () => { if (!ringing) return false; StartCoroutine(Answer()); return true; };
        StartCoroutine(Schedule());
    }

    private IEnumerator Schedule()
    {
        while (!answered)
        {
            var r = HomeRound.Instance;
            bool due = Time.time - startTime > minDelay &&
                       (Time.time - startTime > ringAfterSeconds || (r != null && r.FoundCount >= ringAfterFakes));
            if (!due) { yield return new WaitForSeconds(1f); continue; }

            ringing = true;
            ring = Sfx.Loop("phone_ring", transform, 1f, false);
            float until = Time.time + ringDuration;
            while (ringing && Time.time < until) yield return null;
            StopRing();
            if (!answered) yield return new WaitForSeconds(retryDelay);
        }
    }

    private void StopRing()
    {
        ringing = false;
        if (ring != null) { Destroy(ring.gameObject); ring = null; }
    }

    private IEnumerator Answer()
    {
        answered = true;
        StopRing();
        var handset = Handset();
        Vector3 p0 = Vector3.zero; Quaternion r0 = Quaternion.identity;
        if (handset != null) { p0 = handset.localPosition; r0 = handset.localRotation; handset.localPosition = p0 + new Vector3(0f, 0.16f, 0.05f); handset.localRotation = r0 * Quaternion.Euler(-35f, 0f, 0f); }
        Sfx.Play("metal_click", this);

        Subtitles.Say("speaker.mom", momLines[0]);
        Hero.Think("hero.phone_mom");
        for (int i = 1; i < momLines.Length; i++) Subtitles.Say("speaker.mom", momLines[i]);
        yield return new WaitForSeconds(6.5f);
        Sfx.Applause();                                   // «смех зала» в трубке
        yield return new WaitForSeconds(7f);
        Hero.Think("hero.phone_after1");
        Hero.Think("hero.phone_after2");
        yield return new WaitForSeconds(2f);
        if (handset != null) { handset.localPosition = p0; handset.localRotation = r0; }
        Sfx.Play("metal_click", this);
        if (HomeRound.Instance != null) HomeRound.Instance.CallDone = true;
        yield return new WaitForSeconds(6f);
        RadioBroadcast.React("radio.react_call");
    }

    private Transform Handset()
    {
        var root = prop != null && prop.IsFake ? prop.fake : prop != null ? prop.real : gameObject;
        if (root == null) return null;
        foreach (var t in root.GetComponentsInChildren<Transform>()) if (t.name == "Handset") return t;
        return null;
    }
}
