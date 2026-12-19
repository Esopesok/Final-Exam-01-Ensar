using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Cv = PixelCanvas;

public static partial class SamuraiArt
{
    const string Hero = "Assets/Martial Hero/Sprites/", Bird = "Assets/MMDevelopers/Wooden Arakocra/Art/Sprites/";

    static Cv Read(string path)
    {
        var t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(path));
        var c = new Cv(t.width, t.height);
        Array.Copy(t.GetPixels(), c.Px, c.Px.Length);
        UnityEngine.Object.DestroyImmediate(t);
        return c;
    }

    static void Put(Cv c, Cv src, int x0, int w, Vector2 from, Vector2 to, float shear = 0, float rot = 0, Func<Color, Color> paint = null)
    {
        for (int y = 0; y < c.H; y++)
            for (int x = 0; x < c.W; x++)
            {
                Vector2 q = V(x, y) - to;
                if (rot != 0) q = Cv.R(q, -rot);
                q.x -= Mathf.Round(q.y * shear);
                int sx = Mathf.RoundToInt(q.x + from.x), sy = Mathf.RoundToInt(q.y + from.y);
                if (sx < 0 || sy < 0 || sx >= w || sy >= src.H) continue;
                Color p = src.Px[sy * src.W + x0 + sx];
                if (p.a < 0.1f) continue;
                c.Blend(x, y, paint != null ? paint(p) : p);
            }
    }

    public const int PW = 200, PH = 80;

    static void PlayerSheets(string dir)
    {
        var sheets = new Dictionary<string, Cv>();
        void P(Cv c, string file, int frame, float dx = 0, float dy = 0, float shear = 0, Func<Color, Color> paint = null)
        {
            if (!sheets.ContainsKey(file)) sheets[file] = Read(Hero + file + ".png");
            Put(c, sheets[file], frame * 200, 200, V(95, 78), V(100 + dx, 8 + dy), shear, 0, paint);
        }
        void S(string n, int frames, Action<Cv, int> draw) { Sheet(dir + "Player_" + n + ".png", PW, PH, frames, draw); }

        S("Idle", 8, (c, f) => P(c, "Idle", f));
        S("Run", 8, (c, f) => P(c, "Run", f));
        S("Jump", 2, (c, f) => P(c, "Jump", f));
        S("Fall", 2, (c, f) => P(c, "Fall", f));
        int[] cut1 = { 1, 3, 4, 4, 5, 5 }, cut2 = { 0, 2, 4, 4, 5, 5 };
        S("Attack1", 6, (c, f) => P(c, "Attack1", cut1[f]));
        S("Attack2", 6, (c, f) => P(c, "Attack2", cut2[f]));
        Color Fire(Color p) { return p.r > 0.97f && p.g > 0.97f && p.b > 0.97f ? C(255, 196, 96) : p; }
        S("Attack3", 7, (c, f) =>
        {
            if (f < 3) { P(c, "Attack2", f, -3 - f); if (f == 2) Star(c, V(73, 68), 4, C(255, 178, 96)); }
            else if (f < 5) P(c, "Attack1", 4, 4, 0, 0, Fire);
            else P(c, "Attack2", 5, 6, 0, 0, Fire);
        });
        S("Dash", 4, (c, f) =>
        {
            for (int i = 0; i < 6; i++) Rect(c, 44 - f * 6 + i * 7 % 20, 14 + i * 8, 78 - i * 5 % 16, 15 + i * 8, i % 2 == 0 ? C(226, 240, 232, 170) : C(196, 44, 60, 170));
            P(c, "Run", f + 2, 4, -1, 0.5f);
        });
        S("Block", 3, (c, f) =>
        {
            P(c, "Attack1", 3, 0, 0, f == 0 ? 0 : -0.04f);
            Vector2 hand = V(114, 34), tip = hand + Cv.Dir(f == 0 ? 60 : 82) * 34;
            c.Cap(hand, tip, 1.3f, 0.8f, C(226, 232, 240), 0); c.Cap(hand - Cv.Dir(82) * 7, hand, 1.2f, 1.2f, C(74, 60, 130), 0); c.Cap(hand - V(3, 0), hand + V(3, 0), 0.8f, 0.8f, C(196, 44, 60), 2);
            if (f == 1) Star(c, tip - Cv.Dir(82) * 8, 5, C(255, 236, 190));
        });
        S("Hurt", 3, (c, f) => P(c, "Take Hit", f + 1, -2));
        S("Dead", 6, (c, f) => P(c, "Death", f));
    }

    public const int BW = 320, BH = 280;

    static Cv[] Frames(string folder) { return Directory.GetFiles(Bird + folder, "*.png").OrderBy(q => q).Select(Read).ToArray(); }

    static int Lowest(Cv c) { for (int i = 0; i < c.Px.Length; i++) if (c.Px[i].a > 0.1f) return i / c.W; return 0; }

    static Color Rage(Color p)
    {
        float l = p.r * 0.45f + p.g * 0.4f + p.b * 0.15f, warm = p.r - p.b;
        Color k = warm > 0.12f ? (l < 0.5f ? Color.Lerp(C(34, 4, 14), C(226, 32, 40), l * 2) : Color.Lerp(C(226, 32, 40), C(255, 206, 140), l * 2 - 1))
            : warm < -0.06f ? Color.Lerp(C(14, 6, 18), C(150, 40, 84), l * 1.6f) : Color.Lerp(p, C(255, 224, 214), 0.15f);
        k.a = p.a; return k;
    }

    static void BossSheets(string dir, string suffix, Func<Color, Color> paint)
    {
        Cv[] idle = Frames("Idle"), kick = Frames("Attack 1"), dive = Frames("Attack 2");
        Color glow = paint == null ? P1.glow : P2.glow;

        void P(Cv c, Cv src, float foot, float dx = 0, float shear = 0, float rot = 0, Func<Color, Color> other = null) { Put(c, src, 0, 256, V(122, Lowest(src)), V(160 + dx, 8 + foot), shear, rot, other ?? paint); }
        void S(string n, int frames, Action<Cv, int> draw) { Sheet(dir + "Boss_" + n + suffix + ".png", BW, BH, frames, draw); }

        float[] hover = { 9, 5, 3, 2, 5, 8 };
        S("Idle", 6, (c, f) => P(c, idle[f], hover[f]));
        S("Move", 6, (c, f) => P(c, idle[f], hover[f] + 4, 0, 0.12f));

        S("Attack", 8, (c, f) =>
        {
            if (f < 4)
            {
                float s = f % 2;
                P(c, kick[0], 2 + f * 2, -f * 2 + s, -0.04f * f);
                c.Ell(206, 150 + f * 2, 4 + f * 3, 4 + f * 3, A(glow, 0.45f), 2); c.Ell(206, 150 + f * 2, 2 + f * 2, 2 + f * 2, glow, 2); c.Ell(206, 150 + f * 2, 1 + f, 1 + f, Color.white, 2);
            }
            else if (f < 7) P(c, dive[1], 34 - (f - 4) * 8, 12 - (f - 4) * 3, 0.08f);
            else P(c, idle[4], 6);
        });
        S("Slash", 8, (c, f) =>
        {
            if (f < 4) P(c, f < 2 ? kick[2] : kick[4], 6 + f * 7, -f * 4, -0.05f * f);
            else if (f < 6)
            {
                P(c, kick[f == 4 ? 7 : 8], 2, 16);
                for (int i = 0; i < 3; i++) c.Brush(V(186, 60), 78 - i * 13, 14, -58 + i * 5, (f == 4 ? 62 : 30) - i * 5, glow, Color.white, glow, f == 4 ? 1 : 0.5f, false, 60 + i);
            }
            else P(c, kick[f + 3], 4, 22 - f * 2);
        });
        S("Lunge", 11, (c, f) =>
        {
            if (f == 0) P(c, dive[0], 4);
            else if (f < 5) P(c, dive[1], 8 + f * 5, -f * 3 + (f > 2 ? f % 2 * 2 - 1 : 0), -0.05f * f);
            else if (f < 8) { P(c, dive[2], 18 - (f - 5) * 5, 6); for (int i = 0; i < 7; i++) Rect(c, 10 + i * 23 % 40, 40 + i * 17, 84 + i * 31 % 40, 41 + i * 17, A(i % 2 == 0 ? glow : Color.white, 0.6f)); }
            else if (f == 8) P(c, dive[4], 2);
            else P(c, f == 9 ? dive[5] : dive[6], f == 9 ? 8 : 5);
        });
        int[] call = { 0, 1, 2, 2, 2, 3, 2, 4 };
        S("Summon", 8, (c, f) =>
        {
            P(c, idle[call[f]], f < 6 ? 3 + f * 2 : 6, f % 2, 0);
            if (f > 1 && f < 7) for (int i = 0; i < 9; i++) { float a = i * 40 + f * 15; Vector2 q = V(160, 120) + Cv.Dir(a) * (112 - f * 4); c.Ell(q.x, q.y, 2.4f, 2.4f, glow, 2); c.Ell(q.x, q.y, 1.1f, 1.1f, Color.white, 2); }
        });
        S("Hurt", 3, (c, f) => P(c, kick[0], 4, -8 + f * 3, 0, 10 - f * 4));
        S("Stunned", 4, (c, f) =>
        {
            float s = Mathf.Sin(f / 4f * Tau);
            P(c, idle[0], 0, -4, 0, -13 + s * 2);
            for (int i = 0; i < 3; i++) { float a = f / 4f * Tau + i * Tau / 3; Star(c, V(212 + Mathf.Cos(a) * 24 + s * 2, 178 + Mathf.Sin(a) * 6), 4, C(255, 220, 120)); }
        });
        S("Dead", 10, (c, f) =>
        {
            float k = Mathf.Clamp01((f - 1) / 4f);
            P(c, f < 2 ? dive[1] : kick[0], f < 2 ? 12 : 4 + k * 22, k * 66, 0, 8 + 74 * k * k);
            c.Dissolve(f < 6 ? 0 : (f - 5) * 0.2f, glow, 3);
        });
        if (paint != null) return;

        S("Enrage", 12, (c, f) =>
        {
            if (f < 5) { P(c, idle[0], 0, f % 2 * 2 - 4, 0, -4 - Mathf.Min(f, 3) * 3.5f); return; }
            float r = Mathf.Clamp01((f - 4) / 4f);
            P(c, f % 2 == 0 ? idle[2] : idle[1], 6 + r * 10 + f % 2 * 2, f % 2 * 2 - 1, 0, 0, p => Color.Lerp(p, f < 7 ? Color.Lerp(Rage(p), Color.white, 0.35f) : Rage(p), Mathf.Max(0.5f, r)));
        });
    }
}
