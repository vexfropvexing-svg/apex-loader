using System;
using System.Collections.Generic;
using System.Globalization;

namespace ApexMods;

/// <summary>The sizes the menu font was painted in. The number is the size on a screen of 1080 lines.</summary>
enum Face { Tiny, Info, Text, Name, Lead, Head, Title, Big }      // 14.5  16  18  20  22  26  36  58

/// <summary>Writes text with the letters from the menu's own sheet. Knows the width of every letter and which pairs belong closer together.</summary>
static class Letters
{
    public struct Glyph { public Uv Uv; public float X, Y, W, H, Go; public bool Known; }
    sealed class Set { public float Space, Cap, Track; public readonly Glyph[] Table = new Glyph[Codes]; public readonly Dictionary<int, float> Pairs = new(); }

    const int Codes = 9000;
    static readonly Set[] sets = new Set[8];
    static readonly Dictionary<(Face, string, int), string> cut = new();
    static readonly Dictionary<(Face, string, int), string[]> wrapped = new();

    public static void Read(string[] lines)
    {
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        Set set = null; int n = -1;
        foreach (var line in lines)
        {
            var w = line.Split(' ');
            if (w[0] == "style") sets[++n] = set = new Set { Space = F(w[5]), Cap = F(w[6]), Track = n == (int)Face.Big ? -1.4f : n == (int)Face.Title ? -0.7f : n == (int)Face.Head ? -0.3f : 0f };
            else if (w[0] == "kern") { for (int i = 1; i < w.Length; i++) { var k = w[i].Split(','); if (k.Length == 3) set.Pairs[int.Parse(k[0]) << 16 | int.Parse(k[1])] = F(k[2]); } }
            else if (w.Length == 8 && int.TryParse(w[0], out int code) && code < Codes)
                set.Table[code] = new Glyph { Uv = Uv.Px(F(w[1]), F(w[2]), F(w[3]), F(w[4]), 2048, 2560, 0f), X = F(w[5]) / 2f, Y = F(w[6]) / 2f, W = F(w[3]) / 2f, H = F(w[4]) / 2f, Go = F(w[7]), Known = true };
        }
    }

    public static float Cap(Face face) => sets[(int)face].Cap;
    public static bool Knows(string text) { foreach (char c in text) if (c != ' ' && c != '\u00A0' && (c >= Codes || !sets[(int)Face.Name].Table[c].Known)) return false; return true; }

    public static float Width(Face face, string text) => Walk(null, face, text, 0f, 0f, default, 0f, 0f);

    /// <summary>x is where the text starts, y its base line. Returns how wide it was.</summary>
    public static float Walk(Sheet sheet, Face face, string text, float x, float y, Tone tone, float fade, float cover)
    {
        var set = sets[(int)face];
        if (set == null || string.IsNullOrEmpty(text)) return 0f;
        float pen = x; int before = 0;
        foreach (char c in text)
        {
            if (c == ' ' || c == '\u00A0') { pen += set.Space + set.Track; before = 0; continue; }
            if (c >= Codes) continue;
            ref var g = ref set.Table[c];
            if (!g.Known) continue;
            if (before != 0 && set.Pairs.TryGetValue(before << 16 | c, out var pull)) pen += pull;
            if (sheet != null) { float left = Ui.Half(pen) + g.X, top = Ui.Half(y) + g.Y; Ui.Put(sheet, left, top, left + g.W, top + g.H, g.Uv, tone, tone, fade, fade, cover); }
            pen += g.Go + set.Track;
            before = c;
        }
        return pen - x;
    }

    /// <summary>Shortened with three dots if it does not fit.</summary>
    public static string Fit(Face face, string text, float width)
    {
        if (string.IsNullOrEmpty(text)) return "";
        var key = (face, text, (int)width);
        if (cut.TryGetValue(key, out var done)) return done;
        if (cut.Count > 600) cut.Clear();
        done = text;
        if (Width(face, text) > width) { int n = text.Length; do n--; while (n > 1 && Width(face, text.Substring(0, n).TrimEnd() + "…") > width); done = text.Substring(0, n).TrimEnd() + "…"; }
        return cut[key] = done;
    }

    /// <summary>Broken into lines at the spaces. The last allowed line is shortened if there is more.</summary>
    public static string[] Wrap(Face face, string text, float width, int most)
    {
        var key = (face, text ?? "", (int)width * 10 + most);
        if (wrapped.TryGetValue(key, out var done)) return done;
        if (wrapped.Count > 300) wrapped.Clear();
        var lines = new List<string>(); string now = "";
        foreach (var word in (text ?? "").Replace('\n', ' ').Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = now == "" ? word : now + " " + word;
            if (now == "" || lines.Count == most - 1 || Width(face, longer) <= width) now = longer; else { lines.Add(now); now = word; }
        }
        if (now != "") lines.Add(Fit(face, now, width));
        return wrapped[key] = lines.ToArray();
    }
}
