using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Onyx;

public static class Images
{
    /// <summary>Room for the points of one picture, clean, and given back at once. As an array of our own, a megabyte or two for every one, it made the whole program stand still again and again while they were swept away.</summary>
    internal unsafe readonly struct Points(int n) : IDisposable { public readonly byte* At = (byte*)NativeMemory.AllocZeroed((nuint)n); public void Dispose() => NativeMemory.Free(At); }
    /// <summary>A Windows bitmap as a picture for WPF. `owned`: it is ours to delete.</summary>
    public static unsafe BitmapSource? FromHandle(IntPtr h, bool owned)
    {
        if (h.ToInt64() is >= -1 and < 32) return null;
        try
        {
            if (Native.GetObject(h, Marshal.SizeOf<Native.Bitmap>(), out var b) == 0 || b.Width <= 0 || b.Height == 0) return null; int w = b.Width, t = Math.Abs(b.Height), all = checked(w * t * 4); using var room = new Points(all); byte* px = room.At;
            var info = new Native.BitmapInfo { Size = 40, Width = w, Height = -t, Planes = 1, Bits = 32 }; var dc = Native.GetDC(IntPtr.Zero); Native.GetDIBits(dc, h, 0, (uint)t, (IntPtr)px, ref info, 0); Native.ReleaseDC(IntPtr.Zero, dc);
            bool any = false; for (int i = 3; i < all; i += 4) if (px[i] != 0) { any = true; break; } bool bare = false; if (!any) for (int i = 3; i < all; i += 4) px[i] = 255; /* thumbnails come with their colours as they are, icons with the clearness already in them: a colour stronger than its cover tells which */ else for (int i = 0; i < all; i += 4) if (px[i] > px[i + 3] || px[i + 1] > px[i + 3] || px[i + 2] > px[i + 3]) { bare = true; break; }
            var s = BitmapSource.Create(w, t, 96, 96, bare ? PixelFormats.Bgra32 : PixelFormats.Pbgra32, null, (IntPtr)px, all, w * 4); s.Freeze(); return s;
        }
        catch { return null; }
        finally { if (owned) Native.DeleteObject(h); }
    }
    static readonly HashSet<string> Photo = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".heic", ".heif", ".avif", ".jxl", ".psd", ".psb", ".cr2", ".cr3", ".nef", ".arw", ".dng", ".raf", ".orf", ".rw2", ".jfif" }, Film = new(StringComparer.OrdinalIgnoreCase) { ".mp4", ".mov", ".mkv", ".avi", ".webm", ".m4v", ".wmv" };
    public static bool IsPhoto(string p) => Photo.Contains(Path.GetExtension(p));
    public static bool IsFilm(string p) => Film.Contains(Path.GetExtension(p));

    /// <summary>What Windows shows for a file: `only` 1 = just the icon, 2 = just the picture, 3 = just the picture and only when it is ready, 0 = whichever there is.</summary>
    /// <summary>What a photo or a film shows, never the sign of the program that opens it. A sign itself (.ico) has no other picture.</summary>
    public static BitmapSource? Seen(string path, int size, /** a copy that lies here only for this moment */ bool passing = false)
    {
        var e = Path.GetExtension(path); if (passing) return Plain.Contains(e) && Own(path, size) is { } now ? now : Thumb(path, size, 2); if (!Plain.Contains(e) || Away(path)) return Thumb(path, size, 2); /* Windows also hands out a smaller one that happens to be ready: that would be stretched and never asked for again */ if (Thumb(path, size, 3) is { } had && Math.Max(had.PixelWidth, had.PixelHeight) >= size) return had;
        /* Windows makes them one after another, however many of us ask: we make it ourselves, and let it make its own when there is time */ long at = Environment.TickCount64; if (Own(path, size) is not { } b) return Thumb(path, size, 2); if (Environment.TickCount64 - at > 60) Aside.Spare(() => Thumb(path, size, 2)); return b;
    }
    static readonly HashSet<string> Plain = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".gif", ".tif", ".tiff", ".webp" };
    /// <summary>A photo made as small as it is needed, the way it was held. The file is free again when this returns.</summary>
    public static BitmapSource? Own(string path, int size)
    {
        try
        {
            using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16); if (s.Length is 0 or > 300 << 20) return null; if (Reader.Read(s.SafeFileHandle, size) is { pic: { } quick } r) return r.turn is > 1 and < 9 ? Solid(Held(quick, r.turn)) : quick; s.Position = 0; var f = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; int w = f.PixelWidth, h = f.PixelHeight, turn = 1; try { if (f.Metadata is BitmapMetadata m && m.GetQuery("System.Photo.Orientation") is ushort o) turn = o; } catch { }
            s.Position = 0; var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; if (Math.Max(w, h) > size) { if (w >= h) i.DecodePixelWidth = size; else i.DecodePixelHeight = size; } i.StreamSource = s; i.EndInit(); BitmapSource b = i;
            return Solid(turn is > 1 and < 9 ? Held(b, turn) : b);
        }
        catch { return null; }
    }
    /** the way it was held */ static BitmapSource Held(BitmapSource b, int turn) { var x = Matrix.Identity; x.Rotate(turn is 3 ? 180 : turn is 5 or 6 ? 90 : turn is 7 or 8 ? 270 : 0); if (turn is 2 or 5 or 7) x.Scale(-1, 1); if (turn == 4) x.Scale(1, -1); b = new TransformedBitmap(b, new MatrixTransform(new Matrix(Math.Round(x.M11), Math.Round(x.M12), Math.Round(x.M21), Math.Round(x.M22), 0, 0))); return b; }
    /** its points alone, bound to no file */ static unsafe BitmapSource Solid(BitmapSource b)
    {
        if (b.Format != PixelFormats.Pbgra32) b = new FormatConvertedBitmap(b, PixelFormats.Pbgra32, null, 0); int bw = b.PixelWidth, bh = b.PixelHeight, all = checked(bw * bh * 4); using var px = new Points(all); b.CopyPixels(new System.Windows.Int32Rect(0, 0, bw, bh), (IntPtr)px.At, all, bw * 4); var made = BitmapSource.Create(bw, bh, 96, 96, PixelFormats.Pbgra32, null, (IntPtr)px.At, all, bw * 4); made.Freeze(); return made;
    }
    [ThreadStatic] static Shell.Kin? kin;
    public static BitmapSource? Thumb(string path, int size, int only = 0)
    {
        try { var f = (IShellItemImageFactory)(kin ??= new()).Item(path); uint flags = only == 1 ? 0x4u : only == 2 ? 0x8u : only == 3 ? 0x18u : 0u; var b = f.GetImage(new SIZE { W = size, H = size }, flags | 0x1, out var h) == 0 ? FromHandle(h, true) : null; return b != null && size >= 96 && only < 2 && Kind.Of(path) == Kind.App ? Bare(b) : b; } catch { return null; }
    }
    /// <summary>The icon alone: without the empty room round it, and without the frame Windows draws when a program has only a small one.</summary>
    static BitmapSource Bare(BitmapSource s)
    {
        try
        {
            int w = s.PixelWidth, h = s.PixelHeight; var p = new byte[w * h * 4]; s.CopyPixels(p, w * 4, 0); bool Full(int x, int y) => p[(y * w + x) * 4 + 3] > 24; int l = 0, t = 0, r = w - 1, b = h - 1; bool Trim() { bool Col(int x) { for (int y = t; y <= b; y++) if (Full(x, y)) return true; return false; } bool Line(int y) { for (int x = l; x <= r; x++) if (Full(x, y)) return true; return false; } while (l < r && !Col(l)) l++; while (r > l && !Col(r)) r--; while (t < b && !Line(t)) t++; while (b > t && !Line(b)) b--; return r - l > 6 && b - t > 6; }
            if (!Trim()) return s; int on = 0, all = 0, inner = 0, some = 0; for (int x = l; x <= r; x++) { all += 2; if (Full(x, t)) on++; if (Full(x, b)) on++; } for (int y = t; y <= b; y++) { all += 2; if (Full(l, y)) on++; if (Full(r, y)) on++; } int q = Math.Max(5, (r - l) / 32); for (int x = l + q; x <= r - q; x++) { some += 2; if (Full(x, t + q)) inner++; if (Full(x, b - q)) inner++; }
            if (on > all * .94 && inner < some * .12) { l += q; r -= q; t += q; b -= q; if (!Trim()) return s; } if (l == 0 && t == 0 && r == w - 1 && b == h - 1) return s; var c = new CroppedBitmap(s, new System.Windows.Int32Rect(l, t, r - l + 1, b - t + 1)); var o = new WriteableBitmap(c); o.Freeze(); return o;
        }
        catch { return s; }
    }
    /// <summary>It lies only in the cloud (OneDrive and others): reading it would bring all of it here, so it is not touched before somebody opens it.</summary>
    public static bool Away(FileSystemInfo i) => Away(i.Attributes); public static bool Away(FileAttributes a) => ((int)a & (0x400000 | 0x40000 | 0x1000)) != 0;
    public static bool Away(string path) { try { return ((int)File.GetAttributes(path) & (0x400000 | 0x40000 | 0x1000)) != 0; } catch { return false; } }
    /// <summary>Width and height as the picture is seen, read from the file's first bytes.</summary>
    public static (int w, int h)? Dimensions(string path)
    {
        try
        {
            using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16); if (Path.GetExtension(path).ToLowerInvariant() is not (".psd" or ".psb")) { if (Reader.Read(s.SafeFileHandle, 0) is { } r) return r.turn >= 5 ? (r.h, r.w) : (r.w, r.h); s.Position = 0; } return Dimensions(s, path);
        }
        catch { return null; }
    }
    public static (int w, int h)? Dimensions(Stream s, string name)
    {
        try
        {
            var e = Path.GetExtension(name).ToLowerInvariant();
            if (e is ".psd" or ".psb") { var b = new byte[26]; s.ReadExactly(b); return ((b[18] << 24) | (b[19] << 16) | (b[20] << 8) | b[21], (b[14] << 24) | (b[15] << 16) | (b[16] << 8) | b[17]); }
            var f = BitmapDecoder.Create(s, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; int w = f.PixelWidth, h = f.PixelHeight;
            try { if (f.Metadata is BitmapMetadata m && m.GetQuery("System.Photo.Orientation") is ushort o && o >= 5) (w, h) = (h, w); } catch { } return (w, h);
        }
        catch { return null; }
    }
    /// <summary>A black drawing without a background cannot be seen on a dark window.</summary>
    public static bool DarkOnNothing(BitmapSource s)
    {
        try { BitmapSource t = new TransformedBitmap(s, new ScaleTransform(32.0 / s.PixelWidth, 32.0 / s.PixelHeight)); t = new FormatConvertedBitmap(t, PixelFormats.Bgra32, null, 0); var p = new byte[t.PixelWidth * t.PixelHeight * 4]; t.CopyPixels(p, t.PixelWidth * 4, 0); double lum = 0, n = 0; int empty = 0; for (int i = 0; i < p.Length; i += 4) { if (p[i + 3] < 30) { empty++; continue; } double k = p[i + 3]; lum += (p[i] * .11 + p[i + 1] * .59 + p[i + 2] * .3) * k; n += k; } return n > 0 && empty > p.Length / 4 * .2 && lum / n < 70; } catch { return false; }
    }
    /// <summary>Only the light of a picture: twelve colours of it, flowing into each other. Nothing in it can be known again.</summary>
    public static BitmapSource? Veil(BitmapSource s)
    {
        try
        {
            const int cw = 4, ch = 3, w = 256, h = 192; BitmapSource t = new TransformedBitmap(s, new ScaleTransform(24.0 / s.PixelWidth, 24.0 / s.PixelHeight)); t = new FormatConvertedBitmap(t, PixelFormats.Bgra32, null, 0); int tw = t.PixelWidth, th = t.PixelHeight; var p = new byte[tw * th * 4]; t.CopyPixels(p, tw * 4, 0); var sum = new double[cw * ch, 4]; for (int y = 0; y < th; y++) for (int x = 0; x < tw; x++) { int i = (y * tw + x) * 4, c = Math.Min(ch - 1, y * ch / th) * cw + Math.Min(cw - 1, x * cw / tw); for (int k = 0; k < 3; k++) sum[c, k] += p[i + k] * (p[i + 3] / 255.0); sum[c, 3]++; }
            /* a dark picture is brought up and a glaring one down, and its colours a little out */ double most = 1; for (int c = 0; c < cw * ch; c++) { double n = Math.Max(1, sum[c, 3]); for (int k = 0; k < 3; k++) sum[c, k] /= n; most = Math.Max(most, sum[c, 0] * .11 + sum[c, 1] * .59 + sum[c, 2] * .3); } double gain = Math.Clamp(135 / most, .7, 2.6); for (int c = 0; c < cw * ch; c++) { double l = sum[c, 0] * .11 + sum[c, 1] * .59 + sum[c, 2] * .3; for (int k = 0; k < 3; k++) sum[c, k] = Math.Max(0, (l + (sum[c, k] - l) * 1.35) * gain + 10); }
            /* no edge anywhere: every point takes from three of them each way; and a grain finer than one step of colour */ static double[,] Shares(int n, int of) { var o = new double[n, of]; for (int i = 0; i < n; i++) { double at = (i + .5) / n * of - .5; int m = (int)Math.Round(at); double f = at - m; double[] q = [.5 * (.5 - f) * (.5 - f), .75 - f * f, .5 * (.5 + f) * (.5 + f)]; for (int k = 0; k < 3; k++) o[i, Math.Clamp(m + k - 1, 0, of - 1)] += q[k]; } return o; }
            var sx = Shares(w, cw); var sy = Shares(h, ch); var grain = new Random(5); var o = new byte[w * h * 4]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { double dust = grain.NextDouble(); for (int k = 0; k < 3; k++) { double v = 0; for (int j = 0; j < ch; j++) if (sy[y, j] > 0) for (int i = 0; i < cw; i++) v += sum[j * cw + i, k] * sx[x, i] * sy[y, j]; o[(y * w + x) * 4 + k] = (byte)Math.Clamp(v + dust, 0, 255); } o[(y * w + x) * 4 + 3] = 255; }
            var r = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, o, w * 4); r.Freeze(); return r;
        }
        catch { return null; }
    }
    /// <summary>The colour a picture is remembered by: its strongest hue, not the grey average.</summary>
    public static Color? Tone(BitmapSource s)
    {
        try
        {
            BitmapSource t = new TransformedBitmap(s, new ScaleTransform(24.0 / s.PixelWidth, 24.0 / s.PixelHeight)); t = new FormatConvertedBitmap(t, PixelFormats.Bgra32, null, 0); int w = t.PixelWidth, h = t.PixelHeight; var p = new byte[w * h * 4]; t.CopyPixels(p, w * 4, 0);
            double r = 0, g = 0, b = 0, n = 0; for (int i = 0; i < p.Length; i += 4) { double mx = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])), mn = Math.Min(p[i], Math.Min(p[i + 1], p[i + 2])), k = (mx - mn) / 255 * (p[i + 3] / 255.0) + 0.004; b += p[i] * k; g += p[i + 1] * k; r += p[i + 2] * k; n += k; }
            return Color.FromRgb((byte)(r / n), (byte)(g / n), (byte)(b / n));
        }
        catch { return null; }
    }
}

