using System;
using UnityEngine;
using Cv = PixelCanvas;

public static partial class SamuraiArt
{
    const int SW = 704, SH = 416;

    static readonly Color Mist = C(178, 208, 190), Teal = C(150, 200, 168);

    static float Wave(float x, int w, int seed, params int[] freq)
    {
        float s = 0, amp = 0;
        for (int i = 0; i < freq.Length; i++)
        {
            float a = 1f / (i + 1);
            s += a * Mathf.Sin(Tau * (freq[i] * x / w + Cv.Hash(i, seed, 9)));
            amp += a;
        }
        return s / amp;
    }

    static void Rect(Cv c, float x0, float y0, float x1, float y1, Color col)
    {
        for (int y = Mathf.RoundToInt(y0); y < Mathf.RoundToInt(y1); y++)
            for (int x = Mathf.RoundToInt(x0); x < Mathf.RoundToInt(x1); x++) c.Blend(x, y, col);
    }

    static void Glow(Cv c, float x, float y, float rx, float ry, Color col, float a)
    {
        for (int i = 4; i > 0; i--) c.Ell(x, y, rx * i / 4f, ry * i / 4f, A(col, a / 4f), 2);
    }

    static float Dither(int x, int y) { return 0.22f * Mathf.Sin(Tau * x * 9 / SW + y * 0.13f) + 0.16f * Mathf.Sin(Tau * x * 25 / SW - y * 0.21f + 1) + 0.1f * Mathf.Sin(Tau * x * 61 / SW + y * 0.34f + 2); }

    static void Leaves(Cv c, float x, float y, float rx, float ry, Color col, Color light, int seed)
    {
        int n = (int)(rx * ry * 0.5f);
        for (int i = 0; i < n; i++)
        {
            float a = Cv.Hash(i, 1, seed) * Tau, r = Mathf.Pow(Cv.Hash(i, 2, seed), 0.6f) * 1.1f;
            float px = Mathf.Round((x + Mathf.Cos(a) * r * rx) / 2) * 2, py = Mathf.Round((y + Mathf.Sin(a) * r * ry) / 2) * 2;
            float w = r > 0.85f ? 2 : 2 + (int)(Cv.Hash(i, 3, seed) * 3) * 2;
            Rect(c, px, py, px + w, py + (w > 4 ? 4 : 2), Cv.Hash(i, 4, seed) > 0.9f ? light : col);
        }
    }

    static void Tree(Cv c, float x, float foot, float width, Color col, int seed, float crown, float leaf)
    {
        Color light = Color.Lerp(col, C(190, 210, 190), 0.45f), dark = Color.Lerp(col, C(30, 38, 34), 0.15f);
        float lean = (Cv.Hash(seed, 1, 61) - 0.5f) * 22, bend = (Cv.Hash(seed, 2, 61) - 0.5f) * 14;
        float X(float y) { float t = (y - foot) / 380f; return x + lean * t + bend * Mathf.Sin(t * 5 + seed); }
        float R(float y) { float t = (y - foot) / 380f; return width / 2 * (1 - 0.36f * t) + width * 0.75f * Mathf.Exp(-(y - foot) / (width * 0.5f + 3)); }
        for (int y = (int)foot; y < c.H; y += 2)
        {
            float m = X(y), l = m - R(y) - Mathf.Floor(Cv.Hash(y / 6, 1, seed) * 1.7f), r = m + R(y) + Mathf.Floor(Cv.Hash(y / 8, 2, seed) * 1.7f);
            Rect(c, l, y, r, y + 2, col);
        }
        for (int i = 0; i < 5; i++)
        {
            float s = Cv.Hash(seed, i, 62) > 0.5f ? 1 : -1, y = crown - 30 + i * (c.H - crown) / 6f, len = (34 + Cv.Hash(seed, i, 63) * 42) * (0.6f + width / 40f), b = Mathf.Max(1.6f, width * 0.12f);
            Vector2 a = V(X(y), y), k = a + V(s * len * 0.5f, len * 0.35f), e = a + V(s * len, len * (0.5f + Cv.Hash(seed, i, 64) * 0.5f));
            c.Chain(i % 2 == 0 ? col : dark, 2, 1, new[] { a, k, e }, new[] { b, b * 0.7f, 0.7f });
            c.Cap(k, k + V(s * len * 0.15f, len * 0.4f), b * 0.5f, 0.6f, col, 2);
            if (y < crown) continue;
            Leaves(c, e.x, e.y, leaf * (0.8f + Cv.Hash(seed, i, 65) * 0.5f), leaf * 0.5f, i % 3 == 0 ? dark : col, light, seed * 31 + i);
            Leaves(c, k.x, k.y + leaf * 0.5f, leaf * 0.7f, leaf * 0.4f, col, light, seed * 37 + i);
        }
    }

