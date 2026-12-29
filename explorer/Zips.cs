using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using K = System.Windows.Input.Key;

namespace Onyx;

/// <summary>An archive that is looked into as if it were a folder: its names are read once, and a file is taken out only when somebody wants to see it.</summary>
public class Box
{
    public sealed class Item { /** with \ between, as it would lie on the disc */ public string Name = ""; public bool Folder, Locked; public long Size; public DateTime When; internal int Nth = -1; /** how the shell knows it, on a phone */ internal byte[]? Id; public string Leaf => Name[(Name.LastIndexOf('\\') + 1)..]; }

    static readonly HashSet<string> ends = new(StringComparer.OrdinalIgnoreCase) { ".zip", ".rar", ".7z", ".tar", ".gz", ".tgz", ".bz2", ".tbz2", ".xz", ".txz", ".zst", ".tzst", ".cab" }, single = new(StringComparer.OrdinalIgnoreCase) { ".gz", ".bz2", ".xz", ".zst" };
    /// <summary>Off: archives are opened by whatever Windows has for them.</summary>
    public static bool On => Kept.Get("packs", "1") == "1";
    public static bool Can(string path) => ends.Contains(Path.GetExtension(path)) && (Zip_(path) || Lib.There); public static bool Takes(string path) => On && Can(path); static bool Zip_(string p) => Path.GetExtension(p).Equals(".zip", StringComparison.OrdinalIgnoreCase);

    static readonly ConcurrentDictionary<string, Box> all = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>The archive this path leads into, or is; only those somebody has gone into are known.</summary>
    public static Box? Of(string? path) { if (path == null || path.Length < 5 || all.IsEmpty) return null; Box? best = null; foreach (var b in all.Values) if (b.Holds(path) && (best == null || b.Root.Length > best.Root.Length)) best = b; return best; }
    /// <summary>The archive in which this thing lies. The archive itself is a file like any other.</summary>
    public static Box? In(string? path) { if (path == null || path.Length < 6 || all.IsEmpty) return null; Box? best = null; foreach (var b in all.Values) if (b.Root.Length < path.Length && b.Holds(path) && (best == null || b.Root.Length > best.Root.Length)) best = b; return best; }
    bool Holds(string p) => p.Length >= Root.Length && p.StartsWith(Root, StringComparison.OrdinalIgnoreCase) && (p.Length == Root.Length || p[Root.Length] == '\\');
    /// <summary>Goes into the archive a path leads to; null when there is none on it. Asks the disc: never from a window's thread.</summary>
    public static Box? Enter(string path, string? copy = null)
    {
        if (copy != null) return all[path] = new Box(path, copy); if (Phone.Is(path)) return Of(path) is { } o and not Phone ? o : Phone.Enter(path); if (Of(path) is { } b && File.Exists(b.source)) return b; if (!On) return null;
        for (var p = path.TrimEnd('\\'); p is { Length: > 3 }; p = Path.GetDirectoryName(p)) if (ends.Contains(Path.GetExtension(p)) && File.Exists(p)) return Can(p) ? all.GetOrAdd(p, _ => new Box(p, p)) : null; return null;
    }
    /// <summary>For taking everything out: also while the person has turned the looking into them off.</summary>
    public static Box At(string path) => Of(path) is { } b && b.Root.Length == path.Length ? b : new Box(path, path);
    protected Box(string root, string source) { Root = root; this.source = source; } protected void Known() => all[Root] = this;

    public readonly string Root; readonly string source; readonly object one = new(); Dictionary<string, List<Item>>? tree; Dictionary<string, Item> names = new(StringComparer.OrdinalIgnoreCase); (long size, long when) stamp; bool lib, watched; string? word;
    /** something in it wants a word */ public bool Locked { get; private set; } /** and no word would help: this sort cannot be opened here */ public bool Hopeless { get; private set; } public bool Shut => Locked && word == null; public virtual bool There => File.Exists(source);

