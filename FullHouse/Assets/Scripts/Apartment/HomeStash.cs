using System.Collections;
using UnityEngine;

// Возможный тайник детства: телевизор (задняя крышка), ковёр на стене (угол), бачок (крышка).
// Пока герой не прочитал дневник, клик — обычная мысль. Когда знает, где тайник, — нужный
// тайник открывается (части едут по очереди), внутри отцовский ключ. Остальные так и молчат.
public class HomeStash : MonoBehaviour
{
    public string id = "tv";                     // tv / rug / tank — ключ записи в дневнике
    public string mundaneLineKey;                // пока не знает
    public string openLineKey;                   // открывает тайник
    public Transform[] movers;                   // по очереди
    public Vector3[] openEuler;
    public Vector3[] openOffset;
    public float moveTime = 0.7f;
    public string sound = "wood_knock";
    public Transform keyPoint;                   // где лежит ключ
    public bool autoCollect;                     // ключа не видно (бачок под потолком) — сразу в карман
    public float maxDistance = 3.2f;

    private ClickableNote key;
    private bool opened, busy;
    private Camera cam;

    public void PlaceKey(ClickableNote k)
    {
        key = k;
        if (keyPoint == null || k == null) return;
        k.transform.SetParent(keyPoint, false);
        k.transform.localPosition = Vector3.zero;
        k.transform.localRotation = Quaternion.identity;
    }

    void Update()
    {
        if (!InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(InteractionInput.GetPointerRay(cam), out RaycastHit hit, maxDistance) && hit.collider.transform.IsChildOf(transform))
            Click();
    }

    void Click()
    {
        if (busy || opened) return;
        var round = HomeRound.Instance;
        if (round == null || !round.StashKnown || round.Stash != this) { Hero.Think(mundaneLineKey); return; }
        StartCoroutine(Open());
    }

    private IEnumerator Open()
    {
        busy = true; opened = true;
        Hero.Think(openLineKey);
        for (int i = 0; i < movers.Length; i++)
        {
            var m = movers[i]; if (m == null) continue;
            Sfx.Play(sound, m.position);
            Quaternion r0 = m.localRotation, r1 = r0 * Quaternion.Euler(i < openEuler.Length ? openEuler[i] : Vector3.zero);
            Vector3 p0 = m.localPosition, p1 = p0 + (i < openOffset.Length ? openOffset[i] : Vector3.zero);
            for (float t = 0f; t < 1f; t += Time.deltaTime / moveTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                m.localRotation = Quaternion.Slerp(r0, r1, k); m.localPosition = Vector3.Lerp(p0, p1, k);
                yield return null;
            }
            m.localRotation = r1; m.localPosition = p1;
        }
        foreach (var c in GetComponentsInChildren<Collider>()) if (c.gameObject.layer != 2) c.enabled = false; // не мешать взять ключ
        if (key != null)
        {
            key.gameObject.SetActive(true);
            if (autoCollect) { yield return new WaitForSeconds(0.4f); key.Collect(); Hero.Think("hero.stash_tank_key"); }
            else Hero.Think("hero.stash_key_seen");
        }
        busy = false;
    }
}
