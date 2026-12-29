using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Media;
using Application_ = System.Windows.Application;

namespace Onyx;

/// <summary>What sort of thing a file is: each sort has its own colour and sign, the same everywhere.</summary>
public sealed class Kind
{
    public readonly string Name, Glyph; public readonly Color Tone; readonly string[] ends;
    Kind(string name, string glyph, uint tone, string ends) { Name = name; Glyph = glyph; Tone = Hex(tone); this.ends = ends.Split(' ', StringSplitOptions.RemoveEmptyEntries); }
    public static Color Hex(uint c) => Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c);
    public static readonly Kind Photo = new(Say.T("Nuotraukos"), "\uE8B9", 0xE8609F, "jpg jpeg png webp gif bmp tif tiff heic heif avif jxl psd psb cr2 cr3 nef arw dng raf orf rw2 jfif svg"),
        Film = new(Say.T("Vaizdo įrašai"), "\uE714", 0xF0894A, "mp4 mov mkv avi webm m4v wmv mts m2ts mpg mpeg flv 3gp"),
        Music = new(Say.T("Muzika"), "\uE8D6", 0xEE5A6B, "mp3 flac wav m4a aac ogg opus wma aif aiff mid"),
        Paper = new(Say.T("Dokumentai"), "\uE8A5", 0x4F93F0, "pdf doc docx odt rtf txt md log epub ppt pptx odp pages tex srt vtt"),
        Table = new(Say.T("Lentelės"), "\uE80A", 0x37B584, "xls xlsx ods csv tsv numbers"),
        Code = new(Say.T("Kodas"), "\uE943", 0x8C7BF2, "js mjs cjs ts tsx jsx py cs cpp c h hpp hlsl glsl java kt swift go rs php rb lua sh bat ps1 psm1 html htm css scss less json jsonl xml yml yaml toml ini cfg conf sql dart vue svelte gradle csproj sln props env gitignore map lock"),
        Pack = new(Say.T("Archyvai"), "\uF012", 0xD5A53C, "zip rar 7z tar gz bz2 xz zst cab iso apk aab ccx"),
        App = new(Say.T("Programos"), "\uECAA", 0x36B3C9, "exe msi lnk url appx msix dll sys com scr ico cur"),
        Font = new(Say.T("Šriftai"), "\uE8D2", 0xB4889E, "ttf otf woff woff2 ttc"),
        Folder = new(Say.T("Aplankai"), "\uE8B7", 0x8B95A8, ""), Other = new(Say.T("Kiti"), "\uE7C3", 0x8D8896, "");
    static readonly Dictionary<string, Kind> by = new Kind[] { Photo, Film, Music, Paper, Table, Code, Pack, App, Font }.SelectMany(k => k.ends.Select(e => (e, k))).ToDictionary(x => x.e, x => x.k, StringComparer.OrdinalIgnoreCase);
    public static Kind Of(string path) => by.GetValueOrDefault(Path.GetExtension(path).TrimStart('.'), Other);
    public static readonly Kind[] All = [Folder, Photo, Film, Music, Paper, Table, Code, Pack, App, Font, Other];
    /// <summary>The colour of one file: a few are known by a colour of their own.</summary>
    public static Color ToneOf(string path) => Path.GetExtension(path).ToLowerInvariant() switch { ".pdf" => Hex(0xE5484D), ".psd" or ".psb" => Hex(0x31A8FF), ".ppt" or ".pptx" => Hex(0xE0683C), ".svg" => Hex(0xF0A33C), ".html" or ".htm" => Hex(0xE8703A), ".css" or ".scss" => Hex(0x4A8FE8), ".js" or ".mjs" or ".cjs" => Hex(0xD9B93A), ".ts" or ".tsx" => Hex(0x4C8FD6), ".py" => Hex(0x5B9BD5), ".json" => Hex(0x9AA35A), _ => Of(path).Tone };
    public static bool HasWords(string path) => Of(path) is var k && (!Path.GetFileName(path).StartsWith('.') && Path.GetExtension(path).ToLowerInvariant() is not (".env" or ".conf" or ".cfg" or ".ini" or ".toml" or ".log" or ".sql" or ".json" or ".jsonl" or ".xml" or ".yml" or ".yaml" or ".map" or ".lock") && k == Code && !Private(path));
    /* words are shown only from code: notes and tables can hold what nobody else should read off the screen */
    static bool Private(string path) { var n = Path.GetFileName(path).ToLowerInvariant(); foreach (var w in new[] { "slapt", "pass", "secret", "token", "key", "login", "cred", "wallet", "parol", "парол", "пароль", "contras", "senha", "geheim", "kennwort", "hasł", "haslo", "heslo", "lozink" }) if (n.Contains(w)) return true; return false; }
    /* ours open these; what the person works on in other programs (PSD, camera files) is left to them */
    static readonly HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp", ".tif", ".tiff", ".heic", ".heif", ".avif", ".jxl", ".jfif" };
    static readonly string root = Root(); static string Root() { var d = AppContext.BaseDirectory; while (d != null) { if (new[] { "bar", "view", "wall", "play" }.Any(n => Spots(d, n, $"onyx-{n}.exe").Any(File.Exists))) return d; d = Path.GetDirectoryName(d.TrimEnd('\\')); } return ""; }
    static string[] Spots(string root, string dir, string name) => [Path.Combine(root, dir, name), Path.Combine(root, dir, "out", name), Path.Combine(root, name)]; static string? Exe(string dir, string name) => root == "" ? null : Spots(root, dir, name).FirstOrDefault(File.Exists);
    public static string? Viewer => Exe("view", "onyx-view.exe"); public static string? Player => Exe("play", "onyx-play.exe"); public static string? Bar => Exe("bar", "onyx-bar.exe"); public static string? Wall => Exe("wall", "onyx-wall.exe");
    /// <summary>Which of our own programs opens this file, if any.</summary>
    public static string? Ours(string path) => seen.Contains(Path.GetExtension(path)) ? Viewer : Of(path) == Film || Of(path) == Music ? Player : null;
    public static bool Open(string path) { if (Ours(path) is not { } exe) return false; /* only who had the last click may let another window come to the front */ Native.AllowSetForegroundWindow(-1); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(exe, $"\"{path}\"") { UseShellExecute = false }); return true; }
}

