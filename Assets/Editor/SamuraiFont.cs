using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

public static class SamuraiFont
{
    public const string Path = "Assets/Art/UI/Akira Pixel SDF.asset";
    const int U = 8;
    const int Pad = 16;
    const int Size = 1024;

    static readonly string[] Letters =
    {
        "A|.###.|#...#|#...#|#####|#...#|#...#|#...#",
        "B|####.|#...#|#...#|####.|#...#|#...#|####.",
        "C|.###.|#...#|#....|#....|#....|#...#|.###.",
        "D|####.|#...#|#...#|#...#|#...#|#...#|####.",
        "E|#####|#....|#....|####.|#....|#....|#####",
        "F|#####|#....|#....|####.|#....|#....|#....",
        "G|.###.|#...#|#....|#.###|#...#|#...#|.####",
        "H|#...#|#...#|#...#|#####|#...#|#...#|#...#",
        "I|###|.#.|.#.|.#.|.#.|.#.|###",
        "J|..###|....#|....#|....#|#...#|#...#|.###.",
        "K|#...#|#..#.|#.#..|##...|#.#..|#..#.|#...#",
        "L|#....|#....|#....|#....|#....|#....|#####",
        "M|#...#|##.##|#.#.#|#.#.#|#...#|#...#|#...#",
        "N|#...#|#...#|##..#|#.#.#|#..##|#...#|#...#",
        "O|.###.|#...#|#...#|#...#|#...#|#...#|.###.",
        "P|####.|#...#|#...#|####.|#....|#....|#....",
        "Q|.###.|#...#|#...#|#...#|#.#.#|#..#.|.##.#",
        "R|####.|#...#|#...#|####.|#.#..|#..#.|#...#",
        "S|.####|#....|#....|.###.|....#|....#|####.",
        "T|#####|..#..|..#..|..#..|..#..|..#..|..#..",
        "U|#...#|#...#|#...#|#...#|#...#|#...#|.###.",
        "V|#...#|#...#|#...#|#...#|#...#|.#.#.|..#..",
        "W|#...#|#...#|#...#|#.#.#|#.#.#|#.#.#|.#.#.",
        "X|#...#|#...#|.#.#.|..#..|.#.#.|#...#|#...#",
        "Y|#...#|#...#|.#.#.|..#..|..#..|..#..|..#..",
        "Z|#####|....#|...#.|..#..|.#...|#....|#####",

        "a|.....|.....|.###.|....#|.####|#...#|.####",
        "b|#....|#....|####.|#...#|#...#|#...#|####.",
        "c|....|....|.###|#...|#...|#...|.###",
        "d|....#|....#|.####|#...#|#...#|#...#|.####",
        "e|.....|.....|.###.|#...#|#####|#....|.###.",
        "f|..##|.#..|####|.#..|.#..|.#..|.#..",
        "g|.....|.....|.####|#...#|#...#|#...#|.####|....#|.###.",
        "h|#....|#....|####.|#...#|#...#|#...#|#...#",
        "i|#|.|#|#|#|#|#",
        "j|..#|...|..#|..#|..#|..#|..#|#.#|.#.",
        "k|#...|#...|#..#|#.#.|##..|#.#.|#..#",
        "l|#.|#.|#.|#.|#.|#.|.#",
        "m|.....|.....|##.#.|#.#.#|#.#.#|#.#.#|#.#.#",
        "n|.....|.....|####.|#...#|#...#|#...#|#...#",
        "o|.....|.....|.###.|#...#|#...#|#...#|.###.",
        "p|.....|.....|####.|#...#|#...#|#...#|####.|#....|#....",
        "q|.....|.....|.####|#...#|#...#|#...#|.####|....#|....#",
        "r|....|....|#.##|##..|#...|#...|#...",
        "s|.....|.....|.####|#....|.###.|....#|####.",
        "t|.#..|.#..|####|.#..|.#..|.#..|..##",
        "u|.....|.....|#...#|#...#|#...#|#...#|.####",
        "v|.....|.....|#...#|#...#|#...#|.#.#.|..#..",
        "w|.....|.....|#...#|#...#|#.#.#|#.#.#|.#.#.",
        "x|.....|.....|#...#|.#.#.|..#..|.#.#.|#...#",
        "y|.....|.....|#...#|#...#|#...#|#...#|.####|....#|.###.",
        "z|.....|.....|#####|...#.|..#..|.#...|#####",

        "0|.###.|#...#|#..##|#.#.#|##..#|#...#|.###.",
        "1|.#.|##.|.#.|.#.|.#.|.#.|###",
        "2|.###.|#...#|....#|...#.|..#..|.#...|#####",
        "3|####.|....#|....#|.###.|....#|....#|####.",
        "4|...#.|..##.|.#.#.|#..#.|#####|...#.|...#.",
        "5|#####|#....|####.|....#|....#|#...#|.###.",
        "6|..##.|.#...|#....|####.|#...#|#...#|.###.",
        "7|#####|....#|...#.|..#..|.#...|.#...|.#...",
        "8|.###.|#...#|#...#|.###.|#...#|#...#|.###.",
        "9|.###.|#...#|#...#|.####|....#|...#.|.##..",

        ".|.|.|.|.|.|.|#",
        ",|..|..|..|..|..|.#|.#|#.|..",
        "!|#|#|#|#|#|.|#",
        "?|.###.|#...#|....#|...#.|..#..|.....|..#..",
        "'|#|#|.|.|.|.|.",
        "\"|#.#|#.#|...|...|...|...|...",
        "-|....|....|....|####|....|....|....",
        "+|.....|..#..|..#..|#####|..#..|..#..|.....",
        "=|....|....|####|....|####|....|....",
        "/|....#|....#|...#.|..#..|.#...|#....|#....",
        ":|.|#|.|.|.|#|.",
        "(|..#|.#.|#..|#..|#..|.#.|..#",
        ")|#..|.#.|..#|..#|..#|.#.|#..",
        "<|...#|..#.|.#..|#...|.#..|..#.|...#",
        ">|#...|.#..|..#.|...#|..#.|.#..|#...",
        "_|.....|.....|.....|.....|.....|.....|#####",
    };

