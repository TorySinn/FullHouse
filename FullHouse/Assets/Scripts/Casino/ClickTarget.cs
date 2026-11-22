using UnityEngine;

// Простой кликабельный объект в мире: клик прицелом по коллайдеру — onClick.
public class ClickTarget : MonoBehaviour
{
    public System.Action onClick;
    public float maxDistance = 4f;
    private Camera cam;

    void Update()
    {
        if (onClick == null || !InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        Ray ray = InteractionInput.GetPointerRay(cam);
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance) && hit.collider.gameObject == gameObject)
            onClick();
    }
}
