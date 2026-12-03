using UnityEngine;

// Ключ от цепи. Появляется в шкафу после решения его головоломки.
// Клик по ключу (через прицел) снимает цепь и разрешает ходьбу.
public class ChainKey : MonoBehaviour
{
    public PlayerMovement player;

    private Camera cam;

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (cam == null) return;

        if (InteractionInput.WorldClickPressed)
        {
            Ray ray = InteractionInput.GetPointerRay(cam);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider.gameObject == gameObject)
            {
                PickUp();
            }
        }
    }

    public void PickUp()
    {
        Sfx.Play("metal_click", this);
        if (player != null) { player.Unchain(); Sfx.Play("chain", player.transform.position + Vector3.down * 1.5f); Sfx.Play("metal_heavy", player.transform.position, 0.6f); RadioBroadcast.React("radio.react_chain"); }
        Hero.Think("hero.key");
        gameObject.SetActive(false);
    }
}
