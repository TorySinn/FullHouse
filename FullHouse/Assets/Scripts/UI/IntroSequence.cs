using UnityEngine;
using UnityEngine.Playables;

// Место для вступительной катсцены при старте уровня.
// Пока катсцены нет (cutscene не задана) — игрок сразу получает управление.
// Когда появится Timeline с катсценой (и озвучкой), достаточно указать её PlayableDirector.
public class IntroSequence : MonoBehaviour
{
    public PlayableDirector cutscene;
    public Behaviour[] disableWhilePlaying; // например PlayerMovement, CameraLookController

    void Start()
    {
        if (cutscene == null || cutscene.playableAsset == null) return;

        foreach (var b in disableWhilePlaying) if (b != null) b.enabled = false;
        cutscene.stopped += OnCutsceneEnd;
        cutscene.Play();
    }

    private void OnCutsceneEnd(PlayableDirector d)
    {
        d.stopped -= OnCutsceneEnd;
        foreach (var b in disableWhilePlaying) if (b != null) b.enabled = true;
    }
}
