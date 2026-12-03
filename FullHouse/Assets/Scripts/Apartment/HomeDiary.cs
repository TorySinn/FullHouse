using System.Collections;
using UnityEngine;

// Школьный дневник героя (#32). Клик — обложка откидывается, запись попадает в инвентарь.
// На последней странице детским почерком — где «клад» (зависит от тайника этого прохождения).
public class HomeDiary : MonoBehaviour
{
    public Transform cover;
    public Vector3 openEuler = new Vector3(0f, 0f, 170f);
    public float maxDistance = 3.2f;

    private bool opened;
    private Camera cam;

    void Update()
    {
        if (!InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(InteractionInput.GetPointerRay(cam), out RaycastHit hit, maxDistance) && hit.collider.transform.IsChildOf(transform))
            Read();
    }

    public void Read()
    {
        Sfx.Play("paper", this);
        if (!opened && cover != null) StartCoroutine(Open());
        bool first = !opened;
        opened = true;
        if (NoteInventory.Instance != null) NoteInventory.Instance.Add("diary", "note.diary", Content);
        if (first) { Hero.Think("hero.diary"); if (HomeRound.Instance != null) HomeRound.Instance.OnDiaryRead(); }
    }

    private static string Content()
    {
        var r = HomeRound.Instance;
        string where = r != null && r.Stash != null ? Loc.T("note.diary_" + r.Stash.id) : "";
        return Loc.T("note.diary_body") + "\n\n" + where;
    }

    private IEnumerator Open()
    {
        Quaternion r0 = cover.localRotation, r1 = r0 * Quaternion.Euler(openEuler);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { cover.localRotation = Quaternion.Slerp(r0, r1, Mathf.SmoothStep(0, 1, t)); yield return null; }
        cover.localRotation = r1;
    }
}
