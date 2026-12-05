using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Ходьба на WASD в сторону взгляда камеры.
// В начале игрок прикован цепью: ходить нельзя, пока не найден ключ.
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Камера (направление ходьбы)")]
    public Transform cameraTransform;

    [Header("Движение")]
    public float walkSpeed = 3f;
    public float gravity = -20f;

    [Header("Приседание (зажать Ctrl)")]
    public float standHeight = 2.7f;      // высота коллайдера стоя
    public float crouchHeight = 1.55f;    // высота коллайдера в приседе
    public float standEyeHeight = 2.5f;   // высота камеры стоя
    public float crouchEyeHeight = 1.4f;  // высота камеры в приседе
    public float crouchSpeedMultiplier = 0.5f;
    public float crouchTransitionTime = 0.25f;

    // Для модели тела: насколько присели (0 — стоим, 1 — сидим) и скорость по горизонтали.
    public float CrouchAmount { get; private set; }
    public float HorizontalSpeed { get; private set; }

    [Header("Цепь")]
    public bool isChained = true;
    [Tooltip("Герой замер по сценарию (появление, смена декораций): нельзя ходить и садиться, но подсказки про цепь нет")]
    public bool isFrozen = false;
    public GameObject chainVisual; // модель цепи, исчезает при освобождении

    [Header("Подсказки на экране")]
    public TextMeshProUGUI hintText;
    public string chainedHintKey = "hint.chained"; // ключи локализации (Loc)
    public string freedHintKey = "hint.freed";

    private CharacterController controller;
    private float verticalVelocity;
    private float hintHideTime;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (hintText != null) hintText.gameObject.SetActive(false);
        FitHint();
        PreventSeeThroughWalls();
    }

    void Update()
    {
        if (hintText != null && hintText.gameObject.activeSelf && Time.time > hintHideTime)
        {
            hintText.gameObject.SetActive(false);
        }

        if (IsSeated) { UpdateSeated(); return; }

        UpdateCrouch();

        Vector2 input = ReadMoveInput();

        if (isFrozen) { HorizontalSpeed = 0f; return; }

        if (isChained)
        {
            HorizontalSpeed = 0f;
            if (input.sqrMagnitude > 0f && !InteractionInput.IsUIOpen && Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            {
                ShowHint(Loc.T(chainedHintKey), 2.5f);
            }
            return;
        }

        // Пока открыта панель (например, вводим код двери), не ходим.
        if (InteractionInput.IsUIOpen) input = Vector2.zero;

        Transform view = cameraTransform != null ? cameraTransform : transform;
        Vector3 forward = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(view.right, Vector3.up).normalized;
        Vector3 move = (forward * input.y + right * input.x);
        if (move.sqrMagnitude > 1f) move.Normalize();

        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        verticalVelocity += gravity * Time.deltaTime;

        float speed = walkSpeed * Mathf.Lerp(1f, crouchSpeedMultiplier, CrouchAmount);
        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;
        Vector3 before = transform.position;
        controller.Move(velocity * Time.deltaTime);
        Vector3 moved = transform.position - before;
        moved.y = 0f;
        HorizontalSpeed = Time.deltaTime > 0f ? moved.magnitude / Time.deltaTime : 0f;
    }

    // Чтобы, упёршись в стену или предмет, нельзя было заглянуть сквозь него: камера должна
    // рисовать ближе, чем герой может подойти к поверхности. Ближняя плоскость отсечения ≤ 5 см,
    // а радиус героя — с запасом больше расстояния до углов этой плоскости.
    // Работает в любой комнате автоматически (у каждой комнаты свой Player).
    private void PreventSeeThroughWalls()
    {
        const float near = 0.05f;
        var cam = cameraTransform != null ? cameraTransform.GetComponent<Camera>() : null;
        if (cam != null && cam.nearClipPlane > near) cam.nearClipPlane = near;
        float n = cam != null ? cam.nearClipPlane : near;
        float minRadius = n * 2f + controller.skinWidth;   // угол ближней плоскости ≈ 1.3 × near
        if (controller.radius < minRadius) controller.radius = minRadius;
    }

    private void UpdateCrouch()
    {
        var kb = Keyboard.current;
        bool wantCrouch = kb != null && !InteractionInput.IsUIOpen && (kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed);

        // Под низким препятствием встать нельзя — остаёмся в приседе.
        if (!wantCrouch && CrouchAmount > 0f && !CanStandUp()) wantCrouch = true;

        CrouchAmount = Mathf.MoveTowards(CrouchAmount, wantCrouch ? 1f : 0f, Time.deltaTime / crouchTransitionTime);
        float t = Mathf.SmoothStep(0f, 1f, CrouchAmount);

        float h = Mathf.Lerp(standHeight, crouchHeight, t);
        controller.height = h;
        controller.center = new Vector3(0f, h * 0.5f, 0f);

        if (cameraTransform != null)
        {
            Vector3 lp = cameraTransform.localPosition;
            lp.y = Mathf.Lerp(standEyeHeight, crouchEyeHeight, t);
            cameraTransform.localPosition = lp;
        }
    }

    private bool CanStandUp()
    {
        float r = controller.radius * 0.9f;
        float extra = standHeight - controller.height;
        if (extra <= 0.01f) return true;
        Vector3 start = transform.position + Vector3.up * (controller.height - r);
        return !Physics.SphereCast(start, r, Vector3.up, out _, extra, ~0, QueryTriggerInteraction.Ignore);
    }

    private Vector2 ReadMoveInput()
    {
        var kb = Keyboard.current;
        if (kb == null) return Vector2.zero;

        float x = 0f, y = 0f;
        if (kb.wKey.isPressed) y += 1f;
        if (kb.sKey.isPressed) y -= 1f;
        if (kb.dKey.isPressed) x += 1f;
        if (kb.aKey.isPressed) x -= 1f;
        return new Vector2(x, y);
    }

    // ---------- сидеть на стуле (казино: за столами) ----------

    public bool IsSeated { get; private set; }
    private Vector3 standUpPosition;
    private float seatedEyeHeight;
    private float seatedAt;

    public void Sit(Vector3 feetPosition, float eyeHeight, Vector3 standUpAt)
    {
        IsSeated = true;
        seatedAt = Time.time;
        standUpPosition = standUpAt;
        seatedEyeHeight = eyeHeight;
        CrouchAmount = 0f;
        HorizontalSpeed = 0f;
        controller.enabled = false;
        transform.position = feetPosition;
    }

    public void StandUp()
    {
        if (!IsSeated) return;
        IsSeated = false;
        transform.position = standUpPosition;
        controller.enabled = true;
        controller.height = standHeight;
        controller.center = new Vector3(0f, standHeight * 0.5f, 0f);
        if (hintText != null) hintText.gameObject.SetActive(false);
    }

    private void UpdateSeated()
    {
        if (cameraTransform != null)
        {
            Vector3 lp = cameraTransform.localPosition;
            lp.y = Mathf.MoveTowards(lp.y, seatedEyeHeight, Time.deltaTime * 3f);
            cameraTransform.localPosition = lp;
        }
        var kb = Keyboard.current;
        if (kb == null || InteractionInput.IsUIOpen || Time.time - seatedAt < 0.3f) return;
        if (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame
            || kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
            StandUp();
    }

    public void Unchain()
    {
        if (!isChained) return;

        isChained = false;
        // Кандала откидывается и падает на доску; старая цепь-заглушка без неё просто прячется.
        var cuff = chainVisual != null ? chainVisual.GetComponentInChildren<ShackleRelease>() : null;
        if (cuff != null) cuff.Release();
        else if (chainVisual != null) chainVisual.SetActive(false);
        ShowHint(Loc.T(freedHintKey), 4f);
        Debug.Log("Цепь снята, игрок может ходить");
    }

    // Подсказки за столами в 2–3 строки (особенно русские) не влезали в поле 60 px и наезжали на субтитры:
    // поле выше, растёт снизу вверх, шрифт при нужде чуть уменьшается.
    private void FitHint()
    {
        if (hintText == null) return;
        var r = hintText.rectTransform;
        r.anchoredPosition = new Vector2(r.anchoredPosition.x, 16f);
        r.sizeDelta = new Vector2(Mathf.Max(r.sizeDelta.x, 1300f), 112f);
        hintText.alignment = TextAlignmentOptions.Bottom;
        hintText.enableAutoSizing = true; hintText.fontSizeMax = hintText.fontSize; hintText.fontSizeMin = hintText.fontSize * 0.7f;
    }

    public void ShowHint(string message, float seconds)
    {
        if (hintText == null || !GameSettings.HintsOn) return;
        hintText.text = message;
        hintText.gameObject.SetActive(true);
        hintHideTime = Time.time + seconds;
    }
}