/// <summary>What the person has chosen for the window, kept in small files next to our settings.</summary>
public static class Kept
{
    static readonly string Home = Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"); static readonly Dictionary<string, Dictionary<string, string>> files = new(); /* asked from several threads: one after another. The desktop's own book is read and written by its thread alone */ static readonly object one = new();
    static Dictionary<string, string> Of(string file) { lock (one) { if (files.TryGetValue(file, out var d)) return d; d = new(StringComparer.OrdinalIgnoreCase); try { foreach (var l in File.ReadAllLines(Path.Combine(Home, file))) { int i = l.IndexOf('\t'); if (i > 0) d[l[..i]] = l[(i + 1)..]; } } catch { } return files[file] = d; } }
    static void Save(string file) { lock (one) try { Directory.CreateDirectory(Home); var to = Path.Combine(Home, file); /* never half a file, whatever happens in between */ File.WriteAllLines(to + ".new", Of(file).Select(p => p.Key + "\t" + p.Value)); File.Move(to + ".new", to, true); } catch (Exception x) { App.Note(x); } }
    public static Dictionary<string, string> Book(string file) => Of(file); public static void Write(string file) => Save(file);
    public static string Get(string key, string other = "") { lock (one) return Of("window.txt").GetValueOrDefault(key, other); }
    public static void Set(string key, string v) { lock (one) { Of("window.txt")[key] = v; Save("window.txt"); } }
    static System.Windows.Threading.DispatcherTimer? late; public static void Flush() { if (late?.IsEnabled == true) { late.Stop(); Save("window.txt"); } }
    /// <summary>For what changes many times a second while it is dragged: written once the hand rests.</summary>
    public static void Later(string key, string v) { lock (one) Of("window.txt")[key] = v; if (late == null) { late = new() { Interval = TimeSpan.FromMilliseconds(500) }; late.Tick += (_, _) => { late!.Stop(); Save("window.txt"); }; } late.Stop(); late.Start(); }
    public static Color? Tone(string folder) { string? v; lock (one) if (!Of("tones.txt").TryGetValue(folder.TrimEnd('\\'), out v)) return null; return uint.TryParse(v, System.Globalization.NumberStyles.HexNumber, null, out var c) ? Kind.Hex(c) : null; }
    public static void Tone(string folder, Color? c) { lock (one) { if (c is { } v) Of("tones.txt")[folder.TrimEnd('\\')] = $"{v.R:X2}{v.G:X2}{v.B:X2}"; else Of("tones.txt").Remove(folder.TrimEnd('\\')); Save("tones.txt"); } }
    /* whether they are there is looked up aside: a drive that is gone must not hold the window up */ static HashSet<string> lost = new(StringComparer.OrdinalIgnoreCase); public static IReadOnlyList<string> Pins { get { lock (one) return Of("folders.txt").Keys.Where(p => !lost.Contains(p)).ToList(); } } internal static string[] AllPins { get { lock (one) return Of("folders.txt").Keys.ToArray(); } } internal static bool Lost(HashSet<string> l) { bool other = !l.SetEquals(lost); lost = l; return other; }
    /// <summary>A folder or file has another name now: what was chosen for it goes with it.</summary>
    public static void Moved(string from, string to)
    {
        if (Application_.Current is { } a && !a.Dispatcher.CheckAccess()) { a.Dispatcher.BeginInvoke(() => Moved(from, to)); return; } from = from.TrimEnd('\\'); to = to.TrimEnd('\\'); foreach (var f in new[] { "tones.txt", "folders.txt", "desk.txt" }) { bool any = false; lock (one) { var d = Of(f); foreach (var k in d.Keys.Where(k => k.Equals(from, StringComparison.OrdinalIgnoreCase) || k.StartsWith(from + "\\", StringComparison.OrdinalIgnoreCase)).ToArray()) { var v = d[k]; d.Remove(k); d[to + k[from.Length..]] = v; any = true; } if (any) Save(f); } if (any && f == "folders.txt") News.Tell(Changed); }
    } public static bool Pinned(string p) { lock (one) return Of("folders.txt").ContainsKey(p.TrimEnd('\\')); }
    public static event Action? Changed; /** what stands at the side was turned on or off */ public static void Beside() => News.Tell(Changed); public static void Pin(string p, bool on) { lock (one) { if (on) Of("folders.txt")[p.TrimEnd('\\')] = "1"; else Of("folders.txt").Remove(p.TrimEnd('\\')); Save("folders.txt"); } News.Tell(Changed); }
}

