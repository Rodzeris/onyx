using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Onyx;

/// <summary>Which files a program takes. Windows shows only the name of a type and not its endings, so they are read out of the name when they stand there, else learnt from what Windows' own list lets through, and kept for the next time.</summary>
sealed class Sieve
{
    readonly string key; readonly HashSet<string> yes = new(StringComparer.OrdinalIgnoreCase), no = new(StringComparer.OrdinalIgnoreCase); readonly HashSet<string>? exact; readonly HashSet<Kind> kinds = new(); public readonly bool All;
    static readonly HashSet<string> all = new(StringComparer.OrdinalIgnoreCase) { "visi failai", "all files", "any file", "everything", "alle dateien", "tous les fichiers", "todos los archivos", "tutti i file", "todos os arquivos", "todos os ficheiros", "alle bestanden", "toate fișierele", "wszystkie pliki", "все файлы", "усі файли", "všechny soubory", "visi faili", "kõik failid", "minden fájl", "alla filer", "alle filer", "kaikki tiedostot", "tüm dosyalar", "すべてのファイル", "모든 파일", "所有文件" };
    static readonly (Kind kind, string words)[] words = [(Kind.Photo, "image picture photo nuotrauk paveiksl vaizdų bild imagen immagin imágen foto изображ картин зображ фото 画像 图片 图像 사진 이미지 obraz obráz kép pilt attēl resim kuva afbeelding imagini"), (Kind.Film, "video vídeo vaizdo įraš film movie видео відео 動画 ビデオ 视频 동영상 비디오"), (Kind.Music, "audio sound music garso muzik аудио музык аудіо オーディオ 音 오디오"), (Kind.Paper, "document dokument documento pdf word документ 文档 ドキュメント 문서"), (Kind.Table, "excel spreadsheet table lentel csv"), (Kind.Pack, "archive archyv zip архив")];
    public Sieve(string exe, string label)
    {
        key = Path.GetFileName(exe).ToLowerInvariant() + "|" + label; var plain = Regex.Replace(label, @"\(.*\)", "").Trim(); var ends = Regex.Matches(label, @"\*\.([^;,\s\)\*]+)").Select(m => "." + m.Groups[1].Value.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase); if (label == "" || label.Contains("*.*") || all.Contains(plain) || plain.Equals(Say.T("Visi failai"), StringComparison.OrdinalIgnoreCase)) { All = true; return; } if (ends.Count > 0) { exact = ends; return; }
        foreach (var (k, w) in words) foreach (var x in w.Split(' ')) if (x is not ("vaizdo" or "įraš") && label.Contains(x, StringComparison.OrdinalIgnoreCase)) kinds.Add(k); if (label.Contains("vaizdo įraš", StringComparison.OrdinalIgnoreCase)) kinds.Add(Kind.Film); /* a type that is called like an ending: PNG, PDF */ if (kinds.Count == 0 && Kind.Of("a." + plain) != Kind.Other) exact = plain.ToLowerInvariant() switch { "jpeg" or "jpg" => [".jpg", ".jpeg"], "tiff" or "tif" => [".tif", ".tiff"], "html" or "htm" => [".htm", ".html"], _ => [ "." + plain ] };
        var d = Kept.Book("picker-types.txt"); string? v; lock (d) d.TryGetValue(key, out v); if (v != null) { var p = v.Split('/'); foreach (var e in p[0].Split(' ', StringSplitOptions.RemoveEmptyEntries)) oldYes.Add(e); if (p.Length > 1) foreach (var e in p[1].Split(' ', StringSplitOptions.RemoveEmptyEntries)) oldNo.Add(e); }
    }
    /* what was so the last time under this name. Only a guess for the first moment: a browser calls the types of every page by one name */ readonly HashSet<string> oldYes = new(StringComparer.OrdinalIgnoreCase), oldNo = new(StringComparer.OrdinalIgnoreCase); public bool Guess = true;
    /// <summary>What Windows' own list lets through and what not.</summary>
    public void Learn(HashSet<string> on, HashSet<string> off)
    {
        if (All || exact != null) return; Guess = false; foreach (var e in on) { yes.Add(e); no.Remove(e); } foreach (var e in off) if (!yes.Contains(e)) no.Add(e); var a = oldYes.Except(no).Union(yes).ToList(); var b = oldNo.Except(yes).Union(no).ToList(); if (oldYes.SetEquals(a) && oldNo.SetEquals(b)) return; var d = Kept.Book("picker-types.txt"); lock (d) { if (d.Count > 400) d.Clear(); d[key] = string.Join(' ', a) + "/" + string.Join(' ', b); } Kept.Write("picker-types.txt");
    }
    static bool Like(HashSet<string> l, Kind k) => l.Any(x => Kind.Of("a" + x) == k);
    public bool Lets(string path)
    {
        if (All) return true; var e = Path.GetExtension(path); if (exact != null) return exact.Contains(e); if (e == "") return kinds.Count == 0 && yes.Count == 0 && no.Count == 0 && (!Guess || oldYes.Count + oldNo.Count == 0); if (yes.Contains(e)) return true; if (no.Contains(e)) return false; if (Guess) { if (oldYes.Contains(e)) return true; if (oldNo.Contains(e)) return false; }
        var k = Kind.Of(path); if (k != Kind.Other && Like(yes, k)) return !Like(no, k) || k == Kind.Photo && yes.Count > 2; if (k != Kind.Other && Like(no, k)) return false; /* nobody has said anything about this one: rather one too many than one that cannot be found */ return kinds.Count == 0 || kinds.Contains(k);
    }
    /// <summary>Is it one of those that are asked for by their name. What was only learnt does not count: it may be of another page.</summary>
    public bool Named(string path) => exact != null ? exact.Contains(Path.GetExtension(path)) : kinds.Contains(Kind.Of(path)); /** can that be said at all */ public bool Names => exact != null || kinds.Count > 0;
    /// <summary>Is anything known about what is wanted.</summary>
    public bool Known => exact != null || kinds.Count > 0 || yes.Count > 0;
    /// <summary>Mostly pictures and films are wanted here.</summary>
    public bool Seen => !All && (exact ?? (yes.Count > 0 ? yes : null)) is { } l ? l.Count(e => Kind.Of("a" + e) is var k && (k == Kind.Photo || k == Kind.Film)) * 2 > l.Count : kinds.Contains(Kind.Photo) || kinds.Contains(Kind.Film);
    /// <summary>The ending such a file gets, when it is known for sure.</summary>
    public string? End => exact is { Count: 1 } ? exact.First() : null;
}

