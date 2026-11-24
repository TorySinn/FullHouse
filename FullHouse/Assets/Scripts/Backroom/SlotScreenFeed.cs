using System.Collections;
using UnityEngine;

// Признак шоу: экран случайного автомата на пару секунд показывает героя сзади — картинку с потолочной камеры.
public class SlotScreenFeed : MonoBehaviour
{
    public Transform cameraMount;         // CeilingCamera
    public Renderer[] screens;            // Screen каждого автомата
    public Vector2 interval = new Vector2(40f, 70f);
    public float showTime = 2f;

    private Camera feed;
    private RenderTexture rt;

    void Start()
    {
        rt = new RenderTexture(320, 192, 16);
        var go = new GameObject("FeedCamera");
        go.transform.SetParent(cameraMount != null ? cameraMount : transform, false);
        feed = go.AddComponent<Camera>();
        feed.targetTexture = rt;
        feed.fieldOfView = 55f;
        feed.nearClipPlane = 0.1f;
        feed.enabled = false;
        StartCoroutine(Loop());
    }

    private IEnumerator Loop()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(interval.x, interval.y));
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player == null || screens == null || screens.Length == 0) continue;
            var screen = screens[Random.Range(0, screens.Length)];
            if (screen == null) continue;
            var mat = screen.material;
            var old = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : mat.mainTexture;
            feed.enabled = true;
            for (float t = 0f; t < showTime; t += Time.deltaTime)
            {
                feed.transform.LookAt(player.transform.position + Vector3.up * 1.2f);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", rt); else mat.mainTexture = rt;
                yield return null;
            }
            feed.enabled = false;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", old); else mat.mainTexture = old;
        }
    }

    void OnDestroy() { if (rt != null) rt.Release(); }
}
