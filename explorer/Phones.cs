using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Onyx;

/// <summary>A phone, a camera or a player on a cable. It has no disc letter: Windows shows it only through its shell. Every question to it goes over the cable and may take seconds, so all of them are asked on threads of its own, and a long folder is shown as it comes.</summary>
sealed class Phone : Box
{
    const string Front = "::phone-", ThisPc = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}"; const int Patience = 25000;
    /// <summary>Its cable was pulled, or it does not answer any more.</summary>
    public sealed class Torn(string say) : IOException(say);
    public static bool Is(string? path) => path != null && path.StartsWith(Front, StringComparison.Ordinal); /** the name of a whole phone, null for anything else */ public static string? NameOf(string path) => Is(path) && path.IndexOf('\\') < 0 ? path[Front.Length..] : null;
    static bool On_ => Kept.Get("phones", "1") == "1"; static readonly Dictionary<string, Phone> met = new(StringComparer.OrdinalIgnoreCase); static volatile Phone[] all = []; static readonly ManualResetEventSlim looked = new();
    /// <summary>Those that stand at the side now.</summary>
    public static IReadOnlyList<Phone> Joined => On_ ? all : []; public static bool Here(string path) => Of(path) is Phone { There: true };

    readonly string name; byte[] root; bool there; public override bool There => there; public string Name => name;
    Phone(string name, byte[] id) : base(Front + name, Front + name) { this.name = name; root = id; Known(); }

    /* ---- which are there ---- */
    /// <summary>Looks anew; true when one came or went. Not on the window's thread.</summary>
    public static bool Look()
    {
        lock (turn) return Look_();
    }
    static readonly object turn = new(); static bool Look_()
    {
        var l = new List<(string name, string key, byte[] id)>(); try { if (On_ || Environment.GetEnvironmentVariable("ONYX_PHONES") != null) Sta(() => Gather(l)); } catch (Exception x) { App.Note(x); }
        lock (met)
        {
            var now = new List<Phone>(); foreach (var (n, key, id) in l) { if (!met.TryGetValue(key, out var p)) { var s = (Safe(n.Replace('\\', ' ').Replace('/', ' ')) ?? "?").Trim(); var one = s; for (int i = 2; met.Values.Any(o => o.name.Equals(one, StringComparison.OrdinalIgnoreCase)); i++) one = $"{s} ({i})"; met[key] = p = new(one, id); } if (!p.there) { p.root = id; p.Clear(); p.there = true; } now.Add(p); }
            bool other = !now.SequenceEqual(all); foreach (var o in all.Except(now)) { o.there = false; o.Clear(); } all = [.. now]; looked.Set(); return other;
        }
    }
    static void Gather(List<(string, string, byte[])> l)
    {
        /* for a test: name|folder;name|folder, read through the same doors as a phone */ if (Environment.GetEnvironmentVariable("ONYX_PHONES") is { } made) { foreach (var p in made.Split(';')) if (p.Split('|') is { Length: 2 } a && Directory.Exists(a[1])) l.Add((a[0], a[1], IdOf(Shell.Item(a[1])))); return; } if (Environment.GetEnvironmentVariable("ONYX_PLACES") != null) return;
        var e = Open(Shell.Item(ThisPc)); while (e.Next(1, out var i, out _) == 0 && i != null) try { /* a folder that lies on no disc, and whose name is that of a device */ i.GetAttributes(0x60000000, out var f); if ((f & 0x20000000) == 0 || (f & 0x40000000) != 0) continue; var key = Said(i, 0x80028000); if (key == null || !key.Contains(@"\\?\") && !key.Contains("{6ac27878-a6fa-4155-ba85-f98f491d4f33}", StringComparison.OrdinalIgnoreCase)) continue; l.Add((Said(i, 0) ?? Say.T("Telefonas"), key, IdOf(i))); } catch (Exception x) { App.Note(x); } finally { Marshal.ReleaseComObject(i); }
    }
    /** for a test: how many things This PC holds, and how many of them are devices; no names */ internal static string Counted() { int n = 0, d = 0; var w = System.Diagnostics.Stopwatch.StartNew(); Sta(() => { var e = Open(Shell.Item(ThisPc)); while (e.Next(1, out var i, out _) == 0 && i != null) { n++; i.GetAttributes(0x60000000, out var f); if ((f & 0x60000000) == 0x20000000) d++; } }); return $"{n} in This PC, {d} without a disc, {w.ElapsedMilliseconds} ms"; }
    /// <summary>The phone a path leads to, also right after the start, while nobody has looked yet.</summary>
    public static Phone? Enter(string path) { if (!looked.IsSet) { _ = Discs.All; looked.Wait(5000); } return Of(path) as Phone; }
    void Clear() { lock (pages) { foreach (var p in pages.Values) lock (p.Bell) { p.Bad ??= new Torn(Gone); p.Going = p.Whole = false; Monitor.PulseAll(p.Bell); } pages.Clear(); known.Clear(); hand?.BeginInvokeShutdown(DispatcherPriority.Send); hand = null; } }
    string Gone => Say.F("{0} neprijungtas", name);

    /* ---- its own thread ---- */
    Dispatcher? hand; long since;
    static Dispatcher Make_() { Dispatcher d = null!; using var up = new ManualResetEventSlim(); var t = new Thread(() => { d = Dispatcher.CurrentDispatcher; d.UnhandledException += (_, e) => { App.Note(e.Exception); e.Handled = true; }; up.Set(); Dispatcher.Run(); }) { IsBackground = true, Name = "phone" }; t.SetApartmentState(ApartmentState.STA); t.Start(); up.Wait(); return d; }
    /** folders go before pictures. One that has not answered for a long time is left to itself, and another hand is taken */ Task<T> Ask<T>(Func<T> f, bool first) { Dispatcher d; lock (pages) { if (hand != null && Volatile.Read(ref since) is > 0 and var t && Environment.TickCount64 - t > Patience) { hand.BeginInvokeShutdown(DispatcherPriority.Send); hand = null; Volatile.Write(ref since, 0); } d = hand ??= Make_(); } return d.InvokeAsync(() => { Volatile.Write(ref since, Environment.TickCount64); try { return f(); } finally { Volatile.Write(ref since, 0); } }, first ? DispatcherPriority.Normal : DispatcherPriority.Background).Task; }
    /// <summary>Done on a thread made for it: what is asked of the shell from any other one would come to the window's own thread.</summary>
    static void Sta(Action a) { System.Runtime.ExceptionServices.ExceptionDispatchInfo? bad = null; var t = new Thread(() => { try { a(); } catch (Exception x) { bad = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(x); } }) { IsBackground = true, Name = "phone files" }; t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); bad?.Throw(); }

    /* ---- its folders ---- */
    sealed class Page { public volatile Item[] Items = []; public bool Whole, Going, Shown, /** something came while it was read */ Late; public long At; public Exception? Bad; public readonly object Bell = new(); }
    readonly Dictionary<string, Page> pages = new(StringComparer.OrdinalIgnoreCase); readonly ConcurrentDictionary<string, Item> known = new(StringComparer.OrdinalIgnoreCase); readonly ConcurrentDictionary<string, double> forms = new(StringComparer.OrdinalIgnoreCase); int count;
    /// <summary>What lies in a folder of it. A new look begins when the last one is older than two seconds; meanwhile the old one is shown. Without "whole" the first ones are enough, and the rest is told of when it comes.</summary>
    Item[] Wait(string at, bool whole)
    {
        if (!there) throw new Torn(Gone); Page? p; bool go = false; long began = Environment.TickCount64; lock (pages) { if (!pages.TryGetValue(at, out p)) pages[at] = p = new(); if (!p.Going && (!p.Whole || began - p.At > 2000)) { p.Going = go = true; p.Bad = null; } } if (go) List(at, p);
        lock (p.Bell) { while (!p.Whole && p.Bad == null) { long gone = Environment.TickCount64 - began; if (!whole && p.Items.Length > 0 && gone > 260) { p.Shown = true; break; } if (gone > (whole ? 4 : 1) * Patience) throw new Torn(Say.F("{0} neatsako", name)); Monitor.Wait(p.Bell, 60); } if (p.Bad != null && !p.Whole) throw p.Bad; return p.Items; }
    }
    /** more of it is still coming */ public bool Going(string path) { lock (pages) return pages.TryGetValue(Inner(path), out var p) && p.Going && !p.Whole; } /** asked for anew: something was brought there */ void Stale(string at) { lock (pages) if (pages.TryGetValue(at, out var p)) p.At = -9000; }
    Item? Locate(string at) { if (known.TryGetValue(at, out var i) && i.Id != null) return i; Wait(Path.GetDirectoryName(at) ?? "", true); return known.GetValueOrDefault(at); }
    static readonly int slow = int.TryParse(Environment.GetEnvironmentVariable("ONYX_PHONE_SLOW"), out var n) ? n : 0;
    void List(string at, Page p)
    {
        var l = new List<Item>(); var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var old = p.Items.ToDictionary(i => i.Name, StringComparer.OrdinalIgnoreCase); IItems? e = null; int steps = 0; long told = Environment.TickCount64; byte[] id;
        try { id = at == "" ? root : Locate(at)?.Id ?? throw new DirectoryNotFoundException(); } catch (Exception x) { End(x); return; }
        void End(Exception? x)
        {
            bool tell; lock (p.Bell) { var n = l.ToArray(); tell = x != null ? p.Whole || p.Shown : p.Shown || p.Whole && !(n.Length == p.Items.Length && n.Zip(p.Items).All(z => ReferenceEquals(z.First, z.Second))); if (x == null) p.Items = n; p.Bad = x; p.Whole = x == null; p.Shown = p.Going = false; p.At = p.Late ? -9000 : Environment.TickCount64; tell |= p.Late; p.Late = false; Monitor.PulseAll(p.Bell); } if (tell) Browser.Grew(at == "" ? Root : Root + "\\" + at);
            /* locked: it shows nothing until somebody allows it on its screen. Then its folders are there by themselves */ if (x == null && Closed_(at)) _ = Task.Delay(2500).ContinueWith(_ => { if (there && Browser.Shows(Root)) try { Wait(at, false); } catch { } });
        }
        void Step()
        {
            try
            {
                if (!there) { End(new Torn(Gone)); return; } e ??= Open(From(id)); long end = Environment.TickCount64 + 110; do { if (e.Next(1, out var i, out _) != 0 || i == null) { End(null); return; } try { if (slow > 0) Thread.Sleep(slow); if (Read(i, at, names, old) is { } o) { l.Add(o); known[o.Name] = o; } } finally { Marshal.ReleaseComObject(i); } } while (Environment.TickCount64 < end);
                if (!p.Whole) { lock (p.Bell) { p.Items = l.ToArray(); Monitor.PulseAll(p.Bell); } if (p.Shown && Environment.TickCount64 - told > 900) { told = Environment.TickCount64; Browser.Grew(at == "" ? Root : Root + "\\" + at); } } Next(++steps % 3 != 0); /* now and then the pictures get their turn */
            }
            catch (Exception x) { End(x); }
        }
        void Next(bool first) => Ask(() => { Step(); return 0; }, first).ContinueWith(_ => End(new Torn(Gone)), TaskContinuationOptions.OnlyOnCanceled); Next(true);
    }
    Item? Read(IShellItem i, string at, HashSet<string> names, Dictionary<string, Item> old)
    {
        i.GetAttributes(0x20400000, out var f); bool folder = (f & 0x20000000) != 0 && (f & 0x400000) == 0; var j = (IItem2)i; var n = folder ? null : Word(j, Original) ?? Word(j, FileName); n ??= Said(i, 0); if (n == null) return null; if (!folder && Path.GetExtension(n) == "" && Word(j, Ending) is { Length: > 1 } e) n += e; if (Safe(n.Replace('\\', '_').Replace('/', '_')) is not { } s) return null;
        /* two of the same name may lie side by side there */ var one = s; for (int k = 2; !names.Add(one); k++) one = $"{Path.GetFileNameWithoutExtension(s)} ({k}){Path.GetExtension(s)}"; var name = at == "" ? one : at + "\\" + one; long size = folder ? -1 : j.GetUInt64(Size_, out var u) == 0 || j.GetUInt64(Size2, out u) == 0 ? (long)u : 0; DateTime when = default; foreach (var k in new[] { Changed, Dated, Born }) if (j.GetFileTime(k, out long t) == 0 && t > 0) { try { when = DateTime.FromFileTime(t); } catch (ArgumentOutOfRangeException) { continue; } break; }
        if (old.TryGetValue(name, out var was) && was.Folder == folder && was.Size == size && was.When == when) { was.Id = IdOf(i); return was; } return new Item { Name = name, Folder = folder, Size = size, When = when, Id = IdOf(i), Nth = Interlocked.Increment(ref count) };
    }
    /** nothing is seen in it, not even a storage: it waits for somebody to unlock it and to allow it */ bool Closed_(string at) { if (at.Contains('\\')) return false; lock (pages) return pages.GetValueOrDefault("") is { Whole: true } r && (at == "" ? r.Items.Length == 0 : r.Items.Length == 1 && pages.GetValueOrDefault(at) is { Whole: true, Items.Length: 0 }); }
    public bool Closed(string path) => Closed_(Inner(path));

    /* ---- looked into like a folder ---- */
    public override Item? Find(string path) => known.GetValueOrDefault(Inner(path)); protected override void Load() { if (!there) throw new Torn(Gone); }
    protected override List<Item> Of_(string path) { lock (pages) return pages.GetValueOrDefault(Inner(path))?.Items.ToList() ?? []; }
    Thing Shown_(Item i) { var t = Make(i); if (t.Photo) t.Aspect = forms.GetValueOrDefault(i.Name, 4 / 3.0); return t; }
    public override List<Thing> Things(string path) => Wait(Inner(path), false).Select(Shown_).ToList();
    public override List<string> Folders(string path) => Wait(Inner(path), true).Where(i => i.Folder).Select(i => Root + "\\" + i.Name).ToList();
    /** only what lies right in it: to weigh all of it would take minutes */ public override (int files, int folders, long size) Count(string path) { var l = Wait(Inner(path), true); return (l.Count(i => !i.Folder), l.Count(i => i.Folder), -1); }
    public override Kind? Mostly(string path) => Path.GetFileName(path).ToLowerInvariant() switch { "dcim" or "camera" or "pictures" or "screenshots" => Kind.Photo, "music" or "ringtones" or "alarms" or "notifications" or "podcasts" or "recordings" => Kind.Music, "movies" or "video" or "videos" => Kind.Film, "documents" => Kind.Paper, _ => base.Mostly(path) };
    public override List<string> Photos(string path) => []; public override (int w, int h)? Shape(string path) => null;
    /// <summary>These, and everything in those that are folders.</summary>
    public List<Item> Deep(IEnumerable<Item>? of, Func<bool> stop) { var o = new List<Item>(); var way = new Queue<Item>(of ?? Wait("", true)); while (way.Count > 0) { if (stop()) return o; var i = way.Dequeue(); o.Add(i); if (i.Folder) foreach (var x in Wait(i.Name, true)) way.Enqueue(x); } return o.Distinct().ToList(); }
    public override List<Item> Below(IEnumerable<Item>? of) => Deep(of, () => false);
    /// <summary>Goes through its folders for these words; what is found is told of on the way.</summary>
    public void Seek(string path, string q, Action<List<Thing>> some, Func<bool> stop)
    {
        var w = new Quest(q); var at = Inner(path); var found = new List<Thing>(); var way = new Queue<string>([at]); long began = Environment.TickCount64, told = began; while (way.Count > 0 && found.Count < Onyx.Seek.Most && Environment.TickCount64 - began < 60000) { if (stop()) return; Item[] l; try { l = Wait(way.Dequeue(), true); } catch (Exception x) when (x is not Torn) { continue; } foreach (var i in l) { if (i.Folder) way.Enqueue(i.Name); var up = Path.GetDirectoryName(i.Name) ?? ""; /* what lies right here is shown already */ if (up.Length <= at.Length || !w.Fits(i.Leaf)) continue; var t = Shown_(i); t.Note = up[(at == "" ? 0 : at.Length + 1)..]; found.Add(t); } if (Environment.TickCount64 - told > 700) { told = Environment.TickCount64; some(found.ToList()); } } some(found);
    }

    /* ---- pictures and copies ---- */
    /// <summary>The small picture the phone itself has of a photo or a film: nothing else goes over the cable for it.</summary>
    public override BitmapSource? Picture(string path, int size)
    {
        if (!there || Find(path) is not { Folder: false, Id: { } id } i) return null; try { var t = Ask(() => { if (!Browser.Shows(Path.GetDirectoryName(path)!)) return null; var f = (IShellItemImageFactory)From(id); try { if (slow > 0) Thread.Sleep(slow * 3); return f.GetImage(new SIZE { W = size, H = size }, 0x9, out var h) == 0 ? Images.FromHandle(h, true) : null; } finally { Marshal.ReleaseComObject(f); } }, false); if (!t.Wait(Patience)) return null; if (t.Result is { PixelHeight: > 0 } b) forms[i.Name] = Math.Clamp(b.PixelWidth / (double)b.PixelHeight, .4, 3.2); return t.Result; } catch (Exception) { return null; }
    }
    readonly object pull = new(); long lent;
    /** only what is small is brought over for a picture of it, one at a time */ public override T? Lent<T>(string path, Func<string, T?> f) where T : class
    {
        if (!there || Find(path) is not { Folder: false } i || i.Size > (Images.IsPhoto(i.Name) ? 14L << 20 : 2L << 20)) return null; var to = Where(i); bool Left() => !there || !Browser.Shows(Path.GetDirectoryName(path)!); bool keep; lock (pull) { if (Left()) return null; if (!Good(i, to)) { try { Out([i], Where, null, Left, false, true); } catch (Exception) { return null; } if (!File.Exists(to)) return null; lent += i.Size; } keep = lent < 300L << 20; } try { return f(to); } finally { if (!keep) try { File.Delete(to); } catch { } }
    }
    static bool Good(Item i, string f) { try { return new FileInfo(f) is { Exists: true } x && x.Length == i.Size; } catch { return false; } }
    public override List<string> Copies(IEnumerable<string> paths, Job? job = null, Func<bool>? stop = null, bool keep = true)
    {
        var l = These(paths); busy |= keep; var all = Deep(l, () => stop?.Invoke() == true || job?.Stop == true).Where(i => i.Folder || !Good(i, Where(i))).ToList(); if (Carry.Room(Path.GetTempPath()) is >= 0 and var room && room < all.Sum(i => Math.Max(0, i.Size)) + (512L << 20)) throw new IOException("full"); Out(all, Where, job, stop); return l.Select(Where).ToList();
    }
    /** a long one is seen on its way, and can be stopped */ public override string Copy(string path, bool keep = true)
    {
        if (Locate(Inner(path)) is not { } i) throw new FileNotFoundException(); if (i.Size < 24 << 20) return Copies([path], null, null, keep)[0]; var job = Jobs.Begin(Job.Sort.Copy, "", 1); try { var f = Copies([path], job, null, keep)[0]; return job.Stop ? throw new OperationCanceledException() : f; } finally { Jobs.End(job); }
    }
    protected override void Feed(Dictionary<int, Item> files, Func<bool> halt, Func<Item, Stream, bool> write, Action<Item, Exception>? miss) => Sta(() =>
    {
        foreach (var i in files.Values.OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)) { if (halt()) return; try { if (!there) throw new Torn(Gone); using var s = new Pipe(From(i.Id ?? Locate(i.Name)?.Id ?? throw new FileNotFoundException(i.Leaf))); if (!write(i, s)) return; } catch (Exception x) when (x is COMException or FileNotFoundException or DirectoryNotFoundException or InvalidCastException or Cut) { /* one file, or the whole phone? */ if (!Alive()) { _ = Discs.Look(); throw new Torn(Gone); } if (miss == null) throw new IOException(x.Message, x.HResult); miss(i, x); } }
    });
    bool Alive() { if (!there) return false; try { return Open(From(root)).Next(1, out _, out _) >= 0; } catch { return false; } }
    /** the reading broke off, not the writing */ sealed class Cut(int hr) : IOException("cable", hr);
    sealed class Pipe : Stream
    {
        readonly IStream s; byte[]? own; readonly IntPtr got = Marshal.AllocCoTaskMem(8); public Pipe(IShellItem i) { var h = StreamOf; var g = typeof(IStream).GUID; i.BindToHandler(IntPtr.Zero, ref h, ref g, out var o); s = (IStream)o; }
        public override int Read(byte[] b, int at, int n) { bool straight = at == 0 && n == b.Length; try { if (straight) s.Read(b, n, got); else { if (own == null || own.Length < n) own = new byte[n]; s.Read(own, n, got); } } catch (Exception x) { throw new Cut(x.HResult); } int k = Marshal.ReadInt32(got); if (!straight && k > 0) Buffer.BlockCopy(own!, 0, b, at, k); return k; }
        protected override void Dispose(bool d) { if (d) { Marshal.FreeCoTaskMem(got); try { Marshal.ReleaseComObject(s); } catch { } } base.Dispose(d); }
        public override bool CanRead => true; public override bool CanSeek => false; public override bool CanWrite => false; public override long Length => throw new NotSupportedException(); public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); } public override void Flush() { } public override long Seek(long o, SeekOrigin w) => throw new NotSupportedException(); public override void SetLength(long v) => throw new NotSupportedException(); public override void Write(byte[] b, int o, int n) => throw new NotSupportedException();
    }

    /* ---- brought onto it ---- */
    /** a phone takes nothing beside its storages, only into them */ public bool Takes_(string path) => there && Inner(path) != "";
    /// <summary>The folder of it as the shell knows it. For the thread that asks.</summary>
    internal IShellItem Item_(string path) => From((Locate(Inner(path)) ?? throw new DirectoryNotFoundException()).Id!); long said;
    /// <summary>One has been laid there: it is seen right away, and the folder is read anew behind it.</summary>
    internal void Came(string path, string from, IShellItem? made)
    {
        var at = Inner(path); Item? i = null; var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase); if (made != null) try { i = Read(made, at, names, []); } catch { } bool dir = Directory.Exists(from); i ??= new Item { Name = at + "\\" + Path.GetFileName(from), Folder = dir, Size = dir ? -1 : new FileInfo(from).Length, When = File.GetLastWriteTime(from), Nth = Interlocked.Increment(ref count) };
        lock (pages) if (pages.TryGetValue(at, out var p)) lock (p.Bell) { if (p.Whole && (i.Id != null || p.Items.All(x => !x.Name.Equals(i.Name, StringComparison.OrdinalIgnoreCase)))) { p.Items = [.. p.Items.Where(x => !x.Name.Equals(i.Name, StringComparison.OrdinalIgnoreCase)), i]; known[i.Name] = i; } p.Late = p.Going; } if (Environment.TickCount64 - said > 600) { said = Environment.TickCount64; Browser.Grew(path); }
    }
    internal void Came(string path) { Stale(Inner(path)); Browser.Grew(path); }

    /* ---- the shell ---- */
    static readonly Guid Children = new("94f60519-2850-4924-aa5a-d15e84868039"), StreamOf = new("1CEBB3AB-7C10-499a-A417-92CA16C4CB83");
    [StructLayout(LayoutKind.Sequential, Pack = 4)] readonly struct Key(string g, uint n) { readonly Guid a = new(g); readonly uint b = n; }
    static readonly Key FileName = new("41CF5AE0-F75A-4806-BD87-59C7D9248EB9", 100), Original = new("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C", 12), Size2 = new("EF6B490D-5CD8-437A-AFFC-DA8B60EE4A3C", 11), Ending = new("E4F10A3C-49E6-405D-8288-A23BD4EEAA6C", 100), Size_ = new("B725F130-47EF-101A-A5F1-02608C9EEBAC", 12), Changed = new("B725F130-47EF-101A-A5F1-02608C9EEBAC", 14), Born = new("B725F130-47EF-101A-A5F1-02608C9EEBAC", 15), Dated = new("F7DB74B4-4287-4103-AFBA-F1B13DCD75CF", 100);
    static IItems Open(IShellItem i) { var h = Children; var g = typeof(IItems).GUID; i.BindToHandler(IntPtr.Zero, ref h, ref g, out var o); return (IItems)o; }
    static string? Said(IShellItem i, uint kind) { try { i.GetDisplayName(kind, out var p); var s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return string.IsNullOrWhiteSpace(s) ? null : s; } catch { return null; } }
    static string? Word(IItem2 i, in Key k) { if (i.GetString(k, out var p) != 0 || p == IntPtr.Zero) return null; var s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return string.IsNullOrWhiteSpace(s) ? null : s; }
    static byte[] IdOf(IShellItem i) { Marshal.ThrowExceptionForHR(SHGetIDListFromObject(i, out var p)); try { var b = new byte[ILGetSize(p)]; Marshal.Copy(p, b, 0, b.Length); return b; } finally { Marshal.FreeCoTaskMem(p); } }
    static unsafe IShellItem From(byte[] id) { fixed (byte* p = id) { var g = typeof(IShellItem).GUID; Marshal.ThrowExceptionForHR(SHCreateItemFromIDList((IntPtr)p, ref g, out var o)); return (IShellItem)o; } }
    [DllImport("shell32")] static extern int SHGetIDListFromObject([MarshalAs(UnmanagedType.IUnknown)] object o, out IntPtr id); [DllImport("shell32")] static extern uint ILGetSize(IntPtr id); [DllImport("shell32")] static extern int SHCreateItemFromIDList(IntPtr id, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out object o);
    [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IItems { [PreserveSig] int Next(uint n, out IShellItem? i, out uint got); [PreserveSig] int Skip(uint n); [PreserveSig] int Reset(); }
    [ComImport, Guid("7E9FB0D3-919F-4307-AB2E-9B1860310C93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItem2
    {
        void BindToHandler(IntPtr bc, ref Guid bhid, ref Guid iid, out IntPtr o); void GetParent(out IntPtr p); void GetDisplayName(uint kind, out IntPtr name); void GetAttributes(uint mask, out uint a); void Compare(IntPtr o, uint hint, out int order);
        void GetPropertyStore(int f, ref Guid iid, out IntPtr o); void GetPropertyStoreWithCreateObject(int f, IntPtr u, ref Guid iid, out IntPtr o); void GetPropertyStoreForKeys(IntPtr keys, uint n, int f, ref Guid iid, out IntPtr o); void GetPropertyDescriptionList(IntPtr k, ref Guid iid, out IntPtr o); void Update(IntPtr bc); void GetProperty(in Key k, IntPtr v); [PreserveSig] int GetCLSID(in Key k, out Guid v);
        [PreserveSig] int GetFileTime(in Key k, out long v); [PreserveSig] int GetInt32(in Key k, out int v); [PreserveSig] int GetString(in Key k, out IntPtr v); [PreserveSig] int GetUInt32(in Key k, out uint v); [PreserveSig] int GetUInt64(in Key k, out ulong v); [PreserveSig] int GetBool(in Key k, out int v);
    }
}

public static partial class Carry
{
    /** the same file, brought before: a clock that was set forward an hour since then does not make it another one */ static bool Same(string f, Box.Item i) { try { var x = new FileInfo(f); if (!x.Exists || x.Length != i.Size) return false; if (i.When.Year < 1981) return true; var d = Math.Abs((x.LastWriteTime - i.When).TotalSeconds); return d < 3 || d < 14 * 3600 + 3 && d % 3600 is < 3 or > 3597; } catch { return false; } }
    /// <summary>Brings files from a phone. What was brought before is left out, a folder of the same name takes in what is new, and whatever has arrived whole stays, also when the cable is pulled on the way.</summary>
    internal static List<string> Fetch(Phone from, IReadOnlyCollection<string> chosen, string to)
    {
        var made = new List<string>(); var fresh = new List<string>(); var job = Jobs.Begin(Job.Sort.Copy, to, chosen.Count); var part = Path.Combine(to, Passing(to, from.Name)); Note(job, [new('P', from.Root, part, "")]); try
        {
            var tops = from.These(chosen); var ends = new Dictionary<Box.Item, string>(); long sum = 0; foreach (var t in tops) { job.Now = t.Leaf; int k = t.Name.Length - t.Leaf.Length; bool born = !There(Path.Combine(to, t.Leaf)), any = false; foreach (var i in from.Deep([t], () => job.Stop)) { var end = Path.Combine(to, i.Name[k..]); if (i.Folder) { if (File.Exists(end)) throw new IOException(end, unchecked((int)0x800700B7)); Directory.CreateDirectory(end); any = true; continue; } if (Same(end, i)) continue; if (There(end)) end = Free(end); ends[i] = end; sum += i.Size; any = true; if (!t.Folder) made.Add(end); else if (!born) fresh.Add(end); } if (t.Folder && born && any) made.Add(Path.Combine(to, t.Leaf)); }
            if (job.Stop || ends.Count == 0) return made; if (Room(to) is >= 0 and var room && room < sum) { job.Asking = true; bool go = Questions.Room(to, sum, room); job.Asking = false; if (!go) { job.Stop = true; return made; } }
            Directory.CreateDirectory(part); var left = ends.Keys.ToList(); while (true)
            {
                var missed = new List<(Box.Item i, int why)>(); from.Out(left, i => ends[i], job, null, true, false, i => Path.Combine(part, i.Nth.ToString()), (i, x) => missed.Add((i, x.HResult))); if (missed.Count == 0 || job.Stop) break; job.Asking = true; bool again = Questions.Missed(Job.Sort.Copy, missed.Select(m => new Miss(from.Root + "\\" + m.i.Name, to, m.why)).ToList()); job.Asking = false; if (!again) { job.Left = missed.Count; break; } job.Next(); left = missed.Select(m => m.i).ToList();
            }
            return made.Where(There).ToList();
        }
        finally { try { if (Directory.Exists(part)) Directory.Delete(part, true); } catch { } var done = made.Concat(fresh).Where(There).ToList(); if (done.Count > 0) Remember(new(What.Made, done.Select(m => ("", m)).ToList(), [])); Note(job, null); Jobs.End(job); Told(); }
    }
    /// <summary>Takes files onto a phone, by Windows' own copying: only it can write there. What a camera or a phone does not let in is told of.</summary>
    internal static void Send(IReadOnlyCollection<string> files, Phone to, string folder)
    {
        var l = files.Where(There).ToList(); if (l.Count == 0) return; Exception? bad = null; var job = Jobs.Begin(Job.Sort.Copy, folder, l.Count); var t = new Thread(() => { try { var place = to.Item_(folder); var w = Engine(job, null, Calm, l, o => { foreach (var f in l) o.CopyItem(Shell.Item(f), place, null, IntPtr.Zero); }, false, (f, made) => to.Came(folder, f, made)); if (w.Missed.Count > 0 && !job.Stop) { job.Left = w.Missed.Count; job.Asking = true; Questions.Missed(Job.Sort.Copy, w.Missed); job.Asking = false; } } catch (Exception x) { bad = x; } }) { IsBackground = true, Name = "phone files" }; t.SetApartmentState(ApartmentState.STA); t.Start(); t.Join(); Jobs.End(job); to.Came(folder); if (bad != null) throw to.There ? bad : new Phone.Torn(Say.F("{0} neprijungtas", to.Name));
    }
}

public sealed partial class Browser
{
    /// <summary>A folder of a phone has shown more of itself: whoever looks at it looks again.</summary>
    internal static void Grew(string path) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => { foreach (var o in System.Windows.Application.Current.Windows.OfType<Browser>().SelectMany(x => new[] { x, x.twin })) if (o?.now != null && string.Equals(o.now.Path, path, StringComparison.OrdinalIgnoreCase)) o.Read(true); });
    static string Pictures => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
    void Fetch(Phone p, string to, bool show) { var l = files.Chosen.Select(t => t.Path).ToList(); if (l.Count > 0) Taken(p, l, to, show); }
    void Send(Phone p, IReadOnlyCollection<string> l, string to) { if (l.Count > 0 && p.Takes_(to)) Packs.Do(() => { Carry.Send(l, p, to); return ""; }, Say.T("Nepavyko nukopijuoti")); }
    /** what was copied elsewhere is laid down here */ void Laid(Phone p) { var at = now.Path; Side.Do(() => { var l = Ops.Files; Dispatcher.BeginInvoke(() => Send(p, l, at)); }); }
    MenuModel PhoneMenu(Thing? t, Phone p)
    {
        var m = new MenuModel(); if (t == null) { m.Title = NameOf(now.Path); if (p.Takes_(now.Path)) m.Lines.Add(new() { Glyph = "\uE77F", Text = Say.T("Įklijuoti"), Keys = Say.T("Ctrl+V"), Enabled = Ops.HasFiles, Do = () => Laid(p) }); m.Lines.Add(new() { Glyph = "\uE72C", Text = Say.T("Atnaujinti"), Keys = "F5", Do = () => Read(true) }); return m; }
        var c = files.Chosen.ToList(); bool one = c.Count == 1; m.Title = one ? t.Name : Menus.Count(c.Count); if (one && t.Folder && Info.Sign(t.Path) is BitmapSource s) m.Picture = s; else if (t.Pic != null) m.Picture = t.Pic; if (c.All(x => !x.Folder)) m.Facts = () => Shell.Size(c.Sum(x => x.Size));
        if (one) { m.Lines.Add(new() { Glyph = t.Folder ? "\uE838" : "\uE8E5", Text = Say.T("Atidaryti"), Keys = Say.T("Enter"), Do = () => Open(t) }); if (!t.Folder) m.Lines.Add(new() { Glyph = "\uE7B3", Text = Say.T("Peržiūrėti"), Do = () => Look_(true) }); m.Lines.Add(Entry.Gap); }
        m.Lines.Add(new() { Glyph = "\uE8B9", Tint = Look.Accent, Text = Say.F("Kopijuoti į „{0}“", NameOf(Pictures)), Do = () => Fetch(p, Pictures, true) }); if (Other_ is { Real: true }) m.Lines.Add(new() { Glyph = "\uF413", Text = Say.T("Kopijuoti į kitą pusę"), Do = () => Across(false) }); m.Lines.Add(new() { Glyph = "\uE8C8", Text = Say.T("Kopijuoti"), Keys = Say.T("Ctrl+C"), Do = () => Verb("copy") }); return m;
    }
    /// <summary>Copied with Ctrl+C: our own windows take it straight from the phone. For other programs what is not too large is brought aside right away.</summary>
    void Copy(Phone p)
    {
        var l = files.Chosen.Select(t => t.Path).ToList(); if (l.Count == 0) return; bool small = files.Chosen.All(t => !t.Folder) && files.Chosen.Sum(t => t.Size) < 500L << 20; Side.Do(() => { uint n = Ops.Boxed(l, null); if (small) Task.Run(() => { var real = p.Copies(l, null, () => Ops.Number != n); if (Ops.Number != n) return; Writable(real); Side.Do(() => { if (Ops.Number == n) Ops.Boxed(l, real); }); }).ContinueWith(t => App.Note(t.Exception!.InnerException!), TaskContinuationOptions.OnlyOnFaulted); });
    }
}
