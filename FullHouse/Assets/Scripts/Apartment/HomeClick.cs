using System.Collections;
using UnityEngine;

// Вещь в квартире, по которой можно кликнуть: мысль героя (первая — lineKeys[0], дальше по кругу
// остальные), по желанию — открыть/закрыть подвижные части (дверцы, ящик, крышка), выдать записку
// (квитанция в кармане пальто), включить петлю звука (проигрыватель).
// Клик ловится коллайдером на любом дочернем объекте (обычно — «Click»).
public class HomeClick : MonoBehaviour
{
    [Header("Мысли героя")]
    public string[] lineKeys;
    public string openedLineKey;                 // мысль, когда части открылись (первый раз)

    [Header("Подвижные части (локально)")]
    public Transform[] movers;
    public Vector3[] openEuler;                  // поворот относительно закрытого положения
    public Vector3[] openOffset;                 // сдвиг относительно закрытого положения (в осях родителя)
    public bool toggle = true;                   // можно закрыть обратно
    public float moveTime = 0.6f;
    public string openSound = "door_open";
    public string closeSound = "latch";
    public Collider[] disableWhenOpen;           // напр. «фасад» шкафа, чтобы достать то, что внутри

    [Header("Разное")]
    public ClickableNote giveOnFirstClick;       // находка (квитанция в кармане)
    public string loopSound;                     // петля, пока открыто (пластинка)
    public Transform spinWhileOpen;              // пластинка крутится
    public float maxDistance = 3.2f;

    public bool IsOpen { get; private set; }
    public System.Action<bool> onToggled;

    private Quaternion[] closedRot;
    private Vector3[] closedPos;
    private int clicks;
    private bool busy, openedOnce;
    private AudioSource loop;
    private Camera cam;

    void Start()
    {
        int n = movers != null ? movers.Length : 0;
        closedRot = new Quaternion[n]; closedPos = new Vector3[n];
        for (int i = 0; i < n; i++) if (movers[i] != null) { closedRot[i] = movers[i].localRotation; closedPos[i] = movers[i].localPosition; }
    }

    void Update()
    {
        if (IsOpen && spinWhileOpen != null) spinWhileOpen.Rotate(0f, 200f * Time.deltaTime, 0f, Space.Self);
        if (!InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(InteractionInput.GetPointerRay(cam), out RaycastHit hit, maxDistance) && hit.collider.transform.IsChildOf(transform))
            Click();
    }

    public void Click()
    {
        if (busy) return;
        // Мысли не сыплются на каждый клик: каждая — один раз, потом вещь молчит (дверцы просто открываются).
        // Если клик открывает части и для этого есть своя мысль (openedLineKey) — говорим только её.
        bool willOpen = movers != null && movers.Length > 0 && !IsOpen && !openedOnce && !string.IsNullOrEmpty(openedLineKey);
        if (!willOpen && lineKeys != null && clicks < lineKeys.Length) Hero.Think(lineKeys[clicks]);
        clicks++;

        if (giveOnFirstClick != null && clicks == 1)
        {
            giveOnFirstClick.gameObject.SetActive(true);   // Awake записки — чтобы подтянулся текст
            giveOnFirstClick.Collect();
        }

        if (movers != null && movers.Length > 0 && (!IsOpen || toggle)) StartCoroutine(Move(!IsOpen));
    }

    private IEnumerator Move(bool open)
    {
        busy = true;
        IsOpen = open;
        if (!string.IsNullOrEmpty(open ? openSound : closeSound)) Sfx.Play(open ? openSound : closeSound, this);
        if (open && disableWhenOpen != null) foreach (var c in disableWhenOpen) if (c != null) c.enabled = false;

        int n = movers.Length;
        var fromR = new Quaternion[n]; var fromP = new Vector3[n];
        for (int i = 0; i < n; i++) if (movers[i] != null) { fromR[i] = movers[i].localRotation; fromP[i] = movers[i].localPosition; }
        for (float t = 0f; t < 1f; t += Time.deltaTime / moveTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t);
            for (int i = 0; i < n; i++) Pose(i, open, fromR[i], fromP[i], k);
            yield return null;
        }
        for (int i = 0; i < n; i++) Pose(i, open, fromR[i], fromP[i], 1f);

        if (!string.IsNullOrEmpty(loopSound))
        {
            if (open && loop == null) loop = Sfx.Loop(loopSound, transform, 1f, false);
            else if (!open && loop != null) { Destroy(loop.gameObject); loop = null; }
        }
        if (open && !openedOnce && !string.IsNullOrEmpty(openedLineKey)) Hero.Think(openedLineKey);
        if (open) openedOnce = true;
        busy = false;
        onToggled?.Invoke(open);
    }

    private void Pose(int i, bool open, Quaternion fromR, Vector3 fromP, float k)
    {
        if (movers[i] == null) return;
        var e = openEuler != null && i < openEuler.Length ? openEuler[i] : Vector3.zero;
        var o = openOffset != null && i < openOffset.Length ? openOffset[i] : Vector3.zero;
        var toR = open ? closedRot[i] * Quaternion.Euler(e) : closedRot[i];
        var toP = open ? closedPos[i] + o : closedPos[i];
        movers[i].localRotation = Quaternion.Slerp(fromR, toR, k);
        movers[i].localPosition = Vector3.Lerp(fromP, toP, k);
    }
}
