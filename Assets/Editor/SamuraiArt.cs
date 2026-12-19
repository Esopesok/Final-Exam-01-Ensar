using System;
using System.IO;
using UnityEngine;
using Cv = PixelCanvas;

public static partial class SamuraiArt
{
    static Color C(int r, int g, int b, int a = 255) { return new Color(r / 255f, g / 255f, b / 255f, a / 255f); }
    static Color A(Color c, float a) { return new Color(c.r, c.g, c.b, a); }
    static Vector2 V(float x, float y) { return new Vector2(x, y); }
    static float L(float a, float b, float t) { return Mathf.Lerp(a, b, t); }
    const float Tau = Mathf.PI * 2;

    static void Save(string path, Cv c) { SavePx(path, c.W, c.H, c.Px); }
    static void SavePx(string path, int w, int h, Color[] px)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.SetPixels(px);
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
    }

    static void Sheet(string path, int w, int h, int frames, Action<Cv, int> draw)
    {
        var px = new Color[w * frames * h];
        for (int f = 0; f < frames; f++)
        {
            var c = new Cv(w, h);
            draw(c, f);
            for (int y = 0; y < h; y++) Array.Copy(c.Px, y * w, px, y * w * frames + f * w, w);
        }
        SavePx(path, w * frames, h, px);
    }

    class Arc { public float a0, a1, alpha, r, width; public bool up; }

    static void Trail(Cv c, Vector2 center, Arc a, Color glow, Color edge)
    {
        if (a != null) c.Brush(center, a.r + 1, a.width, a.a0, a.a1, glow, Color.white, edge, a.alpha, a.up, 5);
    }

    static void Katana(Cv c, Vector2 hand, float ang, float len, float width, float curve, float grip, Color steel, Color edge, Color handle, Color guard)
    {
        Vector2 d = Cv.Dir(ang), n = Cv.Dir(ang + 90);
        c.Cap(hand - d * grip, hand + d * 1.5f, width * 0.85f, width * 0.85f, handle, 3);
        const int k = 8;
        var pts = new Vector2[k]; var r = new float[k]; var glow = new float[k];
        for (int i = 0; i < k; i++)
        {
            float t = i / (k - 1f);
            pts[i] = hand + d * (2 + t * len) + n * (curve * t * t);
            r[i] = width * 0.5f * (1 - t * t * 0.55f); glow[i] = r[i] + 0.7f;
        }
        c.Chain(edge, 2, 1, pts, glow);
        c.Chain(steel, 2, 1, pts, r);
        c.Cap(hand + d * 2 - n * width * 1.5f, hand + d * 2 + n * width * 1.5f, 0.8f, 0.8f, guard, 2);
    }

    static Vector2 Joint(Vector2 a, Vector2 b, float bone, int side)
    {
        Vector2 d = b - a;
        float h = Mathf.Sqrt(Mathf.Max(0f, bone * bone - d.sqrMagnitude * 0.25f));
        return (a + b) / 2 + V(-d.y, d.x).normalized * h * side;
    }

    static void Ribbon(Cv c, Vector2 from, Vector2 step, int n, float w0, float w1, float wave, float swing, Color col, int mode)
    {
        var pts = new Vector2[n]; var r = new float[n];
        Vector2 side = V(-step.y, step.x).normalized, p = from;
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f);
            pts[i] = p + side * Mathf.Sin(wave - i * 0.75f) * swing * t;
            r[i] = L(w0, w1, t);
            p += step + V(0, -0.25f * i);
        }
        c.Chain(col, mode, 1.2f, pts, r);
    }

    static void Star(Cv c, Vector2 p, float size, Color glow)
    {
        c.Ell(p.x, p.y, size * 0.7f, size * 0.7f, glow, 2);
        c.Cap(p, p + V(0, size * 1.7f), size * 0.22f, 0.2f, Color.white, 2); c.Cap(p, p - V(0, size * 1.7f), size * 0.22f, 0.2f, Color.white, 2);
        c.Cap(p, p + V(size * 1.7f, 0), size * 0.22f, 0.2f, Color.white, 2); c.Cap(p, p - V(size * 1.7f, 0), size * 0.22f, 0.2f, Color.white, 2);
        c.Ell(p.x, p.y, size * 0.35f, size * 0.35f, Color.white, 2);
    }

    public const int MW = 96, MH = 72;

    class Pose
    {
        public float dx, dy, lean = 4, head, arm = -42, reach = 12.5f, sword = 38, wind = 1, wave, rot, dissolve, glint, streak, lift;
        public bool two = true;
        public Vector2 fL = new Vector2(-6, 0), fR = new Vector2(7, 0), off = new Vector2(-5, -11);
        public Arc arc;
    }

    class Look
    {
        public Color skin, hide, pants, wrap, hair, rope, straw, cloth, rimA, rimB, steel, edge, trail;
        public float blade; public bool shadow;
    }
    static readonly Look Spawn = new Look
    {
        skin = C(74, 44, 32), hide = C(74, 44, 32), pants = C(46, 28, 28), wrap = C(46, 28, 28), hair = C(46, 28, 28), rope = C(120, 74, 44), straw = C(40, 62, 70), cloth = C(255, 160, 56),
        rimA = C(232, 130, 62), rimB = C(150, 78, 44), steel = C(255, 246, 208), edge = C(255, 160, 56), trail = C(255, 160, 56), blade = 12, shadow = true
    };

    static void Tendril(Cv c, Vector2 from, float angle, float len, float curl, float width, float wave, float droop, Color col)
    {
        const int n = 18;
        var pts = new Vector2[n]; var r = new float[n];
        Vector2 p = from;
        for (int i = 0; i < n; i++)
        {
            float t = i / (n - 1f);
            pts[i] = p; r[i] = L(width, 0.95f, Mathf.Pow(t, 1.15f));
            float a = angle + Mathf.Sin(wave - i * 0.42f) * 16 * t + curl * Mathf.Pow(t, 2.1f);
            a = L(a, -90 + curl * 0.15f * t, droop * Mathf.Clamp01(t * 2.2f));
            p += Cv.Dir(a) * len / n * (1.25f - 0.55f * t);
        }
        c.Chain(col, 2, 1, pts, r);
    }

    static void Leg(Cv c, Vector2 hip, Vector2 foot, Color cloth, Color wrap, Color skin)
    {
        Vector2 ankle = foot + V(0, 2.4f), knee = Joint(hip, ankle, Mathf.Max(9.6f, (hip - ankle).magnitude * 0.515f), 1);
        c.Cap(knee, ankle, 2f, 1.5f, skin, 3, 0.9f);
        c.Cap(foot + V(-0.8f, 1.2f), foot + V(3.6f, 0.8f), 1.3f, 1f, skin, 3, 0.8f);
        Vector2 a = Vector2.Lerp(knee, ankle, 0.45f), b = Vector2.Lerp(knee, ankle, 0.95f);
        c.Cap(a, b, 1.9f, 1.6f, wrap, 1, 0.8f);
        c.Chain(cloth, 3, 1.3f, new[] { hip, knee, Vector2.Lerp(knee, ankle, 0.22f) }, new[] { 3.3f, 3.1f, 2.6f });
    }

    static void Human(Cv c, int cellW, Pose p, Look k)
    {
        c.Origin = V(cellW / 2, 8 + p.lift); c.Pivot = V(0, 4); c.Rot = p.rot;
        Vector2 hip = V(p.dx, 19.5f + p.dy), up1 = Cv.Dir(90 - p.lean * 0.6f), chest = hip + up1 * 6.5f, up = Cv.Dir(90 - p.lean * 1.15f), neck = chest + up * 8;
        Vector2 fwd = V(up.y, -up.x);

        if (p.streak > 0)
            for (int i = 0; i < 5; i++)
                c.Cap(V(-14 - i * 5 % 13, 6 + i * 7), V(-40 - i * 7 % 20 - p.streak * 8, 6 + i * 7), 0.9f, 0.3f, A(i % 2 == 0 ? k.rimA : k.rimB, 0.7f), 2);

        Vector2 shF = neck - fwd * 2 - up * 2.4f, sh = neck + fwd * 1.2f - up * 2.6f;
        Vector2 hand = sh + Cv.Dir(p.arm) * p.reach, sd = Cv.Dir(p.sword);
        Vector2 far = p.two && !k.shadow ? hand - sd * 4.5f : shF + p.off;
        Vector2 h = neck + up * 5.4f + fwd * 1.3f;
        float ha = -p.lean * 0.45f + p.head, fl = Mathf.Sin(p.wave) * 0.7f;
        Vector2 H(float x, float y) { return h + Cv.R(V(x, y), ha); }

        if (k.shadow)
            for (int i = 0; i < 5; i++) Tendril(c, H(-1.5f + i * 0.6f, 3), 168 - i * 27 - p.lean * 0.5f, 19 + i % 2 * 6, (i < 3 ? 1 : -1) * (230 + i * 30), 1.5f, p.wave + i * 1.7f, 0, k.hair);
        else
        {
            Vector2 blow = V(-3.4f - p.wind, -2.2f + p.wind * 1.2f);
            Ribbon(c, H(-3.4f, 1.6f), blow + V(0.2f, -0.9f), 6, 1.2f, 0.6f, p.wave + 1.2f, 2.4f, Cv.Lo(k.cloth), 2);
            Ribbon(c, H(-3.4f, 2.2f), blow, 7, 1.4f, 0.6f, p.wave, 2.8f, k.cloth, 2);
            Ribbon(c, H(-2.6f, 0), V(-1.7f - p.wind * 0.5f, -2.6f + p.wind * 0.9f), 5, 3f, 0.6f, p.wave + 0.6f, 1.6f, k.hair, 1);
            Ribbon(c, H(-2.6f, 2.4f), V(-2f - p.wind * 0.5f, -1.7f + p.wind * 0.8f), 5, 2.8f, 0.5f, p.wave, 1.6f, k.hair, 1);
        }

        Vector2 elF = Joint(shF, far, 7.6f, -1);
        c.Chain(Cv.Lo(k.skin), 3, 1, new[] { shF, elF, far }, new[] { 2.4f, 2f, 1.5f });
        Leg(c, hip + V(-1.4f, 0), p.fL, Cv.Lo(k.pants), Cv.Lo(k.wrap), Cv.Lo(k.skin));
        Leg(c, hip + V(1.4f, 0), p.fR, k.pants, k.wrap, k.skin);

        c.Poly(k.skin, 3, 1.5f, neck + fwd * 2.4f, neck - fwd * 2.6f, neck - fwd * 4.4f - up * 2.8f, chest - fwd * 3.4f, hip - fwd * 3.4f, hip + fwd * 3.6f, chest + fwd * 3.7f, neck + fwd * 4.7f - up * 3.2f);
        if (!k.shadow)
        {
            c.Cap(chest + fwd * 0.6f + up * 1.6f, chest + fwd * 3.4f + up * 1.2f, 0.5f, 0.4f, Cv.Lo(k.skin), 2);
            c.Cap(hip - fwd * 3.4f + up1 * 4.5f, hip + fwd * 3.4f + up1 * 5, 1.2f, 1.2f, k.wrap, 1, 0.7f);
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f; Vector2 a = hip + fwd * L(-4, 4, t) + up1 * 1.2f;
                c.Cap(a, a + V((t - 0.5f) * 5 - p.wind * 1.3f + Mathf.Sin(p.wave + i) * 0.7f, -7.4f - Cv.Hash(i, 1, 91) * 2.4f), 1f, 0.6f, i % 2 == 0 ? k.straw : Cv.Lo(k.straw), 2);
            }
            c.Cap(hip - fwd * 4.2f + up1 * 1.6f, hip + fwd * 4.2f + up1 * 1.6f, 1.3f, 1.3f, k.rope, 1, 0.8f);
            c.Cap(hip + fwd * 2.4f + up1 * 1.2f, hip + fwd * 2.8f - up1 * 4.5f, 0.8f, 0.6f, k.rope, 2);
            for (int i = 0; i < 3; i++) { Vector2 b = hip - fwd * (1.6f - i * 1.8f) + up1 * 0.2f; c.Ell(b.x, b.y, 0.8f, 0.9f, C(244, 238, 220), 2); }
        }

        c.Cap(neck, h, 1.8f, 1.7f, Cv.Lo(k.skin), 2);
        c.Ell(h.x, h.y, 4.2f, 4.7f, k.skin, 3, ha, 1.2f);
        if (k.shadow)
        {
            Vector2 e = H(1.2f, 0.4f), e2 = H(4, 1);
            foreach (Vector2 o in new[] { e, e2 }) { c.Ell(o.x, o.y, 1.9f, 1.7f, A(k.cloth, 0.5f), 2); c.Ell(o.x, o.y, 1.1f, 1f, k.steel, 2); }
        }
        else
        {
            c.Chain(k.hair, 1, 1, new[] { H(-1, 5), H(-3.6f, 8 + fl), H(-6.6f, 8.6f + fl * 1.5f) }, new[] { 1.8f, 1.8f, 0.6f });
            c.Cap(H(-1.4f, 5.2f), H(-2.6f, 6.8f), 1.5f, 1.4f, k.rope, 2);
            c.Chain(k.hair, 1, 1.1f, new[] { H(3.4f, 3.6f), H(0.4f, 4.4f), H(-2.8f, 2.8f), H(-3.4f, -2) }, new[] { 1.4f, 2.2f, 2.4f, 1.4f });
            c.Cap(H(1.6f, 5.4f), H(3.8f, 7.4f), 1.1f, 0.3f, k.hair, 2); c.Cap(H(-3.8f, 2), H(-6.6f, 3.4f), 1.4f, 0.3f, k.hair, 2); c.Cap(H(-3.8f, -1), H(-6.4f, -1.6f), 1.4f, 0.3f, k.hair, 2);
            c.Cap(H(-3.6f, 2.2f), H(4.2f, 2), 0.9f, 0.8f, k.cloth, 2);
            c.Cap(H(2.2f, 0.3f), H(3.6f, 0.3f), 0.7f, 0.7f, C(24, 16, 24), 2);
            c.Cap(H(1.6f, -1.4f), H(3.8f, -1.6f), 0.5f, 0.4f, k.cloth, 2);
            c.Chain(k.hair, 2, 1, new[] { H(-0.6f, -3.4f), H(1.8f, -4.4f), H(3.6f, -3.4f) }, new[] { 1f, 1.3f, 0.8f });
        }

        if (k.shadow) { c.Rim(k.rimA, -1, 1, 0.5f); c.Rim(k.rimB, 1, 0, 0.4f); }

        Vector2 el = Joint(sh, hand, 7.6f, -1);
        if (k.shadow)
            for (int i = -1; i <= 1; i++) { Vector2 d = Cv.Dir(p.sword + i * 20); c.Cap(hand, hand + d * k.blade * 0.6f, 1.5f, 0.3f, k.edge, 2); c.Cap(hand, hand + d * k.blade * 0.5f, 0.8f, 0.2f, k.steel, 2); }
        else
        {
            Katana(c, hand, p.sword, k.blade, 2.5f, 2.2f, 7, k.steel, k.edge, k.wrap, k.hide);
            foreach (float t in new[] { 0.38f, 0.66f }) { Vector2 n = Cv.Dir(p.sword - 90); Vector2 b = hand + sd * (2 + t * k.blade) + Cv.Dir(p.sword + 90) * 2.2f * t * t; c.Cap(b + n * 1.9f, b + n * 1.1f, 0.7f, 0.3f, k.edge, 2); }
        }
        c.Chain(k.skin, 3, 1.2f, new[] { sh, el, hand }, new[] { 2.8f, 2.4f, 1.5f });
        if (!k.shadow) c.Cap(Vector2.Lerp(el, hand, 0.35f), Vector2.Lerp(el, hand, 0.85f), 1.9f, 1.6f, k.wrap, 1, 0.8f);
        c.Ell(hand.x, hand.y, 1.7f, 1.7f, k.skin, 3, 0, 0.7f);
        if (!k.shadow)
        {
            c.Chain(k.hide, 3, 1.4f, new[] { neck - fwd * 4.4f - up * 1.6f, neck - up * 0.2f, sh + fwd * 1.6f + up * 0.4f }, new[] { 2.4f, 2.6f, 2.7f });
            for (int i = 0; i < 8; i++)
            {
                float t = i / 7f; Vector2 a = Vector2.Lerp(neck - fwd * 5.6f - up * 2.4f, sh + fwd * 3.6f - up * 0.4f, t);
                c.Cap(a, a + V(-0.8f - p.wind * 0.5f + (t - 0.5f) * 3, -3.4f - Cv.Hash(i, 2, 92) * 2), 1.2f, 0.2f, i % 2 == 0 ? k.hide : Cv.Hi(k.hide), 2);
            }
            c.Cap(neck + fwd * 2.6f - up * 2.6f, neck + fwd * 3.6f - up * 4.8f, 0.9f, 0.3f, C(244, 238, 220), 2);
        }

        if (!k.shadow)
        {
            c.Palette(k.skin, Cv.Lo(k.skin), Cv.Hi(k.skin), k.hide, Cv.Lo(k.hide), Cv.Hi(k.hide), k.pants, Cv.Lo(k.pants), k.wrap, Cv.Lo(k.wrap), k.hair, k.straw, Cv.Lo(k.straw), k.rope, k.cloth, Cv.Lo(k.cloth), k.steel, k.edge, C(244, 238, 220));
            c.Outline(C(26, 16, 22));
        }
        if (p.arc != null)
        {
            var t = new Cv(c.W, c.H) { Origin = c.Origin, Pivot = c.Pivot, Rot = c.Rot };
            Trail(t, neck + V(3, -4), p.arc, k.trail, k.cloth);
            c.Under(t);
        }

        if (p.glint > 0) Star(c, hand + sd * k.blade * 0.7f, p.glint, k.rimA);
        c.Dissolve(p.dissolve, k.shadow ? k.cloth : k.rimA, 7);
    }

    static Vector2 Step(float t, float stride, float height)
    {
        float lift = Mathf.Max(0, -Mathf.Sin(t));
        return V(Mathf.Cos(t) * stride, lift * height);
    }

    static void MinionSheets(string dir)
    {
        void S(string n, int frames, Func<int, Pose> pose) { Sheet(dir + "Minion_" + n + ".png", MW, MH, frames, (c, f) => Human(c, MW, pose(f), Spawn)); }
        S("Run", 8, f =>
        {
            float t = f / 8f * Tau;
            return new Pose { dy = Mathf.Abs(Mathf.Cos(t)) * 2 - 3, lean = 24, fL = Step(t, 11, 9), fR = Step(t + Mathf.PI, 11, 9), wave = t, arm = -70 + Mathf.Cos(t) * 25, reach = 11, sword = 10 + Mathf.Cos(t) * 20, off = V(-Mathf.Cos(t) * 7, -8), head = 10 };
        });
        S("Attack", 6, f => f < 3
            ? new Pose { dy = -6 - f, lean = 20 + f * 4, fL = V(-10, 0), fR = V(8, 0), arm = -150 - f * 8, reach = 10, sword = 200, off = V(8, -3), head = 8, glint = f == 2 ? 6 : 0 }
            : new Pose { dy = 2, lean = 40, fL = V(-13, 3), fR = V(6, 9), arm = -8, reach = 14, sword = -6, off = V(-9, 2), head = 20, wave = f, arc = f == 3 ? new Arc { a0 = -40, a1 = 80, alpha = 0.95f, r = 27, width = 11 } : f == 4 ? new Arc { a0 = -50, a1 = 30, alpha = 0.5f, r = 27, width = 6 } : null });
        S("Hurt", 3, f => new Pose { dx = -3 + f, dy = -1, lean = -26 + f * 6, fL = V(-9, 0), fR = V(8, 5 - f * 2), arm = 20 - f * 20, sword = 60, off = V(8, 2 - f * 2), head = 18 });
        S("Dead", 6, f => new Pose { dy = -f * 1.2f, lean = -20 - f * 4, rot = f * 15, lift = f * 1.5f, fL = V(-6, 0), fR = V(9, f * 1.5f), arm = 40 + f * 10, sword = 100, off = V(8, 4), head = 16, dissolve = f < 2 ? 0 : (f - 1) * 0.19f });
    }

    struct Pal
    {
        public Color body, fur, rim, glow, core;
    }
    static readonly Pal P1 = new Pal { body = C(40, 20, 14), fur = C(92, 46, 24), rim = C(255, 170, 84), glow = C(255, 160, 56), core = C(255, 246, 208) };
    static readonly Pal P2 = new Pal { body = C(16, 8, 14), fur = C(66, 24, 32), rim = C(255, 104, 72), glow = C(255, 56, 40), core = C(255, 236, 190) };

    static void BurningSeed(string path, Pal q)
    {
        var c = new Cv(64, 48) { Origin = V(40, 24) };
        for (int i = 0; i < 5; i++) { float y = (i - 2) * 6; c.Cap(V(-4, y), V(-20 - (2 - Mathf.Abs(i - 2)) * 8, y * 1.2f + (i % 2) * 2), 5.5f, 0.6f, A(q.glow, 0.75f), 2); }
        c.Ell(0, 0, 18, 18, A(q.glow, 0.3f), 2); c.Ell(0, 0, 15.5f, 15.5f, q.glow, 2); c.Ell(0, 0, 13.5f, 13.5f, q.core, 2); c.Ell(-0.5f, 0, 11, 11, q.body, 2);
        for (int i = 0; i < 4; i++) c.Cap(V(-6, (i - 1.5f) * 4), V(-22, (i - 1.5f) * 6), 2f, 0.3f, q.body, 2);
        c.Ell(4, 3, 2.2f, 2, q.core, 2); c.Ell(5, -4, 1.7f, 1.6f, q.core, 2);
        Save(path, c);
    }

    static void Thorn(string path, Pal q)
    {
        var c = new Cv(72, 20) { Origin = V(10, 10) };
        var pts = new[] { V(0, 2), V(14, -2), V(30, 1), V(54, 0) };
        c.Chain(A(q.glow, 0.35f), 2, 1, pts, new[] { 6f, 5.5f, 4.5f, 1.6f }); c.Chain(q.glow, 2, 1, pts, new[] { 4.4f, 4.2f, 3.4f, 0.8f }); c.Chain(q.body, 2, 1, pts, new[] { 3.2f, 3f, 2.2f, 0.3f });
        for (int i = 0; i < 4; i++) { float s = i % 2 == 0 ? 1 : -1; c.Cap(V(8 + i * 9, s * 2), V(2 + i * 9, s * 7.5f), 1.4f, 0.2f, q.glow, 2); }
        c.Cap(V(40, 0.5f), V(54, 0), 1.2f, 0.4f, q.core, 2);
        Save(path, c);
    }

    static Color[] Soft(int n, Func<float, float, float> alpha)
    {
        var px = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(alpha((x + 0.5f) / n * 2 - 1, (y + 0.5f) / n * 2 - 1)));
        return px;
    }

    public static string Characters()
    {
        string d = "Assets/Art/Characters/";
        PlayerSheets(d + "Player/");
        BossSheets(d + "Boss/", "", null);
        BossSheets(d + "Boss/", "_Phase2", Rage);
        MinionSheets(d + "Minion/");

        string fx = "Assets/Art/Effects/";
        BurningSeed(fx + "Seed.png", P1); BurningSeed(fx + "Seed_Phase2.png", P2);
        Thorn(fx + "Thorn.png", P1); Thorn(fx + "Thorn_Phase2.png", P2);
        SavePx(fx + "SoftCircle.png", 64, 64, Soft(64, (u, v) => Mathf.Pow(Mathf.Clamp01(1 - Mathf.Sqrt(u * u + v * v)), 2f) * 1.2f));
        SavePx(fx + "Spark.png", 32, 32, Soft(32, (u, v) => Mathf.Abs(u) + Mathf.Abs(v) < 0.85f ? 1 : 0));
        return "characters ok";
    }
}
