using System.Collections;
using UnityEngine;

// Комната 4: герой «просыпается дома». Темнота → медленный рассвет (экран светлеет, голова опущена,
// поднимается) → мысли «Это был сон?..». Ходить можно, когда поднял голову.
public class HomeArrival : MonoBehaviour
{
    public float darkTime = 1.2f;
    public float fadeTime = 2.5f;
    public float headDownPitch = 35f;
    public string[] lines = { "hero.room4_wake1", "hero.room4_wake2", "hero.room4_wake3" };

    IEnumerator Start()
    {
        var player = FindAnyObjectByType<PlayerMovement>();
        var cam = Camera.main;
        var look = cam != null ? cam.GetComponent<CameraLookController>() : null;
        if (player != null) { player.isChained = false; player.isFrozen = true; }
        if (look != null) look.enabled = false;
        if (cam != null) cam.transform.localRotation = Quaternion.Euler(headDownPitch, 0f, 0f);
        if (ScreenFader.Instance != null) ScreenFader.Instance.SetBlack(true);

        yield return new WaitForSeconds(darkTime);
        if (ScreenFader.Instance != null) ScreenFader.Instance.FadeIn();
        Hero.Think(lines.Length > 0 ? lines[0] : "");

        // голова медленно поднимается
        for (float t = 0f; t < fadeTime; t += Time.deltaTime)
        {
            if (cam != null) cam.transform.localRotation = Quaternion.Euler(Mathf.Lerp(headDownPitch, 0f, Mathf.SmoothStep(0, 1, t / fadeTime)), 0f, 0f);
            yield return null;
        }
        if (cam != null) cam.transform.localRotation = Quaternion.identity;
        if (look != null) look.enabled = true;
        if (player != null) player.isFrozen = false;
        for (int i = 1; i < lines.Length; i++) Hero.Think(lines[i]);
    }
}
