using UnityEngine;

// Зона-выход: герой с картой комнаты заходит в неё — свет гаснет (ShowBlackout) и грузится
// следующая комната. Без карты — мысль героя.
[RequireComponent(typeof(Collider))]
public class BlackoutZone : MonoBehaviour
{
    public ShowBlackout blackout;
    public string requiredCard = "KH";
    public float delay = 0.4f;
    public string missingCardLineKey = "hero.forgot_card";

    private float lastLine = -10f;

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null || blackout == null) return;
        if (!GameProgress.HasCard(requiredCard))
        {
            if (Time.time - lastLine > 5f) { lastLine = Time.time; Hero.Think(missingCardLineKey); }
            return;
        }
        blackout.Begin(delay);
    }
}
