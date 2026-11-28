using UnityEngine;
using UnityEngine.InputSystem;

public class ClockPuzzle : MonoBehaviour
{
    [Header("Циферблат и стрелки")]
    public Transform clockFace;
    public Transform hourHand;
    public Transform minuteHand;
    public Collider hourHandCollider;
    public Collider minuteHandCollider;

    [Header("Настройки")]
    public float toleranceMinutes = 0f; // 0 — нужно точное время до минуты
    private string symbolForDoor;

    public System.Action<string> OnSolved;

    [Header("Корпус с маятником")]
    public ClockPendulum pendulum;
    public Transform caseDoorHinge;
    public float caseDoorOpenAngle = -110f;

    [Header("Потайной ящичек под корпусом (выезжает после решения, внутри — карта)")]
    public Transform secretDrawer;
    public float drawerTravel = 0.2f;

    [Header("Карта в ящичке (появляется после решения)")]
    public GameObject noteItemObject;
    public ClickableNote noteScript;

    private int targetHour;
    private int targetMinute;
    private bool isSolved = false;

    // Время на часах в минутах от 12:00 (0..720).
    // Обе стрелки считаются из него, поэтому двигаются вместе, как у настоящих часов:
    // полный круг минутной = 1 час для часовой, и наоборот.
    private float clockMinutes;

    private Transform draggingHand = null;
    private Collider draggingCollider = null;
    private Camera cam;

    void Start()
    {
        cam = Camera.main;
        symbolForDoor = Cards.Draw(); // карта для кода двери
        GenerateTargetTime();

        // Стартуем со случайного времени, далёкого от правильного, и так,
        // чтобы стрелки не лежали друг на друге (их удобнее хватать).
        float target = targetHour * 60 + targetMinute;
        for (int i = 0; i < 50; i++)
        {
            clockMinutes = Random.Range(0f, 720f);
            float diff = Mathf.Abs(clockMinutes - target);
            diff = Mathf.Min(diff, 720f - diff);
            float handsGap = Mathf.Abs(Mathf.DeltaAngle(Mathf.Repeat(clockMinutes, 60f) * 6f, clockMinutes * 0.5f));
            if (diff > 90f && handsGap > 40f) break;
        }
        ApplyHands();

        if (noteItemObject != null) noteItemObject.SetActive(false);
    }


    private void GenerateTargetTime()
    {
        targetHour = Random.Range(0, 12);
        targetMinute = Random.Range(0, 60);
    }

    public string GetFormattedTargetTime()
    {
        int displayHour = targetHour == 0 ? 12 : targetHour;
        return displayHour + ":" + targetMinute.ToString("00");
    }

    void Update()
    {
        if (isSolved) return;
        if (Mouse.current == null || cam == null) return;

        if (InteractionInput.WorldClickPressed)
        {
            TryStartDrag();
        }

        if (Mouse.current.leftButton.isPressed && draggingHand != null)
        {
            DragHand();
        }

        if (!Mouse.current.leftButton.isPressed && draggingHand != null)
        {
            StopDrag();
            // Стрелки защёлкиваются на целую минуту — время на циферблате точное.
            clockMinutes = Mathf.Repeat(Mathf.Round(clockMinutes), 720f);
            ApplyHands();
            CheckSolved();
        }
    }

    void OnDisable()
    {
        if (draggingHand != null) StopDrag();
    }

    private void StopDrag()
    {
        draggingHand = null;
        draggingCollider = null;
    }

