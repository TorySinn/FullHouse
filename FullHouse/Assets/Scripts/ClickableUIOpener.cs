using UnityEngine;
using UnityEngine.InputSystem;

public class ClickableUIOpener : MonoBehaviour
{
    [Header("Панель, которая будет открываться по клику")]
    public GameObject panelToOpen;

    private Camera cam;

    void Start()
    {
        cam = Camera.main;

        if (panelToOpen != null)
        {
            panelToOpen.SetActive(false); // изначально панель скрыта
            InteractionInput.RegisterPanel(panelToOpen);
        }
    }

    void Update()
    {
        if (cam == null) return;

        if (InteractionInput.WorldClickPressed)
        {
            Ray ray = InteractionInput.GetPointerRay(cam);

            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                if (hit.collider.gameObject == gameObject)
                {
                    OpenPanel();
                }
            }
        }
    }

    public void OpenPanel()
    {
        if (panelToOpen != null)
        {
            panelToOpen.SetActive(true);
            Sfx.Play2D("ui_open");
        }
    }
}