    /* ---- what is in it ---- */
    protected virtual void Load()
    {
        lock (one)
        {
            var f = new FileInfo(source); if (!f.Exists) throw new DirectoryNotFoundException(); var now = (f.Length, f.LastWriteTimeUtc.Ticks); if (tree != null && stamp == now) return; Close(); if (stamp != now) word = null; Locked = Hopeless = false; lib = !Zip_(source); var l = new List<Item>(); List<Item>? plain = null;
            if (!lib) { int n = 0; foreach (var e in Zip().Entries) { bool dir = e.FullName.EndsWith('/') || e.FullName.EndsWith('\\'); l.Add(new Item { Name = e.FullName, Folder = dir, Size = e.Length, When = e.LastWriteTime.DateTime, Locked = e.IsEncrypted, Nth = n++ }); if (Odd(e)) lib = true; } Locked = l.Any(i => i.Locked); if ((Locked || lib) && Lib.There) { lib = true; plain = l.ToList(); Close(); } else { lib = false; Hopeless = Locked; } }
            if (lib) { l.Clear(); try { int n = 0; foreach (var (i, _) in Lib.Each(source, word)) { i.Nth = n++; l.Add(i); if (l.Count > 400000) break; /* a long one is given up when nobody waits for it any more */ if (watched && n % 32 == 0 && Left) throw new IOException("left"); } } catch (InvalidDataException x) when (x.Message == "locked") { Locked = true; } catch (InvalidDataException) when (l.Count > 0) { /* what could be read of a broken one is shown */ } /* the letters of old names are read better by our own reader: both go through them in the same order */ if (plain?.Count == l.Count && plain.Zip(l).All(p => p.First.Size == p.Second.Size || p.Second.Folder)) for (int k = 0; k < l.Count; k++) l[k].Name = plain[k].Name; Locked |= l.Any(i => i.Locked); Hopeless = Locked && !Zip_(source); }
            var t = new Dictionary<string, List<Item>>(StringComparer.OrdinalIgnoreCase) { [""] = new() }; var seen = new Dictionary<string, Item>(StringComparer.OrdinalIgnoreCase);
            Item Folder(string name) { if (seen.TryGetValue(name, out var o) && o.Folder) return o; var d = new Item { Name = name, Folder = true }; seen[name] = d; t[name] = new(); Under(d); return d; }
            void Under(Item i) { int k = i.Name.LastIndexOf('\\'); var up = k < 0 ? "" : i.Name[..k]; if (up != "") Folder(up); t[up].Add(i); }
            foreach (var i in l) { if (Safe(i.Name) is not { } name) continue; i.Name = name; if (i.Folder) { Folder(name).When = i.When; continue; } if (seen.TryGetValue(name, out var had)) { /* packed twice: the later one counts, as when they are taken out */ if (!had.Folder) { had.Nth = i.Nth; had.Size = i.Size; had.When = i.When; } continue; } seen[name] = i; Under(i); }
            foreach (var d in seen.Values.Where(i => i.Folder).OrderByDescending(i => i.Name.Length)) { d.Size = t[d.Name].Sum(i => i.Size); if (d.When == default) d.When = t[d.Name].Select(i => i.When).DefaultIfEmpty(DateTime.Now).Max(); }
            names = seen; tree = t; stamp = now;
        }
    }
    static readonly System.Reflection.PropertyInfo? method = typeof(ZipArchiveEntry).GetProperty("CompressionMethod", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
    /** packed in a way .NET cannot read, but Windows can */ static bool Odd(ZipArchiveEntry e) { try { return method?.GetValue(e) is { } m && Convert.ToInt32(m) is not (0 or 8 or 9); } catch { return false; } }
    static readonly HashSet<string> devices = new(StringComparer.OrdinalIgnoreCase) { "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9" };
    /// <summary>The name as it may lie on a disc; null for one that would land somewhere else.</summary>
    protected static string? Safe(string n)
    {
        /* a made-up one may lie thousands of folders deep, only to make programs fall */ if (n.Length > 2000 || n.Count(c => c is '/' or '\\') > 128) return null; var o = new List<string>(); foreach (var p in n.Replace('/', '\\').Split('\\')) { var s = new string(p.Select(c => c < 32 || "<>:\"|?*".Contains(c) ? '_' : c).ToArray()); if (s.Trim() == "..") return null; s = s.TrimEnd('.', ' '); if (s == "") continue; o.Add(devices.Contains(s.Split('.')[0]) ? "_" + s : s); } return o.Count == 0 ? null : string.Join('\\', o);
    }
    protected string Inner(string path) => path.Length <= Root.Length ? "" : path[(Root.Length + 1)..].TrimEnd('\\'); string Outer(Item i) => Root + "\\" + i.Name;
    public virtual Item? Find(string path) { lock (one) return names.GetValueOrDefault(Inner(path)); }
    protected virtual List<Item> Of_(string path) { lock (one) return tree?.GetValueOrDefault(Inner(path)) ?? []; }
    /// <summary>What lies in one of its folders.</summary>
    public virtual List<Thing> Things(string path) { watched = true; Load(); lock (one) return tree!.TryGetValue(Inner(path), out var l) ? l.Select(Make).ToList() : throw new DirectoryNotFoundException(); }
    internal Thing Make(Item i) { var n = i.Leaf; bool photo = !i.Folder && Images.IsPhoto(n); return new Thing { Path = Outer(i), Name = i.Folder ? n : Ends.Name(n), Folder = i.Folder, Photo = photo, Size = i.Folder ? 0 : i.Size, Inside = i.Folder ? i.Size : -1, When = i.When, Made = i.When, Aspect = photo ? 1.5 : Images.IsFilm(n) ? 16 / 9.0 : .86, Sort = i.Folder ? Kind.Other : Kind.Of(n) }; }
    /// <summary>Everything below a folder of it whose name holds these letters.</summary>
    public List<Thing> Seek(string path, string q)
    {
        Load(); var at = Inner(path); var w = new Quest(q); lock (one) return names.Values.Where(i => (at == "" || i.Name.StartsWith(at + "\\", StringComparison.OrdinalIgnoreCase)) && i.Name.IndexOf('\\', at == "" ? 0 : at.Length + 1) >= 0 && w.Fits(i.Leaf)).Take(Onyx.Seek.Most).Select(i => { var t = Make(i); t.Note = Path.GetDirectoryName(i.Name)![(at == "" ? 0 : at.Length + 1)..]; return t; }).ToList();
    }
    /// <summary>The folders beside each other in it.</summary>
    public virtual List<string> Folders(string path) { Load(); return Of_(path).Where(i => i.Folder).Select(Outer).ToList(); }
    /// <summary>How many files and folders lie below, and how much they weigh.</summary>
    public virtual (int files, int folders, long size) Count(string path) { Load(); var at = Inner(path); int f = 0, d = 0; long n = 0; lock (one) foreach (var i in names.Values) if (at == "" || i.Name.StartsWith(at + "\\", StringComparison.OrdinalIgnoreCase)) { if (i.Folder) d++; else { f++; n += i.Size; } } return (f, d, n); }
    public virtual Kind? Mostly(string path) { var l = Of_(path).Where(i => !i.Folder).Take(300).ToList(); if (l.Count == 0) l = Of_(path).Take(6).SelectMany(d => Of_(Outer(d))).Where(i => !i.Folder).Take(300).ToList(); if (l.Count == 0) return null; var best = l.GroupBy(i => Kind.Of(i.Name)).MaxBy(g => g.Count())!; return best.Key != Kind.Other && best.Count() * 2 > l.Count ? best.Key : null; }
    /// <summary>A few photos of a folder, to look out of it.</summary>
    public virtual List<string> Photos(string path) => new[] { path }.Concat(Of_(path).Where(i => i.Folder).Take(6).Select(Outer)).SelectMany(p => Of_(p).Where(i => !i.Folder && !i.Locked && i.Size < 30 << 20 && Images.IsPhoto(i.Name)).Take(3)).Take(3).Select(Outer).ToList();

    /* ---- taken out ---- */
    ZipArchive? held; Timer? rest; long used; ZipArchive Zip() { Volatile.Write(ref used, Environment.TickCount64); if (held != null) return held; rest ??= new Timer(_ => { if (Monitor.TryEnter(one)) try { if (Environment.TickCount64 - Volatile.Read(ref used) > 2500) Close(); } finally { Monitor.Exit(one); } }); rest.Change(3000, 3000); return held = Open(); }
    /** nobody is kept from throwing it away meanwhile */ ZipArchive Open() => new(new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16), ZipArchiveMode.Read, false, Packs.Letters);
    void Close() { held?.Dispose(); held = null; rest?.Change(Timeout.Infinite, Timeout.Infinite); }
    /// <summary>The photos of an archive that can only be read from front to back: how large they are is not asked for there. In a zip a few first bytes tell it.</summary>
    public virtual (int w, int h)? Shape(string path)
    {
        if (lib || Shut || Find(path) is not { Folder: false } i) return null; try { var b = new MemoryStream(); lock (one) { using var s = Zip().Entries[i.Nth].Open(); var p = new byte[1 << 16]; int n; while (b.Length < 1 << 18 && (n = s.Read(p, 0, p.Length)) > 0) b.Write(p, 0, n); } b.Position = 0; return Images.Dimensions(b, i.Name); } catch { return null; }
    }
    /// <summary>The small picture somebody else keeps of it, when it need not be copied for that.</summary>
    public virtual System.Windows.Media.Imaging.BitmapSource? Picture(string path, int size) => null;
    const long Few = 60L << 20, Many = 300L << 20;
    /// <summary>A copy of one file, made aside for as long as a picture of it is drawn.</summary>
    public virtual T? Lent<T>(string path, Func<string, T?> f) where T : class
    {
        if (Shut || Find(path) is not { Folder: false } i || i.Size > Few) return null; /* only the taking out goes one after another: what is made of the files is made by all hands at once */ lock (hands.GetOrAdd(i.Name, _ => new object()))
        {
            string to; bool had; lock (one) { to = Where(i); had = File.Exists(to); if (!had) { if (Left) return null; /* read from front to back only once: all pictures of this folder come together */ long sum = 0; var l = lib ? Of_(Path.GetDirectoryName(path)!).Where(x => !x.Folder && x.Size <= Few && Images.IsPhoto(x.Name) && !File.Exists(Where(x))).TakeWhile(x => (sum += x.Size) < Many).Append(i).Distinct().ToList() : [i]; if (lib && tried.Contains(i.Name)) return null; foreach (var x in l) tried.Add(x.Name); Out(l, Where, null, () => Left, false, true); if (!File.Exists(to)) return null; } }
            try { return f(to); } finally { if (!had && !lib) try { File.Delete(to); } catch { } }
        }
    }
    readonly HashSet<string> tried = new(StringComparer.OrdinalIgnoreCase); readonly ConcurrentDictionary<string, object> hands = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Copies for a person: they stay as long as they may be needed. Returns where the chosen ones lie.</summary>
    public virtual List<string> Copies(IEnumerable<string> paths, Job? job = null, Func<bool>? stop = null, bool keep = true) { Load(); var l = paths.Select(Find).OfType<Item>().ToList(); lock (one) { busy |= keep; Out(Below(l).Where(i => i.Folder || !File.Exists(Where(i))).ToList(), Where, job, stop); return l.Select(Where).ToList(); } }
    public virtual string Copy(string path, bool keep = true)
    {
        Load(); if (Find(path) is not { } i) throw new FileNotFoundException(); var l = new List<string> { path }; var k = Kind.Of(i.Name); /* our viewer goes on to the next photo, a program wants what lies beside it */ var by = Of_(Path.GetDirectoryName(path)!); if (k == Kind.Photo) { var all = by.Where(x => !x.Folder && Images.IsPhoto(x.Name)).ToList(); if (all.Sum(x => x.Size) < Many / 2) l.AddRange(all.Select(Outer)); } else if (k == Kind.App || Path.GetExtension(i.Name).ToLowerInvariant() is ".htm" or ".html") { var all = Below(by); if (all.Sum(x => x.Size) < Many * 2 && all.Count < 4000) l.AddRange(by.Select(Outer)); } return Copies(l.Distinct(), null, null, keep)[0];
    }
    /// <summary>These, and everything in those that are folders.</summary>
    public virtual List<Item> Below(IEnumerable<Item>? of) { lock (one) { if (of == null) return names.Values.ToList(); var o = new List<Item>(); void Add(Item i) { o.Add(i); if (i.Folder) foreach (var x in tree!.GetValueOrDefault(i.Name) ?? []) Add(x); } foreach (var i in of) Add(i); return o.Distinct().ToList(); } }
    public List<Item> All() { watched = false; Load(); return Below(null); } public List<Item> These(IEnumerable<string> paths) { Load(); return paths.Select(Find).OfType<Item>().ToList(); }

