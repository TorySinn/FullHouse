using System.Collections;
using UnityEngine;

// Стена ванной, за которой павильон (#33). Без кочерги — стук: «звучит пусто». С кочергой —
// удар: целая панель меняется на проломленную, 12 кусков (Splinters) разлетаются в павильон.
// Дыра ~0.75 × 1.25 м (низ на 0.33) — пролезть можно только пригнувшись (Ctrl).
public class HomeBreakWall : MonoBehaviour
{
    public GameObject panel;              // целая (кафель)
    public GameObject broken;             // проломленная, со Splinters
    public Collider walkBlocker;          // коллайдер заглушки — пока стена цела
    public Light[] revealLights;          // свет павильона, который «вспыхивает» в дыре
    public string requiredItem = "poker";
    public Vector2 holeSize = new Vector2(0.75f, 1.25f);
    public float holeCenterY = 0.95f;
    public float passTop = 1.62f;         // выше — стена (стоя не пройти, в приседе — 1.55)
    public float maxDistance = 3f;

    private bool brokenDone, busy;
    public bool Broken => brokenDone;

    // Стук с той стороны (рабочие павильона) — подсказка, куда идти, когда карта уже у героя.
    public IEnumerator KnockFromBehind()
    {
        Vector3 c = panel.transform.position + Vector3.up;
        for (int i = 0; i < 3 && !brokenDone; i++)
        {
            Sfx.Play("wood_knock", c, 1.6f, 0.55f);
            Sfx.Play2D("wood_knock", 0.25f, 0.55f);      // слышно и из комнаты, но глухо
            yield return new WaitForSeconds(0.45f);
        }
    }
    private int knocks;
    private GameObject click, blockTop, blockL, blockR;
    private Camera cam;

    void Start()
    {
        if (broken != null) broken.SetActive(false);
        var t = panel.transform;
        // кликабельная «кожа» стены со стороны ванной (после пролома убирается — иначе не пролезть)
        click = Box("Click", new Vector3(0f, 1f, 0.03f), new Vector3(1f, 2f, 0.04f), 0);
        click.transform.SetParent(transform, true);
        // блокеры прохода (слой Ignore Raycast): целиком — пока цела; после пролома — над дырой и по бокам
        blockTop = Box("Block_Top", new Vector3(0f, (passTop + 2f) / 2f, 0f), new Vector3(1f, 2f - passTop, 0.12f), 2);
        float side = (1f - holeSize.x) / 2f;
        blockL = Box("Block_L", new Vector3(-(holeSize.x / 2f + side / 2f), 1f, 0f), new Vector3(side, 2f, 0.12f), 2);
        blockR = Box("Block_R", new Vector3(holeSize.x / 2f + side / 2f, 1f, 0f), new Vector3(side, 2f, 0.12f), 2);
        foreach (var b in new[] { blockTop, blockL, blockR }) { b.transform.SetParent(transform, true); b.SetActive(false); }
        foreach (var l in revealLights) if (l != null) l.enabled = false;

        GameObject Box(string n, Vector3 local, Vector3 size, int layer)
        {
            var go = new GameObject(n); go.layer = layer;
            go.transform.SetPositionAndRotation(t.TransformPoint(local), t.rotation);
            var c = go.AddComponent<BoxCollider>(); c.size = size;
            return go;
        }
    }

    void Update()
    {
        if (brokenDone || busy || !InteractionInput.WorldClickPressed) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        if (Physics.Raycast(InteractionInput.GetPointerRay(cam), out RaycastHit hit, maxDistance) && hit.collider.transform.IsChildOf(transform))
            Click();
    }

    void Click()
    {
        if (!HomeRound.Has(requiredItem))
        {
            Sfx.Play("wood_knock", panel.transform.position + Vector3.up, 0.9f, 0.7f);
            Hero.Think(knocks++ == 0 ? "hero.wall_hollow" : "hero.wall_hollow2");
            return;
        }
        StartCoroutine(Break());
    }

    private IEnumerator Break()
    {
        busy = true;
        Hero.Think("hero.wall_swing");
        yield return new WaitForSeconds(0.6f);
        Vector3 c = panel.transform.position + Vector3.up;
        Sfx.Play("wood_knock", c, 1f, 0.6f);
        Sfx.Play("metal_hit", c, 1f, 0.8f);
        yield return new WaitForSeconds(0.45f);
        Sfx.Play("wood_knock", c, 1f, 0.5f);
        Sfx.Play("metal_heavy", c, 0.8f, 1.2f);
        Sfx.Play("glass", c, 0.6f, 0.8f);

        panel.SetActive(false);
        broken.SetActive(true);
        if (walkBlocker != null) walkBlocker.enabled = false;
        if (click != null) click.SetActive(false);
        foreach (var b in new[] { blockTop, blockL, blockR }) b.SetActive(true);

        // куски летят внутрь павильона
        var into = -panel.transform.forward;   // кафель смотрит в ванную (+Z)
        var bodies = new System.Collections.Generic.List<Rigidbody>();
        var splinters = broken.transform.Find("Splinters");
        if (splinters != null)
            foreach (Transform s in splinters)
            {
                s.gameObject.layer = 2;
                var mf = s.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) { var mc = s.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; mc.convex = true; }
                else s.gameObject.AddComponent<BoxCollider>();
                var rb = s.gameObject.AddComponent<Rigidbody>(); rb.mass = 0.4f;
                rb.AddForce(into * Random.Range(0.45f, 1.0f) + Vector3.up * Random.Range(0.05f, 0.3f) + Random.insideUnitSphere * 0.15f, ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 0.25f, ForceMode.Impulse); rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                bodies.Add(rb);
            }
        foreach (var l in revealLights) if (l != null) l.enabled = true;
        brokenDone = true;

        Hero.Think("hero.wall_broken");
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null) player.ShowHint(Loc.T("hint.crouch_through"), 6f);
        RadioBroadcast.React("radio.react_wall");

        yield return new WaitForSeconds(3f);
        foreach (var rb in bodies) if (rb != null) { var col = rb.GetComponent<Collider>(); Destroy(rb); if (col != null) Destroy(col); }
        busy = false;
    }
}
