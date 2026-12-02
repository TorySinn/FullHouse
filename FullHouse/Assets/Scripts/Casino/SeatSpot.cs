using UnityEngine;

// Стул или табурет, на который можно сесть: клик — герой садится лицом к столу,
// показывается подсказка, как играть за этим столом. Встать — пробел или WASD.
public class SeatSpot : MonoBehaviour
{
    public Transform lookTarget;          // куда смотреть сидя (центр поля, бокалы)
    public float eyeHeight = 1.25f;       // глаза сидящего героя
    public float standUpDistance = 0.75f; // встаёт позади стула
    public float leanIn = 0.08f;          // насколько сидящий ближе к столу, чем центр сиденья
    public float clickDistance = 2.6f;
    public string hintKey = "";

    private Camera cam;

    void Update()
    {
        if (!InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player == null || player.IsSeated || player.isChained || player.isFrozen) return;

        Ray ray = InteractionInput.GetPointerRay(cam);
        if (!Physics.Raycast(ray, out RaycastHit hit, clickDistance) || !hit.collider.transform.IsChildOf(transform)) return;
        if (hit.collider.GetComponent<ClickableNote>() != null) return;   // записка в кармане — это не «сесть»

        Vector3 seat = transform.position;
        Vector3 look = lookTarget != null ? lookTarget.position : seat + transform.forward;
        Vector3 flat = Vector3.ProjectOnPlane(look - seat, Vector3.up).normalized;
        Vector3 standAt = seat - flat * standUpDistance;
        standAt.y = player.transform.position.y;

        seat += flat * leanIn;
        Sfx.Play("cloth", transform);
        player.Sit(new Vector3(seat.x, player.transform.position.y, seat.z), eyeHeight, standAt);

        var look2 = cam.GetComponent<CameraLookController>();
        if (look2 != null)
        {
            Vector3 eye = new Vector3(seat.x, player.transform.position.y + eyeHeight, seat.z);
            Vector3 d = look - eye;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            look2.SetLook(yaw, pitch);
        }
        if (!string.IsNullOrEmpty(hintKey)) player.ShowHint(Loc.T(hintKey), 8f);
    }
}