    static Cv Blocks(Cv c, int n)
    {
        for (int y = 0; y < c.H; y += n)
            for (int x = 0; x < c.W; x += n)
            {
                int full = 0; Color k = Color.clear;
                for (int i = 0; i < n * n; i++) { Color p = c.Px[Mathf.Min(c.H - 1, y + i / n) * c.W + x + i % n]; if (p.a > 0.5f) { full++; k = p; } }
                if (full * 5 < n * n * 2) k = Color.clear;
                for (int i = 0; i < n * n; i++) if (y + i / n < c.H) c.Px[(y + i / n) * c.W + x + i % n] = k;
            }
        return c;
    }

    static Cv Trees(int count, float width, float foot, Color col, int seed, float crown, float leaf, float floor)
    {
        var c = new Cv(SW, SH) { WrapX = true };
        for (int i = 0; i < count; i++) Tree(c, (i + 0.5f + (Cv.Hash(i, 1, seed) - 0.5f) * 0.75f) * SW / count, foot + Cv.Hash(i, 2, seed) * 6, width * (0.7f + Cv.Hash(i, 3, seed) * 0.6f), col, seed * 50 + i, crown, leaf);
        for (int x = 0; x < SW; x += 2) Rect(c, x, 0, x + 2, floor + 5 * Wave(x, SW, seed, 2, 5, 11) + Mathf.Floor(Cv.Hash(x / 4, 7, seed) * 4) * 2, col);
        return Blocks(c, 4);
    }

    static void Bush(Cv c, float x, float y, float w, float h, Color col, Color light, int seed)
    {
        for (int i = 0; i < 4; i++) Leaves(c, x + (i - 1.5f) * w * 0.28f, y + h * (0.3f + Cv.Hash(i, 1, seed) * 0.25f), w * 0.3f, h * 0.5f, col, light, seed * 13 + i);
        Rect(c, x - w * 0.5f, 0, x + w * 0.5f, y + h * 0.28f, col);
        for (int i = 0; i < 7; i++) { float a = x + (Cv.Hash(i, 2, seed) - 0.5f) * w, b = (Cv.Hash(i, 3, seed) - 0.5f) * 20; c.Chain(col, 2, 1, new[] { V(a, y), V(a + b * 0.3f, y + h * 0.6f), V(a + b, y + h * (0.8f + Cv.Hash(i, 4, seed) * 0.4f)) }, new[] { 1.4f, 1.1f, 0.4f }); }
    }

