using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Onyx;

/// <summary>How every Onyx window looks, as chosen in our settings: one small file that all our programs read and follow while they run.</summary>
public static class Theme
{
    static readonly string Home = Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"); static Dictionary<string, string> kept = new();
    public static Color Ground = Kind.Hex(0x141416); public static double Tint, Light = .4, See = .4; public static string Style = "graphite", Folders = "kind", Motion = "full"; public static event Action? Changed; static FileSystemWatcher? eye, signs;
    static double Part(string k, double other) => kept.TryGetValue(k, out var v) && double.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, out var n) ? Math.Clamp(n / 100, 0, 1) : other;
    static Color? Colour(string? s) => s is { Length: 6 } && uint.TryParse(s, System.Globalization.NumberStyles.HexNumber, null, out var c) ? Kind.Hex(c) : null;
    public static void Read()
    {
        try { var f = Path.Combine(Home, "theme.txt"); kept = File.Exists(f) ? File.ReadAllLines(f).Select(l => l.Split('=', 2)).Where(p => p.Length == 2).GroupBy(p => p[0].Trim()).ToDictionary(g => g.Key, g => g.Last()[1].Trim()) : new(); } catch (Exception x) { App.Note(x); return; }
        /* as it comes: the theme Graphite */ Look.Accent = Colour(kept.GetValueOrDefault("accent", "C9CCD3")) ?? Look.SystemAccent(); Ground = Colour(kept.GetValueOrDefault("ground")) ?? Kind.Hex(0x141416); Tint = Part("tint", 0); Light = Part("light", .4); See = Part("glass", .4); Style = kept.GetValueOrDefault("style", "graphite"); Folders = kept.GetValueOrDefault("folders", "kind"); Motion = kept.GetValueOrDefault("motion", "full");
    }
    /// <summary>The file is looked at whenever it is written; the accent of Windows is followed too.</summary>
    public static void Watch(System.Windows.Threading.Dispatcher d)
    {
        void Hit() => d.BeginInvoke(async () => { var mine = ++round; await Task.Delay(60); if (mine != round) return; var was = (Look.Accent, Ground, Tint, Light, See, Style, Folders, Motion); Read(); if (was != (Look.Accent, Ground, Tint, Light, See, Style, Folders, Motion)) { Signs.Forget(); News.Tell(Changed); /* the bar draws the signs anew a moment later */ await Task.Delay(1500); if (mine == round) { Signs.Forget(); News.Tell(Changed); } } });
        try { Directory.CreateDirectory(Home); eye = new FileSystemWatcher(Home, "theme.txt") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size }; eye.Changed += (_, _) => Hit(); eye.Created += (_, _) => Hit(); eye.Renamed += (_, _) => Hit(); eye.EnableRaisingEvents = true; } catch (Exception x) { App.Note(x); }
        try { var icons = Path.Combine(Home, "icons"); Directory.CreateDirectory(icons); signs = new FileSystemWatcher(icons, "tone.txt") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size }; void Anew() => d.BeginInvoke(async () => { await Task.Delay(120); Signs.Forget(); News.Tell(Changed); }); signs.Changed += (_, _) => Anew(); signs.Created += (_, _) => Anew(); signs.Renamed += (_, _) => Anew(); signs.EnableRaisingEvents = true; } catch (Exception x) { App.Note(x); }
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += (_, e) => { if (e.Category is Microsoft.Win32.UserPreferenceCategory.Color or Microsoft.Win32.UserPreferenceCategory.General) Hit(); };
    }
    static int round; public static Color FolderTone => Folders == "accent" ? Look.Accent : Colour(Folders) ?? Kind.Hex(0x8B95A8); public static bool ByKind => Folders == "kind";
    static Color Mix(Color a, Color b, double k) => Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
    /// <summary>The ground with the chosen amount of accent in it, lighter or darker by `k`.</summary>
    public static Color Shade(double k) { var c = Mix(Ground, Mix(Ground, Look.Accent, .45), Tint); return k >= 0 ? Mix(c, Colors.White, k) : Mix(c, Colors.Black, -k); }

    /// <summary>What stands behind a window: Windows' own dark glass only while the look lets it through. Behind solid stone nobody sees it, and it would be reckoned anew for every step the window is carried.</summary>
    public static void Behind(IntPtr h)
    {
        if (h == IntPtr.Zero || System.Windows.Interop.HwndSource.FromHwnd(h) is not { CompositionTarget: { } to }) return; bool glass = Style == "glass"; to.BackgroundColor = glass ? Colors.Transparent : Shade(0); int kind = glass ? 3 : 1; Native.DwmSetWindowAttribute(h, 38, ref kind, 4);
    }

    /* ---- the ground of a window ---- */
    static readonly Dictionary<string, BitmapSource> grounds = new();
    public static void Clear() { lock (grounds) grounds.Clear(); }
    /// <summary>Stone lit softly from above, darker where the places are listed, with a grain finer than one step of colour; `tone` = the colour of the place, only breathed into the light.</summary>
    public static BitmapSource Back(Color? tone)
    {
        var key = $"{Ground} {Tint} {Light} {See} {Style} {Look.Accent} {tone}"; lock (grounds) if (grounds.TryGetValue(key, out var old)) return old; const int w = 1440, h = 900; var p = new byte[w * h * 4]; var g = Shade(0); var lit = tone is { } t ? Mix(Colors.White, t, .55) : Mix(Colors.White, Look.Accent, Tint * .8); bool glass = Style == "glass"; double alpha = glass ? 1 - See * .75 : 1;
        Parallel.For(0, h, y =>
        {
            var r = new Random(y * 7919 + 3); double v = y / (double)h; for (int x = 0; x < w; x++)
            {
                double u = x / (double)w, fall = 1.12 - .34 * v, side = 1 - .16 * Math.Pow(Math.Max(0, 1 - u / .3), 2); double dx = (u - .42) / .95, dy = v / .8, d = Math.Sqrt(dx * dx + dy * dy), k = Math.Max(0, 1 - d); k = k * k * (3 - 2 * k) * .2 * Light;
                double cr = g.R * fall * side, cg = g.G * fall * side, cb = g.B * fall * side; cr += (lit.R - cr) * k; cg += (lit.G - cg) * k; cb += (lit.B - cb) * k; int i = (y * w + x) * 4; double q = r.NextDouble(); byte Put(double c) => (byte)Math.Clamp(c * alpha + q, 0, 255 * alpha); p[i] = Put(cb); p[i + 1] = Put(cg); p[i + 2] = Put(cr); p[i + 3] = (byte)Math.Round(255 * alpha);
            }
        });
        var b = BitmapSource.Create(w, h, 96, 96, glass ? PixelFormats.Pbgra32 : PixelFormats.Bgr32, null, p, w * 4); b.Freeze(); lock (grounds) { if (grounds.Count > 3) grounds.Clear(); grounds[key] = b; } return b;
    }
}