/// <summary>Our own signs for folders and discs, read once from where the bar keeps them. Without them the window draws its own.</summary>
public static class Signs
{
    static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx", "icons"); static readonly Dictionary<(string, bool), BitmapSource?> kept = new(); static readonly Dictionary<string, string> places = Places();
    static Dictionary<string, string> Places()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); void Add(string? p, string sign) { if (!string.IsNullOrEmpty(p)) d[p.TrimEnd('\\')] = sign; }
        Add(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "home"); Add(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "desktop"); Add(Native.Downloads, "downloads"); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "documents"); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "pictures"); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), "music"); Add(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "videos"); return d;
    }
    public static string For(string path) => places.GetValueOrDefault(path.TrimEnd('\\'), "folder");
    static readonly Dictionary<string, uint> tones = new() { ["home"] = 0x8B95A8, ["desktop"] = 0x5AA0F2, ["downloads"] = 0x3DBE8B, ["documents"] = 0x6F8DF5, ["pictures"] = 0xE8609F, ["music"] = 0xEE5A6B, ["videos"] = 0xF0894A };
    public static Color? ToneFor(string path) => tones.TryGetValue(For(path), out var c) ? Kind.Hex(c) : null; static readonly Dictionary<(string, Color, bool), BitmapSource?> tinted = new(); static readonly object one = new();
    /// <summary>The same sign in another colour: what is coloured in it turns, its light, shade and white paper stay.</summary>
    public static BitmapSource? Tinted(string name, Color c, bool big = false) { lock (one) return Turned(name, c, big); }
    static BitmapSource? Turned(string name, Color c, bool big)
    {
        if (tinted.TryGetValue((name, c, big), out var b)) return b; if (Get(name, big) is not { } s) return null; if (tinted.Count > 60) tinted.Clear();
        var f = new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0); int w = f.PixelWidth, h = f.PixelHeight; var p = new byte[w * h * 4]; f.CopyPixels(p, w * 4, 0); double tl = (c.R * .3 + c.G * .59 + c.B * .11) / 255, r = c.R / 255.0, g = c.G / 255.0, l = c.B / 255.0;
        for (int i = 0; i < p.Length; i += 4) { if (p[i + 3] == 0) continue; double B = p[i] / 255.0, G = p[i + 1] / 255.0, R = p[i + 2] / 255.0, mx = Math.Max(R, Math.Max(G, B)), mn = Math.Min(R, Math.Min(G, B)), sat = mx <= 0 ? 0 : (mx - mn) / mx, k = Math.Clamp((sat - .06) / .16, 0, 1); if (k <= 0) continue; double y = Math.Min(1, (R * .3 + G * .59 + B * .11) * 1.06); double T(double t) => y <= tl ? t * y / tl : t + (1 - t) * (y - tl) / (1 - tl); p[i] = (byte)Math.Round(255 * (B + (T(l) - B) * k)); p[i + 1] = (byte)Math.Round(255 * (G + (T(g) - G) * k)); p[i + 2] = (byte)Math.Round(255 * (R + (T(r) - R) * k)); }
        b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, p, w * 4); b.Freeze(); return tinted[(name, c, big)] = b;
    }
    public static void Forget() { lock (one) { kept.Clear(); tinted.Clear(); } }
    /// <summary>256 points are enough for almost every place; `big` = all 512 of them.</summary>
    public static BitmapSource? Get(string name, bool big = false) { lock (one) return Taken(name, big); }
    static BitmapSource? Taken(string name, bool big)
    {
        if (kept.TryGetValue((name, big), out var b)) return b; if (name is "bin" or "binfull" or "pc") return kept[(name, big)] = Emblem.Solid(name, big ? 512 : 256); try { var f = Path.Combine(Home, name + "@2.png"); if (!File.Exists(f)) f = Path.Combine(Home, name + ".png"); if (File.Exists(f)) { var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; if (!big) i.DecodePixelWidth = 256; i.UriSource = new Uri(f); i.EndInit(); i.Freeze(); b = i; } } catch (Exception x) { App.Note(x); }
        return kept[(name, big)] = b;
    }
}

