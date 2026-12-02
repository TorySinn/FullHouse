using UnityEngine;
using UnityEngine.InputSystem;

// Обзор мышью в стиле FPS. Курсор захвачен, пока не открыта UI-панель.
// Esc закрывает открытые панели. Правая кнопка мыши — приближение.
public class CameraLookController : MonoBehaviour
{
    [Header("Обзор мышью")]
    public float mouseSensitivity = 0.12f; // градусов на пиксель движения мыши
    public float maxPitch = 85f;           // насколько можно смотреть вверх/вниз

    [Header("Прицел (скрывается, когда открыта панель)")]
    public GameObject crosshair;

    [Header("Настройки зума (удержание правой кнопки мыши)")]
    public float maxFOV = 60f;
    public float zoomedFOV = 20f;
    public float zoomSmoothSpeed = 8f;

    private Camera cam;
    private float targetFOV;
    private float yaw;
    private float pitch;
    private bool zoomToggled;

    // Поле зрения из настроек; зум — в той же пропорции, что и раньше (20 из 60).
    public void SetBaseFov(float fov)
    {
        float k = maxFOV > 0f ? zoomedFOV / maxFOV : 1f / 3f;
        maxFOV = fov; zoomedFOV = fov * k;
        if (cam == null) cam = GetComponent<Camera>();
        if (cam != null && Mathf.Abs(cam.fieldOfView - targetFOV) < 0.5f) { targetFOV = fov; cam.fieldOfView = fov; }
    }

    void Start()
    {
        cam = GetComponent<Camera>();
        SetBaseFov(GameSettings.Fov);
        targetFOV = maxFOV;
        cam.fieldOfView = maxFOV;

        Vector3 e = transform.eulerAngles;
        yaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
    }

    void Update()
    {
        InteractionInput.Tick();
        // Esc обрабатывает PauseMenu: закрывает открытую панель или ставит игру на паузу.

        bool uiOpen = InteractionInput.IsUIOpen;

        Cursor.lockState = uiOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = uiOpen;

        bool showCross = !uiOpen && GameSettings.CrosshairOn;
        if (crosshair != null && crosshair.activeSelf != showCross)
        {
            crosshair.SetActive(showCross);
        }

        if (!uiOpen && !InteractionInput.LookBlocked && Mouse.current != null && Application.isFocused)
        {
            // При зуме чувствительность ниже, чтобы было удобно целиться.
            float zoomFactor = cam.fieldOfView / maxFOV * GameSettings.Sensitivity;
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity * zoomFactor;
            pitch -= delta.y * mouseSensitivity * zoomFactor * (GameSettings.InvertY ? -1f : 1f);
            pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        bool rmb = Mouse.current != null && Mouse.current.rightButton.isPressed;
        if (GameSettings.ZoomToggle) { if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame && !uiOpen) zoomToggled = !zoomToggled; if (uiOpen) zoomToggled = false; }
        bool zooming = !uiOpen && (GameSettings.ZoomToggle ? zoomToggled : rmb);
        targetFOV = zooming ? zoomedFOV : maxFOV;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, Time.deltaTime * zoomSmoothSpeed);
    }

    // Повернуть взгляд (например, когда герой садится за стол).
    public void SetLook(float newYaw, float newPitch)
    {
        yaw = newYaw;
        pitch = Mathf.Clamp(newPitch, -maxPitch, maxPitch);
        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
