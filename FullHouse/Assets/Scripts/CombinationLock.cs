using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Кодовый замок с барабанами на двери.
// Барабан крутится кликом по стрелкам ▲/▼ над и под ним, кликом по верхней/нижней
// половине самого барабана или колёсиком мыши, когда прицел на барабане.
// Как только выставлен верный код, замок открывается сам.
public class CombinationLock : MonoBehaviour
{
    [Header("Символы на барабанах")]
    public string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    [Header("Барабаны (по одному элементу на символ кода)")]
    public Collider[] wheels;
    public TMP_Text[] wheelTexts;
    public Collider[] upButtons;
    public Collider[] downButtons;

    [Header("Лампочка состояния")]
    public Renderer statusLight;
    public Color lockedColor = new Color(0.9f, 0.1f, 0.1f);
    public Color openColor = new Color(0.1f, 0.9f, 0.2f);

    [Header("Дверь")]
    public DoorLock doorLock;

    private int[] indices;
    private bool opened;
    private Camera cam;
    private MaterialPropertyBlock mpb;

    void Start()
    {
        cam = Camera.main;
        indices = new int[wheels.Length];
        for (int i = 0; i < wheels.Length; i++) Refresh(i);
        SetLight(lockedColor);
    }

    void Update()
    {
        if (opened || cam == null || Mouse.current == null) return;
        if (!InteractionInput.CanInteractWithWorld) return;

        bool click = Mouse.current.leftButton.wasPressedThisFrame;
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (!click && Mathf.Approximately(scroll, 0f)) return;

        Ray ray = InteractionInput.GetPointerRay(cam);
        if (!Physics.Raycast(ray, out RaycastHit hit, 100f)) return;

        for (int i = 0; i < wheels.Length; i++)
        {
            bool onUp = hit.collider == upButtons[i];
            bool onDown = hit.collider == downButtons[i];
            bool onWheel = hit.collider == wheels[i];
            if (!onUp && !onDown && !onWheel) continue;

            if (click)
            {
                if (onUp) Step(i, 1);
                else if (onDown) Step(i, -1);
                else
                {
                    // Верхняя половина барабана — вперёд, нижняя — назад.
                    float local = Vector3.Dot(hit.point - wheels[i].bounds.center, transform.up);
                    Step(i, local >= 0f ? 1 : -1);
                }
            }
            else
            {
                Step(i, scroll > 0f ? 1 : -1);
            }
            return;
        }
    }

    private void Step(int wheel, int delta)
    {
        int n = alphabet.Length;
        indices[wheel] = ((indices[wheel] + delta) % n + n) % n;
        Refresh(wheel);

        if (doorLock != null && doorLock.TryCode(CurrentCode()))
        {
            opened = true;
            SetLight(openColor);
        }
    }

    public string CurrentCode()
    {
        var chars = new char[indices.Length];
        for (int i = 0; i < indices.Length; i++) chars[i] = alphabet[indices[i]];
        return new string(chars);
    }

    private void Refresh(int wheel)
    {
        if (wheelTexts != null && wheel < wheelTexts.Length && wheelTexts[wheel] != null)
        {
            wheelTexts[wheel].text = alphabet[indices[wheel]].ToString();
        }

        // Барабан чуть проворачивается — чисто для вида.
        if (wheels[wheel] != null)
        {
            float step = 360f / alphabet.Length;
            wheels[wheel].transform.localRotation = Quaternion.Euler(indices[wheel] * step, 0f, 90f);
        }
    }

    private void SetLight(Color c)
    {
        if (statusLight == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        statusLight.GetPropertyBlock(mpb);
        mpb.SetColor("_BaseColor", c);
        mpb.SetColor("_EmissionColor", c * 2f);
        statusLight.SetPropertyBlock(mpb);
    }
}