/// <summary>What the window for choosing files asks the discs for. Nothing here runs on the thread of the window.</summary>
static class Finds
{
    static readonly ConcurrentDictionary<string, double> shapes = new();
    /// <summary>The shapes of photos, so that their rows lie right.</summary>
    public static Task Shapes(List<Thing> l, Func<bool> stop) => Task.Run(() => { if (shapes.Count > 30000) shapes.Clear(); Parallel.ForEach(l, new ParallelOptions { MaxDegreeOfParallelism = 5 }, t => { if (stop()) return; var k = t.Path + t.When.Ticks; if (!shapes.TryGetValue(k, out var a)) { a = Images.Dimensions(t.Path) is { } d && d.h > 0 && d.w > 0 ? Math.Clamp(d.w / (double)d.h, .4, 3.2) : 1.4999; shapes[k] = a; } t.Aspect = a; }); });
    static readonly EnumerationOptions quiet = new() { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System };
    static readonly string[] skip = ["node_modules", ".git", "obj", "bin", "AppData", "__pycache__"];
    /** when it came here: a file that was fetched or copied keeps its old date of change */ static DateTime Came(FileSystemInfo i) => i.CreationTime > i.LastWriteTime ? i.CreationTime : i.LastWriteTime;
    /// <summary>The newest files from every place where new ones land, all in one row. Told as they are found.</summary>
    public static List<Thing> Newest(Func<string, bool> lets, Func<string, bool>? first, Func<bool> stop, Action<List<Thing>> tell, int most = 300)
    {
        var until = Environment.TickCount64 + 3500; var line = new Queue<(string dir, int deep)>(); foreach (var p in Browser.Known.Select(k => k.path)) line.Enqueue((p, 0)); foreach (var s in new[] { "OneDrive" }) if (Environment.GetEnvironmentVariable("ONYX_PLACES") == null && Environment.GetEnvironmentVariable(s) is { Length: > 0 } o && Directory.Exists(o)) line.Enqueue((o, 1)); var found = new List<(FileInfo f, DateTime at)>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); int looked = 0, told = 0; long last = Environment.TickCount64;
        /* what is asked for has its place among them, however much else is newer */ IEnumerable<(FileInfo f, DateTime at)> Best() { var l = found.OrderByDescending(x => x.at); if (first == null) return l.Take(most); var a = l.Where(x => first(x.f.FullName)).Take(most * 2 / 3).ToList(); return a.Concat(l.Where(x => !first(x.f.FullName)).Take(most - a.Count)); }
        List<Thing> Made() => Best().Select(x => { var t = Browser.Make(x.f); t.When = x.at; t.Note = Browser.NameOf(Path.GetDirectoryName(x.f.FullName)!); return t; }).ToList();
        while (line.Count > 0 && !stop() && Environment.TickCount64 < until && looked < 60000)
        {
            var (dir, deep) = line.Dequeue(); if (!seen.Add(dir.TrimEnd('\\'))) continue; try { foreach (var i in new DirectoryInfo(dir).EnumerateFileSystemInfos("*", quiet)) { looked++; if (i is DirectoryInfo) { if (deep < 4 && !skip.Contains(i.Name, StringComparer.OrdinalIgnoreCase) && (i.Attributes & FileAttributes.ReparsePoint) == 0) line.Enqueue((i.FullName, deep + 1)); } else if (lets(i.FullName)) found.Add(((FileInfo)i, Came(i))); } } catch { }
            if (found.Count > told && deep > 0 && Environment.TickCount64 - last > 350) { told = found.Count; last = Environment.TickCount64; tell(Made()); }
        }
        return Made();
    }
    /// <summary>What carries this in its name, in this folder and below it.</summary>
    public static List<Thing> Below(IEnumerable<string> roots, string q, Func<string, bool> lets, bool folders, Func<bool> stop, Action<List<Thing>> tell)
    {
        List<Thing> found = []; var first = roots.Select(r => r.TrimEnd('\\')).ToHashSet(StringComparer.OrdinalIgnoreCase); void Told(List<Thing> l) { found = l; tell(l); }
        Seek.Gather(roots.ToList(), new Quest(q), () => !stop(), h => { if (h.What is DirectoryInfo ? !folders : !lets(h.What.FullName)) return null; var up = Path.GetDirectoryName(h.What.FullName)!; var t = Browser.Make(h.What); if (!first.Contains(up.TrimEnd('\\'))) t.Note = Browser.NameOf(up); return t; }, Told); return found;
    }
}

