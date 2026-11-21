using UnityEngine;
using UnityEngine.UI;

// Пылинки в луче света на фоне меню (UI, без системы частиц).
public class MenuDust : MonoBehaviour
{
    public int count = 40;
    public Vector2 sizeRange = new Vector2(2f, 5f);
    public Vector2 speedRange = new Vector2(8f, 22f);
    public Color color = new Color(1f, 0.89f, 0.69f, 0.8f);

    private RectTransform area;
    private RectTransform[] motes;
    private Image[] images;
    private Vector2[] velocity;
    private float[] life, lifeTime;

    void Start()
    {
        area = (RectTransform)transform;
        motes = new RectTransform[count];
        images = new Image[count];
        velocity = new Vector2[count];
        life = new float[count];
        lifeTime = new float[count];
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("Mote", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            motes[i] = (RectTransform)go.transform;
            images[i] = go.GetComponent<Image>();
            images[i].raycastTarget = false;
            Respawn(i, true);
        }
    }

    private void Respawn(int i, bool randomAge)
    {
        Rect r = area.rect;
        float s = Random.Range(sizeRange.x, sizeRange.y);
        motes[i].sizeDelta = new Vector2(s, s);
        motes[i].anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
        float sp = Random.Range(speedRange.x, speedRange.y);
        velocity[i] = new Vector2(Random.Range(-0.4f, 0.1f), -1f).normalized * sp;
        lifeTime[i] = Random.Range(4f, 9f);
        life[i] = randomAge ? Random.Range(0f, lifeTime[i]) : 0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < count; i++)
        {
            life[i] += dt;
            if (life[i] > lifeTime[i]) { Respawn(i, false); continue; }
            motes[i].anchoredPosition += velocity[i] * dt + new Vector2(Mathf.Sin(life[i] * 1.3f + i) * 4f * dt, 0f);
            float k = life[i] / lifeTime[i];
            float a = Mathf.Sin(k * Mathf.PI); // появляется и гаснет
            var c = color; c.a *= a;
            images[i].color = c;
        }
    }
}