    static readonly string Shelf = Path.Combine(Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"), "boxes"); static bool swept;
    string? dir; string Dir { get { if (dir != null) return dir; if (!swept) { swept = true; Task.Run(() => { try { foreach (var d in new DirectoryInfo(Shelf).EnumerateDirectories()) if (DateTime.UtcNow - d.LastWriteTimeUtc > TimeSpan.FromDays(1)) try { Free(d.FullName); } catch { } } catch { } }); } var h = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.Unicode.GetBytes($"{source.ToLowerInvariant()}|{stamp.size}|{stamp.when}")); return dir = Path.Combine(Shelf, Convert.ToHexString(h, 0, 5).ToLowerInvariant()); } }
    static void Free(string d) { foreach (var f in new DirectoryInfo(d).EnumerateFiles("*", SearchOption.AllDirectories)) if (f.IsReadOnly) f.IsReadOnly = false; Directory.Delete(d, true); }
    protected string Where(Item i) => Path.Combine(Dir, i.Name); protected bool busy; /** no window looks into it any more */ bool Left => !Browser.Shows(Root);
    /// <summary>The windows have gone on: what was read of an archive and copied only to be looked at is given back.</summary>
    public static void Tidy() { if (all.IsEmpty) return; Task.Run(() => { foreach (var b in all.Values) if (b.Left && (b.tree != null || b.dir != null)) lock (b.one) { b.Close(); b.tree = null; b.names = new(StringComparer.OrdinalIgnoreCase); b.tried.Clear(); if (b.dir != null && !b.busy) { try { if (Directory.Exists(b.dir)) Free(b.dir); } catch { } b.dir = null; } } }); }
    /** where the copies of these will lie */ public List<string> Places(IEnumerable<string> paths) => paths.Select(Find).OfType<Item>().Select(Where).ToList();

