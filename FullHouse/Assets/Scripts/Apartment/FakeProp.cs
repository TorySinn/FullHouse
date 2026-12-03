using System.Collections;
using UnityEngine;

// Вещь, которая может оказаться бутафорией (модели #31: X / X_Fake, или нарисованная ручка двери).
// HomeRound при старте решает, какая версия стоит. Клик — герой берёт вещь в руки (короткий подъём
// с наклоном): настоящая — мысль-воспоминание, подделка — «это муляж!», смех зала и штамп
// «РЕКВИЗИТ — сцена 4 — №k/5: цифра» (на дне или на обороте) — в записку «Штампы».
public class FakeProp : MonoBehaviour
{
    public string nameKey = "fake.fruit";        // название вещи (для записки со штампами)
    public GameObject real, fake;
    public string realLineKey, fakeLineKey;
    public string stampPlaceKey = "stamp.bottom";  // «на дне» / «на обороте»
    public bool canLift = true;                  // настенные вещи не поднимаем
    public Transform lift;                       // что поднимать (по умолчанию — сам объект)
    public float maxDistance = 3.2f;

    public bool IsFake { get; private set; }
    public int Stamp { get; private set; }
    public int Digit { get; private set; }
    public bool Found { get; private set; }

    // Если возвращает true — клик забран (например, звонящий телефон).
    public System.Func<bool> clickOverride;

    private bool busy;
    private int realClicks;
    private Camera cam;

    public void SetFake(bool isFake, int stamp, int digit)
    {
        IsFake = isFake; Stamp = stamp; Digit = digit;
        if (real != null) real.SetActive(!isFake);
        if (fake != null) fake.SetActive(isFake);
    }

    void Update()
    {
        if (!InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(InteractionInput.GetPointerRay(cam), out RaycastHit hit, maxDistance) && hit.collider.transform.IsChildOf(transform))
            Click();
    }

    public void Click()
    {
        if (busy) return;
        if (clickOverride != null && clickOverride()) return;
        if (canLift) StartCoroutine(Inspect());

        if (IsFake)
        {
            if (!Found)
            {
                Found = true;
                Hero.Think(fakeLineKey);
                Hero.Think(StampLine);
                if (HomeRound.Instance != null) HomeRound.Instance.OnFakeFound(this);
            }
            else Hero.Think(StampLine);
        }
        else
        {
            // настоящая вещь: мысль о ней — первый раз, «настоящая» — второй, дальше молча (не засорять субтитры)
            if (realClicks == 0) Hero.Think(realLineKey);
            else if (realClicks == 1) Hero.Think("hero.real_again");
            realClicks++;
        }
    }

    private string StampLine() => Loc.F("hero.stamp", Loc.T(stampPlaceKey), Stamp, HomeRound.Instance != null ? HomeRound.Instance.Fakes.Count : 5, Digit);

    // Герой поднимает вещь и поворачивает — смотрит на дно.
    private IEnumerator Inspect()
    {
        busy = true;
        var t = lift != null ? lift : transform;
        Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation;
        Vector3 p1 = p0 + Vector3.up * 0.07f; Quaternion r1 = r0 * Quaternion.Euler(28f, 0f, 0f);
        Sfx.Play("cloth", this, 0.5f);
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.35f) { float s = Mathf.SmoothStep(0, 1, k); t.localPosition = Vector3.Lerp(p0, p1, s); t.localRotation = Quaternion.Slerp(r0, r1, s); yield return null; }
        yield return new WaitForSeconds(0.6f);
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.35f) { float s = Mathf.SmoothStep(0, 1, k); t.localPosition = Vector3.Lerp(p1, p0, s); t.localRotation = Quaternion.Slerp(r1, r0, s); yield return null; }
        t.localPosition = p0; t.localRotation = r0;
        Sfx.Play("card_place", this, 0.5f);
        busy = false;
    }
}