    public static TMP_FontAsset Get()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Path);
        if (font == null)
        {
            Build();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Path);
        }
        return font;
    }

    public static string Build()
    {
        AssetDatabase.DeleteAsset(Path);
        var font = ScriptableObject.CreateInstance<TMP_FontAsset>();
        font.name = "Akira Pixel SDF";
        var pixels = new Color32[Size * Size];
        int x = 0, y = 0;
        uint index = 1;

        var space = new Glyph(index, new GlyphMetrics(0, 0, 0, 0, 4 * U), new GlyphRect(0, 0, 0, 0), 1, 0);
        font.glyphTable.Add(space);
        font.characterTable.Add(new TMP_Character(32, space));

        foreach (string letter in Letters)
        {
            string[] parts = letter.Split('|');
            uint unicode = parts[0][0];
            var rows = new string[parts.Length - 1];
            System.Array.Copy(parts, 1, rows, 0, rows.Length);
            int w = rows[0].Length, h = rows.Length;
            int cellW = w * U + 2 * Pad, cellH = 9 * U + 2 * Pad;
            if (x + cellW > Size) { x = 0; y += cellH; }
            if (y + cellH > Size) throw new System.Exception("The font atlas is full.");
            DrawDistance(pixels, x, y, rows);

            index++;
            var metrics = new GlyphMetrics(w * U, h * U, 0, 7 * U, (w + 1) * U);
            var glyph = new Glyph(index, metrics, new GlyphRect(x + Pad, y + Pad, w * U, h * U), 1, 0);
            font.glyphTable.Add(glyph);
            font.characterTable.Add(new TMP_Character(unicode, glyph));
            x += cellW;
        }

        var atlas = new Texture2D(Size, Size, TextureFormat.Alpha8, false) { name = font.name + " Atlas", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        atlas.SetPixels32(pixels);
        atlas.Apply(false, false);

        var face = new FaceInfo();
        face.familyName = "Akira Pixel"; face.styleName = "Regular";
        face.pointSize = 72; face.scale = 1; face.unitsPerEM = 72;
        face.lineHeight = 12 * U; face.ascentLine = 8 * U; face.capLine = 7 * U; face.meanLine = 5 * U; face.baseline = 0; face.descentLine = -2 * U;
        face.underlineOffset = -1 * U; face.underlineThickness = U; face.strikethroughOffset = 3 * U; face.strikethroughThickness = U;
        face.superscriptOffset = 7 * U; face.superscriptSize = 0.5f; face.subscriptOffset = -2 * U; face.subscriptSize = 0.5f; face.tabWidth = 4 * U;
        font.faceInfo = face;

        Field(font, "m_Version", "1.1.0");
        Field(font, "m_AtlasWidth", Size);
        Field(font, "m_AtlasHeight", Size);
        Field(font, "m_AtlasPadding", Pad);
        Field(font, "m_AtlasRenderMode", GlyphRenderMode.SDFAA);
        font.atlasTextures = new[] { atlas };
        var liberation = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (liberation != null) font.fallbackFontAssetTable = new List<TMP_FontAsset> { liberation };

        var mat = new Material(Shader.Find("TextMeshPro/Distance Field")) { name = font.name + " Material" };
        mat.SetTexture(ShaderUtilities.ID_MainTex, atlas);
        mat.SetFloat(ShaderUtilities.ID_TextureWidth, Size);
        mat.SetFloat(ShaderUtilities.ID_TextureHeight, Size);
        mat.SetFloat(ShaderUtilities.ID_GradientScale, Pad + 1);
        mat.SetFloat(ShaderUtilities.ID_WeightNormal, 0);
        mat.SetFloat(ShaderUtilities.ID_WeightBold, 0.5f);
        mat.EnableKeyword("UNDERLAY_ON");
        mat.SetColor("_UnderlayColor", new Color(0.03f, 0.06f, 0.05f, 0.85f));
        mat.SetFloat("_UnderlayOffsetX", (float)U / (Pad + 1));
        mat.SetFloat("_UnderlayOffsetY", -(float)U / (Pad + 1));
        mat.SetFloat("_UnderlayDilate", 0);
        mat.SetFloat("_UnderlaySoftness", 0);
        ShaderUtilities.UpdateShaderRatios(mat);
        font.material = mat;

        AssetDatabase.CreateAsset(font, Path);
        AssetDatabase.AddObjectToAsset(atlas, font);
        AssetDatabase.AddObjectToAsset(mat, font);
        font.ReadFontAssetDefinition();
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(Path);
        return "font ok: " + (Letters.Length + 1) + " letters";
    }

    static void DrawDistance(Color32[] pixels, int left, int bottom, string[] rows)
    {
        int w = rows[0].Length, h = rows.Length;
        int cellW = w * U + 2 * Pad, cellH = h * U + 2 * Pad;
        for (int ty = 0; ty < cellH; ty++)
            for (int tx = 0; tx < cellW; tx++)
            {
                float px = (tx - Pad + 0.5f) / U;
                float py = (ty - Pad + 0.5f) / U;
                bool inside = On(rows, Mathf.FloorToInt(px), h - 1 - Mathf.FloorToInt(py));
                float best = 99;
                for (int r = -1; r <= h; r++)
                    for (int c = -1; c <= w; c++)
                    {
                        if (On(rows, c, r) == inside) continue;
                        float x0 = c, x1 = c + 1, y0 = h - 1 - r, y1 = h - r;
                        float dx = Mathf.Max(x0 - px, 0, px - x1), dy = Mathf.Max(y0 - py, 0, py - y1);
                        best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
                    }
                float d = (inside ? best : -best) * U;
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f + d / (2f * Pad)) * 255);
                pixels[(bottom + ty) * Size + left + tx] = new Color32(0, 0, 0, a);
            }
    }

    static bool On(string[] rows, int c, int r)
    {
        if (r < 0 || r >= rows.Length || c < 0 || c >= rows[r].Length) return false;
        return rows[r][c] == '#';
    }

    static void Field(object target, string name, object value)
    {
        for (var t = target.GetType(); t != null; t = t.BaseType)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) { f.SetValue(target, value); return; }
        }
        throw new System.Exception("TMP_FontAsset has no field " + name);
    }
}
