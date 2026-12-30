using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Text; using System.Globalization; using System.IO; using System.Runtime.InteropServices; using System.Text;
public static class Lua
{
    const string D = @"C:\Program Files\obs-studio\bin\64bit\lua51.dll"; const CallingConvention C = CallingConvention.Cdecl;
    [DllImport(D, CallingConvention = C)] static extern IntPtr luaL_newstate();
    [DllImport(D, CallingConvention = C)] static extern void luaL_openlibs(IntPtr L);
    [DllImport(D, CallingConvention = C)] static extern int luaL_loadbuffer(IntPtr L, byte[] b, IntPtr n, string name);
    [DllImport(D, CallingConvention = C)] static extern int lua_pcall(IntPtr L, int a, int r, int e);
    [DllImport(D, CallingConvention = C)] static extern IntPtr lua_tolstring(IntPtr L, int i, out IntPtr n);
    [DllImport(D, CallingConvention = C)] static extern void lua_pushlstring(IntPtr L, byte[] b, IntPtr n);
    [DllImport(D, CallingConvention = C)] static extern void lua_setfield(IntPtr L, int i, string k);
    [DllImport(D, CallingConvention = C)] static extern void lua_getfield(IntPtr L, int i, string k);
    static string Str(IntPtr L) { IntPtr n; var p = lua_tolstring(L, -1, out n); if (p == IntPtr.Zero) return ""; var b = new byte[(int)n]; Marshal.Copy(p, b, 0, b.Length); return Encoding.UTF8.GetString(b); }
    public static string Run(string mock, string src, string dir)
    {
        var L = luaL_newstate(); luaL_openlibs(L); var s = Encoding.UTF8.GetBytes(src); lua_pushlstring(L, s, (IntPtr)s.Length); lua_setfield(L, -10002, "SOURCE");
        var m = Encoding.UTF8.GetBytes(mock); string e = ""; if (luaL_loadbuffer(L, m, (IntPtr)m.Length, "mock") != 0 || lua_pcall(L, 0, 0, 0) != 0) e = "ERROR " + Str(L) + "\n";
        lua_getfield(L, -10002, "REPORT"); e += Str(L); lua_getfield(L, -10002, "SHOTS"); Draw(Str(L), dir); return e;
    }
    static void Draw(string all, string dir)
    {
        Bitmap b = null; Graphics g = null; string name = ""; Action save = () => { if (b != null) { g.Dispose(); b.Save(Path.Combine(dir, name + ".png")); b.Dispose(); } };
        foreach (var l in all.Split('\n'))
        {
            if (l == "") continue;
            if (l[0] == '#') { save(); name = l.Substring(1); b = new Bitmap(1920, 1080); g = Graphics.FromImage(b); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.Clear(Color.FromArgb(70, 95, 120)); continue; }
            var f = l.Split('|'); var v = new float[17]; for (int i = 1; i < 17; i++) float.TryParse(f[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]);
            Func<float, int> k = q => (int)(255 * Math.Max(0, Math.Min(1, q))); var c = Color.FromArgb(k(v[10]), k(v[7]), k(v[8]), k(v[9])); float size = float.Parse(f[16], CultureInfo.InvariantCulture); string al = f[15];
            g.ResetTransform(); g.SetClip(new RectangleF(v[11], v[12], v[13], v[14])); g.TranslateTransform(v[1], v[2]); g.RotateTransform(-v[6]);
            using (var br = new SolidBrush(c))
            {
                if (f[0] == "text") { using (var fo = new Font("Segoe UI", size * 0.82f, f[17].StartsWith("bold") ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel)) { var fm = new StringFormat(StringFormat.GenericTypographic) { LineAlignment = StringAlignment.Center, Alignment = al.Contains("right") ? StringAlignment.Far : al.Contains("center") ? StringAlignment.Center : StringAlignment.Near }; g.DrawString(f[18], fo, br, 0, 0, fm); } continue; }
                float w = v[3], h = v[4], x = al.Contains("center") ? -w / 2 : 0, y = al.Contains("middle") ? -h / 2 : 0, r = Math.Min(v[5], Math.Min(w, h) / 2);
                using (var p = new GraphicsPath())
                {
                    if (r < 0.5f) p.AddRectangle(new RectangleF(x, y, w, h)); else { float q = 2 * r; p.AddArc(x, y, q, q, 180, 90); p.AddArc(x + w - q, y, q, q, 270, 90); p.AddArc(x + w - q, y + h - q, q, q, 0, 90); p.AddArc(x, y + h - q, q, q, 90, 90); p.CloseFigure(); }
                    if (f[0] == "edge") using (var pen = new Pen(c)) g.DrawPath(pen, p); else g.FillPath(br, p);
                }
            }
        }
        save();
    }
}