    private void TryStartDrag()
    {
        Ray ray = InteractionInput.GetPointerRay(cam);

        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            if (hourHandCollider != null && hit.collider == hourHandCollider)
            {
                draggingHand = hourHand;
                draggingCollider = hourHandCollider;
            }
            else if (minuteHandCollider != null && hit.collider == minuteHandCollider)
            {
                draggingHand = minuteHand;
                draggingCollider = minuteHandCollider;
            }
        }

    }

    private void DragHand()
    {
        // Камера продолжает свободно крутиться мышью, а стрелка поворачивается
        // к точке циферблата, куда смотрит прицел. Так взгляд «ведёт» стрелку.
        Ray ray = InteractionInput.GetPointerRay(cam);
        Vector3 center = clockFace.position;
        Vector3 normal = clockFace.forward;
        if (Vector3.Dot(normal, center - cam.transform.position) < 0f) normal = -normal; // от камеры к часам

        Plane facePlane = new Plane(normal, center);
        if (!facePlane.Raycast(ray, out float dist)) return;

        Vector3 onFace = ray.GetPoint(dist) - center;
        Vector3 up = clockFace.up;
        Vector3 right = Vector3.Cross(up, normal); // «право» с точки зрения смотрящего на часы

        float x = Vector3.Dot(onFace, right);
        float y = Vector3.Dot(onFace, up);

        if (x * x + y * y > 0.0004f) // не крутим, если прицел ровно в центре циферблата
        {
            float pointerAngle = Mathf.Atan2(x, y) * Mathf.Rad2Deg;

            if (draggingHand == minuteHand)
            {
                // 1° минутной стрелки = 1/6 минуты
                float current = Mathf.Repeat(clockMinutes, 60f) * 6f;
                clockMinutes += Mathf.DeltaAngle(current, pointerAngle) / 6f;
            }
            else
            {
                // 1° часовой стрелки = 2 минуты
                float current = clockMinutes * 0.5f;
                clockMinutes += Mathf.DeltaAngle(current, pointerAngle) * 2f;
            }

            clockMinutes = Mathf.Repeat(clockMinutes, 720f);
            ApplyHands();
            // храповик: щелчок на каждые 5 минут, не чаще 25 раз в секунду
            int notch = Mathf.FloorToInt(clockMinutes / 15f);
            if (notch != lastNotch && Time.time - lastNotchTime > 0.12f) { lastNotch = notch; lastNotchTime = Time.time; Sfx.Play("ui_tick", clockFace.position, 0.35f, 1.1f); }
        }
    }

    private int lastNotch = -1;
    private float lastNotchTime;

    private void ApplyHands()
    {
        float minuteAngle = Mathf.Repeat(clockMinutes, 60f) * 6f;
        float hourAngle = clockMinutes * 0.5f;
        minuteHand.localRotation = Quaternion.Euler(0f, 0f, minuteAngle);
        hourHand.localRotation = Quaternion.Euler(0f, 0f, hourAngle);
    }

    private void CheckSolved()
    {
        float targetTotalMinutes = targetHour * 60 + targetMinute;
        float diff = Mathf.Abs(clockMinutes - targetTotalMinutes);
        diff = Mathf.Min(diff, 720f - diff);

        if (diff <= toleranceMinutes)
        {
            Solve();
        }
    }

    private System.Collections.IEnumerator OpenCaseDoor()
    {
        yield return new WaitForSeconds(0.6f); // маятник замирает, потом щелчок дверцы
        Sfx.Play("door_creak", caseDoorHinge.position, 0.5f, 1.4f);
        Quaternion from = caseDoorHinge.localRotation;
        Quaternion to = from * Quaternion.Euler(0f, caseDoorOpenAngle, 0f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.9f;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            caseDoorHinge.localRotation = Quaternion.Slerp(from, to, e);
            yield return null;
        }
        if (secretDrawer != null) yield return OpenDrawer();
    }

    // Потайной ящичек под корпусом выезжает вперёд — внутри карта.
    private System.Collections.IEnumerator OpenDrawer()
    {
        yield return new WaitForSeconds(0.3f);
        Sfx.Play("drawer", secretDrawer.position);
        Vector3 from = secretDrawer.localPosition, to = from + Vector3.forward * drawerTravel;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.7f;
            secretDrawer.localPosition = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
    }

    // Текущее время на часах (для отладки), например "3:45".
    public string GetFormattedCurrentTime()
    {
        int total = Mathf.RoundToInt(clockMinutes) % 720;
        int h = total / 60;
        return (h == 0 ? 12 : h) + ":" + (total % 60).ToString("00");
    }

    private float NormalizeAngle(float angle)
    {
        angle = angle % 360f;
        if (angle < 0f) angle += 360f;
        return angle;
    }

    private void Solve()
    {
        isSolved = true;

        if (pendulum != null) pendulum.Stop();
        // часы замолкают и бьют
        foreach (var a in GetComponentsInChildren<AmbientSound>()) a.FadeOut(0.3f);
        if (pendulum != null) foreach (var a in pendulum.GetComponentsInParent<AmbientSound>()) a.FadeOut(0.3f);
        Sfx.Play("chime", clockFace != null ? clockFace.position : transform.position);
        Sfx.Applause();
        if (caseDoorHinge != null) StartCoroutine(OpenCaseDoor());

        if (noteItemObject != null) { noteItemObject.SetActive(true); Cards.ShowOn(noteItemObject, symbolForDoor); }
        string symbol = symbolForDoor;
        if (noteScript != null) noteScript.SetNoteContent(() => Cards.BigDisplay(symbol));

        Hero.Think("hero.clock");
        Debug.Log("Часы выставлены верно! Карта для двери: " + symbolForDoor);
        OnSolved?.Invoke(symbolForDoor);
    }
}