/// <summary>The discs of the computer. They are asked aside, each on its own: one that sleeps or does not answer never holds a window up.</summary>
public static class Discs
{
    public sealed record Disc(string Path, string Name, double Full, long Free, long All, string Format) { /** can be pulled out: it is let go first */ public bool Loose { get; init; } /** locked by BitLocker: nothing in it is seen before its word is given */ public bool Shut { get; init; } }
    static volatile Disc[] all = []; static bool begun; static int busy; static volatile bool again; public static event Action? Changed;
    public static IReadOnlyList<Disc> All { get { if (!begun) try { Look().Wait(300); } catch { } return all; } }
    public static string NameOf(string root) => all.FirstOrDefault(d => d.Path.TrimEnd('\\').Equals(root.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))?.Name ?? (root.StartsWith(@"\\") ? root.TrimEnd('\\') : Say.F("Diskas {0}", root.TrimEnd('\\')));
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string n, uint access, uint share, IntPtr s, uint how, uint f, IntPtr t);
    [DllImport("kernel32", SetLastError = true)] static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle h, uint code, byte[] a, int an, byte[] b, int bn, out int n, IntPtr o);
    static readonly ConcurrentDictionary<string, (bool loose, long at)> loose = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Can this disc be pulled out: a stick, a card, or a whole disc on a USB cable? Such a one is never held open. Not on the window's thread.</summary>
    public static bool Loose(string path)
    {
        var r = System.IO.Path.GetPathRoot(path); if (string.IsNullOrEmpty(r) || r.StartsWith(@"\\")) return false; if (loose.TryGetValue(r, out var was) && Environment.TickCount64 - was.at < 60000) return was.loose; bool yes = false;
        try { yes = new DriveInfo(r).DriveType is DriveType.Removable or DriveType.CDRom; if (!yes && !r.Equals(System.IO.Path.GetPathRoot(Environment.SystemDirectory), StringComparison.OrdinalIgnoreCase)) yes = Bus(r) is 4 or 7 or 12 or 13; } catch { } loose[r] = (yes, Environment.TickCount64); return yes;
    }
    /** by which way the disc is joined: 4 FireWire, 7 USB, 12 and 13 cards, 11 and 17 inside */ internal static int Bus(string root) { using var h = CreateFileW(@"\\.\" + root.TrimEnd('\\'), 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h.IsInvalid) return -1; var o = new byte[1024]; return DeviceIoControl(h, 0x2D1400, new byte[12], 12, o, o.Length, out var n, IntPtr.Zero) && n > 32 ? BitConverter.ToInt32(o, 28) : -1; }
    /** has it an arm that must travel? What does not say counts as one that has */ internal static bool Turns(string path) { try { using var h = CreateFileW(@"\\.\" + path[..2], 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); if (h.IsInvalid) return true; var o = new byte[16]; return !DeviceIoControl(h, 0x2D1400, [7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0], 12, o, o.Length, out var n, IntPtr.Zero) || n < 9 || o[8] != 0; } catch { return true; } }
    /// <summary>Is it locked by BitLocker? Asks the disc.</summary>
    internal static bool Sealed(string root) { if (tried == root) return true; try { _ = new DriveInfo(root).TotalSize; return false; } catch (IOException x) { return x.HResult == unchecked((int)0x80310000); } catch { return false; } } /** for a test */ internal static string? tried;
    static Disc? One(string r) => One_(r) is { } d ? d with { Loose = Loose(r) } : null;
    static Disc? One_(string r)
    {
        var d = new DriveInfo(r); var plain = Say.F("Diskas {0}", r.TrimEnd('\\')); try { if (tried == r || !d.IsReady) return d.DriveType == DriveType.Network ? new(r, plain, -1, 0, 0, "") : Sealed(r) ? new(r, plain, -1, 0, 0, "") { Shut = true } : null; var name = d.VolumeLabel is { Length: > 0 } l ? $"{l} ({r.TrimEnd('\\')})" : plain; long size = d.TotalSize, free = d.AvailableFreeSpace; return new(r, name, size > 0 ? 1 - free / (double)size : -1, free, size, d.DriveFormat); } catch { return d.DriveType is DriveType.Fixed or DriveType.Network ? new(r, plain, -1, 0, 0, "") : null; }
    }
    /// <summary>Looks at them anew, and at the pinned folders; whoever shows them is told when something is different.</summary>
    public static System.Threading.Tasks.Task Look()
    {
        begun = true; if (System.Threading.Interlocked.Exchange(ref busy, 1) == 1) { again = true; return System.Threading.Tasks.Task.CompletedTask; } var pins = Kept.AllPins; return System.Threading.Tasks.Task.Run(() =>
        {
            try
            {
                do
                {
                    again = false; bool cloudy = false; var asks = Environment.GetLogicalDrives().Select(r => (r, t: System.Threading.Tasks.Task.Factory.StartNew(() => One(r), System.Threading.Tasks.TaskCreationOptions.LongRunning))).ToArray(); /* nobody waits for a phone */ System.Threading.Tasks.Task.Factory.StartNew(() => { if (Phone.Look()) Application_.Current?.Dispatcher.BeginInvoke(() => News.Tell(Changed)); }, System.Threading.Tasks.TaskCreationOptions.LongRunning); var pinned = System.Threading.Tasks.Task.Factory.StartNew(() => { cloudy = Clouds.Look(); return pins.Where(p => !Directory.Exists(p)).ToHashSet(StringComparer.OrdinalIgnoreCase); }, System.Threading.Tasks.TaskCreationOptions.LongRunning); System.Threading.Tasks.Task[] each = [.. asks.Select(x => (System.Threading.Tasks.Task)x.t), pinned];
                    void Put() { var l = asks.Select(x => x.t.IsCompletedSuccessfully ? x.t.Result : all.FirstOrDefault(d => d.Path == x.r) ?? new Disc(x.r, Say.F("Diskas {0}", x.r.TrimEnd('\\')), -1, 0, 0, "")).OfType<Disc>().ToArray(); static string Key(IEnumerable<Disc> l) => string.Join('|', l.Select(d => $"{d.Path}{d.Name}{d.Full:0.000}{Shell.Size(d.Free)}{d.Loose}{d.Shut}")); bool other = Key(l) != Key(all); all = l; if (pinned.IsCompletedSuccessfully) { other |= Kept.Lost(pinned.Result) | cloudy; cloudy = false; } if (other) Application_.Current?.Dispatcher.BeginInvoke(() => News.Tell(Changed)); }
                    bool whole = System.Threading.Tasks.Task.WaitAll(each, 900); Put(); if (!whole) { System.Threading.Tasks.Task.WaitAll(each, 25000); Put(); }
                } while (again);
            }
            catch (Exception x) { App.Note(x); }
            finally { System.Threading.Interlocked.Exchange(ref busy, 0); }
        });
    }
}

/// <summary>What was opened last, from the list Windows itself keeps.</summary>
public static partial class Recent
{
    [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class LinkClass { }
    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ILink { [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s, int n, IntPtr fd, uint f); }
    [ComImport, Guid("0000010b-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IFile { void GetClassID(out Guid g); [PreserveSig] int IsDirty(); void Load([MarshalAs(UnmanagedType.LPWStr)] string f, uint mode); }
    public static List<string> Files(int most)
    {
        var l = new List<string>(); try
        {
            foreach (var f in new DirectoryInfo(Environment.GetEnvironmentVariable("ONYX_RECENT") ?? Environment.GetFolderPath(Environment.SpecialFolder.Recent)).EnumerateFiles("*.lnk").OrderByDescending(f => f.LastWriteTimeUtc).Take(most * 5))
            {
                if (l.Count >= most) break; var o = new LinkClass(); try { ((IFile)o).Load(f.FullName, 0); var s = new System.Text.StringBuilder(1024); if (((ILink)o).GetPath(s, 1024, IntPtr.Zero, 0) == 0 && s.Length > 3 && s[1] == ':' && File.Exists(s.ToString()) && !l.Contains(s.ToString(), StringComparer.OrdinalIgnoreCase)) l.Add(s.ToString()); } catch { } finally { Marshal.FinalReleaseComObject(o); }
            }
        }
        catch { } return l;
    }
}

/// <summary>What has been thrown away and can still be brought back.</summary>
public static class Bin
{
    public const string Path = "::bin"; [StructLayout(LayoutKind.Sequential)] struct Info { public int Size; public long Bytes, Count; }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHQueryRecycleBinW(string? root, ref Info i);
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHEmptyRecycleBinW(IntPtr h, string? root, uint f);
    public static long Count { get { var i = new Info { Size = Marshal.SizeOf<Info>() }; return SHQueryRecycleBinW(null, ref i) == 0 ? i.Count : 0; } }
    public static (long count, long bytes) Full { get { var i = new Info { Size = Marshal.SizeOf<Info>() }; return SHQueryRecycleBinW(null, ref i) == 0 ? (i.Count, i.Bytes) : (0, 0); } }
    /// <summary>Asks, and empties; not from the window's own thread. With our own windows turned off Windows asks.</summary>
    public static void Empty(IntPtr h)
    {
        if (!Carry.Own) { SHEmptyRecycleBinW(h, null, 0); return; } var (n, bytes) = Full; if (n == 0 || !Questions.Bin(n, bytes)) return; if (Environment.GetEnvironmentVariable("ONYX_HOME") != null) return; /* a test never empties the person's bin */
        var j = Jobs.Begin(Job.Sort.Delete, "", (int)Math.Min(n, int.MaxValue)); j.From = Path; /* half an emptied bin harms nobody */ Leave.Out(j); try { using var eye = new System.Threading.Timer(_ => j.Of(n - Count, n), null, 300, 400); SHEmptyRecycleBinW(IntPtr.Zero, null, 7); } finally { Jobs.End(j); }
    }
    static dynamic Place() { dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")!)!; return s.NameSpace(10); }
    public static List<Thing> Things() { var l = new List<Thing>(); dynamic p = Place(); foreach (dynamic i in p.Items()) { try { string path = i.Path, name = i.Name; bool dir = Directory.Exists(path); var from = (string)p.GetDetailsOf(i, 1); var ext = System.IO.Path.GetExtension(path); if (!dir && !name.EndsWith(ext, StringComparison.OrdinalIgnoreCase)) name += ext; l.Add(new Thing { Path = path, Name = name, Folder = dir, Photo = !dir && Images.IsPhoto(path), Aspect = 1.5, Size = dir ? 0 : new FileInfo(path).Length, When = File.GetLastWriteTime(path), Note = from }); } catch { } } return l; }
    /// <summary>"undelete" brings back, "delete" is for good: Windows asks about that itself.</summary>
    public static void Verb(ICollection<string> paths, string verb) { try { Verb_(paths, verb); } finally { if (verb is "undelete" or "delete") _ = Records(paths.ToArray()); } }
    static void Verb_(ICollection<string> paths, string verb)
    {
        /* all of them in one wish, as Windows' own window does it: one question and one progress, however many there are */
        var ids = new List<IntPtr>(); try { foreach (dynamic i in Place().Items()) if (paths.Contains((string)i.Path) && SHGetIDListFromObject((object)i, out IntPtr id) == 0) ids.Add(id); if (ids.Count > 0) { Shell.Verb(ids, verb); return; } } catch (Exception x) { App.Note(x); } finally { foreach (var i in ids) Marshal.FreeCoTaskMem(i); }
        foreach (dynamic i in ((System.Collections.IEnumerable)Place().Items()).Cast<object>().ToArray()) if (paths.Contains((string)i.Path)) i.InvokeVerb(verb);
    }
    /// <summary>Beside every thing in the bin ($R…) lies a small record of where it was ($I…). When the thing has left and its record stayed behind, that record goes too. Nothing else in the bin is looked at.</summary>
    internal static async System.Threading.Tasks.Task<int> Records(string[] things)
    {
        int gone = 0; var l = things.Select(t => (thing: t, note: Note(t))).Where(x => x.note != null).ToList(); /* Windows brings them back in its own time, and takes the record itself as a rule */ for (int i = 0; i < 20 && l.Count > 0; i++)
        {
            await System.Threading.Tasks.Task.Delay(i < 4 ? 700 : 3000); foreach (var x in l.ToArray()) try { if (!File.Exists(x.note)) { l.Remove(x); continue; } if (File.Exists(x.thing) || Directory.Exists(x.thing)) continue; /* half a second more: it may be just about to go */ await System.Threading.Tasks.Task.Delay(500); l.Remove(x); if (File.Exists(x.note) && Told(x.note!)) { File.SetAttributes(x.note!, FileAttributes.Normal); File.Delete(x.note!); gone++; } } catch (Exception z) when (z is IOException or UnauthorizedAccessException) { }
        }
        return gone;
    }
    /** the record of a thing in the bin, by its name; null for everything that does not lie in one */ static string? Note(string thing) { var n = System.IO.Path.GetFileName(thing); var d = System.IO.Path.GetDirectoryName(thing); return d != null && n.Length >= 8 && n.StartsWith("$R", StringComparison.OrdinalIgnoreCase) && System.IO.Path.GetFileName(d).StartsWith("S-1-", StringComparison.OrdinalIgnoreCase) && string.Equals(System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(d)), "$Recycle.Bin", StringComparison.OrdinalIgnoreCase) ? System.IO.Path.Combine(d, "$I" + n[2..]) : null; }
    /** is it really such a record: a number 1 or 2, a size, a time and a path */ static bool Told(string note) { var b = File.ReadAllBytes(note); return b.Length is >= 28 and < 70000 && b[0] is (1 or 2) && b.Skip(1).Take(7).All(x => x == 0); }
    [DllImport("shell32")] static extern int SHGetIDListFromObject([MarshalAs(UnmanagedType.IUnknown)] object o, out IntPtr id);
    /** for a test: does Windows know this wish for the first things in the bin; nothing is done */ internal static bool Knows(string verb, int most = 3) { var ids = new List<IntPtr>(); try { foreach (dynamic i in Place().Items()) { if (ids.Count == most) break; if (SHGetIDListFromObject((object)i, out IntPtr id) == 0) ids.Add(id); } return ids.Count > 0 && Shell.Has(ids, verb); } finally { foreach (var i in ids) Marshal.FreeCoTaskMem(i); } }
}
