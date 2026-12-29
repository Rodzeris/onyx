using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace Onyx;

/// <summary>What Windows' copy engine tells whoever shows its progress, and asks of him: go on, wait, stop.</summary>
[ComImport, Guid("0C9FB851-E5C9-43EB-A370-F0677B13874C"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMeter
{
    [PreserveSig] int StartProgressDialog(IntPtr owner, uint flags); [PreserveSig] int StopProgressDialog(); [PreserveSig] int SetOperation(uint action); [PreserveSig] int SetMode(uint mode);
    [PreserveSig] int UpdateProgress(ulong points, ulong allPoints, ulong size, ulong allSize, ulong items, ulong allItems); [PreserveSig] int UpdateLocations(IntPtr from, IntPtr to, IntPtr item);
    [PreserveSig] int ResetTimer(); [PreserveSig] int PauseTimer(); [PreserveSig] int ResumeTimer(); [PreserveSig] int GetMilliseconds(out ulong gone, out ulong left); [PreserveSig] int GetOperationStatus(out int status);
}

/// <summary>One piece of work on files. Written by the thread that does it, read ten times a second by the windows that show it.</summary>
public sealed class Job(Job.Sort kind, string to, int count, IntPtr over = 0)
{
    public enum Sort { Copy, Move, Bin, Delete, Back, Unpack, Pack }
    public readonly Sort Kind = kind; /** the folder it goes to */ public readonly string To = to; public readonly int Count = count; /** the folder it comes from, when there is one to be named */ public string From = ""; /** the explorer window it was begun in: its own window opens over that one */ public readonly IntPtr Over_ = over; public readonly long Began = Environment.TickCount64;
    long bytes, allBytes, items, allItems, points, allPoints; public long Bytes => Volatile.Read(ref bytes); public long AllBytes => Volatile.Read(ref allBytes); public long Items => Volatile.Read(ref items); public long AllItems => Volatile.Read(ref allItems);
    /** the file it is at */ public volatile string Now = ""; public volatile bool Paused, Stop, Over, Asking; /** what could not be done, and was left */ public volatile int Left;
    /// <summary>Only when the size says how far it is: a move on the same disc carries no bytes.</summary>
    public bool Heavy => AllBytes > 0 && Kind is Sort.Copy or Sort.Move or Sort.Unpack or Sort.Pack; long doneBytes, doneItems;
    internal void At(ulong p, ulong pAll, ulong size, ulong sizeAll, ulong item, ulong itemAll) { Volatile.Write(ref points, (long)p); Volatile.Write(ref allPoints, (long)pAll); Volatile.Write(ref allBytes, doneBytes + (long)sizeAll); Volatile.Write(ref bytes, doneBytes + (long)size); Volatile.Write(ref allItems, doneItems + (long)itemAll); Volatile.Write(ref items, doneItems + (long)item); }
    /** for work that only counts */ internal void Of(long done, long all) { Volatile.Write(ref items, done); Volatile.Write(ref allItems, all); Volatile.Write(ref points, done); Volatile.Write(ref allPoints, all); }
    /** another try begins: what is behind stays behind */ internal void Next() { doneBytes = bytes; doneItems = items; }

    /* ---- what the windows show; only their thread writes here ---- */
    public double Share { get; private set; } public double Speed { get; private set; } /** seconds, or -1 while nobody can tell */ public double Rest { get; private set; } = -1; public readonly List<(double at, double speed)> Line = new(); double before; long at = -1; double even; bool seen; public long Ended;
    /// <summary>Short work is never shown: nothing flickers up for it.</summary>
    public bool Shown { get { if (!seen && !Over && Environment.TickCount64 - Began > 800) seen = true; return seen; } }
    /** a file costs time by itself, however small it is: about as much as half a million bytes */ static double Toil(long bytes, long items) => bytes + items * 524288.0; double toilWas;
    internal void Look()
    {
        long now = Environment.TickCount64; if (at < 0) { at = now; before = Bytes; return; } double dt = (now - at) / 1000.0; if (dt < .05) return; at = now; double p = Volatile.Read(ref allPoints) is > 0 and var pa ? Volatile.Read(ref points) / (double)pa : 0, share = Heavy ? Toil(Bytes, Items) / Math.Max(1, Toil(AllBytes, AllItems)) : doneItems > 0 || p == 0 ? AllItems > 0 ? Items / (double)AllItems : 0 : p; Share = Over && Left == 0 && !Stop ? 1 : Math.Clamp(Math.Max(Share, share), 0, 1);
        double done = Heavy ? Bytes : Items, v = Math.Max(0, done - before) / dt; before = done; if (Paused || Asking) { Rest = -1; return; } Speed = Speed <= 0 ? v : Speed + (v - Speed) * (1 - Math.Exp(-dt / .7)); /* the time left is reckoned by the toil, not by the bytes alone */ double toil = Heavy ? Toil(Bytes, Items) : Items, u = Math.Max(0, toil - toilWas) / dt; toilWas = toil; even = even <= 0 ? u : even + (u - even) * (1 - Math.Exp(-dt / 6)); double left = (Heavy ? Toil(AllBytes, AllItems) : AllItems) - toil; Rest = now - Began > 1800 && even > 0 && left >= 0 ? left / even : -1;
        if (Line.Count == 0 || Share - Line[^1].at > .004) Line.Add((Share, Speed)); else if (Line.Count > 0 && Share >= Line[^1].at) Line[^1] = (Line[^1].at, (Line[^1].speed + Speed) / 2);
    }
}

/// <summary>All work that goes on now. The lists here belong to the window's thread; anyone may begin and end.</summary>
public static class Jobs
{
    static readonly List<Job> all = new(); static DispatcherTimer? clock; static int shown;
    public static IReadOnlyList<Job> All => all;
    /// <summary>One came, went, or has now lasted long enough to be shown.</summary>
    public static event Action? Changed; /** ten times a second while there is any */ public static event Action? Tick;
    static void Ui(Action a) { if (System.Windows.Application.Current?.Dispatcher is { } d) d.BeginInvoke(a); }
    public static Job Begin(Job.Sort kind, string to, int count) { var j = new Job(kind, to, count, Native.GetForegroundWindow() is var f && Browser.Near(f, null) ? f : IntPtr.Zero); Leave.In(j); Ui(() => { all.Add(j); if (clock == null) { clock = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(100) }; clock.Tick += (_, _) => Go(); } clock.Start(); JobWindow.Begin(); }); return j; }
    public static void End(Job j) { j.Ended = Environment.TickCount64; j.Over = true; Leave.Out(j); }
    static void Go()
    {
        long now = Environment.TickCount64; foreach (var j in all) j.Look(); /* its end is seen for a moment, then it goes */ all.RemoveAll(j => j.Over && (!j.Shown || j.Stop || now - j.Ended > (j.Left > 0 ? 1600 : 900))); int n = all.Count(j => j.Shown); if (n != shown || all.Count == 0) { shown = n; News.Tell(Changed); } News.Tell(Tick); if (all.Count == 0) clock!.Stop();
    }
    /// <summary>For pictures of it: a job in the middle of its way.</summary>
    internal static void Pretend(Job j) { all.Add(j); shown = all.Count; News.Tell(Changed); News.Tell(Tick); }
}

/// <summary>Two files that want the same name.</summary>
public sealed class Clash { public string From = "", Dir = "", To = ""; public bool FromFolder, ToFolder; public bool Same => !FromFolder && !ToFolder; public long FromSize, ToSize; public DateTime FromWhen, ToWhen; }
public enum Choice { None, Replace, Skip, Both, /** the one that was changed later stays */ Newer, /** the whole work is given up */ Stop }

public static partial class Carry
{
    /// <summary>Our own way of carrying files, with our own progress and questions. Off = Windows' own windows again.</summary>
    public static bool Own => Kept.Get("jobs", "1") == "1";
    /** One thing to be carried. Place = the file whose place it takes, once it has arrived under a passing name */ sealed record Take(string From, string Dir, string? Name, string? Place);
    sealed class Plan { public readonly List<Take> All = new(); public readonly List<Clash> Clashes = new(); /** folders whose things go one by one into another one */ public readonly List<string> Husks = new(); public readonly List<Miss> Missed = new(); public int Skipped; }
    /// <summary>What could not be done, and why.</summary>
    public sealed record Miss(string Path, string Dir, int Why, bool Throw = false) { /** for a file that only waits to take its place */ public string? Arrived; }

    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string n, uint access, uint share, IntPtr s, uint how, uint f, IntPtr t);
    static string Deep(string p) => p.Length < 248 || p.StartsWith(@"\\?\") ? p : p.StartsWith(@"\\") ? @"\\?\UNC\" + p[2..] : @"\\?\" + p;
    /// <summary>May something be made in this folder? Only asked, nothing is written.</summary>
    static bool Open_(string dir) { using var h = CreateFileW(Deep(dir), 0x2 | 0x4, 7, IntPtr.Zero, 3, 0x02000000, IntPtr.Zero); return !h.IsInvalid; }
    /// <summary>0, or why this file could not be taken away now.</summary>
    internal static int Held(string p) { using var h = CreateFileW(Deep(p), 0x10000, 7, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero); return h.IsInvalid ? Marshal.GetLastWin32Error() : 0; }
    static bool Look(string p, out FileAttributes a) { try { a = File.GetAttributes(p); return true; } catch { a = 0; return false; } }

    /// <summary>Goes through what is to be carried, and finds every place where a name is taken already. Folders of the same name grow together.</summary>
    static void Lay(Plan p, Job job, string from, string dir, bool move, bool beside)
    {
        if (job.Stop) return; var name = Path.GetFileName(from.TrimEnd('\\')); var to = Path.Combine(dir, name); if (name == "" || !Look(from, out var a) || !Look(to, out var b)) { p.All.Add(new(from, dir, null, null)); return; }
        if (string.Equals(from.TrimEnd('\\'), to, StringComparison.OrdinalIgnoreCase)) { if (!move) p.All.Add(new(from, dir, null, null)); return; } if (beside) { p.All.Add(new(from, dir, null, null)); return; }
        bool folder = a.HasFlag(FileAttributes.Directory), other = b.HasFlag(FileAttributes.Directory); if (folder && other && ((a | b) & FileAttributes.ReparsePoint) == 0)
        {
            string[] in_; try { in_ = Directory.GetFileSystemEntries(from); } catch (Exception x) { p.Missed.Add(new(from, dir, x.HResult)); return; } job.Now = name; foreach (var i in in_) Lay(p, job, i, to, move, false); if (move) p.Husks.Add(from); return;
        }
        var c = new Clash { From = from, Dir = dir, To = to, FromFolder = folder, ToFolder = other }; try { if (!folder) { var i = new FileInfo(from); c.FromSize = i.Length; c.FromWhen = i.LastWriteTime; } else c.FromWhen = Directory.GetLastWriteTime(from); if (!other) { var i = new FileInfo(to); c.ToSize = i.Length; c.ToWhen = i.LastWriteTime; } else c.ToWhen = Directory.GetLastWriteTime(to); } catch { } p.Clashes.Add(c);
    }
    /// <summary>Every taken name is asked about before anything begins. False: the whole work is given up.</summary>
    static bool Settle(Plan p, Job job)
    {
        var all = Choice.None; int n = p.Clashes.Count; for (int i = 0; i < n; i++)
        {
            var c = p.Clashes[i]; var w = all; if (w == Choice.None) { job.Asking = true; bool rest; (w, rest) = Questions.Clash(c, i, n); job.Asking = false; if (rest) all = w; } /* a file never takes the place of a folder, nor a folder that of a file: both stay */ if (w is Choice.Replace or Choice.Newer && !c.Same) w = Choice.Both; if (w == Choice.Stop || job.Stop) return false; if (w == Choice.Newer) w = c.FromWhen > c.ToWhen ? Choice.Replace : Choice.Skip; if (w == Choice.Skip) { p.Skipped++; continue; } if (w != Choice.Replace) { p.All.Add(new(c.From, c.Dir, null, null)); continue; }
            /* what holds the old one would hold it after the copying too: said at once */ if (Held(c.To) is var why && why != 0 && why != 5) { p.Missed.Add(new(c.From, c.Dir, unchecked((int)0x80070000) | why) { Arrived = "" }); continue; }
            p.All.Add(new(c.From, c.Dir, Passing(c.Dir, Path.GetFileName(c.To)), c.To));
        }
        return true;
    }
    /// <summary>The end of a name a file has only while it is being brought: our windows leave such ones out.</summary>
    public const string Mark = ".onyx~"; static string Passing(string dir, string name) { for (int i = 0; ; i++) { var n = (name.Length > 200 ? name[..200] : name) + (i == 0 ? "" : "." + i) + Mark; if (!There(Path.Combine(dir, n))) return n; } }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    sealed class Meter(Job job, string? to) : IMeter
    {
        bool asked; long told;
        public int StartProgressDialog(IntPtr owner, uint flags) => 0; public int StopProgressDialog() => 0; public int SetOperation(uint action) => 0; public int SetMode(uint mode) => 0; public int ResetTimer() => 0; public int PauseTimer() => 0; public int ResumeTimer() => 0; public int GetMilliseconds(out ulong gone, out ulong left) { gone = left = 0; return 0; }
        public int UpdateProgress(ulong p, ulong pAll, ulong size, ulong sizeAll, ulong item, ulong itemAll)
        {
            job.At(p, pAll, size, sizeAll, item, itemAll); /* before the first byte: is there room for all of it? */ if (pAll > 0 && !asked) { asked = true; if (to != null && sizeAll > size && Room(to) is >= 0 and var room && (ulong)room < sizeAll - size) { job.Asking = true; if (!Questions.Room(to, (long)(sizeAll - size), room)) job.Stop = true; job.Asking = false; } } return 0;
        }
        public int UpdateLocations(IntPtr from, IntPtr dir, IntPtr item)
        {
            long now = Environment.TickCount64; if (item == IntPtr.Zero && from == IntPtr.Zero || now - told < 90) return 0; told = now; try { var i = (IShellItem)Marshal.GetObjectForIUnknown(item != IntPtr.Zero ? item : from); i.GetDisplayName(0x80058000, out var s); var p = Marshal.PtrToStringUni(s); Marshal.FreeCoTaskMem(s); if (p != null) job.Now = Path.GetFileName(p.TrimEnd('\\')) is var n && n.EndsWith(Mark) ? n[..^Mark.Length] : n; } catch { } return 0;
        }
        /* 1 goes on, 2 waits, 3 stops: Windows takes back the half of a file by itself */
        public int GetOperationStatus(out int status) { status = job.Stop ? 3 : job.Paused ? 2 : 1; return 0; }
    }
    internal static long Room(string dir) { try { return dir.StartsWith(@"\\") ? GetDiskFreeSpaceExW(dir.TrimEnd('\\') + "\\", out var f, out _, out _) ? f : -1 : new DriveInfo(Path.GetPathRoot(dir)!).AvailableFreeSpace; } catch { return -1; } }
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool GetDiskFreeSpaceExW(string p, out long mine, out long all, out long free);

    /// <summary>Writes down what came of every single thing.</summary>
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    sealed class Witness(HashSet<string> asked, /** only into the bin: what it would not take is left where it is, and told of */ bool binned = false, /** each that has arrived, as soon as it has */ Action<string, IShellItem?>? came = null) : ISink
    {
        public readonly List<(string was, string now)> Done = new(); public readonly List<Miss> Missed = new();
        static bool Bad(int hr) => hr < 0 && hr != unchecked((int)0x80270000) && hr != unchecked((int)0x80270001) && hr != unchecked((int)0x800704C7);
        int Note(IShellItem i, IShellItem? to, int hr, IShellItem? made, bool away = false) { try { var a = Shell.PathOf(i); if (a == null) return 0; if (Bad(hr)) { Missed.Add(new(a, (to == null ? null : Shell.PathOf(to)) ?? "", hr, away)); return 0; } if (hr >= 0 && hr is not (0x270005 or 0x270006) && asked.Contains(a) && (made == null ? away ? "" : null : Shell.PathOf(made)) is { } b) Done.Add((a, b)); } catch { } return 0; }
        public int StartOperations() => 0; public int FinishOperations(int hr) => 0; public int PreRenameItem(uint f, IntPtr i, IntPtr name) => 0; public int PostRenameItem(uint f, IntPtr i, IntPtr name, int hr, IntPtr made) => 0; public int PreMoveItem(uint f, IShellItem i, IShellItem to, string? name) => 0; public int PostMoveItem(uint f, IShellItem i, IShellItem? to, IntPtr name, int hr, IShellItem? made) => Note(i, to, hr, made);
        public int PreCopyItem(uint f, IShellItem i, IShellItem to, string? name) => 0; public int PostCopyItem(uint f, IShellItem i, IShellItem? to, IntPtr name, int hr, IShellItem? made) { if (came != null && hr >= 0) try { if (Shell.PathOf(i) is { } a && asked.Contains(a)) came(a, made); } catch (Exception x) { App.Note(x); } return Note(i, to, hr, made); } public int PreNewItem(uint f, IntPtr to, IntPtr name) => 0; public int PostNewItem(uint f, IntPtr to, IntPtr name, IntPtr template, uint attributes, int hr, IntPtr made) => 0;
        /* 0x80 = it can go into the bin. Without it Windows would delete it for good, and say nothing */ readonly HashSet<string> kept = new(StringComparer.OrdinalIgnoreCase); internal static bool Refuse; public bool Refused => kept.Count > 0;
        public int PreDeleteItem(uint f, IntPtr i) { if (!binned || (f & 0x80) != 0 && !Refuse) return 0; try { if (Shell.PathOf((IShellItem)Marshal.GetObjectForIUnknown(i)) is { } p && kept.Add(p)) Missed.Add(new(p, "", unchecked((int)0x80270035), true)); } catch { } return unchecked((int)0x80004004); }
        public int PostDeleteItem(uint f, IShellItem i, int hr, IShellItem? made) { try { if (kept.Count > 0 && Shell.PathOf(i) is { } p && kept.Contains(p)) return 0; } catch { } return Note(i, null, hr, made, true); }
        public int UpdateProgress(uint all, uint done) => 0; public int ResetTimer() => 0; public int PauseTimer() => 0; public int ResumeTimer() => 0;
    }
    /* no window of Windows at all, only its question for an administrator; and a name that is taken after all is never written over: the file gets a number */
    const uint NoErrors = 0x400, Silent = 0x4, Calm = 0x40 | 0x200 | Beside | Quiet | NoErrors | Silent | Raise;
    static Witness Engine(Job job, string? to, uint flags, IEnumerable<string> asked, Action<IOperation> what, bool binned = false, Action<string, IShellItem?>? came = null)
    {
        var o = (IOperation)new OperationClass(); var w = new Witness(asked.ToHashSet(StringComparer.OrdinalIgnoreCase), binned, came); try { o.SetOperationFlags(flags); o.SetProgressDialog(new Meter(job, to)); o.Advise(w, out var c); what(o); var front = Native.GetForegroundWindow(); /* the question for an administrator belongs to our window */ if (Browser.Near(front, null)) o.SetOwnerWindow(front); began = true; int hr = o.PerformOperations(); o.GetAnyOperationsAborted(out var cut); o.Unadvise(c); /* a failure of one file is told by the witness; when all of it could not even begin, that is said for each */ if (hr < 0 && !cut && w.Done.Count == 0 && w.Missed.Count == 0 && !job.Stop) App.Note(new COMException("files", hr)); return w; } finally { Marshal.FinalReleaseComObject(o); }
    }
    static void One(Plan p, Shell.Kin kin, string path, string dir, Action<IShellItem> f) { IShellItem i; try { i = kin.Item(path); } catch (Exception x) { p.Missed.Add(new(path, dir, x.HResult)); return; } f(i); }

    /// <summary>Copies or moves, asks what must be asked, tries again what the person wants tried again; true = everything arrived.</summary>
    static bool Carried(IReadOnlyCollection<string> files, string to, bool move, bool beside)
    {
        var job = Jobs.Begin(move ? Job.Sort.Move : Job.Sort.Copy, to, files.Count); job.From = Above(files); var done = new List<(string was, string now)>(); var olds = new List<(string was, string now)>(); bool whole = false, theirs = Hands.Theirs; try
        {
            var plan = new Plan(); foreach (var f in files) if ((to.TrimEnd('\\') + "\\").StartsWith(f.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) && Directory.Exists(f)) plan.Missed.Add(new(f, to, unchecked((int)0x8027000A))); else Lay(plan, job, f, to, move, beside); if (!Settle(plan, job)) { job.Stop = true; return false; } bool skipped = plan.Skipped > 0;
            while (true)
            {
                if (plan.All.Count > 0)
                {
                    Note(job, plan.All.Where(t => t.Place != null).Select(t => new Piece('H', t.From, Path.Combine(t.Dir, t.Name!), t.Place!)));
                    var dirs = new Dictionary<string, IShellItem>(StringComparer.OrdinalIgnoreCase); IShellItem Dir(string d) => dirs.TryGetValue(d, out var i) ? i : dirs[d] = Shell.Item(d); var room = move && files.All(f => string.Equals(Path.GetPathRoot(f), Path.GetPathRoot(to), StringComparison.OrdinalIgnoreCase)) ? null : to;
                    /* what is plain goes by our own hands, the rest by Windows'. Its own windows keep a list of their own of what can be taken back: what was begun in them is all left to it */ var hands = new Hands(job, room); var rest = theirs ? plan.All : hands.Bring(plan.All, move); if (hands.Done.Count > 0) job.Next();
                    var w = rest.Count == 0 ? new Witness([]) : Engine(job, hands.Asked ? null : room, Calm | (plan.All.Any(t => t.Place != null) ? 0u : 0x20000000u), plan.All.Select(t => t.From), o => { var kin = new Shell.Kin(); foreach (var t in rest) One(plan, kin, t.From, t.Dir, i => { if (move) o.MoveItem(i, Dir(t.Dir), t.Name, IntPtr.Zero); else o.CopyItem(i, Dir(t.Dir), t.Name, IntPtr.Zero); }); }); w.Done.InsertRange(0, hands.Done);
                    var places = plan.All.Where(t => t.Place != null).ToDictionary(t => t.From, StringComparer.OrdinalIgnoreCase); var waits = new List<(string was, string now, string place)>(); foreach (var d in w.Done) if (places.TryGetValue(d.was, out var t)) waits.Add((d.was, d.now, t.Place!)); else done.Add(d); plan.Missed.AddRange(w.Missed); if (waits.Count > 0) { Note(job, waits.Select(t => new Piece('A', t.was, t.now, t.place))); Changeover(job, waits, move, done, olds, plan.Missed); } /* stopped on the way: no half one stays under its passing name while the first one is there */ foreach (var t in plan.All.Where(t => t.Place != null)) { var half = Path.Combine(t.Dir, t.Name!); if (File.Exists(half) && File.Exists(t.From)) try { File.Delete(half); } catch (Exception x) { App.Note(x); } } Note(job, null);
                }
                foreach (var h in plan.Husks) try { Directory.Delete(h, false); } catch { } var bad = Top(plan.Missed, move); if (bad.Count == 0 || job.Stop) { whole = !job.Stop && !skipped; break; }
                job.Asking = true; bool again = Questions.Missed(job.Kind, bad); job.Asking = false; if (!again) { job.Left = bad.Count; break; }
                var next = new Plan(); job.Next(); foreach (var m in bad) { if (m.Arrived == "") { /* the choice was made already: it takes that place */ var place = Path.Combine(m.Dir, Path.GetFileName(m.Path)); if (Held(place) is var why && why != 0 && why != 5 && There(place)) next.Missed.Add(m with { Why = unchecked((int)0x80070000) | why, Arrived = "" }); else next.All.Add(new(m.Path, m.Dir, There(place) ? Passing(m.Dir, Path.GetFileName(place)) : null, There(place) ? place : null)); } else Lay(next, job, m.Path, m.Dir == "" ? to : m.Dir, move, beside); } next.Husks.AddRange(plan.Husks); if (!Settle(next, job)) { job.Stop = true; break; } skipped |= next.Skipped > 0; plan = next;
            }
            return whole;
        }
        finally { if (done.Count > 0) Remember(new(move ? What.Moved : What.Made, done, olds)); Note(job, null); Jobs.End(job); Told(); }
    }
    /// <summary>Of a folder and what is in it only one is told of: when things are moved the folder, when they are copied the files themselves.</summary>
    static List<Miss> Top(List<Miss> l, bool move) { var all = l.DistinctBy(m => m.Path, StringComparer.OrdinalIgnoreCase).ToList(); if (all.Count < 2 || all.Count > 4000) return all; bool In(string a, string b) => a.StartsWith(b.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); return all.Where(m => !all.Any(o => o != m && (move ? In(m.Path, o.Path) : In(o.Path, m.Path)))).ToList(); }
    /// <summary>The new files have arrived whole, under passing names. Only now the old ones go into the bin and the new ones take their places.</summary>
    static void Changeover(Job job, List<(string was, string now, string place)> waits, bool move, List<(string was, string now)> done, List<(string was, string now)> olds, List<Miss> missed)
    {
        var gone = Binned(null, waits.Select(w => w.place).Where(There).ToList(), Calm | Recycle | (dry ? 0u : 0x20000000u)); var bins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var d in gone.Done) bins.TryAdd(d.was, d.now); foreach (var (was, now, place) in waits)
        {
            try { if (!There(place)) { File.Move(now, place); done.Add((was, place)); if (bins.GetValueOrDefault(place) is { Length: > 0 } bin) olds.Add((place, bin)); continue; } } catch (Exception x) { App.Note(x); }
            /* the old one would not go: it stays, and so does the one that was to be brought */ int why = gone.Missed.FirstOrDefault(m => string.Equals(m.Path, place, StringComparison.OrdinalIgnoreCase))?.Why ?? unchecked((int)0x80070005); try { if (move) File.Move(now, was); else File.Delete(now); missed.Add(new(was, Path.GetDirectoryName(place)!, why) { Arrived = "" }); } catch (Exception x) { App.Note(x); /* even that does not go: both stay beside each other */ var free = Free(place); try { File.Move(now, free); done.Add((was, free)); } catch { done.Add((was, now)); } }
        }
    }
    static string Free(string f) { string d = Path.GetDirectoryName(f)!, n = Path.GetFileNameWithoutExtension(f), e = Path.GetExtension(f); for (int i = 2; ; i++) { var t = Path.Combine(d, $"{n} ({i}){e}"); if (!There(t)) return t; } }
    /* a test keeps its own bin, beside its settings: the person's is never touched */
    /// <summary>Where one thing is refused Windows gives up all that come after it: they are tried again without it, and what is still there after a few rounds is told of like the first.</summary>
    static Witness Thrown(Job job, IReadOnlyCollection<string> files, uint flags, bool only)
    {
        Witness? all = null; for (int i = 0; ; i++)
        {
            var w = Engine(job, null, flags, files, o => { var kin = new Shell.Kin(); foreach (var f in files) try { o.DeleteItem(kin.Item(f), IntPtr.Zero); } catch (Exception x) { App.Note(x); } }, only); if (all == null) all = w; else { all.Done.AddRange(w.Done); all.Missed.AddRange(w.Missed); } if (!w.Refused || job.Stop) return all;
            var out_ = all.Missed.Select(m => m.Path).ToHashSet(StringComparer.OrdinalIgnoreCase); files = files.Where(f => !out_.Contains(f) && There(f)).ToList(); if (files.Count == 0) return all; if (i == 5) { all.Missed.AddRange(files.Select(f => new Miss(f, "", unchecked((int)0x80270035), true))); return all; }
        }
    }
    /** `only`: into the bin or not at all */ static Witness Binned(Job? job, IReadOnlyCollection<string> files, uint flags, bool only = false)
    {
        if (!dry) return Thrown(job ?? new Job(Job.Sort.Bin, "", files.Count), files, flags, only);
        var w = new Witness(new(StringComparer.OrdinalIgnoreCase)); var bin = Path.Combine(Environment.GetEnvironmentVariable("ONYX_HOME")!, "bin"); Directory.CreateDirectory(bin); foreach (var f in files) { var to = Path.Combine(bin, Guid.NewGuid().ToString("N")[..8] + "-" + Path.GetFileName(f)); try { if (Directory.Exists(f)) Directory.Move(f, to); else File.Move(f, to); w.Done.Add((f, to)); } catch (Exception x) { w.Missed.Add(new(f, "", x.HResult, true)); } } return w;
    }

    /* ---- away ---- */
    /// <summary>Has the disc of this file a bin? A stick, a server and a disc without one lose at once what is thrown away there.</summary>
    static bool HasBin(string path) { try { var r = Path.GetPathRoot(path); if (string.IsNullOrEmpty(r) || r.StartsWith(@"\\")) return false; if (dry) return Environment.GetEnvironmentVariable("ONYX_NOBIN") is not { } n || !path.Contains(n); return new DriveInfo(r).DriveType == DriveType.Fixed; } catch { return true; } }
    /** the bin takes neither this name nor so much */ static bool TooMuch(int why) => why is unchecked((int)0x80270035) or unchecked((int)0x80270036) or unchecked((int)0x80270037) or unchecked((int)0x80270038) or unchecked((int)0x8027003a);
    /** the folder all of them lie in, or nothing */ static string Above(IEnumerable<string> files) { try { var l = files.Take(200).Select(f => Path.GetDirectoryName(f.TrimEnd('\\')) ?? "").Distinct(StringComparer.OrdinalIgnoreCase).Take(2).ToList(); return l.Count == 1 ? l[0] : ""; } catch { return ""; } }
    static void Gone(IReadOnlyCollection<string> files, bool forGood)
    {
        var binned = new List<(string was, string now)>(); var way = files.GroupBy(f => !forGood && HasBin(f)).ToDictionary(g => g.Key, g => g.ToList()); var sure = way.GetValueOrDefault(false) ?? new(); var bin = way.GetValueOrDefault(true) ?? new(); if (sure.Count > 0 && !Questions.Forever(sure, !forGood)) { sure.Clear(); if (bin.Count == 0) return; }
        var job = Jobs.Begin(bin.Count > 0 ? Job.Sort.Bin : Job.Sort.Delete, "", files.Count); job.From = Above(files); try
        {
            while (true)
            {
                var missed = new List<Miss>(); if (bin.Count > 0) { var w = Binned(job, bin, 0x40 | 0x20000000 | 0x200 | NoErrors | Silent | Raise | Recycle | Warn, true); binned.AddRange(w.Done.Where(d => d.now != "")); var much = w.Missed.Where(m => TooMuch(m.Why)).Select(m => m.Path).Where(There).ToList(); missed.AddRange(w.Missed.Where(m => !TooMuch(m.Why))); if (much.Count > 0 && !job.Stop) { job.Asking = true; if (Questions.Forever(much, true)) sure.AddRange(much); job.Asking = false; } }
                if (sure.Count > 0 && !job.Stop) { var rest = new Hands(job).Drop(sure); if (rest.Count > 0 && !job.Stop) { if (rest.Count < sure.Count) job.Next(); var w = Engine(job, null, 0x200 | Quiet | NoErrors | Silent | Raise, rest, o => { var kin = new Shell.Kin(); foreach (var f in rest) if (There(f)) try { o.DeleteItem(kin.Item(f), IntPtr.Zero); } catch (Exception x) { missed.Add(new(f, "", x.HResult, true)); } }); missed.AddRange(w.Missed); } }
                var bad = Top(missed.Where(m => There(m.Path)).ToList(), true); if (bad.Count == 0 || job.Stop) break; job.Asking = true; bool again = Questions.Missed(job.Kind, bad); job.Asking = false; if (!again) { job.Left = bad.Count; break; } job.Next(); bool Was(List<string> l, string p) => l.Any(f => string.Equals(f, p, StringComparison.OrdinalIgnoreCase) || p.StartsWith(f.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)); var a = bad.Where(m => Was(sure, m.Path)).Select(m => m.Path).ToList(); bin = bad.Select(m => m.Path).Except(a).ToList(); sure = a;
            }
        }
        finally { if (binned.Count > 0) Remember(new(What.Binned, binned, [])); Jobs.End(job); Told(); }
    }

    /* ---- why it did not go ---- */
    [StructLayout(LayoutKind.Sequential)] struct One_ { public int Id; public long Began; } [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Holder { public One_ Who; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string Service; public int Type; public uint Status, Session; public int Restart; }
    [DllImport("rstrtmgr", CharSet = CharSet.Unicode)] static extern int RmStartSession(out uint s, int flags, System.Text.StringBuilder key); [DllImport("rstrtmgr")] static extern int RmEndSession(uint s); [DllImport("rstrtmgr", CharSet = CharSet.Unicode)] static extern int RmRegisterResources(uint s, uint n, string[] files, uint a, IntPtr b, uint c, IntPtr d); [DllImport("rstrtmgr")] static extern int RmGetList(uint s, out uint need, ref uint n, [In, Out] Holder[]? l, ref uint why);
    /// <summary>The programs that hold a file, by the names the person knows them by.</summary>
    static string? Holders(string path) { try { /* of a folder: whoever holds something in it */ if (Directory.Exists(path)) { var held = Directory.EnumerateFiles(path, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 }).Take(400).FirstOrDefault(f => Held(f) == 32); return held == null ? null : Holders(held); } if (RmStartSession(out var s, 0, new System.Text.StringBuilder(40)) != 0) return null; try { if (RmRegisterResources(s, 1, [path], 0, IntPtr.Zero, 0, IntPtr.Zero) != 0) return null; uint n = 6, why = 0; var l = new Holder[6]; if (RmGetList(s, out _, ref n, l, ref why) != 0 || n == 0) return null; return string.Join(", ", l.Take((int)n).Select(h => h.Name).Where(x => !string.IsNullOrWhiteSpace(x)).Distinct()); } finally { RmEndSession(s); } } catch { return null; } }
    internal static string Because(Miss m)
    {
        int code = m.Why & 0xFFFF, kind = m.Why >> 16 & 0x7FF; bool own = kind == 0x27, win = kind == 7; if (own && code is 0x27 or 0x28 || win && code is 32 or 33) { var who = (code is 0x28 || m.Arrived != null ? Holders(Path.Combine(m.Dir, Path.GetFileName(m.Path))) : null) ?? Holders(m.Path); return string.IsNullOrEmpty(who) ? Say.T("Failą naudoja kita programa") : Say.F("Naudoja {0}", who); }
        if (!Phone.Is(m.Path) && !There(m.Path)) return Say.T("Jo čia nebėra"); if (own && code is 0x21 or 0x22 or 0x2 or 0x3f || win && code is 5) { /* a folder is refused too when something in it is open */ return Holders(m.Path) is { Length: > 0 } who ? Say.F("Naudoja {0}", who) : Say.T("Nėra teisės"); } if (own && code is >= 0xf and <= 0x1a || win && code is 19) return Say.T("Diskas apsaugotas nuo įrašymo"); if (own && code is 0x32 or 0x33 or 0xe || win && code is 112 or 39) return Say.T("Diske per mažai vietos"); if (own && code is 0x1d or 0x1e or 0x3b or 0x3c or 0x38 || win && code is 206 or 111) return Say.T("Per ilgas pavadinimas"); if (own && code is 0xd || win && code is 223) return Say.T("Failas šiam diskui per didelis"); if (own && code is 0x25 or 0x26 || win && code is 53 or 59 or 64 or 67 or 121 or 1231) return Say.T("Nutrūko ryšys"); if (own && code is 0x9 or 0xa) return Say.T("Aplanko negalima įdėti į jį patį");
        try { if (win) return new System.ComponentModel.Win32Exception(code).Message.TrimEnd('.', ' ', '\r', '\n'); } catch { } return Say.T("Nepavyko");
    }
}