    /// <summary>Takes these out, each to its own place.</summary>
    internal void Out(IReadOnlyCollection<Item> what, Func<Item, string> to, Job? job, Func<bool>? stop, bool plain = false, bool look = false, /** where each lies until it has arrived whole */ Func<Item, string>? half = null, /** one that could not be read, while the others can */ Action<Item, Exception>? miss = null)
    {
        if (what.Count == 0) return; string? mark = null; try { mark = File.ReadAllText(source + ":Zone.Identifier"); } catch { } foreach (var d in what.Where(i => i.Folder)) Directory.CreateDirectory(to(d)); var files = what.Where(i => !i.Folder).ToDictionary(i => i.Nth); long sum = files.Values.Sum(i => i.Size), done = 0; int n = 0; long whole = 0, looked = 0; var made = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var tally = new object(); var disc = Path.GetPathRoot(to(what.First()))!; bool Halt() { while (job is { Paused: true, Stop: false }) Thread.Sleep(60); return job?.Stop == true || stop?.Invoke() == true; } job?.At(0, (ulong)sum, 0, (ulong)sum, 0, (ulong)files.Count);
        void Tell(int more, int whole_) { lock (tally) { done += more; n += whole_; job?.At((ulong)done, (ulong)Math.Max(sum, done), (ulong)done, (ulong)Math.Max(sum, done), (ulong)n, (ulong)files.Count); } }
        bool Write(Item i, Stream s)
        {
            var end = to(i); var f = half?.Invoke(i) ?? (plain ? end : end + Carry.Mark); var at = Path.GetDirectoryName(f)!; lock (tally) if (!made.Contains(at)) { Directory.CreateDirectory(at); made.Add(at); } if (job != null) job.Now = i.Leaf; long one_ = 0; var b = System.Buffers.ArrayPool<byte>.Shared.Rent(1 << 18); try { using (var o = new FileStream(f, FileMode.Create, FileAccess.Write, FileShare.None, 1)) { int k; while ((k = s.Read(b, 0, b.Length)) > 0) { if (Halt()) { o.Dispose(); File.Delete(f); return false; } bool room = false; /* how large it says it is may be a lie, or not said at all. For a picture of it never more than this; and a disc is never filled to its end */ lock (tally) { whole += k; if ((looked += k) > 32 << 20) { looked = 0; room = done > sum; } } one_ += k; if (look && (whole > Many || one_ > Few)) { o.Dispose(); File.Delete(f); return false; } if (room) { if (Carry.Room(disc) is >= 0 and < 512L << 20) throw new IOException(Say.T("Diske per mažai vietos"), unchecked((int)0x80070070)); } o.Write(b, 0, k); Tell(k, 0); } /* its date, while it is open: to open it once more costs more than to write it */ try { if (i.When.Year > 1980) File.SetLastWriteTime(o.SafeFileHandle, i.When); } catch { } } } catch { try { File.Delete(f); } catch { } throw; } finally { System.Buffers.ArrayPool<byte>.Shared.Return(b); }
            Tell(0, 1); /* what came from the internet stays marked so, as Windows itself does */ if (mark != null) try { File.WriteAllText(f + ":Zone.Identifier", mark); } catch { } if (half != null) { /* what came to lie there meanwhile is never written over */ Directory.CreateDirectory(Path.GetDirectoryName(end)!); File.Move(f, end, false); } else if (!plain) File.Move(f, end, true); return true;
        }
        if (files.Count == 0) return; if (Shut) throw new InvalidDataException("locked");
        /* a zip can be read at many places at once: several hands, each with the archive open for itself. The first thing that goes wrong stops them all */ if (!lib && this is not Phone && plain && job != null && half == null && files.Count > 7 && !Discs.Loose(disc) && !Discs.Turns(disc))
        {
            var l = files.OrderBy(f => f.Key).ToList(); int next = -1; bool enough = false; Exception? fell = null; Parallel.For(0, Math.Clamp(Environment.ProcessorCount / 2, 1, 4), _ => { try { using var z = Open(); while (!Volatile.Read(ref enough) && !Halt() && Interlocked.Increment(ref next) is var q && q < l.Count) { using var s = z.Entries[l[q].Key].Open(); if (!Write(l[q].Value, s)) Volatile.Write(ref enough, true); } } catch (Exception x) { Interlocked.CompareExchange(ref fell, x, null); Volatile.Write(ref enough, true); } });
            if (fell != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(fell); return;
        }
        Feed(files, Halt, Write, miss);
    }
    /// <summary>Hands over the content of these, one after another.</summary>
    protected virtual void Feed(Dictionary<int, Item> files, Func<bool> halt, Func<Item, Stream, bool> write, Action<Item, Exception>? miss)
    {
        if (!lib) { bool own = Monitor.IsEntered(one); var z = own ? Zip() : Open(); try { foreach (var (k, i) in files.OrderBy(f => f.Key)) { if (halt()) return; if (own) Zip(); using var s = z.Entries[k].Open(); if (!write(i, s)) return; } } finally { if (!own) z.Dispose(); } return; }
        int at = 0, left = files.Count; foreach (var (_, s) in Lib.Each(source, word)) { if (halt()) return; if (files.TryGetValue(at++, out var i)) { if (!write(i, s) || --left == 0) return; } }
    }
    /// <summary>Is this the word? Tried on the smallest file.</summary>
    public bool Try(string w)
    {
        Load(); lock (one) { if (names.Values.Where(i => i.Locked && !i.Folder).MinBy(i => i.Size) is not { } i) return true; try { int at = 0; foreach (var (_, s) in Lib.Each(source, w)) if (at++ == i.Nth) { var b = new byte[1 << 16]; while (s.Read(b, 0, b.Length) > 0) { } word = w; tried.Clear(); return true; } } catch (InvalidDataException) { } return false; }
    }
}

/// <summary>What Windows itself reads archives with. It is asked for by name: where it is missing, only zips are opened.</summary>

static class Lib
{
    const string D = "archiveint.dll"; const CallingConvention C = CallingConvention.Cdecl;
    [DllImport(D, CallingConvention = C)] static extern IntPtr archive_read_new(); [DllImport(D, CallingConvention = C)] static extern int archive_read_free(IntPtr a); [DllImport(D, CallingConvention = C)] static extern int archive_read_support_filter_all(IntPtr a); [DllImport(D, CallingConvention = C)] static extern int archive_read_support_format_all(IntPtr a); [DllImport(D, CallingConvention = C)] static extern int archive_read_support_format_raw(IntPtr a);
    [DllImport(D, CallingConvention = C, CharSet = CharSet.Unicode)] static extern int archive_read_open_filename_w(IntPtr a, string f, nuint block); [DllImport(D, CallingConvention = C)] static extern int archive_read_add_passphrase(IntPtr a, byte[] utf8); [DllImport(D, CallingConvention = C)] static extern int archive_read_next_header(IntPtr a, out IntPtr e); [DllImport(D, CallingConvention = C)] static extern nint archive_read_data(IntPtr a, ref byte b, nuint n); [DllImport(D, CallingConvention = C)] static extern IntPtr archive_error_string(IntPtr a); [DllImport(D, CallingConvention = C)] static extern int archive_read_has_encrypted_entries(IntPtr a);
    [DllImport(D, CallingConvention = C)] static extern IntPtr archive_entry_pathname_w(IntPtr e); [DllImport(D, CallingConvention = C)] static extern IntPtr archive_entry_pathname_utf8(IntPtr e); [DllImport(D, CallingConvention = C)] static extern long archive_entry_size(IntPtr e); [DllImport(D, CallingConvention = C)] static extern long archive_entry_mtime(IntPtr e); [DllImport(D, CallingConvention = C)] static extern ushort archive_entry_filetype(IntPtr e); [DllImport(D, CallingConvention = C)] static extern int archive_entry_is_encrypted(IntPtr e);
    static bool? there; public static bool There { get { if (there is { } t) return t; try { /* only Windows' own one */ NativeLibrary.Load(Path.Combine(Environment.SystemDirectory, D)); var a = archive_read_new(); there = a != IntPtr.Zero; archive_read_free(a); } catch (Exception) { there = false; } return there.Value; } }
    static Exception Wrong(IntPtr a) { var s = Marshal.PtrToStringUTF8(archive_error_string(a)) ?? ""; return new InvalidDataException(s.Contains("rypt", StringComparison.OrdinalIgnoreCase) || s.Contains("assphrase") ? "locked" : s); }
    /// <summary>One after another from front to back. The stream is good only until the next one is asked for.</summary>
    public static IEnumerable<(Box.Item item, Stream data)> Each(string file, string? word)
    {
        var a = archive_read_new(); try
        {
            archive_read_support_filter_all(a); archive_read_support_format_all(a); bool raw = Path.GetExtension(file).ToLowerInvariant() is ".gz" or ".bz2" or ".xz" or ".zst"; if (raw) archive_read_support_format_raw(a); if (word != null) archive_read_add_passphrase(a, System.Text.Encoding.UTF8.GetBytes(word + "\0")); if (archive_read_open_filename_w(a, file, 1 << 17) < -20) throw Wrong(a);
            while (true)
            {
                int r = archive_read_next_header(a, out var e); if (r == 1) yield break; if (r == -10) continue; if (r < -20) throw archive_read_has_encrypted_entries(a) > 0 ? new InvalidDataException("locked") : Wrong(a);
                var name = Marshal.PtrToStringUni(archive_entry_pathname_w(e)) ?? Marshal.PtrToStringUTF8(archive_entry_pathname_utf8(e)) ?? ""; var sort = archive_entry_filetype(e) & 0xF000; if (raw && name == "data") name = Path.GetFileNameWithoutExtension(file); long when = archive_entry_mtime(e); DateTime at = default; try { if (when > 0) at = DateTimeOffset.FromUnixTimeSeconds(when).LocalDateTime; } catch (ArgumentOutOfRangeException) { }
                /* a link leads somewhere only on the disc it was made on */ yield return (new Box.Item { Name = sort is 0x4000 or 0x8000 or 0 ? name : "", Folder = sort == 0x4000, Size = Math.Max(0, archive_entry_size(e)), When = at, Locked = archive_entry_is_encrypted(e) > 0 }, new Data(a));
            }
        }
        finally { archive_read_free(a); }
    }
    sealed class Data(IntPtr a) : Stream
    {
        public override int Read(byte[] b, int at, int n) { if (n == 0) return 0; while (true) { var r = archive_read_data(a, ref b[at], (nuint)n); if (r == -10) continue; if (r < 0) throw Wrong(a); return (int)r; } }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false; public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); } public override void Flush() { } public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException(); public override void Write(byte[] b, int o, int n) => throw new NotSupportedException();
    }
}

