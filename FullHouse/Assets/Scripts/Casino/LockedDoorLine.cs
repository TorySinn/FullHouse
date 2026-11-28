using UnityEngine;

// Запертая дверь: клик — мысль героя.
public class LockedDoorLine : MonoBehaviour
{
    public ClickTarget target;
    public string lineKey = "hero.casino_door";
    public string sound = "door_locked";   // пусто — без звука (стенд, манекен)
    private float last = -10f;

    void Start()
    {
        if (target != null) target.onClick = () =>
        {
            if (Time.time - last < 3f) return;
            last = Time.time;
            if (!string.IsNullOrEmpty(sound)) Sfx.Play(sound, target);
            Hero.Think(lineKey);
        };
    }
}
