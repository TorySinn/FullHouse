using System.Collections;
using UnityEngine;

// Постамент «главного приза» (модель #45): под колпаком карта 7♥. До решения клик — мысль героя,
// Open() — колпак уезжает вверх, загорается софит, карту можно взять (CardPickup).
public class PrizeDome : MonoBehaviour
{
    public Transform dome;
    public float lift = 0.4f;
    public Light spot;
    public CardPickup card;
    public ClickTarget lockedClick;           // коллайдер вокруг колпака, пока он закрыт

    public bool IsOpen { get; private set; }

    void Start()
    {
        if (card != null) foreach (var c in card.GetComponentsInChildren<Collider>()) c.enabled = false;
        if (lockedClick != null) lockedClick.onClick = () => { if (!IsOpen) Hero.Think("hero.pedestal"); };
        if (spot != null) spot.intensity *= 0.35f;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        StartCoroutine(Lift());
    }

    private IEnumerator Lift()
    {
        yield return new WaitForSeconds(0.8f);
        Sfx.Play("metal_click", this);
        if (lockedClick != null) lockedClick.gameObject.SetActive(false);
        Vector3 p0 = dome.localPosition, p1 = p0 + Vector3.up * lift;
        float i0 = spot != null ? spot.intensity : 0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
        {
            float s = Mathf.SmoothStep(0f, 1f, t);
            dome.localPosition = Vector3.Lerp(p0, p1, s);
            if (spot != null) spot.intensity = Mathf.Lerp(i0, i0 / 0.35f, s);
            yield return null;
        }
        dome.localPosition = p1;
        if (card != null) foreach (var c in card.GetComponentsInChildren<Collider>()) c.enabled = true;
    }
}
