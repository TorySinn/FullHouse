using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Проверка «можно ли пройти сквозь предмет» для любой комнаты.
// Tools → FullHouse → Check Walk-Through Objects — пишет в консоль крупные видимые предметы
// на высоте тела героя, внутри которых нет твёрдого коллайдера.
// Блокер (AddBlocker) — невидимая коробка на слое Ignore Raycast: герой сквозь неё не проходит,
// а прицел (клики) пролетает насквозь — можно брать вещи внутри шкафа, крутить стрелки часов и т.п.
public static class WalkThroughCheck
{
    public const int BlockerLayer = 2;   // Ignore Raycast

    [MenuItem("Tools/FullHouse/Check Walk-Through Objects")]
    public static void CheckMenu()
    {
        var report = Check();
        Debug.Log(string.IsNullOrEmpty(report) ? "[WalkThrough] OK — проходимых предметов нет" : "[WalkThrough] можно пройти сквозь:\n" + report);
    }

    public static string Check()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var pm = Object.FindAnyObjectByType<PlayerMovement>();
        var player = pm != null ? pm.transform : null;
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (!r.enabled || (player != null && r.transform.IsChildOf(player))) continue;
            var b = r.bounds;
            if (b.size.y < 0.25f || Mathf.Min(b.size.x, b.size.z) < 0.12f) continue;   // тонкое/мелкое
            if (b.max.y < 0.3f || b.min.y > 1.8f) continue;                              // не на высоте тела
            if (b.size.x > 7f || b.size.z > 7f) continue;                                // стены и пол
            float y = Mathf.Clamp(1.0f, b.min.y + 0.05f, b.max.y - 0.15f);   // ниже верха (столешница и т.п.)
            var c = new Vector3(b.center.x, y, b.center.z);
            var half = new Vector3(b.extents.x * 0.5f, 0.05f, b.extents.z * 0.5f);
            bool solid = false;
            foreach (var col in Physics.OverlapBox(c, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                if (player == null || !col.transform.IsChildOf(player)) { solid = true; break; }
            if (!solid) sb.Append(Path(r.transform)).Append("  size=").Append(b.size.ToString("F2")).Append('\n');
        }
        return sb.ToString();
    }

    // Невидимая стенка по видимым границам предмета (мировая коробка, в общей группе Blockers).
    public static BoxCollider AddBlocker(GameObject target, Vector3 shrink = default)
    {
        var bounds = new Bounds(target.transform.position, Vector3.zero);
        bool any = false;
        foreach (var r in target.GetComponentsInChildren<Renderer>())
        {
            if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
        }
        var group = GameObject.Find("Blockers");
        if (group == null) group = new GameObject("Blockers");
        string name = "Blocker_" + target.name;
        var old = group.transform.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var g = new GameObject(name) { layer = BlockerLayer };
        g.transform.SetParent(group.transform, false);
        g.transform.position = bounds.center;
        var box = g.AddComponent<BoxCollider>();
        box.size = bounds.size - shrink;
        return box;
    }

    private static string Path(Transform t)
    {
        var p = t.name;
        while (t.parent != null) { t = t.parent; p = t.name + "/" + p; }
        return p;
    }
}
