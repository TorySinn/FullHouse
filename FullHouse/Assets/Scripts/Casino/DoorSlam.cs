using System.Collections;
using UnityEngine;

// Входная дверь захлопывается за героем, когда он заходит в зал (обратно пути нет).
public class DoorSlam : MonoBehaviour
{
    public Transform door;
    public Vector3 hinge;                // мировые координаты петли
    public float angle = 90f;
    public Transform player;
    public float triggerZ = -4.6f;       // герой прошёл дальше этой линии
    public string heroLineKey = "hero.door_slam";

    private bool done;

    void Update()
    {
        if (done || player == null || player.position.z < triggerZ) return;
        done = true;
        StartCoroutine(Slam());
    }

    private IEnumerator Slam()
    {
        float turned = 0f;
        while (turned < 1f)
        {
            float step = Mathf.Min(Time.deltaTime / 0.25f, 1f - turned);
            door.RotateAround(hinge, Vector3.up, angle * step);
            turned += step;
            yield return null;
        }
        Hero.Think(heroLineKey);
    }
}
