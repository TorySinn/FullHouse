using UnityEngine;

// Триггер в конце коридора за дверью: игрок дошёл — локация пройдена.
// Если задана карта комнаты, без неё выход не засчитывается — герой напоминает о ней.
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    public string messageKey = "hint.level_done"; // ключ локализации (Loc)
    public string requiredCard = "KS";            // карта этой комнаты; пусто — не нужна
    public string missingCardLineKey = "hero.forgot_card";
    private bool done;
    private float lastReminder = -100f;

    void OnTriggerEnter(Collider other)
    {
        if (done) return;
        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null) return;

        if (!string.IsNullOrEmpty(requiredCard) && !GameProgress.HasCard(requiredCard))
        {
            if (Time.time - lastReminder > 8f)
            {
                Hero.Think(missingCardLineKey);
                lastReminder = Time.time;
            }
            return;
        }

        done = true;
        player.ShowHint(Loc.T(messageKey), 6f);
        Debug.Log("Игрок вышел из комнаты — локация пройдена");
    }
}
