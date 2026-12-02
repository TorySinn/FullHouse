using UnityEngine;
using UnityEngine.UI;

// Пылинки в луче света на фоне меню (UI, без системы частиц).
// С useCone пылинки живут в конусе света под лампой на рисунке: объект — дочерний к фону
// и растянут на него, координаты конуса — доли картинки (0..1, низ-лево = 0), поэтому конус
// остаётся под лампой при любом соотношении сторон экрана.
public class MenuDust : MonoBehaviour
{
    public int count = 40;
    public Vector2 sizeRange = new Vector2(2f, 5f);
    public Vector2 speedRange = new Vector2(8f, 22f);
    public Color color = new Color(1f, 0.89f, 0.69f, 0.8f);

    [Header("Конус света (доли фона)")]
    public bool useCone = true;
    public float coneTopY = 0.915f;                       // под абажуром
    public Vector2 coneTopX = new Vector2(0.868f, 0.918f);
    public float coneBottomY = 0.2f;
    public Vector2 coneBottomX = new Vector2(0.72f, 1.0f);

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
            motes[i].anchorMin = motes[i].anchorMax = new Vector2(0.5f, 0.5f);
            images[i] = go.GetComponent<Image>();
            images[i].raycastTarget = false;
            Respawn(i, true);
        }
    }

    // Доля по высоте 0 (низ конуса) .. 1 (лампа) -> края конуса по x в долях фона.
    private Vector2 ConeX(float v)
    {
        return Vector2.Lerp(coneBottomX, coneTopX, v);
    }

    private Vector2 ToLocal(Vector2 uv)
    {
        Rect r = area.rect;
        return new Vector2(r.xMin + uv.x * r.width, r.yMin + uv.y * r.height);
    }

    private Vector2 ToUV(Vector2 local)
    {
        Rect r = area.rect;
        return new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height);
    }

    private void Respawn(int i, bool randomAge)
    {
        Rect r = area.rect;
        float s = Random.Range(sizeRange.x, sizeRange.y);
        motes[i].sizeDelta = new Vector2(s, s);
        float sp = Random.Range(speedRange.x, speedRange.y);
        if (useCone)
        {
            // Гуще у лампы: квадрат случайного числа смещает к верху.
            float v = 1f - Random.value * Random.value;
            float y = Mathf.Lerp(coneBottomY, coneTopY, v);
            var ex = ConeX(v);
            float x = Mathf.Lerp(ex.x, ex.y, Random.Range(0.08f, 0.92f));
            motes[i].anchoredPosition = ToLocal(new Vector2(x, y));
            // Медленно оседают и чуть расходятся вслед за конусом.
            velocity[i] = new Vector2(Random.Range(-0.35f, 0.25f), -1f).normalized * sp;
        }
        else
        {
            motes[i].anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));
            velocity[i] = new Vector2(Random.Range(-0.4f, 0.1f), -1f).normalized * sp;
        }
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

            if (useCone)
            {
                // Вне луча пылинку не видно: гаснет у краёв конуса и ниже него, ярче у лампы.
                var uv = ToUV(motes[i].anchoredPosition);
                float v = Mathf.InverseLerp(coneBottomY, coneTopY, uv.y);
                if (uv.y < coneBottomY - 0.05f || uv.y > coneTopY + 0.02f) { Respawn(i, false); continue; }
                var ex = ConeX(Mathf.Clamp01(v));
                float across = Mathf.InverseLerp(ex.x, ex.y, uv.x);
                float edge = Mathf.Clamp01(Mathf.Min(across, 1f - across) * 6f);
                a *= edge * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(v));
            }

            var c = color; c.a *= a;
            images[i].color = c;
        }
    }
}
