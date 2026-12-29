using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Onyx;

/// <summary>Places that must never go missing by a slip of the hand: a disc, the person's own folder and the known ones in it, Windows and its programs, and whatever holds one of them.</summary>
public static class Fixed
{
    static readonly HashSet<string> set = Find();
    static HashSet<string> Find()
    {
        var s = new HashSet<string>(StringComparer.OrdinalIgnoreCase); void Add(string? p) { if (string.IsNullOrWhiteSpace(p)) return; try { for (var q = Plain(p); q.Length > 3; q = Path.GetDirectoryName(q) ?? "") s.Add(q.TrimEnd('\\')); } catch { } }
        foreach (Environment.SpecialFolder f in Enum.GetValues<Environment.SpecialFolder>()) if (f is not (Environment.SpecialFolder.Cookies or Environment.SpecialFolder.History or Environment.SpecialFolder.InternetCache or Environment.SpecialFolder.CDBurning or Environment.SpecialFolder.AdminTools or Environment.SpecialFolder.NetworkShortcuts or Environment.SpecialFolder.PrinterShortcuts)) try { Add(Environment.GetFolderPath(f)); } catch { }
        Add(Native.Downloads); foreach (var v in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial", "PUBLIC", "ProgramW6432", "SystemRoot" }) Add(Environment.GetEnvironmentVariable(v)); if (Environment.GetEnvironmentVariable("ONYX_HOME") != null) /* for a test: made-up ones */ foreach (var p in (Environment.GetEnvironmentVariable("ONYX_FIXED") ?? "").Split(';')) Add(p); return s;
    }
    static string Plain(string p) { if (p.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) p = @"\\" + p[8..]; else if (p.StartsWith(@"\\?\")) p = p[4..]; return Path.GetFullPath(p.Replace('/', '\\')).TrimEnd('\\'); }
    public static bool Is(string path)
    {
        if (path.Length < 4 || path.StartsWith("::")) return true; try { var p = Plain(path); return p.Length < 3 || p.StartsWith(@"\\") && p.AsSpan(2).Count('\\') < 2 || set.Contains(p); } catch { return false; }
    }
    /// <summary>What may go of these; about the others a small pane says that they stay.</summary>
    public static List<string> Out(IEnumerable<string> files) { var l = new List<string>(); string? stays = null; foreach (var f in files) if (Is(f)) stays ??= f; else l.Add(f); if (stays != null) Refuse(stays); return l; }
    static void Refuse(string p) => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => { Native.GetCursorPos(out var at); MenuWindow.Show(new MenuModel { Title = Path.GetFileName(p.TrimEnd('\\')) is { Length: > 0 } n ? n : p, Under = Say.T("Šio aplanko perkelti ar ištrinti negalima"), Picture = Signs.Get("folder") }, at); });
}

/// <summary>Everyone who listens is told, also when one of them falls over it.</summary>
static class News { public static void Tell(Action? all) { if (all == null) return; foreach (Action a in all.GetInvocationList()) try { a(); } catch (Exception x) { App.Note(x); } } }

/// <summary>Files are carried, copied and thrown away by Windows itself: its own progress, its own questions, long paths too. What came of it is remembered, so that Ctrl+Z can take it back.</summary>
public static partial class Carry
{
    [ComImport, Guid("3ad05575-8857-4850-9277-11b85bdb8e09")] class OperationClass { }
    [ComImport, Guid("947aab5f-0a5c-4c13-b4d6-4bf7836fc9f8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IOperation
    {
        void Advise(ISink s, out uint cookie); void Unadvise(uint cookie); void SetOperationFlags(uint f); void SetProgressMessage([MarshalAs(UnmanagedType.LPWStr)] string s); void SetProgressDialog([MarshalAs(UnmanagedType.Interface)] IMeter? d); void SetProperties(IntPtr p); void SetOwnerWindow(IntPtr h); void ApplyPropertiesToItem(IShellItem i); void ApplyPropertiesToItems(IntPtr i);
        void RenameItem(IShellItem i, [MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr sink); void RenameItems(IntPtr i, [MarshalAs(UnmanagedType.LPWStr)] string name); void MoveItem(IShellItem i, IShellItem to, [MarshalAs(UnmanagedType.LPWStr)] string? name, IntPtr sink); void MoveItems(IntPtr i, IShellItem to);
        void CopyItem(IShellItem i, IShellItem to, [MarshalAs(UnmanagedType.LPWStr)] string? name, IntPtr sink); void CopyItems(IntPtr i, IShellItem to); void DeleteItem(IShellItem i, IntPtr sink); void DeleteItems(IntPtr i); void NewItem(IShellItem to, uint attributes, [MarshalAs(UnmanagedType.LPWStr)] string name, [MarshalAs(UnmanagedType.LPWStr)] string? template, IntPtr sink); [PreserveSig] int PerformOperations(); void GetAnyOperationsAborted(out bool a);
    }
    [ComImport, Guid("04b0f1a7-9490-44bc-96e1-4296a31252e2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISink
    {
        [PreserveSig] int StartOperations(); [PreserveSig] int FinishOperations(int hr); [PreserveSig] int PreRenameItem(uint f, IntPtr i, IntPtr name); [PreserveSig] int PostRenameItem(uint f, IntPtr i, IntPtr name, int hr, IntPtr made); [PreserveSig] int PreMoveItem(uint f, IShellItem i, IShellItem to, [MarshalAs(UnmanagedType.LPWStr)] string? name); [PreserveSig] int PostMoveItem(uint f, IShellItem i, IShellItem? to, IntPtr name, int hr, IShellItem? made);
        [PreserveSig] int PreCopyItem(uint f, IShellItem i, IShellItem to, [MarshalAs(UnmanagedType.LPWStr)] string? name); [PreserveSig] int PostCopyItem(uint f, IShellItem i, IShellItem? to, IntPtr name, int hr, IShellItem? made); [PreserveSig] int PreDeleteItem(uint f, IntPtr i); [PreserveSig] int PostDeleteItem(uint f, IShellItem i, int hr, IShellItem? made); [PreserveSig] int PreNewItem(uint f, IntPtr to, IntPtr name); [PreserveSig] int PostNewItem(uint f, IntPtr to, IntPtr name, IntPtr template, uint attributes, int hr, IntPtr made);
        [PreserveSig] int UpdateProgress(uint all, uint done); [PreserveSig] int ResetTimer(); [PreserveSig] int PauseTimer(); [PreserveSig] int ResumeTimer();
    }
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    sealed class Sink(HashSet<string> asked, bool beside) : ISink
    {
        public readonly List<(string was, string now)> Done = new();
        /* what lay there before is not ours to take back: of folders that grew together only what is new in them is remembered */ readonly HashSet<string> joined = new(StringComparer.OrdinalIgnoreCase), had = new(StringComparer.OrdinalIgnoreCase);
        bool Ours(string a) => asked.Contains(a) || Path.GetDirectoryName(a) is { } d && joined.Contains(d);
        int Ahead(IShellItem i, IShellItem to, string? name) { try { if (beside || Shell.PathOf(i) is not { } a || !Ours(a) || Shell.PathOf(to) is not { } d) return 0; var b = Path.Combine(d, string.IsNullOrEmpty(name) ? Path.GetFileName(a.TrimEnd('\\')) : name); if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return 0; if (Directory.Exists(b)) { had.Add(b); if (Directory.Exists(a)) joined.Add(a); } else if (File.Exists(b)) had.Add(b); } catch { } return 0; }
        int Add(IShellItem i, int hr, IShellItem? made, bool moved = false) { try { if (hr >= 0 && hr is not (0x270005 or 0x270006) && made != null && Shell.PathOf(i) is { } a && Ours(a) && Shell.PathOf(made) is { } b && (!had.Contains(b) || moved && !joined.Contains(a) && File.Exists(b))) lock (Done) Done.Add((a, b)); } catch { } return 0; }
        public int StartOperations() => 0; public int FinishOperations(int hr) => 0; public int PreRenameItem(uint f, IntPtr i, IntPtr name) => 0; public int PostRenameItem(uint f, IntPtr i, IntPtr name, int hr, IntPtr made) => 0; public int PreMoveItem(uint f, IShellItem i, IShellItem to, string? name) => Ahead(i, to, name); public int PostMoveItem(uint f, IShellItem i, IShellItem? to, IntPtr name, int hr, IShellItem? made) => Add(i, hr, made, true);
        public int PreCopyItem(uint f, IShellItem i, IShellItem to, string? name) => Ahead(i, to, name); public int PostCopyItem(uint f, IShellItem i, IShellItem? to, IntPtr name, int hr, IShellItem? made) => Add(i, hr, made); public int PreDeleteItem(uint f, IntPtr i) => 0; public int PostDeleteItem(uint f, IShellItem i, int hr, IShellItem? made) => Add(i, hr, made); public int PreNewItem(uint f, IntPtr to, IntPtr name) => 0; public int PostNewItem(uint f, IntPtr to, IntPtr name, IntPtr template, uint attributes, int hr, IntPtr made) => 0;
        public int UpdateProgress(uint all, uint done) => Leave.Going ? unchecked((int)0x80004004) : 0; public int ResetTimer() => 0; public int PauseTimer() => 0; public int ResumeTimer() => 0;
    }
    const uint Undoable = 0x40 | 0x20000000 | 0x200, Beside = 0x8, Quiet = 0x10, Warn = 0x4000, Recycle = 0x80000, Raise = 0x40000;
    static (List<(string was, string now)> done, bool whole) Run(uint flags, IReadOnlyCollection<string> files, IntPtr owner, Action<IOperation> what)
    {
        /* a test asks nothing and leaves nothing in the person's bin */ if (dry) flags = (flags | Quiet | 0x404) & ~(Recycle | 0x20000040); var o = (IOperation)new OperationClass(); var s = new Sink(files.ToHashSet(StringComparer.OrdinalIgnoreCase), (flags & Beside) != 0); using var hold = Leave.Hold(); try { o.SetOperationFlags(flags); if (owner != IntPtr.Zero) o.SetOwnerWindow(owner); o.Advise(s, out var c); what(o); int hr = o.PerformOperations(); o.GetAnyOperationsAborted(out var cut); o.Unadvise(c); return (s.Done, hr >= 0 && !cut); } finally { Marshal.FinalReleaseComObject(o); Told(); }
    }
    static readonly bool dry = Environment.GetEnvironmentVariable("ONYX_HOME") != null;
    /// <summary>Something was done here: whoever only looks now and then may look at once.</summary>
    public static event Action? Did; public static void Told() => System.Windows.Application.Current?.Dispatcher.BeginInvoke(() => News.Tell(Did));
    static void Each(IReadOnlyCollection<string> files, Action<IShellItem> f) { var kin = new Shell.Kin(); foreach (var p in files) { IShellItem i; try { i = kin.Item(p); } catch (Exception x) { App.Note(x); continue; } f(i); } }

    /// <summary>Moves or copies into a folder; true = everything that was asked.</summary>
    public static bool Bring(IReadOnlyCollection<string> files, string to, bool move, bool beside = false)
    {
        bool all = true; if (move) { var may = Fixed.Out(files); all = may.Count == files.Count; files = may; } if (files.Count == 0) return false;
        /* our own progress and questions. Where only an administrator may write, and wherever our way could not even begin, Windows does it with its own windows */
        if (Own && files.All(Path.IsPathFullyQualified) && Directory.Exists(to) && Open_(to)) try { began = false; return Carried(files, to, move, beside) && all; } catch (Exception x) when (!began) { App.Note(x); }
        var dir = Shell.Item(to); var (done, whole) = Run(Undoable | Raise | (beside ? Beside : 0), files, IntPtr.Zero, o => Each(files, i => { if (move) o.MoveItem(i, dir, null, IntPtr.Zero); else o.CopyItem(i, dir, null, IntPtr.Zero); })); if (done.Count > 0) Remember(new(move ? What.Moved : What.Made, done, [])); return whole && all;
    }
    /// <summary>Another name, given by Windows itself: where only an administrator may do it, Windows asks for one.</summary>
    public static bool Name(string path, string name) { if (Fixed.Is(path)) return false; var to = Path.Combine(Path.GetDirectoryName(path)!, name); Run(Undoable | Raise, [path], IntPtr.Zero, o => Each([path], i => o.RenameItem(i, name, IntPtr.Zero))); return There(to) && (!There(path) || string.Equals(path, to, StringComparison.OrdinalIgnoreCase)); }
    /// <summary>A new folder or an empty file, made the same way.</summary>
    public static bool New(string dir, string name, bool folder) { var f = Path.Combine(dir, name); if (There(f)) return false; var d = Shell.Item(dir); Run(0x200 | Raise, [], IntPtr.Zero, o => o.NewItem(d, folder ? 0x10u : 0x80u, name, null, IntPtr.Zero)); if (!There(f)) return false; Made(f); return true; }
    /// <summary>Into the recycle bin, or for good: Windows asks what it would ask itself.</summary>
    public static void Away(IReadOnlyCollection<string> files, bool forGood, IntPtr owner) { files = Fixed.Out(files); if (files.Count == 0) return; if (Own && files.All(Path.IsPathFullyQualified)) try { began = false; Gone(files, forGood); return; } catch (Exception x) when (!began) { App.Note(x); } var (done, _) = Run(forGood ? Raise : Undoable | Raise | Recycle | Warn, files, owner, o => Each(files, i => o.DeleteItem(i, IntPtr.Zero))); if (!forGood && done.Count > 0) Remember(new(What.Binned, done, [])); }

    /* ---- back again ---- */
    enum What { Moved, Made, Binned, Named }
    sealed record Step(What Kind, List<(string was, string now)> Files, /** what lay there before and went into the bin for them */ List<(string was, string now)> Olds); [ThreadStatic] static bool began;
    static readonly List<Step> steps = new();
    static void Remember(Step s) { lock (steps) { steps.Add(s); if (steps.Count > 40) steps.RemoveAt(0); } Browser.Offer_(s); }
    public static void Named(string was, string now) => Remember(new(What.Named, [(was, now)], [])); public static void Made(string now) => Remember(new(What.Made, [("", now)], []));
    static bool There(string p) => File.Exists(p) || Directory.Exists(p);
    /// <summary>Takes back the last thing that was done here.</summary>
    public static void Back()
    {
        Step s; lock (steps) { if (steps.Count == 0) return; s = steps[^1]; steps.RemoveAt(steps.Count - 1); }
        switch (s.Kind)
        {
            case What.Named when s.Files.Count > 1: { Rename(s.Files.Where(f => There(f.now)).Select(f => (f.now, f.was)).Reverse().ToList(), null, false); break; }
            case What.Named: { var (was, now) = s.Files[0]; if (!There(now) || There(was) && !string.Equals(was, now, StringComparison.OrdinalIgnoreCase)) break; try { if (Directory.Exists(now)) Directory.Move(now, was); else File.Move(now, was); } catch (Exception x) when (x is UnauthorizedAccessException or IOException) { if (!Name(now, Path.GetFileName(was))) break; } Kept.Moved(now, was); Told(); break; }
            case What.Moved:
            {
                var l = s.Files.Where(f => There(f.now) && f.was != "").ToList(); if (l.Count == 0) break; var job = Jobs.Begin(Job.Sort.Back, "", l.Count); try
                {
                    foreach (var g in l.GroupBy(f => Path.GetDirectoryName(f.was) ?? "", StringComparer.OrdinalIgnoreCase)) { /* a folder that grew into another one is gone from here: it is made again */ if (g.Key == "" || !Directory.Exists(Path.GetPathRoot(g.Key))) continue; try { Directory.CreateDirectory(g.Key); } catch (UnauthorizedAccessException) { } var rest = new Hands(job).Bring(g.Select(f => new Take(f.now, g.Key, Path.GetFileName(f.was), null)).ToList(), true); if (rest.Count == 0) continue; var dir = Shell.Item(g.Key); var w = Engine(job, null, Calm, rest.Select(t => t.From), o => { var kin = new Shell.Kin(); foreach (var t in rest) o.MoveItem(kin.Item(t.From), dir, t.Name, IntPtr.Zero); }); if (w.Missed.Count > 0) Questions.Missed(Job.Sort.Move, w.Missed); }
                }
                finally { Jobs.End(job); Told(); } break;
            }
            /* what was made here goes into the bin, never away for good */
            case What.Made: { var l = s.Files.Select(f => f.now).Where(There).ToList(); if (l.Count == 0) break; var job = Jobs.Begin(Job.Sort.Back, "", l.Count); try
                {
                    /* a stick or a server has no bin: there it would be gone for good, so it is asked first */ var bin = l.Where(HasBin).ToList(); var sure = l.Except(bin).ToList(); bool For(List<string> f) { job.Asking = true; bool yes = Questions.Forever(f, true); job.Asking = false; return yes; } if (sure.Count > 0 && !For(sure)) sure.Clear();
                    if (bin.Count > 0) { var w = Binned(job, bin, 0x40 | 0x200 | Quiet | NoErrors | Silent | Raise | Recycle | Warn, true); var much = w.Missed.Where(m => TooMuch(m.Why)).Select(m => m.Path).Where(There).ToList(); if (much.Count > 0 && !job.Stop && For(much)) sure.AddRange(much); }
                    if (sure.Count > 0 && !job.Stop) Engine(job, null, 0x200 | Quiet | NoErrors | Silent | Raise, sure, o => { var kin = new Shell.Kin(); foreach (var f in sure) if (There(f)) try { o.DeleteItem(kin.Item(f), IntPtr.Zero); } catch (Exception x) { App.Note(x); } });
                }
                finally { Jobs.End(job); Told(); } break; }
            case What.Binned: Out(s.Files); break;
        }
        if (s.Olds.Count > 0) Out(s.Olds.Where(o => !There(o.was)).ToList());
    }
    /// <summary>Out of the bin again, each to where it was.</summary>
    static void Out(List<(string was, string now)> l)
    {
        if (l.Count == 0) return; if (dry) foreach (var (was, now) in l) try { if (Directory.Exists(now)) Directory.Move(now, was); else File.Move(now, was); } catch (Exception x) { App.Note(x); } else Bin.Verb(l.Select(f => f.now).ToHashSet(StringComparer.OrdinalIgnoreCase), "undelete"); Told();
    }
}
