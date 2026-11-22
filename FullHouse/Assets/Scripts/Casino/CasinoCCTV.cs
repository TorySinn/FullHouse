using TMPro;
using UnityEngine;

// Распечатка с камеры наблюдения: сверху видно поле рулетки и стопку фишек героя на дюжине,
// где лежит выигрышный номер. Время кадра случайное (ночь), часы зала стоят на минуту позже.
public class CasinoCCTV : MonoBehaviour
{
    public Renderer image;            // сюда кладётся сгенерированный «кадр»
    public TMP_Text stamp;            // «CAM 03  03:46»
    public Transform clockHour, clockMinute;   // стрелки настенных часов
    public ClickTarget target;

    public int Dozen { get; private set; }
    public int Hour { get; private set; }
    public int Minute { get; private set; }

    void Start()
    {
        int n = CasinoRound.Instance != null ? CasinoRound.Instance.WinningNumber : Random.Range(1, 37);
        Dozen = CasinoRound.Dozen(n);
        Hour = Random.Range(1, 5);
        Minute = Random.Range(0, 59);

        if (stamp != null) stamp.text = string.Format("CAM 03   {0:00}:{1:00}", Hour, Minute);
        if (image != null)
        {
            var mat = new Material(image.sharedMaterial);
            mat.SetTexture("_BaseMap", Draw(Dozen));
            mat.SetColor("_BaseColor", Color.white);
            image.sharedMaterial = mat;
        }

        // часы зала остановились через минуту после кадра
        int m = Minute + 1;
        if (clockHour != null) clockHour.localEulerAngles = new Vector3(0, 0, -(Hour + m / 60f) * 30f);
        if (clockMinute != null) clockMinute.localEulerAngles = new Vector3(0, 0, -m * 6f);

        if (target != null) target.onClick = () => Hero.Think(() => Loc.F("hero.cctv", Loc.T("dozen." + Dozen)));
        Debug.Log("[CCTV] dozen=" + Dozen + " time=" + Hour + ":" + Minute);
    }

    // Чёрно-белый зернистый кадр сверху: сетка 3×12, дюжины под ней, стопка фишек на нужной дюжине.
    private static Texture2D Draw(int dozen)
    {
        const int W = 384, H = 240;
        var t = new Texture2D(W, H, TextureFormat.RGB24, false);
        var rnd = new System.Random(dozen * 7919 + Random.Range(0, 99999));
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float v = 0.22f;
                int gx = x - 40, gy = y - 100;                       // сетка номеров
                if (gx >= 0 && gx < 324 && gy >= 0 && gy < 90 && (gx % 27 < 2 || gy % 30 < 2)) v = 0.65f;
                if (gx >= 0 && gx < 324 && y >= 60 && y < 96 && (gx % 108 < 2 || y < 62 || y > 93)) v = 0.65f;   // дюжины
                if (x >= 14 && x < 40 && y >= 100 && y < 190 && (x < 16 || y < 102 || y > 187)) v = 0.65f;      // зеро
                // стопка фишек — светлый круг с тенью в центре нужной дюжины
                float cx = 40 + (dozen - 1) * 108 + 54, cy = 78;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                if (d < 13) v = d < 10 ? 0.85f : 0.1f;
                // рука героя сверху у края стола
                float hx = cx + 30, hy = 30;
                if (((x - hx) * (x - hx)) / 900f + ((y - hy) * (y - hy)) / 260f < 1f) v = 0.45f;
                v += (float)(rnd.NextDouble() - 0.5) * 0.12f;       // зерно
                if (y % 3 == 0) v *= 0.85f;                           // строки развёртки
                t.SetPixel(x, y, new Color(v, v, v * 1.05f));
            }
        t.Apply();
        t.wrapMode = TextureWrapMode.Clamp;
        return t;
    }
}
