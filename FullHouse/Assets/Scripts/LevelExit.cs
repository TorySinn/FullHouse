using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Триггер в конце коридора за дверью: игрок дошёл — локация пройдена.
// Если задана карта комнаты, без неё выход не засчитывается — герой напоминает о ней.
// Если задана следующая сцена, экран затемняется и она загружается.
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    public string messageKey = "hint.level_done"; // ключ локализации (Loc)
    public string requiredCard = "KS";            // карта этой комнаты; пусто — не нужна
    public string missingCardLineKey = "hero.forgot_card";
    public string nextScene = "";                 // следующая комната; пусто — остаёмся
    public float nextDelay = 1.5f;                // пауза перед затемнением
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
        if (!string.IsNullOrEmpty(nextScene)) StartCoroutine(GoNext(player));
    }

    private IEnumerator GoNext(PlayerMovement player)
    {
        yield return new WaitForSeconds(nextDelay);
        player.enabled = false;
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeOut(() => SceneManager.LoadScene(nextScene));
        else SceneManager.LoadScene(nextScene);
    }
}
