using System;
using UnityEngine;

public class PixelCanvas
{
    public readonly int W, H;
    public readonly Color[] Px;
    public bool WrapX;
    public Vector2 Origin, Pivot;
    public float Rot;
    public Color Line = new Color(0.07f, 0.05f, 0.11f);

    static readonly Vector2 Light = new Vector2(-0.55f, 0.83f);

    public PixelCanvas(int w, int h) { W = w; H = h; Px = new Color[w * h]; }

    Vector2 ToCanvas(Vector2 p) { return Origin + Pivot + R(p - Pivot, Rot); }
    Vector2 ToLocal(Vector2 c) { return Pivot + R(c - Origin - Pivot, -Rot); }

    public static Vector2 R(Vector2 v, float deg)
    {
        float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
    public static Vector2 Dir(float deg) { return R(Vector2.right, deg); }

    public void Blend(int x, int y, Color c)
    {
        if (WrapX) x = ((x % W) + W) % W;
        if (x < 0 || y < 0 || x >= W || y >= H || c.a <= 0f) return;
        int i = y * W + x;
        Color d = Px[i];
        float a = c.a + d.a * (1 - c.a);
        Color r = (c * c.a + d * d.a * (1 - c.a)) / a;
        r.a = a;
        Px[i] = r;
    }

    public void Shape(Func<Vector2, float> sdf, Vector2 center, float radius, Color col, int mode, float rim)
    {
        Vector2 cc = ToCanvas(center);
        int x0 = Mathf.FloorToInt(cc.x - radius - 2), x1 = Mathf.CeilToInt(cc.x + radius + 2);
        int y0 = Mathf.Max(0, Mathf.FloorToInt(cc.y - radius - 2)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cc.y + radius + 2));
        if (!WrapX) { x0 = Mathf.Max(0, x0); x1 = Mathf.Min(W - 1, x1); }
        Vector2 l = R(Light, -Rot) * rim;
        Color hi = Hi(col), lo = Lo(col);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Vector2 p = ToLocal(new Vector2(x + 0.5f, y + 0.5f));
                float d = sdf(p);
                if (d <= 0f)
                {
                    Color c = col;
                    if (mode != 2)
                    {
                        if (sdf(p + l) > 0f) c = hi;
                        else if (sdf(p - l * 1.3f) > 0f) c = lo;
                    }
                    Blend(x, y, c);
                }
                else if (mode == 0 && d <= 1.05f) Blend(x, y, Line);
                else if (mode == 3 && d <= 1f && !WrapX && x >= 0 && x < W && Px[y * W + x].a > 0.9f) Blend(x, y, Color.Lerp(lo, Line, 0.65f));
            }
    }

    public static Color Hi(Color c) { var r = Color.Lerp(c, new Color(1f, 0.95f, 0.85f), 0.3f); r.a = c.a; return r; }
    public static Color Lo(Color c) { var r = Color.Lerp(c * 0.62f, new Color(0.12f, 0.08f, 0.28f), 0.18f); r.a = c.a; return r; }

    public void Ell(float x, float y, float rx, float ry, Color col, int mode = 0, float rot = 0, float rim = 2f)
    {
        Vector2 c = new Vector2(x, y);
        float m = Mathf.Min(rx, ry);
        Shape(p =>
        {
            Vector2 q = R(p - c, -rot);
            float k = Mathf.Sqrt(q.x * q.x / (rx * rx) + q.y * q.y / (ry * ry));
            float g = Mathf.Sqrt(q.x * q.x / (rx * rx * rx * rx) + q.y * q.y / (ry * ry * ry * ry));
            return g < 1e-5f ? -m : k * (k - 1f) / g;
        }, c, Mathf.Max(rx, ry), col, mode, rim);
    }

    public void Cap(Vector2 a, Vector2 b, float ra, float rb, Color col, int mode = 0, float rim = 1.6f)
    {
        Vector2 ba = b - a;
        float len2 = Mathf.Max(1e-4f, ba.sqrMagnitude);
        Shape(p =>
        {
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ba) / len2);
            return (p - a - ba * t).magnitude - Mathf.Lerp(ra, rb, t);
        }, (a + b) / 2, ba.magnitude / 2 + Mathf.Max(ra, rb), col, mode, rim);
    }

    public void Poly(Color col, int mode, float rim, params Vector2[] v)
    {
        Vector2 min = v[0], max = v[0];
        foreach (var q in v) { min = Vector2.Min(min, q); max = Vector2.Max(max, q); }
        Vector2 c = (min + max) / 2;
        Shape(p =>
        {
            float d = (p - v[0]).sqrMagnitude, s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Mathf.Max(1e-5f, e.sqrMagnitude));
                d = Mathf.Min(d, b.sqrMagnitude);
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }, c, (max - min).magnitude / 2, col, mode, rim);
    }

    public void Chain(Color col, int mode, float rim, Vector2[] pts, float[] r)
    {
        Vector2 min = pts[0], max = pts[0];
        float big = 0f;
        for (int i = 0; i < pts.Length; i++) { min = Vector2.Min(min, pts[i]); max = Vector2.Max(max, pts[i]); big = Mathf.Max(big, r[i]); }
        Shape(p =>
        {
            float d = 1e9f;
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 ba = pts[i + 1] - pts[i];
                float t = Mathf.Clamp01(Vector2.Dot(p - pts[i], ba) / Mathf.Max(1e-4f, ba.sqrMagnitude));
                d = Mathf.Min(d, (p - pts[i] - ba * t).magnitude - Mathf.Lerp(r[i], r[i + 1], t));
            }
            return d;
        }, (min + max) / 2, (max - min).magnitude / 2 + big, col, mode, rim);
    }

    public void Crescent(Vector2 c, float r, float thickness, float a0, float a1, Color col, bool reverse = false)
    {
        Shape(p =>
        {
            Vector2 q = p - c;
            float ang = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
            if (ang < a0) ang += 360f;
            if (ang < a0 || ang > a1) return 5f;
            float t = (ang - a0) / (a1 - a0);
            if (reverse) t = 1f - t;
            float th = thickness * Mathf.Sin(Mathf.PI * Mathf.Pow(1f - t, 0.6f));
            float m = q.magnitude;
            return Mathf.Max(m - r, r - th - m);
        }, c, r, col, 2, 1f);
    }

    public void Dissolve(float t, Color glow, int seed)
    {
        if (t <= 0f) return;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                if (Px[i].a <= 0f) continue;
                float n = Mathf.PerlinNoise(x * 0.17f + seed, y * 0.17f + seed * 2) * 0.7f + Hash(x, y, seed) * 0.3f;
                n = n * 0.8f + 0.2f * (y / (float)H);
                if (n < t) Px[i] = Color.clear;
                else if (n < t + 0.08f) Px[i] = glow;
            }
    }

    public void Rim(Color col, int dx, int dy, float strength)
    {
        var copy = (Color[])Px.Clone();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x, nx = x + dx, ny = y + dy;
                if (copy[i].a < 0.9f) continue;
                bool open = nx < 0 || ny < 0 || nx >= W || ny >= H || copy[ny * W + nx].a < 0.2f;
                if (!open) continue;
                Color c = Color.Lerp(copy[i], col, strength);
                c.a = 1f;
                Px[i] = c;
            }
    }

    public void Palette(params Color[] colors)
    {
        for (int i = 0; i < Px.Length; i++)
        {
            if (Px[i].a < 0.9f) continue;
            float best = 9f; Color pick = Px[i];
            foreach (Color c in colors)
            {
                float r = c.r - Px[i].r, g = c.g - Px[i].g, b = c.b - Px[i].b, d = r * r * 0.9f + g * g * 1.4f + b * b * 0.7f;
                if (d < best) { best = d; pick = c; }
            }
            pick.a = 1f; Px[i] = pick;
        }
    }

    public void Reduce(int n)
    {
        var count = new System.Collections.Generic.Dictionary<int, int>();
        foreach (Color c in Px)
            if (c.a >= 0.9f) { int key = (int)(c.r * 31) << 10 | (int)(c.g * 31) << 5 | (int)(c.b * 31); count.TryGetValue(key, out int v); count[key] = v + 1; }
        var keys = new System.Collections.Generic.List<int>(count.Keys);
        keys.Sort((a, b) => count[b] != count[a] ? count[b].CompareTo(count[a]) : a.CompareTo(b));
        Color Of(int k) { return new Color((k >> 10 & 31) / 31f, (k >> 5 & 31) / 31f, (k & 31) / 31f); }
        float Dist(Color a, Color b) { return (a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b); }
        var pal = new System.Collections.Generic.List<Color> { Of(keys[0]) };
        while (pal.Count < n && pal.Count < keys.Count)
        {
            float best = -1; Color pick = pal[0];
            foreach (int k in keys) { float d = 9; foreach (Color p in pal) d = Mathf.Min(d, Dist(p, Of(k))); d *= Mathf.Pow(count[k], 0.35f); if (d > best) { best = d; pick = Of(k); } }
            pal.Add(pick);
        }
        for (int step = 0; step < 6; step++)
        {
            var sum = new Vector4[pal.Count];
            foreach (int k in keys) { int b = 0; for (int i = 1; i < pal.Count; i++) if (Dist(pal[i], Of(k)) < Dist(pal[b], Of(k))) b = i; Color c = Of(k); sum[b] += new Vector4(c.r, c.g, c.b, 1) * count[k]; }
            for (int i = 0; i < pal.Count; i++) if (sum[i].w > 0) pal[i] = new Color(sum[i].x / sum[i].w, sum[i].y / sum[i].w, sum[i].z / sum[i].w);
        }
        Palette(pal.ToArray());
    }

    public void Clean(int passes = 1)
    {
        for (int k = 0; k < passes; k++)
        {
            var old = (Color[])Px.Clone();
            for (int y = 1; y < H - 1; y++)
                for (int x = 1; x < W - 1; x++)
                {
                    int i = y * W + x, same = 0, best = 0; Color pick = old[i];
                    if (old[i].a > 0f && old[i].a < 0.9f) continue;
                    for (int n = 0; n < 9; n++)
                    {
                        if (n == 4) continue;
                        Color c = old[i + (n / 3 - 1) * W + n % 3 - 1];
                        if (Same(c, old[i])) same++;
                        int votes = 0;
                        for (int m = 0; m < 9; m++) if (m != 4 && Same(c, old[i + (m / 3 - 1) * W + m % 3 - 1])) votes++;
                        if (votes > best) { best = votes; pick = c; }
                    }
                    if (same == 0 && best >= 3) Px[i] = pick;
                }
        }
    }
    static bool Same(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) < 0.02f || a.a == 0f && b.a == 0f; }

    public void Outline(Color col)
    {
        var old = (Color[])Px.Clone();
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                if (old[y * W + x].a > 0.5f) continue;
                if (x > 0 && old[y * W + x - 1].a > 0.9f || x < W - 1 && old[y * W + x + 1].a > 0.9f || y > 0 && old[(y - 1) * W + x].a > 0.9f || y < H - 1 && old[(y + 1) * W + x].a > 0.9f) Px[y * W + x] = col;
            }
    }

    public void Under(PixelCanvas back)
    {
        for (int i = 0; i < Px.Length; i++)
        {
            Color a = Px[i], b = back.Px[i]; float o = a.a + b.a * (1 - a.a);
            if (o <= 0f) continue;
            Color c = (a * a.a + b * b.a * (1 - a.a)) / o; c.a = o; Px[i] = c;
        }
    }

    public void Brush(Vector2 center, float r, float thickness, float a0, float a1, Color main, Color light, Color edge, float power, bool reverse, int seed)
    {
        Vector2 o = ToCanvas(center);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Vector2 q = new Vector2(x + 0.5f, y + 0.5f) - o;
                float m = q.magnitude, ang = Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg;
                if (ang < a0) ang += 360f;
                if (m > r + 1 || ang < a0 || ang > a1) continue;
                float t = (ang - a0) / (a1 - a0);
                if (reverse) t = 1f - t;
                float th = thickness * Mathf.Sin(Mathf.PI * Mathf.Pow(1f - t, 0.55f)), v = 1 - (r - m) / Mathf.Max(0.01f, th);
                if (v < 0) continue;
                float streak = Hash((int)(m / 1.7f), 1, seed), end = (0.35f + 0.65f * streak) * (0.35f + 0.65f * power);
                if (t > end && v < 0.9f || t > 0.5f + 0.5f * power) continue;
                Blend(x, y, m > r - 0.6f ? edge : v > 0.45f + t * 0.4f && power > 0.5f ? light : main);
            }
    }

    public static float Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
    }
}