public static partial class Carry
{
    /// <summary>Takes things out of an archive into a folder: all of it (one thing as it is, several into a folder of its name), or the chosen ones. Nothing there is written over. Returns what has come, null when it was given up.</summary>
    public static List<string>? Unfold(Box box, IReadOnlyCollection<string>? chosen, string to)
    {
        var tops = chosen == null ? null : box.These(chosen); var all = tops == null ? box.All() : box.Below(tops); if (box.Shut) throw new InvalidDataException("locked"); long sum = all.Where(i => !i.Folder).Sum(i => i.Size); var made = new List<string>(); var name = Path.GetFileNameWithoutExtension(box.Root).TrimEnd('.', ' '); if (name.EndsWith(".tar", StringComparison.OrdinalIgnoreCase)) name = name[..^4]; if (name == "") name = Say.T("Archyvas");
        var job = Jobs.Begin(Job.Sort.Unpack, to, tops?.Count ?? 1); var part = Path.Combine(to, Passing(to, name)); Note(job, [new('P', box.Root, part, "")]); try
        {
            if (Room(to) is >= 0 and var room && room < sum) { job.Asking = true; bool go = Questions.Room(to, sum, room); job.Asking = false; if (!go) { job.Stop = true; return null; } }
            Directory.CreateDirectory(part); /* the chosen ones come without the folders they lay in */ var cut = new Dictionary<Box.Item, string>(); if (tops != null) foreach (var t in tops) { int k = t.Name.Length - t.Leaf.Length; foreach (var i in box.Below([t])) cut[i] = i.Name[k..]; } box.Out(all, i => Path.Combine(part, cut.GetValueOrDefault(i, i.Name)), job, null, true); if (job.Stop) return null;
            var come = Directory.GetFileSystemEntries(part); string Put(string from, string leaf) { var end = Path.Combine(to, leaf); if (There(end)) end = Directory.Exists(from) ? Free_(end) : Free(end); for (int i = 0; ; i++) try { if (Directory.Exists(from)) Directory.Move(from, end); else File.Move(from, end, false); return end; } catch (IOException) when (i < 5) { Thread.Sleep(60 * (i + 1)); } }
            if (tops == null && come.Length != 1) made.Add(Put(part, name)); else foreach (var c in come) made.Add(Put(c, Path.GetFileName(c))); return made;
        }
        finally { try { if (Directory.Exists(part)) Directory.Delete(part, true); } catch { } if (made.Count > 0) Remember(new(What.Made, made.Select(m => ("", m)).ToList(), [])); Note(job, null); Jobs.End(job); Told(); }
    }
    static string Free_(string f) { for (int i = 2; ; i++) if (!There($"{f} ({i})")) return $"{f} ({i})"; }
}