    public static string Environment()
    {
        string d = "Assets/Art/Background/";

        var sky = new Cv(SW, SH);
        for (int y = 0; y < SH; y++)
            for (int x = 0; x < SW; x++)
            {
                float u = (x - SW / 2f) / 300f, v = (y - 170) / 190f, n = Mathf.PerlinNoise(x * 0.01f + 5, y * 0.02f);
                float l = Mathf.Floor(Mathf.Clamp01(Mathf.Exp(-u * u * 0.6f - v * v) + (n - 0.5f) * 0.16f) * 11 + Dither(x, y) * 0.5f + 0.5f) / 11f;
                Color k = Color.Lerp(C(158, 186, 168), C(208, 230, 222), l);
                k.a = 1; sky.Px[y * SW + x] = k;
            }
        Save(d + "Background_Sky.png", Blocks(sky, 4));

        Save(d + "Background_TreesFar.png", Trees(15, 13, 64, C(174, 198, 174), 3, 270, 26, 76));
        Save(d + "Background_TreesMiddle.png", Trees(9, 18, 50, C(136, 160, 138), 4, 275, 32, 58));
        Save(d + "Background_TreesNear.png", Trees(6, 25, 38, C(98, 120, 104), 5, 285, 38, 44));
        Save(d + "Background_TreesClose.png", Trees(4, 34, 14, C(50, 62, 57), 6, 268, 58, 28));

        var bush = new Cv(SW, 96) { WrapX = true };
        for (int i = 0; i < 12; i++) Bush(bush, i * 59 + Cv.Hash(i, 1, 7) * 30, 18, 56 + Cv.Hash(i, 2, 7) * 40, 14 + Cv.Hash(i, 3, 7) * 16, C(84, 104, 90), C(98, 120, 102), 70 + i);
        for (int x = 0; x < SW; x += 2) Rect(bush, x, 0, x + 2, 18 + 5 * Wave(x, SW, 9, 3, 7, 13) + Mathf.Floor(Cv.Hash(x / 2, 5, 9) * 4) * 2, C(84, 104, 90));
        Save(d + "Background_Bushes.png", Blocks(bush, 4));

        var fog = new Cv(SW, 160);
        for (int y = 0; y < 160; y++) for (int x = 0; x < SW; x++)
            {
                float v = y / 160f, top = 0.62f + 0.24f * Wave(x, SW, 41, 2, 3, 7) + 0.12f * Wave(x + y * 2, SW, 42, 5, 11);
                float a = Mathf.Clamp01((top - v) / 0.5f) * Mathf.Clamp01(v / 0.25f + 0.25f) * (0.72f + 0.28f * Wave(x - y * 3, SW, 43, 3, 8));
                fog.Px[y * SW + x] = A(Color.Lerp(Mist, C(224, 238, 226), a * 0.5f), Mathf.Floor(Mathf.Clamp01(a) * 9 + Dither(x, y) + 0.5f) / 9f * 0.8f);
            }
        Save(d + "Background_Fog.png", fog);

        var fore = new Cv(SW, 176) { WrapX = true };
        Color fc = C(34, 42, 38);
        for (int i = 0; i < 5; i++) Bush(fore, i * 141 + 40, 4, 110, 30 + Cv.Hash(i, 3, 8) * 18, fc, C(52, 64, 56), 90 + i);
        for (int i = 0; i < 18; i++)
        {
            float x = Mathf.Floor(i / 4f) * 150 + 30 + Cv.Hash(i, 2, 6) * 70, h = 34 + Cv.Hash(i, 3, 6) * 34, b = (Cv.Hash(i, 4, 6) - 0.5f) * 70;
            Vector2 p0 = V(x, 0), p1 = V(x + b * 0.35f, h * 0.75f), p2 = V(x + b, h);
            fore.Chain(fc, 2, 1, new[] { p0, p1, p2 }, new[] { 1.4f, 1.1f, 0.4f });
            for (int k = 1; k < 9; k++) { float t = k / 9f; Vector2 q = Vector2.Lerp(Vector2.Lerp(p0, p1, t), Vector2.Lerp(p1, p2, t), t), side = V(5 + 7 * (1 - t), 3); fore.Cap(q, q + side, 1.1f, 0.3f, fc, 2); fore.Cap(q, q + V(-side.x, side.y), 1.1f, 0.3f, fc, 2); }
        }
        Save(d + "Background_Foreground.png", fore);

        var g = new Cv(256, 128) { WrapX = true };
        for (int y = 0; y < 119; y++) for (int x = 0; x < 256; x++)
            {
                float n = 0.5f + 0.3f * Wave(x + y * 3, 256, 12, 3, 7) + 0.2f * Wave(x * 2 - y, 256, 13, 5, 9), l = Mathf.Floor(Mathf.Clamp01(y / 119f * 0.85f + (n - 0.5f) * 0.35f) * 6 + 0.5f) / 6f;
                g.Px[y * 256 + x] = Color.Lerp(C(34, 41, 37), C(58, 69, 61), l);
            }
        for (int x = 0; x < 256; x += 2)
        {
            float h = 5 + Mathf.Floor(Cv.Hash(x / 2, 1, 16) * 5) * 2;
            Rect(g, x, 119 - h, x + 2, 119, C(64, 80, 68)); Rect(g, x, 119 - h * 0.55f, x + 2, 119, C(82, 102, 84));
            if (Cv.Hash(x / 2, 2, 16) > 0.62f) { float b = 2 + Mathf.Floor(Cv.Hash(x / 2, 3, 16) * 3) * 2; Rect(g, x, 119, x + 1, 119 + b, C(96, 118, 96)); }
        }
        Rect(g, 0, 117, 256, 119, C(150, 174, 146));
        Save("Assets/Art/Environment/Ground.png", g);

        var old = new Cv(96, 352);
        for (int y = 0; y < 352; y++)
        {
            float e = 10 + 5 * Mathf.PerlinNoise(1, y * 0.03f) - 10 * Mathf.Exp(-y / 22f);
            for (int x = (int)e; x < 96; x++)
            {
                float u = x - e, bark = Mathf.PerlinNoise(x * 0.16f + Mathf.Sin(y * 0.03f) * 0.8f, y * 0.018f + 3), knot = (V(x, y * 0.6f) - V(52, 118)).magnitude;
                float l = 0.55f - u / 150f + (bark - 0.5f) * 0.7f + (u < 3 ? 0.25f : 0);
                if (knot < 15) l = knot < 8 ? 0.02f : knot < 11 ? 0.6f : 0.25f;
                Color k = Color.Lerp(C(34, 42, 39), C(72, 86, 77), Mathf.Floor(Mathf.Clamp01(l) * 6 + 0.5f) / 6f);
                k.a = 1; old.Px[y * 96 + x] = k;
            }
        }
        for (int i = 0; i < 12; i++) Leaves(old, 12 + Cv.Hash(i, 1, 17) * 44, 14 + i * 28 + Cv.Hash(i, 2, 17) * 12, 7 + Cv.Hash(i, 3, 17) * 8, 6, C(64, 80, 68), C(98, 120, 102), 170 + i);
        Save("Assets/Art/Environment/Cliff.png", old);

        var pl = new Cv(128, 108);
        foreach (int x in new[] { 18, 110 }) { for (int y = 27; y < 90; y++) { float r = 6 + 5 * Mathf.Exp(-(y - 27) / 7f); Rect(pl, x - r, y, x + r, y + 1, C(58, 50, 44)); Rect(pl, x - r, y, x - r + 2, y + 1, C(92, 82, 66)); Rect(pl, x + r * 0.4f, y, x + r, y + 1, C(38, 34, 34)); } }
        Rect(pl, 4, 84, 124, 101, C(88, 70, 54)); Rect(pl, 4, 84, 124, 88, C(50, 40, 36)); Rect(pl, 4, 95, 124, 99, C(112, 92, 68));
        for (int i = 0; i < 16; i++) { float x = 12 + Cv.Hash(i, 1, 18) * 92, y = 87 + Cv.Hash(i, 2, 18) * 9; Rect(pl, x, y, x + 6 + Cv.Hash(i, 3, 18) * 14, y + 1, C(54, 42, 38)); }
        pl.Ell(122, 92, 5, 8.6f, C(168, 138, 96), 0, 0, 1); pl.Ell(122, 92, 3, 5.4f, C(126, 98, 68), 2); pl.Ell(122, 92, 1.4f, 2.8f, C(168, 138, 96), 2);
        for (int x = 2; x < 122; x += 2) { float h = 2 + Mathf.Floor(Cv.Hash(x / 2, 1, 19) * 4) * 2; Rect(pl, x, 101 - h, x + 2, 101, C(80, 108, 76)); }
        Rect(pl, 2, 99, 122, 101, C(160, 190, 128));
        Save("Assets/Art/Environment/Platform.png", pl);

        var lf = new Cv(16, 16);
        lf.Poly(C(255, 255, 255), 2, 1, V(1, 3), V(6, 10), V(14, 13), V(11, 6)); lf.Cap(V(2, 4), V(12, 11), 0.5f, 0.4f, C(170, 170, 170), 2);
        Save("Assets/Art/Effects/Leaf.png", lf);

        Color bone = C(232, 226, 204);
        var bar = new Cv(64, 16);
        bar.Poly(bone, 0, 1f, V(1, 1.5f), V(6, 14.5f), V(63, 14.5f), V(58, 1.5f));
        bar.Poly(C(8, 14, 18), 2, 1, V(3.6f, 3.4f), V(7, 12.6f), V(60.4f, 12.6f), V(57, 3.4f));
        Save("Assets/Art/UI/BarFrame.png", bar);
        var fill = new Cv(64, 16);
        for (int y = 0; y < 16; y++) for (int x = 0; x < 64; x++) { float s = y > 12 ? 1f : y > 4 ? 0.88f : 0.66f; fill.Px[y * 64 + x] = new Color(s, s, s, 1); }
        Save("Assets/Art/UI/BarFill.png", fill);
        void Gradient(string n, Color a, Color b) { var t = new Cv(64, 16); for (int i = 0; i < t.Px.Length; i++) { Color k = Color.Lerp(a, b, i % 64 / 63f) * fill.Px[i].r; k.a = 1; t.Px[i] = k; } Save("Assets/Art/UI/" + n + ".png", t); }
        Gradient("BarFill_Player", C(150, 24, 44), C(236, 70, 72)); Gradient("BarFill_Boss", C(255, 190, 92), C(206, 92, 34));
        var panel = new Cv(48, 48);
        panel.Poly(bone, 2, 1, V(1, 1), V(1, 37), V(11, 47), V(47, 47), V(47, 11), V(37, 1));
        panel.Poly(C(8, 16, 20), 2, 1, V(3, 3), V(3, 36), V(12, 45), V(45, 45), V(45, 12), V(36, 3));
        panel.Cap(V(6, 6), V(6, 18), 0.6f, 0.6f, Teal, 2); panel.Cap(V(6, 6), V(18, 6), 0.6f, 0.6f, Teal, 2);
        panel.Cap(V(42, 42), V(42, 30), 0.6f, 0.6f, Teal, 2); panel.Cap(V(42, 42), V(30, 42), 0.6f, 0.6f, Teal, 2);
        Save("Assets/Art/UI/Panel.png", panel);
        return "environment ok";
    }
}