/// <summary>What lies on the clipboard, as files: a copied file, a path, or a copied picture that is laid down as a file first.</summary>
static class Pasted
{
    [DllImport("user32")] static extern bool OpenClipboard(IntPtr h); [DllImport("user32")] static extern bool CloseClipboard(); [DllImport("user32")] static extern IntPtr GetClipboardData(uint f); [DllImport("user32")] static extern bool IsClipboardFormatAvailable(uint f); [DllImport("user32", CharSet = CharSet.Unicode)] static extern uint RegisterClipboardFormatW(string n);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern uint DragQueryFileW(IntPtr d, uint i, System.Text.StringBuilder? s, uint n); [DllImport("kernel32")] static extern IntPtr GlobalLock(IntPtr h); [DllImport("kernel32")] static extern bool GlobalUnlock(IntPtr h); [DllImport("kernel32")] static extern nuint GlobalSize(IntPtr h);
    static readonly uint png = RegisterClipboardFormatW("PNG"); public static bool Files => IsClipboardFormatAvailable(15); public static bool Picture => IsClipboardFormatAvailable(png) || IsClipboardFormatAvailable(8) || IsClipboardFormatAvailable(17);
    static byte[]? Bytes(uint f) { var h = GetClipboardData(f); if (h == IntPtr.Zero) return null; var p = GlobalLock(h); if (p == IntPtr.Zero) return null; try { long n = (long)GlobalSize(h); if (n is < 8 or > 400 << 20) return null; var b = new byte[n]; Marshal.Copy(p, b, 0, b.Length); return b; } finally { GlobalUnlock(h); } }
    static readonly string Home = Path.Combine(Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"), "pasted");
    /// <summary>The files, or one made from the picture, or the words. Not on the window's thread.</summary>
    public static (string[] files, string? words) Take()
    {
        byte[]? sheet = null; bool ready = false; string? words = null; var l = new List<string>(); for (int i = 0; ; i++) { if (OpenClipboard(IntPtr.Zero)) break; if (i > 30) return ([], null); Thread.Sleep(25); }
        try
        {
            var d = Files ? GetClipboardData(15) : IntPtr.Zero; if (d != IntPtr.Zero) { uint n = DragQueryFileW(d, uint.MaxValue, null, 0); for (uint i = 0; i < n; i++) { var s = new System.Text.StringBuilder((int)DragQueryFileW(d, i, null, 0) + 1); DragQueryFileW(d, i, s, (uint)s.Capacity); l.Add(s.ToString()); } return (l.ToArray(), null); }
            if (IsClipboardFormatAvailable(png)) { sheet = Bytes(png); ready = sheet != null; } if (sheet == null && Picture) sheet = Bytes(8) ?? Bytes(17); if (sheet == null && IsClipboardFormatAvailable(13) && Bytes(13) is { } t) { words = System.Text.Encoding.Unicode.GetString(t); int z = words.IndexOf('\0'); if (z >= 0) words = words[..z]; }
        }
        finally { CloseClipboard(); }
        if (sheet == null) return ([], words); try
        {
            Directory.CreateDirectory(Home); /* what was pasted long ago is not kept */ foreach (var old in new DirectoryInfo(Home).EnumerateFiles("*.png")) if (DateTime.Now - old.LastWriteTime > TimeSpan.FromDays(3)) try { old.Delete(); } catch { }
            var to = Path.Combine(Home, Say.F("Nukopijuotas {0}", DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss")) + ".png"); foreach (var c in Path.GetInvalidFileNameChars()) if (Path.GetFileName(to).Contains(c)) to = Path.Combine(Home, Path.GetFileName(to).Replace(c, ' ')); if (ready) { File.WriteAllBytes(to, sheet); return ([to], null); }
            /* a plain bitmap has everything but the head of its file */ int head = BitConverter.ToInt32(sheet, 0), bits = BitConverter.ToInt16(sheet, 14), how = BitConverter.ToInt32(sheet, 16), used = BitConverter.ToInt32(sheet, 32), at = 14 + head + (bits <= 8 ? (used == 0 ? 1 << bits : used) * 4 : 0) + (how == 3 && head == 40 ? 12 : 0); var file = new byte[sheet.Length + 14]; file[0] = (byte)'B'; file[1] = (byte)'M'; BitConverter.GetBytes(file.Length).CopyTo(file, 2); BitConverter.GetBytes(at).CopyTo(file, 10); sheet.CopyTo(file, 14);
            using var m = new MemoryStream(file); BitmapSource f = BitmapDecoder.Create(m, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0]; if (f.Format.BitsPerPixel == 32) f = new FormatConvertedBitmap(f, System.Windows.Media.PixelFormats.Bgr32, null, 0); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(f)); using (var o = File.Create(to)) e.Save(o); return ([to], null);
        }
        catch (Exception x) { App.Note(x); return ([], null); }
    }
}