public sealed partial class Browser
{
    /** which folder each side of each window shows */ static readonly ConcurrentDictionary<Browser, string> looks_ = new(); /// <summary>Does any window look into this place?</summary>
    internal static bool Shows(string root) => looks_.Values.Any(p => p.StartsWith(root, StringComparison.OrdinalIgnoreCase)); void Looks(string? path) { if (path == null) looks_.TryRemove(this, out _); else looks_[this] = path; Box.Tidy(); }
    Box? Box_ => Box.Of(now?.Path);
    const string Boxed = "OnyxBox";

    /* ---- the ways out of it ---- */
    /// <summary>Takes out all of it, or what is chosen, beside the archive, and shows it there.</summary>
    void Unfold(bool everything)
    {
        if (Box_ is not { } b || away) return; if (b.Shut) { Ask_(); return; } var dir = Path.GetDirectoryName(b.Root); /* one that lies in another one goes where that one lies */ while (Box.Of(dir) is { } o) dir = Path.GetDirectoryName(o.Root); /* one on a phone */ if (dir == "") dir = Native.Downloads; if (dir == null) return; var l = everything ? null : files.Chosen.Select(t => t.Path).ToList(); if (l is { Count: 0 }) return; Taken(b, l, dir, true);
    }
    void Taken(Box b, List<string>? l, string to, bool show) { var from = now.Path; var phone = b as Phone; Packs.Do(() => { var made = phone != null ? Carry.Fetch(phone, l ?? [], to) : Carry.Unfold(b, l, to); if (made is { Count: > 0 } && show) Dispatcher.BeginInvoke(() => { if (over_ || now.Path != from) return; wants = made; Go(to); }); return ""; }, phone != null ? Say.T("Nepavyko nukopijuoti") : Say.T("Nepavyko išskleisti")); }
    /** what has just been taken out: chosen as soon as it is seen */ List<string>? wants;
    void Wanted_() { if (wants is not { } w) return; wants = null; var l = files.All.Where(t => w.Contains(t.Path, StringComparer.OrdinalIgnoreCase)).ToList(); if (l.Count == 0) return; files.Chosen = l.ToHashSet(); anchor = focus = l[0]; now.Scroll = Math.Max(0, l[0].Box.Y - 120); Chose(); }
    /// <summary>What a program of ours or of Windows is to open is first copied aside.</summary>
    async void Open(Thing t, Box b)
    {
        if (t.Folder) { Go(t.Path); return; } if (b.Shut) { Ask_(); return; } int mine = version; Busy(true); string real; try { real = await Task.Run(() => b.Copy(t.Path)); } catch (OperationCanceledException) { Busy(false); return; } catch (Exception x) { Busy(false); if (x is not IOException) App.Note(x); Packs.Do(() => throw x, Say.T("Nepavyko atidaryti")); return; }
        if (mine != version) return; Busy(false); if (Box.Takes(real)) { await Task.Run(() => Box.Enter(t.Path, real)); Go(t.Path); return; } try { /* what is changed in it would be lost: a program is told so */ File.SetAttributes(real, File.GetAttributes(real) | FileAttributes.ReadOnly); } catch { } Start(real);
    }
    void Copy(Box b) { if (b is Phone p) { Copy(p); return; } if (b.Shut) { Ask_(); return; } var l = files.Chosen.Select(t => t.Path).ToList(); if (l.Count == 0) return; Busy(true); Task.Run(() => b.Copies(l)).ContinueWith(t => Dispatcher.BeginInvoke(() => { Busy(false); if (t.IsFaulted) { var x = t.Exception!.InnerException!; Packs.Do(() => throw x, Say.T("Nepavyko nukopijuoti")); return; } var real = t.Result; Side.Do(() => { Writable(real); Ops.Copy(real, false); }); })); }
    static void Writable(List<string> l) { foreach (var p in l) try { foreach (var f in Directory.Exists(p) ? new DirectoryInfo(p).EnumerateFiles("*", SearchOption.AllDirectories) : [new FileInfo(p)]) if (f.IsReadOnly) f.IsReadOnly = false; } catch { } }
    /// <summary>Drawn out with the hand. Our own windows take it straight from the archive, with its progress; for others it is copied aside meanwhile and is ready when the hand lets go.</summary>
    void Draw_(Box b, Thing from)
    {
        if (b.Shut || away) return; var l = files.Chosen.Select(t => t.Path).ToList(); var data = new DataObject(); data.SetData(Boxed, new MemoryStream(System.Text.Encoding.UTF8.GetBytes(string.Join('\n', l)))); bool stop = false; var make = Task.Run(() => { var c = b.Copies(l, null, () => Volatile.Read(ref stop)); Writable(c); return c; }); var places = new StringCollection(); places.AddRange(b.Places(l).ToArray()); data.SetFileDropList(places);
        var by = Carried.Of(files.Of(from), l.Count); void Along(object s, GiveFeedbackEventArgs a) => by?.Follow(); void Ends_(object s, QueryContinueDragEventArgs a) { if (a.EscapePressed) return; if ((a.KeyStates & DragDropKeyStates.LeftMouseButton) == 0) { Native.GetCursorPos(out var p); if (!OverOurs(p)) try { if (b is Phone) Patiently(make); else make.Wait(); } catch { a.Action = DragAction.Cancel; a.Handled = true; } } } root_.GiveFeedback += Along; root_.QueryContinueDrag += Ends_; try { DragDrop.DoDragDrop(root_, data, DragDropEffects.Copy); } catch (Exception x) { App.Note(x); } root_.GiveFeedback -= Along; root_.QueryContinueDrag -= Ends_; Volatile.Write(ref stop, true); by?.Close(); Aim(null);
    }
    /** a phone is slow: our window goes on moving until the files are there */ static void Patiently(Task t) { if (t.IsCompleted) { t.Wait(); return; } var f = new System.Windows.Threading.DispatcherFrame(); _ = t.ContinueWith(_ => f.Continue = false); System.Windows.Threading.Dispatcher.PushFrame(f); t.Wait(); }
    [DllImport("user32")] static extern IntPtr WindowFromPoint(POINT p); [DllImport("user32")] static extern IntPtr GetAncestor(IntPtr h, uint f); static bool OverOurs(POINT p) => shown.ContainsKey(GetAncestor(WindowFromPoint(p), 2));
    static List<string>? FromBox(System.Windows.IDataObject d) { try { return d.GetDataPresent(Boxed) && d.GetData(Boxed) is MemoryStream m ? System.Text.Encoding.UTF8.GetString(m.ToArray()).Split('\n').ToList() : null; } catch { return null; } }
    bool TakeBox(DragEventArgs e, string to) { if (FromBox(e.Data) is not { Count: > 0 } l || Box.Of(l[0]) is not { } b) return false; e.Effects = DragDropEffects.Copy; Taken(b, l, to, false); return true; }
    MenuModel BoxMenu(Thing? t, Box b)
    {
        if (b is Phone phone) return PhoneMenu(t, phone);
        var m = new MenuModel(); if (t == null) { m.Title = NameOf(now.Path); m.Fetch = () => Images.Thumb(b.Root, 128); m.Lines.Add(new() { Glyph = "\uE838", Tint = Look.Accent, Text = Say.T("Išskleisti viską"), Do = () => Unfold(true) }); m.Lines.Add(new() { Glyph = "\uE72C", Text = Say.T("Atnaujinti"), Keys = "F5", Do = () => Read(true) }); return m; }
        var l = files.Chosen.ToList(); bool one = l.Count == 1; m.Title = one ? t.Name : Menus.Count(l.Count); if (one && t.Folder && Info.Sign(t.Path) is System.Windows.Media.Imaging.BitmapSource s) m.Picture = s; else if (t.Pic != null) m.Picture = t.Pic; m.Facts = () => Shell.Size(l.Sum(x => x.Folder ? x.Inside : x.Size));
        if (one) { m.Lines.Add(new() { Glyph = t.Folder ? "\uE838" : "\uE8E5", Text = Say.T("Atidaryti"), Keys = Say.T("Enter"), Do = () => Open(t) }); if (!t.Folder) m.Lines.Add(new() { Glyph = "\uE7B3", Text = Say.T("Peržiūrėti"), Do = () => Look_(true) }); m.Lines.Add(Entry.Gap); }
        m.Lines.Add(new() { Glyph = "\uE838", Tint = Look.Accent, Text = Say.T("Išskleisti"), Do = () => Unfold(false) }); if (Other_ is { Real: true }) m.Lines.Add(new() { Glyph = "\uF413", Text = Say.T("Kopijuoti į kitą pusę"), Do = () => Across(false) }); m.Lines.Add(new() { Glyph = "\uE8C8", Text = Say.T("Kopijuoti"), Keys = Say.T("Ctrl+C"), Do = () => Verb("copy") }); return m;
    }

