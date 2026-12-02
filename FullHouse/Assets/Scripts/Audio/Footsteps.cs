using UnityEngine;

// Шаги героя: по пройденному расстоянию, звук зависит от пола комнаты (бетон, ковёр, линолеум).
[RequireComponent(typeof(CharacterController))]
public class Footsteps : MonoBehaviour
{
    public string surface = "step_concrete";
    public float stride = 0.78f;           // метров на шаг
    public float crouchVolume = 0.45f;

    private CharacterController cc;
    private PlayerMovement pm;
    private Vector3 last;
    private float dist;

    void Start()
    {
        cc = GetComponent<CharacterController>();
        pm = GetComponent<PlayerMovement>();
        last = transform.position;
    }

    void Update()
    {
        Vector3 p = transform.position;
        Vector3 d = p - last; d.y = 0f;
        last = p;
        if (pm != null && (pm.IsSeated || pm.isChained || pm.isFrozen)) { dist = 0f; return; }
        if (!cc.isGrounded || d.magnitude > 1f) return;   // прыжки и телепорты не считаем
        dist += d.magnitude;
        bool crouch = cc.height < 1.4f;
        float s = crouch ? stride * 0.8f : stride;
        if (dist >= s)
        {
            dist = 0f;
            var s2 = Sfx.Play(surface, p + Vector3.down * 0.9f, crouch ? crouchVolume : 1f, 0.92f);
            if (s2 != null) s2.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 2500f;   // глуше, без «щелчка»
        }
    }
}
