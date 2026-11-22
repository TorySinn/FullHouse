using System.Collections.Generic;
using UnityEngine;

// Генератор «процарапанных» текстур: линии вырезаются в карте глубины (дрожь руки,
// повторные проходы, разрывы, сколы), затем запекаются свет/тень и пыль.
// Используется для подсказок, нацарапанных на стенах и мебели.
public static class ScratchGen
{
    public delegate void StrokeFn(Vector2[] points, float width);

    public static Texture2D Make(int W, int H, int seed, System.Action<StrokeFn> draw, Color exposed, Color dust)
    {
        var h = new float[W * H];
        var rnd = new System.Random(seed);
        System.Func<float> R = () => (float)rnd.NextDouble();

        void Carve(float x, float y, float r, float depth)
        {
            int x0 = Mathf.FloorToInt(x - r - 1), x1 = Mathf.CeilToInt(x + r + 1), y0 = Mathf.FloorToInt(y - r - 1), y1 = Mathf.CeilToInt(y + r + 1);
            for (int yy = y0; yy <= y1; yy++)
                for (int xx = x0; xx <= x1; xx++)
                {
                    if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                    float d = Mathf.Sqrt((xx - x) * (xx - x) + (yy - y) * (yy - y)) / r;
                    if (d >= 1f) continue;
                    float v = depth * (1f - d * d);
                    int i = yy * W + xx; if (v > h[i]) h[i] = v;
                }
        }

        void Stroke(Vector2[] pts, float width)
        {
            int passes = 2 + (R() < 0.5f ? 1 : 0);
            for (int pass = 0; pass < passes; pass++)
            {
                Vector2 off = new Vector2(R() - 0.5f, R() - 0.5f) * width * 0.9f;
                float seedN = R() * 100f;
                float passDepth = pass == 0 ? 1f : 0.55f + R() * 0.3f;
                for (int s = 0; s < pts.Length - 1; s++)
                {
                    Vector2 a = pts[s] + off, b = pts[s + 1] + off;
                    float len = Vector2.Distance(a, b); if (len < 0.01f) continue;
                    if (s == 0) a -= (b - a) / len * R() * width * 2f;
                    if (s == pts.Length - 2) b += (b - a) / len * R() * width * 2.5f;
                    len = Vector2.Distance(a, b);
                    Vector2 dir = (b - a) / len, n = new Vector2(-dir.y, dir.x);
                    for (float t = 0; t <= len; t += 0.6f)
                    {
                        float u = seedN + (s * 100 + t) * 0.045f;
                        if (Mathf.PerlinNoise(u, 7.3f) < 0.17f) continue;
                        float wob = (Mathf.PerlinNoise(u * 1.7f, 2.1f) - 0.5f) * width * 1.2f;
                        float pres = 0.45f + 0.55f * Mathf.PerlinNoise(u * 0.8f, 5.5f);
                        Vector2 p = a + dir * t + n * wob;
                        Carve(p.x, p.y, width * (0.65f + 0.5f * pres), passDepth * pres);
                        if (R() < 0.025f)
                        {
                            Vector2 c = p + n * (R() < 0.5f ? -1 : 1) * (width + 1 + R() * 2f);
                            Carve(c.x, c.y, 1f + R() * 1.4f, 0.35f + R() * 0.3f);
                        }
                    }
                }
            }
        }

        draw(Stroke);

        // пыль вокруг царапин — размытая глубина
        var blur = new float[W * H]; var tmp = new float[W * H]; int br = Mathf.Max(2, W / 200);
        for (int y = 0; y < H; y++) { float acc = 0; for (int x = -br; x < W + br; x++) { if (x + br < W && x + br >= 0) acc += h[y * W + x + br]; if (x - br - 1 >= 0 && x - br - 1 < W) acc -= h[y * W + x - br - 1]; if (x >= 0 && x < W) tmp[y * W + x] = acc / (2 * br + 1); } }
        for (int x = 0; x < W; x++) { float acc = 0; for (int y = -br; y < H + br; y++) { if (y + br < H && y + br >= 0) acc += tmp[(y + br) * W + x]; if (y - br - 1 >= 0 && y - br - 1 < H) acc -= tmp[(y - br - 1) * W + x]; if (y >= 0 && y < H) blur[y * W + x] = acc / (2 * br + 1); } }

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x; float v = h[i];
                float hl = x > 0 ? h[i - 1] : v, hr = x < W - 1 ? h[i + 1] : v, hd = y > 0 ? h[i - W] : v, hu = y < H - 1 ? h[i + W] : v;
                float shade = Mathf.Clamp(1f + ((hl - hr) + (hu - hd)) * 1.6f, 0.35f, 1.35f);
                float grain = 0.88f + 0.24f * Mathf.PerlinNoise(x * 0.35f, y * 0.35f);
                Color c = Color.Lerp(dust, exposed, Mathf.Clamp01(v * 1.3f)) * shade * grain;
                c.a = Mathf.Clamp01(Mathf.Pow(Mathf.Clamp01(v * 1.6f), 0.75f) * 0.95f + blur[i] * 0.35f);
                px[i] = c;
            }
        tex.SetPixels(px); tex.Apply();
        return tex;
    }

    // ---- рукописные цифры для царапин (в коробке шириной 0.6 и высотой 1) ----
    private static Vector2[] P(params float[] xy)
    {
        var a = new Vector2[xy.Length / 2];
        for (int i = 0; i < a.Length; i++) a[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
        return a;
    }

    private static Vector2[] Ellipse(float cx, float cy, float rx, float ry, int n = 14)
    {
        var a = new Vector2[n + 2];
        for (int i = 0; i < a.Length; i++) { float t = (i / (float)n) * Mathf.PI * 2f + 1.2f; a[i] = new Vector2(cx + Mathf.Cos(t) * rx, cy + Mathf.Sin(t) * ry); }
        return a;
    }

    private static List<Vector2[]> Glyph(char c)
    {
        var g = new List<Vector2[]>();
        switch (c)
        {
            case '0': g.Add(Ellipse(0.3f, 0.5f, 0.27f, 0.48f)); break;
            case '1': g.Add(P(0.12f, 0.78f, 0.34f, 0.98f, 0.33f, 0.0f)); break;
            case '2': g.Add(P(0.05f, 0.74f, 0.17f, 0.95f, 0.43f, 0.97f, 0.55f, 0.74f, 0.05f, 0.02f, 0.6f, 0.02f)); break;
            case '3': g.Add(P(0.05f, 0.92f, 0.52f, 0.95f, 0.24f, 0.56f, 0.55f, 0.4f, 0.48f, 0.07f, 0.04f, 0.06f)); break;
            case '4': g.Add(P(0.46f, 0.0f, 0.46f, 1.0f, 0.0f, 0.34f, 0.62f, 0.34f)); break;
            case '5': g.Add(P(0.56f, 0.98f, 0.1f, 0.98f, 0.06f, 0.56f, 0.38f, 0.6f, 0.56f, 0.34f, 0.44f, 0.05f, 0.04f, 0.06f)); break;
            case '6': g.Add(P(0.5f, 0.96f, 0.16f, 0.7f, 0.05f, 0.3f, 0.2f, 0.02f, 0.5f, 0.07f, 0.56f, 0.34f, 0.3f, 0.5f, 0.07f, 0.34f)); break;
            case '7': g.Add(P(0.0f, 0.98f, 0.6f, 0.98f, 0.2f, 0.0f)); break;
            case '8': g.Add(Ellipse(0.3f, 0.76f, 0.21f, 0.22f)); g.Add(Ellipse(0.3f, 0.27f, 0.27f, 0.27f)); break;
            case '9': g.Add(Ellipse(0.3f, 0.7f, 0.25f, 0.27f)); g.Add(P(0.55f, 0.7f, 0.45f, 0.0f)); break;
            case ':': g.Add(Ellipse(0.12f, 0.72f, 0.035f, 0.035f, 6)); g.Add(Ellipse(0.12f, 0.28f, 0.035f, 0.035f, 6)); break;
        }
        return g;
    }

    // Процарапанная надпись из цифр и двоеточия (например, время «7:06»).
    public static Texture2D ScratchedDigits(string text, int seed, Color exposed, Color dust, out float aspect)
    {
        const int H = 160; const float glyphH = 110f, pad = 24f;
        float width = pad;
        foreach (char c in text) width += (c == ':' ? 0.3f : 0.78f) * glyphH;
        width += pad;
        int W = Mathf.CeilToInt(width);
        aspect = W / (float)H;
        var rnd = new System.Random(seed);
        return Make(W, H, seed, stroke =>
        {
            float x = pad;
            foreach (char c in text)
            {
                float tilt = ((float)rnd.NextDouble() - 0.5f) * 0.12f; // лёгкий наклон каждой цифры
                float dy = ((float)rnd.NextDouble() - 0.5f) * 8f;
                foreach (var line in Glyph(c))
                {
                    var pts = new Vector2[line.Length];
                    for (int i = 0; i < line.Length; i++)
                    {
                        float gx = line[i].x + tilt * (line[i].y - 0.5f);
                        pts[i] = new Vector2(x + gx * glyphH, (H - glyphH) * 0.5f + dy + line[i].y * glyphH);
                    }
                    stroke(pts, 4.2f);
                }
                x += (c == ':' ? 0.3f : 0.78f) * glyphH;
            }
        }, exposed, dust);
    }
}
