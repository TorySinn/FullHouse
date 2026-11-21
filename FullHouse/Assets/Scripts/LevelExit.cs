using UnityEngine;

// Триггер в конце коридора за дверью: игрок дошёл — локация пройдена.
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    public string messageKey = "hint.level_done"; // ключ локализации (Loc)
    private bool done;

    void OnTriggerEnter(Collider other)
    {
        if (done) return;
        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null) return;

        done = true;
        player.ShowHint(Loc.T(messageKey), 6f);
        Debug.Log("Игрок вышел из комнаты — локация пройдена");
    }
}