    /* ---- the word it is locked with ---- */
    Border? gate; PasswordBox? wordBox; bool trying;
    void Gate()
    {
        var b = Box_; bool on = b is { Shut: true } && whole.Count + (b.Hopeless ? 1 : 0) > 0 && !away; if (gate == null && !on) return; if (on) { if (gate != null) ground_.Children.Remove(gate); gate = MakeGate(b!); ground_.Children.Add(gate); } var g = gate!; if (on) { g.Go(OpacityProperty, 1, 200, 0); ((TranslateTransform)g.RenderTransform).Go(TranslateTransform.YProperty, 0, 280, 14); if (IsActive) Dispatcher.BeginInvoke(() => wordBox?.Focus()); } else { gate = null; wordBox = null; g.IsHitTestVisible = false; g.Go(OpacityProperty, 0, 150); var c = ground_; _ = Task.Delay(400).ContinueWith(_ => Dispatcher.BeginInvoke(() => c.Children.Remove(g))); }
    }
    Border MakeGate(Box b)
    {
        var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 6, 0) }; var k = Look.Icon("\uE72E", 15, Look.Of(Look.Accent)); k.Margin = new Thickness(0, 0, 12, 0); s.Children.Add(k); if (b.Hopeless)
        {
            var t = Look.Say(Say.T("Archyvas apsaugotas slaptažodžiu"), 13); t.Margin = new Thickness(0, 0, 14, 1); s.Children.Add(t); var with = Key("", () => { var h = Hand_; Side.Do(() => Shell.Verb([b.Root], "openas", h)); }, double.NaN, 34, 13, Look.Of("#2EFFFFFF"), 17); var w = Look.Say(Say.T("Atidaryti su"), 12.5, null, FontWeights.SemiBold); w.Margin = new Thickness(15, 0, 15, 1); with.Child = w; with.Background = Look.Of("#1EFFFFFF"); with.MouseLeave += (_, _) => with.Background = Look.Of("#1EFFFFFF"); s.Children.Add(with);
        }
        else
        {
            var hint = Look.Say(Say.T("Slaptažodis"), 13.5, Look.Faint); hint.IsHitTestVisible = false; hint.Margin = new Thickness(2, 0, 0, 1); var p = wordBox = new PasswordBox { Width = 230, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Look.Ink, CaretBrush = Look.Ink, FontSize = 14, FontFamily = Look.Text, VerticalAlignment = VerticalAlignment.Center, SelectionBrush = Look.Of(Look.Accent), FocusVisualStyle = null, ContextMenu = null, MaxLength = 200, PasswordChar = '\u2022' }; p.Template = new ControlTemplate(typeof(PasswordBox)) { VisualTree = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost") };
            var go = Key("\uE72A", () => Word(b), 34, 34, 13, Look.Of(Look.Accent), 17); p.PasswordChanged += (_, _) => { hint.Visibility = p.Password == "" ? Visibility.Visible : Visibility.Collapsed; p.Foreground = Look.Ink; }; p.KeyDown += (_, e) => { if (e.Key == K.Enter) { e.Handled = true; Word(b); } else if (e.Key == K.Escape) { e.Handled = true; if (p.Password != "") p.Password = ""; else Focus_(); } }; var g = new Grid { Width = 236 }; g.Children.Add(hint); g.Children.Add(p); s.Children.Add(g); s.Children.Add(go);
        }
        return new Border { CornerRadius = new CornerRadius(23), Height = 46, Background = Look.Of("#F61F1F22"), BorderBrush = Look.Of("#22FFFFFF"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 20), Child = s, Opacity = 0, RenderTransform = new TranslateTransform(0, 14), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 26, ShadowDepth = 7, Direction = 270, Opacity = .5 } };
    }
    /// <summary>Something was wanted that needs the word: its place is pointed at.</summary>
    void Ask_() { if (gate == null) Gate(); wordBox?.Focus(); if (gate != null) No(gate); }
    static void No(Border g) { if (Look.Still) return; var a = new DoubleAnimationUsingKeyFrames(); foreach (var (ms, x) in new[] { (0, 0.0), (60, -7), (140, 6), (220, -4), (300, 2), (380, 0) }) a.KeyFrames.Add(new EasingDoubleKeyFrame(x, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(ms)), new SineEase { EasingMode = EasingMode.EaseInOut })); g.RenderTransform.BeginAnimation(TranslateTransform.XProperty, a); }
    async void Word(Box b) { if (wordBox is not { } p || p.Password == "" || trying) return; trying = true; Busy(true); var w = p.Password; bool good; try { good = await Task.Run(() => b.Try(w)); } catch (Exception x) { App.Note(x); good = false; } trying = false; Busy(false); if (Box_ != b) return; if (good) { Focus_(); Read(false); foreach (var o in Application.Current.Windows.OfType<Browser>().SelectMany(x => new[] { x, x.twin })) if (o != null && o != this && o.Box_ == b) o.Read(false); return; } p.Foreground = Look.Danger; p.SelectAll(); if (gate != null) No(gate); }
}