/// <summary>Work done aside, newest wish first, by threads that Windows allows to ask for thumbnails.</summary>
public static class Aside
{
    static readonly List<(object? who, Action what)> wishes = new(); static readonly SemaphoreSlim bell = new(0); static bool begun;
    public static void Do(Action a, object? who = null, bool late = false)
    {
        lock (wishes) { /* the newest wish is the first to be met; what may wait lies under all the others */ if (late) wishes.Insert(0, (who, a)); else wishes.Add((who, a)); /* below the others they would get nothing at all while other programs are busy; half of the processor stays for whoever draws */ if (!begun) { begun = true; for (int i = 0, n = Math.Clamp(Environment.ProcessorCount / 2, 2, 6); i < n; i++) { var t = new Thread(Loop) { IsBackground = true, Name = "pictures", Priority = Environment.ProcessorCount > 4 ? ThreadPriority.Normal : ThreadPriority.BelowNormal }; t.SetApartmentState(ApartmentState.STA); t.Start(); } } } bell.Release();
    }
    public static void Clear(object who) { lock (wishes) wishes.RemoveAll(w => w.who == who); }
    /* ---- what nobody waits for: one after another, when nothing else wants the processor, and not from the battery ---- */
    static readonly Queue<Action> spare = new(); static bool idle; public static void Forget() { lock (spare) spare.Clear(); }
    public static void Spare(Action a)
    {
        if (Weak.Light == 2 || System.Windows.SystemParameters.PowerLineStatus == System.Windows.PowerLineStatus.Offline) return; lock (spare) { if (spare.Count > 300) return; spare.Enqueue(a); if (idle) return; idle = true; } var t = new Thread(() => { Thread.Sleep(3000); while (true) { Action w; lock (spare) { if (spare.Count == 0) { idle = false; return; } w = spare.Dequeue(); } try { w(); } catch { } } }) { IsBackground = true, Name = "spare", Priority = ThreadPriority.Lowest }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }
    static void Loop() { while (true) { bell.Wait(); Action? a = null; lock (wishes) if (wishes.Count > 0) { a = wishes[^1].what; wishes.RemoveAt(wishes.Count - 1); } try { a?.Invoke(); } catch { } } }
}
