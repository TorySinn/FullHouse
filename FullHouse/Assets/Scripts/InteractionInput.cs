using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Общие правила взаимодействия для FPS-управления:
// - пока открыта любая UI-панель, курсор свободен, а клики по миру не работают;
// - когда панелей нет, курсор захвачен, и клик идёт в точку прицела (центр экрана).
public static class InteractionInput
{
    private static readonly List<GameObject> panels = new List<GameObject>();
    private static int lastUIOpenFrame = -10;

    // Пока true, камера не крутится мышью (например, пока тянем стрелку часов).
    public static bool LookBlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        panels.Clear();
        lastUIOpenFrame = -10;
        LookBlocked = false;
    }

    public static void RegisterPanel(GameObject panel)
    {
        if (panel != null && !panels.Contains(panel))
        {
            panels.Add(panel);
        }
    }

    public static bool IsUIOpen
    {
        get
        {
            foreach (var p in panels)
            {
                if (p != null && p.activeInHierarchy) return true;
            }
            return false;
        }
    }

    public static void CloseAllPanels()
    {
        foreach (var p in panels)
        {
            if (p != null) p.SetActive(false);
        }
    }

    // Вызывается каждый кадр из CameraLookController.
    public static void Tick()
    {
        if (IsUIOpen) lastUIOpenFrame = Time.frameCount;
    }

    // Мир кликабелен, только если панели закрыты и не были открыты в прошлом кадре
    // (чтобы клик по кнопке «Закрыть» не «пробивал» в предмет за ней).
    public static bool CanInteractWithWorld => !IsUIOpen && Time.frameCount - lastUIOpenFrame > 1;

    public static bool WorldClickPressed =>
        Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && CanInteractWithWorld;

    public static Vector2 PointerPosition
    {
        get
        {
            if (Cursor.lockState == CursorLockMode.Locked || Mouse.current == null)
            {
                return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            }
            return Mouse.current.position.ReadValue();
        }
    }

    public static Ray GetPointerRay(Camera cam)
    {
        return cam.ScreenPointToRay(PointerPosition);
    }
}
