using UnityEngine;

// Бокал на стойке: клик прицелом — герой вслух описывает бокал (форма + украшение).
public class BarGlass : MonoBehaviour
{
    public BarDrink drink;
    private Camera cam;
    private float lastClick = -10f;

    void Start() { cam = Camera.main; }

    void Update()
    {
        if (cam == null || drink == null || !InteractionInput.WorldClickPressed) return;
        if (Time.time - lastClick < 1.5f) return;
        Ray ray = InteractionInput.GetPointerRay(cam);
        if (Physics.Raycast(ray, out RaycastHit hit, 4f) && hit.collider.gameObject == gameObject)
        {
            lastClick = Time.time;
            Sfx.Play("glass", this);
            var d = drink;
            Hero.Think(() => Loc.F("hero.glass", BarPuzzle.Describe(d, true)));
        }
    }
}
