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

    void Start()
    {
        cam = GetComponent<Camera>();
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

        if (crosshair != null && crosshair.activeSelf == uiOpen)
        {
            crosshair.SetActive(!uiOpen);
        }

        if (!uiOpen && !InteractionInput.LookBlocked && Mouse.current != null && Application.isFocused)
        {
            // При зуме чувствительность ниже, чтобы было удобно целиться.
            float zoomFactor = cam.fieldOfView / maxFOV * GameSettings.Sensitivity;
            Vector2 delta = Mouse.current.delta.ReadValue();
            yaw += delta.x * mouseSensitivity * zoomFactor;
            pitch -= delta.y * mouseSensitivity * zoomFactor;
            pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
        }

        transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

        bool zooming = !uiOpen && Mouse.current != null && Mouse.current.rightButton.isPressed;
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
