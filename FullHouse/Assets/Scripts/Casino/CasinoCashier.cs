using System.Collections;
using UnityEngine;

// Касса казино — выход из комнаты. Дверь закрыта, пока у героя нет карты комнаты (K♥);
// с картой дверь открывается, внутри LevelExit ведёт дальше.
public class CasinoCashier : MonoBehaviour
{
    public string requiredCard = "KH";
    public Transform door;               // створка, вращается вокруг петли
    public Vector3 hingeLocal;           // петля в координатах кассы
    public float openAngle = -100f;
    public ClickTarget doorTarget;
    public string lockedLineKey = "hero.cashier_locked";
    public string openLineKey = "hero.cashier_open";
    public bool heardFromAfar;           // засов и скрип слышны по всей комнате (квартира: дверь далеко, за стеной)

    private bool open;

    void Start()
    {
        if (doorTarget != null) doorTarget.onClick = () => { if (!open) Hero.Think(lockedLineKey); };
    }

    void Update()
    {
        if (!open && GameProgress.HasCard(requiredCard)) StartCoroutine(Open());
    }

    private IEnumerator Open()
    {
        open = true;
        yield return new WaitForSeconds(1.5f);
        Hero.Think(openLineKey);
        var hinge = transform.TransformPoint(hingeLocal);
        Sfx.Play("latch", hinge + Vector3.up);
        Sfx.Play("door_open", hinge + Vector3.up);
        if (heardFromAfar) { Sfx.Play2D("bolt_slide", 0.9f, 0.8f); Sfx.Play2D("door_creak", 0.55f, 0.85f); }
        float done = 0f;
        while (done < 1f)
        {
            float step = Mathf.Min(Time.deltaTime / 1.6f, 1f - done);
            if (door != null) door.RotateAround(hinge, Vector3.up, openAngle * step);
            done += step;
            yield return null;
        }
    }
}
