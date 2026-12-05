using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Дверь «Выход» с картоприёмником (модель #43). Клик по панели — следующая карта из руки уходит
// в свою щель (K♠ K♥ K♦ 7♣ 7♥), над щелью загорается лампа. Без всех пяти карт — мысль героя.
// Пять карт — засовы отъезжают, створка открывается, затем — финал (nextScene).
public class ExitDoorLock : MonoBehaviour
{
    public Transform door, boltL, boltR;
    public Transform[] slots = new Transform[5];
    public Renderer[] lamps = new Renderer[5];
    public ClickTarget panelClick;
    public GameObject cardPrefab;                 // модель игральной карты (PlayingCard)
    public float cardScale = 1f;
    public string[] order = { "KS", "KH", "KD", "7C", "7H" };
    public string nextScene = "";                 // пусто — остаёмся у открытой двери
    public FinaleCutscene finale;                 // студия за дверью (финал в этой же сцене)
    public float nextDelay = 2.5f;

    public static readonly Color LampOn = new Color(1f, 0.72f, 0.35f) * 2.5f;

    private int inserted;
    private bool busy, open;

    void Start()
    {
        if (panelClick != null) panelClick.onClick = OnPanel;
    }

    private void OnPanel()
    {
        if (busy || open) return;
        if (inserted == 0) Hero.Think("hero.exit_door");
        foreach (var c in order)
            if (!GameProgress.HasCard(c)) { Hero.Think("hero.exit_missing"); Sfx.Play("door_locked", this); return; }
        StartCoroutine(Insert());
    }

    private IEnumerator Insert()
    {
        busy = true;
        string id = order[inserted];
        var slot = slots[inserted];
        if (cardPrefab != null && slot != null)
        {
            var c = Instantiate(cardPrefab, slot);
            c.SetActive(true);
            foreach (var cp in c.GetComponentsInChildren<CardPickup>()) Destroy(cp);
            c.transform.localScale = Vector3.one * cardScale;
            foreach (var col in c.GetComponentsInChildren<Collider>()) Destroy(col);
            var view = c.GetComponentInChildren<PlayingCardView>(); if (view != null) view.SetCard(id);
            // карта стоит ребром (плоскостью поперёк двери) и въезжает в щель по её локальной +Z
            Quaternion rot = Quaternion.LookRotation(slot.forward, slot.right);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
            {
                c.transform.position = slot.position + slot.forward * Mathf.Lerp(-0.07f, 0.06f, t);
                c.transform.rotation = rot;
                yield return null;
            }
            Destroy(c);
        }
        Sfx.Play("card_place", this);
        Sfx.Play("chime", this, 0.4f);
        if (lamps[inserted] != null)
        {
            var mpb = new MaterialPropertyBlock(); lamps[inserted].GetPropertyBlock(mpb);
            mpb.SetColor("_EmissionColor", LampOn); lamps[inserted].SetPropertyBlock(mpb);
        }
        Hero.Think(() => Loc.F("hero.exit_insert", Cards.Display(id)));
        inserted++;
        if (inserted == order.Length) yield return Open();
        busy = false;
    }

    private IEnumerator Open()
    {
        open = true;
        yield return new WaitForSeconds(0.8f);
        Hero.Think("hero.exitdoor_open");
        RadioBroadcast.React("radio.react_exit_door");
        Sfx.Play("bolt_slide", this);
        Vector3 l0 = boltL != null ? boltL.localPosition : Vector3.zero, r0 = boltR != null ? boltR.localPosition : Vector3.zero;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            if (boltL != null) boltL.localPosition = l0 + Vector3.right * 0.09f * t;
            if (boltR != null) boltR.localPosition = r0 - Vector3.right * 0.09f * t;
            yield return null;
        }
        yield return new WaitForSeconds(0.5f);
        if (finale != null) finale.Reveal();       // студия за дверью — теперь её видно
        Sfx.Play("door_creak", this);
        Quaternion d0 = door.localRotation, d1 = d0 * Quaternion.Euler(0f, -80f, 0f);
        foreach (var c in door.GetComponentsInChildren<Collider>()) c.enabled = false;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
        {
            door.localRotation = Quaternion.Slerp(d0, d1, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Sfx.Applause();
        if (finale != null) finale.Arm();
        if (!string.IsNullOrEmpty(nextScene))
        {
            yield return new WaitForSeconds(nextDelay);
            var pm = FindAnyObjectByType<PlayerMovement>(); if (pm != null) pm.enabled = false;
            if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(nextScene));
            else SceneManager.LoadScene(nextScene);
        }
    }
}
