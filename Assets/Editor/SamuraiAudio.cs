using System;
using System.IO;
using UnityEngine;

public static class SamuraiAudio
{
    const int SR = 44100;
    static System.Random rng = new System.Random(7);
    static float N() { return (float)(rng.NextDouble() * 2 - 1); }
    static float Note(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }
    static float Saw(float ph) { return 2f * (ph - Mathf.Floor(ph + 0.5f)); }
    static float Sin(float ph) { return Mathf.Sin(ph * Mathf.PI * 2); }

    static void Save(string name, float[] d, float peak)
    {
        float m = 1e-5f;
        foreach (float v in d) m = Mathf.Max(m, Mathf.Abs(v));
        Directory.CreateDirectory("Assets/Audio");
        using (var w = new BinaryWriter(File.Create("Assets/Audio/" + name + ".wav")))
        {
            int bytes = d.Length * 2;
            w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157);
            w.Write(0x20746D66); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(SR); w.Write(SR * 2); w.Write((short)2); w.Write((short)16);
            w.Write(0x61746164); w.Write(bytes);
            foreach (float v in d) w.Write((short)(Mathf.Clamp(v / m * peak, -1, 1) * 32700));
        }
    }

    static void Add(float[] d, float start, float len, Func<float, float> f)
    {
        int s = (int)(start * SR), n = (int)(len * SR);
        for (int i = 0; i < n; i++) d[(s + i) % d.Length] += f(i / (float)SR);
    }

    static float[] Sfx(float len, Func<float, float> f)
    {
        var d = new float[(int)(len * SR)];
        for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)SR) * Mathf.Clamp01((d.Length - i) / 300f);
        return d;
    }

    static void Pluck(float[] d, float start, float freq, float len, float vol, float bright)
    {
        int n = Mathf.Max(2, (int)(SR / freq)), s = (int)(start * SR), total = (int)(len * SR);
        var buf = new float[n];
        float lp = 0;
        for (int i = 0; i < n; i++) { lp += (N() - lp) * bright; buf[i] = lp; }
        float body = 0;
        for (int i = 0; i < total; i++)
        {
            int k = i % n;
            float v = buf[k];
            buf[k] = (v + buf[(k + 1) % n]) * 0.5f * 0.994f;
            body += (v - body) * 0.35f;
            float snap = i < 260 ? N() * 0.35f * (1 - i / 260f) : 0;
            d[(s + i) % d.Length] += ((v - body) * 0.5f + body + snap) * vol * Mathf.Clamp01((total - i) / 800f);
        }
    }

    static void Taiko(float[] d, float start, float freq, float vol)
    {
        float lp = 0;
        Add(d, start, 0.55f, t => { lp += (N() - lp) * 0.08f; return (Sin(freq * t + 1.6f * (1 - Mathf.Exp(-t * 26))) * Mathf.Exp(-t * 8) + lp * 2.2f * Mathf.Exp(-t * 34)) * vol * Mathf.Clamp01((0.55f - t) * 30); });
    }

    static void Gong(float[] d, float start, float vol)
    {
        float[] ratio = { 1, 1.52f, 2.04f, 2.71f, 3.43f, 4.12f };
        Add(d, start, 3f, t =>
        {
            float s = 0;
            for (int i = 0; i < ratio.Length; i++) s += Sin(98 * ratio[i] * t + 0.2f * Sin((3 + i) * t)) * Mathf.Exp(-t * (1.1f + i * 0.5f)) / (1 + i * 0.4f);
            return s * vol * Mathf.Clamp01(t * 60) * Mathf.Clamp01((3 - t) * 3);
        });
    }

    static Func<float, float> Noise(float cut0, float cut1, float len)
    {
        float lp = 0, lp2 = 0;
        return t => { float k = Mathf.Lerp(cut0, cut1, t / len); lp += (N() - lp) * k; lp2 += (lp - lp2) * k; return lp2; };
    }

    static Func<float, float> Whoosh(float len, float lo, float hi, float ring)
    {
        var n = Noise(lo, hi, len); float p = 0;
        return t => { float x = n(t), h = x - p * 0.8f; p = x; return h * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / len)) * 2 + ring * (Sin(3100 * t) + 0.6f * Sin(4730 * t)) * Mathf.Exp(-t * 16); };
    }

    static float Steel(float t, float f, float decay)
    {
        return (Sin(f * t) + 0.8f * Sin(f * 1.51f * t) + 0.6f * Sin(f * 2.27f * t) + 0.45f * Sin(f * 3.36f * t) + 0.3f * Sin(f * 4.9f * t)) * Mathf.Exp(-t * decay);
    }

    static void Cut(string name, int number, float from, float to, float fadeOut, float loudness)
    {
        var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/SwordSoundPack/SWORD_" + number.ToString("00") + ".wav");
        clip.LoadAudioData();
        var all = new float[clip.samples * clip.channels];
        if (!clip.GetData(all, 0)) throw new Exception("Cannot read " + clip.name);
        var d = new float[(int)((to - from) * SR)];
        float loud = 0, peak = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR, at = (from + t) * clip.frequency;
            int k = Mathf.Min((int)at, clip.samples - 2) * clip.channels;
            for (int c = 0; c < clip.channels; c++) d[i] += Mathf.Lerp(all[k + c], all[k + c + clip.channels], at - (int)at) / clip.channels;
            d[i] *= Mathf.Clamp01(t * 500) * Mathf.Clamp01((to - from - t) / fadeOut);
        }
        for (int i = 0; i + 220 < d.Length; i += 220) { float s = 0; for (int k = 0; k < 220; k++) s += d[i + k] * d[i + k]; loud = Mathf.Max(loud, Mathf.Sqrt(s / 220)); }
        for (int i = 0; i < d.Length; i++) { d[i] = (float)Math.Tanh(d[i] / loud * loudness); peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
        Save(name, d, peak);
    }

    public static string Swords()
    {
        Cut("Sfx_Slash", 14, 0.232f, 0.44f, 0.07f, 0.26f);
        Cut("Sfx_HeavySlash", 16, 0.21f, 0.75f, 0.25f, 0.36f);
        Cut("Sfx_Hit", 9, 0.12f, 0.50f, 0.15f, 0.42f);
        Cut("Sfx_Block", 20, 0.52f, 0.95f, 0.2f, 0.32f);
        Cut("Sfx_Parry", 1, 0.085f, 1.5f, 0.6f, 0.42f);
        return "swords ok";
    }

    static void Effects()
    {
        var heavy = Whoosh(0.32f, 0.06f, 0.6f, 0.08f);
        Save("Sfx_Claw", Sfx(0.34f, t => heavy(t) + Sin(120 * t - 110 * t * t) * 0.35f * Mathf.Exp(-t * 9)), 0.75f);
        Save("Sfx_Jump", Sfx(0.18f, Whoosh(0.18f, 0.05f, 0.3f, 0)), 0.4f);
        var dash = Whoosh(0.28f, 0.5f, 0.08f, 0);
        Save("Sfx_Dash", Sfx(0.28f, t => dash(t) + Sin(520 * t - 800 * t * t) * 0.18f * Mathf.Exp(-t * 10)), 0.6f);
        var hurt = Noise(0.5f, 0.08f, 0.3f);
        Save("Sfx_PlayerHurt", Sfx(0.35f, t => hurt(t) * 1.4f * Mathf.Exp(-t * 14) + Sin(130 * t - 110 * t * t) * 0.6f * Mathf.Exp(-t * 11)), 0.8f);

        var cast = Whoosh(0.5f, 0.05f, 0.5f, 0.05f);
        Save("Sfx_Cast", Sfx(0.55f, t => cast(t) + Sin(180 * t + 1.4f * Sin(31 * t) * 0.3f) * 0.4f * Mathf.Exp(-t * 6)), 0.8f);
        Save("Sfx_Glint", Sfx(0.5f, t => Steel(t, 2350, 9) * 0.35f * Mathf.Clamp01(t * 40) + Sin(1200 * t + 900 * t * t) * 0.2f * Mathf.Exp(-t * 8)), 0.55f);
        var lunge = Whoosh(0.4f, 0.8f, 0.05f, 0.12f);
        Save("Sfx_Lunge", Sfx(0.45f, t => lunge(t) + Sin(95 * t + 2 * (1 - Mathf.Exp(-t * 20))) * 0.6f * Mathf.Exp(-t * 9)), 0.85f);
        var vanish = Noise(0.4f, 0.03f, 0.4f);
        Save("Sfx_Vanish", Sfx(0.4f, t => vanish(t) * 2 * Mathf.Exp(-t * 8) + Sin(400 * t - 450 * t * t) * 0.25f * Mathf.Exp(-t * 6)), 0.6f);
        var boom = Noise(0.45f, 0.02f, 0.4f);
        Save("Sfx_Explosion", Sfx(0.45f, t => boom(t) * 2.2f * Mathf.Exp(-t * 10) + Steel(t, 1300, 20) * 0.16f), 0.75f);
        Save("Sfx_Summon", Sfx(1.2f, t =>
        {
            float s = 0;
            for (int i = 0; i < 5; i++) { float u = t - i * 0.1f; if (u > 0) s += Steel(u, Note(new[] { 74, 75, 79, 81, 82 }[i]), 5) * 0.2f; }
            return s;
        }), 0.6f);

        var roarN = Noise(0.12f, 0.05f, 1.8f); float lr = 0; var gong = new float[SR * 4]; Gong(gong, 0, 0.6f);
        Save("Sfx_Roar", Sfx(2.8f, t =>
        {
            float f = 64 + 40 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.4f));
            float x = t < 1.9f ? (float)Math.Tanh((Saw(f * t) + Saw(f * 1.49f * t) * 0.6f + roarN(Mathf.Min(t, 1.8f)) * 4) * 1.6f * (1 + 0.5f * Sin(27 * t))) : 0;
            lr += (x - lr) * 0.15f;
            return lr * Mathf.Clamp01(t * 9) * Mathf.Clamp01((1.9f - t) * 1.6f) + gong[(int)(t * SR)];
        }), 0.95f);
        var fall = Noise(0.3f, 0.015f, 2f); gong = new float[SR * 4]; Gong(gong, 0, 0.8f);
        Save("Sfx_BossDeath", Sfx(2.8f, t => Steel(t, 780, 4) * 0.35f + fall(Mathf.Min(t, 2)) * 3 * Mathf.Exp(-t * 2.2f) + gong[(int)(t * SR)]), 0.95f);
        var paper = Noise(0.6f, 0.15f, 0.3f);
        Save("Sfx_MinionDeath", Sfx(0.4f, t => paper(t) * 1.6f * (0.5f + 0.5f * Sin(34 * t)) * Mathf.Exp(-t * 9) + Sin(760 * t - 800 * t * t) * 0.35f * Mathf.Exp(-t * 9)), 0.7f);

        var win = new float[(int)(3.6f * SR)]; int[] wn = { 62, 69, 74, 75, 79, 81 };
        for (int i = 0; i < wn.Length; i++) Pluck(win, i * 0.16f, Note(wn[i]), 2.4f, 0.6f, 0.7f);
        Taiko(win, 0, 66, 0.6f); Taiko(win, 0.96f, 60, 0.9f); Gong(win, 0.5f, 0.35f);
        Save("Sfx_Win", win, 0.85f);
        var lose = new float[(int)(4f * SR)]; int[] ln = { 69, 67, 63, 62, 50 };
        for (int i = 0; i < ln.Length; i++) Pluck(lose, i * 0.38f, Note(ln[i]), 2.2f, 0.6f, 0.5f);
        Taiko(lose, 1.52f, 52, 1f); Gong(lose, 0.9f, 0.4f);
        Save("Sfx_Lose", lose, 0.85f);
    }

    public static string All()
    {
        Effects();
        Swords();
        return "audio ok";
    }
}
