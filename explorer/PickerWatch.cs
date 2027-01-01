using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Onyx;

/// <summary>Asks windows of other programs, always with an end to the patience.</summary>
static class Far
{
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, nint w, nint l, uint f, uint ms, out nint r);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, nint w, [Out] StringBuilder l, uint f, uint ms, out nint r);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, nint w, string l, uint f, uint ms, out nint r);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int InternalGetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32")] public static extern int GetDlgCtrlID(IntPtr h); [DllImport("user32")] public static extern IntPtr GetWindow(IntPtr h, uint what); [DllImport("user32")] public static extern bool IsWindow(IntPtr h); [DllImport("user32")] public static extern bool IsWindowVisible(IntPtr h); [DllImport("user32")] public static extern bool GetWindowRect(IntPtr h, out RECT r); [DllImport("user32")] public static extern bool IsIconic(IntPtr h); [DllImport("user32")] public static extern IntPtr GetLastActivePopup(IntPtr h);
    delegate bool Each(IntPtr h, IntPtr l); [DllImport("user32")] static extern bool EnumChildWindows(IntPtr p, Each f, IntPtr l);
    public static nint Say(IntPtr h, uint m, nint w = 0, nint l = 0, uint ms = 700) => SendMessageTimeoutW(h, m, w, l, 2, ms, out var r) == IntPtr.Zero ? -2 : r;
    public static bool Put(IntPtr h, uint m, nint w, string s, uint ms = 3000) => SendMessageTimeoutW(h, m, w, s, 2, ms, out _) != IntPtr.Zero;
    /// <summary>What stands in a field.</summary>
    public static string? Text(IntPtr h, uint ms = 700) { nint n = Say(h, 0xE, 0, 0, ms); if (n < 0) return null; var s = new StringBuilder((int)n + 2); return SendMessageTimeoutW(h, 0xD, s.Capacity, s, 2, ms, out _) == IntPtr.Zero ? null : s.ToString(); }
    /// <summary>The name of a window as Windows keeps it: the other program is not asked, so there is nothing to wait for.</summary>
    public static string Name(IntPtr h) { var s = new StringBuilder(2000); InternalGetWindowText(h, s, 2000); return s.ToString(); }
    public static List<IntPtr> Kids(IntPtr h) { var l = new List<IntPtr>(); EnumChildWindows(h, (k, _) => { l.Add(k); return true; }, IntPtr.Zero); return l; }
    /// <summary>The lines of a list that unfolds, and which one is chosen.</summary>
    public static (List<string> lines, int at)? Lines(IntPtr combo) { nint n = Say(combo, 0x146); if (n < 0 || n > 300) return null; var l = new List<string>(); for (int i = 0; i < n; i++) { nint len = Say(combo, 0x149, i); if (len < 0) return null; var s = new StringBuilder((int)len + 2); if (SendMessageTimeoutW(combo, 0x148, i, s, 2, 700, out _) == IntPtr.Zero) return null; l.Add(s.ToString()); } return (l, (int)Say(combo, 0x147)); }
    public static string Plain(string s) => Lines_(s).Trim(); static string Lines_(string s) => Onyx.Lines.Plain(s);
}

/// <summary>Something a program has put into its dialog: a tick or a list that unfolds.</summary>
public sealed class Extra { public IntPtr At; public string Text = ""; public bool Tick, On; public List<string> Lines = []; public int Chosen; }

public enum Wish { Open, Save, Folder }

/// <summary>One program that asks for files: its dialog stays alive out of sight, is read out, and at the end gets the answer.</summary>
public sealed partial class Asked
{
    public readonly IntPtr Dialog, Owner; public readonly string Exe; readonly int pid; readonly Dispatcher ui; readonly BlockingQueue work = new(); readonly long born = Environment.TickCount64;
    public Wish Wish; public string Title = "", Do = "", No = ""; /** may several be chosen; null while it is not known */ public bool? Many; /** the folder it wanted; null while it is not known, "" when it is none we can show */ public string? Folder; public string? Name; public List<string>? Types; public int Type = -1; public List<Extra> Extras = [];
    /** what is in the folder it shows, of files, by the endings: those it lets through and those it does not */ public (string place, HashSet<string> yes, HashSet<string> no)? Sieve; public event Action<string>? Learnt; public event Action? Over;
    public bool Ended => over; /** nobody asked, it is only being tried */ public bool Trial => Dialog == IntPtr.Zero; internal long Age => Environment.TickCount64 - born; volatile bool over, shown, told, sure; /** it is one of those we know, and may be seen */ public bool Sure => sure; readonly ManualResetEventSlim gone = new(), seen = new(); IntPtr edit, combo, ask; readonly AutoResetEvent asks = new(false); volatile bool handing;
    sealed class BlockingQueue { readonly System.Collections.Concurrent.BlockingCollection<Action> q = new(); public void Add(Action a) { try { q.Add(a); } catch (InvalidOperationException) { } } public bool Take(out Action? a, int ms) => q.TryTake(out a, ms); public void End() => q.CompleteAdding(); public bool Done => q.IsCompleted; }

    /// <summary>Nobody asks: only for trying the window once, unseen.</summary>
    internal Asked(Dispatcher ui) { this.ui = ui; Exe = Environment.ProcessPath ?? ""; }
    internal Asked(IntPtr h, Dispatcher ui, bool tree = false, bool stands = false)
    {
        this.tree = tree; /* it could be seen before we heard of it */ if (stands) { shown = true; seen.Set(); } Dialog = h; this.ui = ui; Owner = Far.GetWindow(h, 4); Native.GetWindowThreadProcessId(h, out var p); pid = (int)p; Exe = ExeOf(Owner != IntPtr.Zero ? Owner : h) ?? ExeOf(h) ?? ""; new Thread(Hide) { IsBackground = true, Name = "veil" }.Start(); var t = new Thread(Live) { IsBackground = true, Name = "asked" }; t.SetApartmentState(ApartmentState.MTA); t.Start();
    }
    [DllImport("kernel32")] static extern IntPtr OpenProcess(uint a, bool b, uint pid); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h); [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr p, uint f, StringBuilder s, ref uint n);
    internal static string? ExeOf(IntPtr h) { Native.GetWindowThreadProcessId(h, out var pid); var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null; try { var s = new StringBuilder(1024); uint n = 1024; return QueryFullProcessImageNameW(p, 0, s, ref n) ? s.ToString() : null; } finally { CloseHandle(p); } }
    void Tell(string what) => ui.BeginInvoke(() => { if (!over) Learnt?.Invoke(what); });

    void Hide() { if (!Veil.Put(Dialog, () => !over)) End("it cannot be put out of sight"); else Mind.Tell(); }
    /// <summary>From here on it is Windows' dialog again. Says why, once, in our log.</summary>
    public void End(string? why) { lock (gone) { if (over) return; over = true; } if (why != null && Far.IsWindow(Dialog)) App.Note(new InvalidOperationException($"dialog of {Path.GetFileName(Exe)} left to Windows: {why}")); var top = Native.GetForegroundWindow(); Native.GetWindowThreadProcessId(top, out var whose); bool front = Asks.Ours(top) || ask != IntPtr.Zero && whose == pid; if (ask != IntPtr.Zero) Veil.Off(ask); Veil.Off(Dialog); gone.Set(); asks.Set(); work.End(); Asks.Forget(this); ui.BeginInvoke(() => { if (front && Far.IsWindow(Dialog)) Native.Front(ask != IntPtr.Zero && Far.IsWindow(ask) ? ask : Dialog); Over?.Invoke(); }); }

    /* ---- what Windows tells about it; on the thread that hears, so nothing here may wait ---- */
    internal void Shown() { shown = true; seen.Set(); if (told) ui.BeginInvoke(() => Learnt?.Invoke("sight")); }
    internal void Hidden() { shown = false; if (handing) gone.Set(); else ui.BeginInvoke(() => Learnt?.Invoke("sight")); }
    internal void Died() { Over_(); } void Over_() { lock (gone) { if (over) { gone.Set(); return; } over = true; } gone.Set(); asks.Set(); work.End(); Asks.Forget(this); ui.BeginInvoke(() => Over?.Invoke()); }
    /// <summary>It asks something of its own: is there already such a file, or is something wrong.</summary>
    internal void Asks_(IntPtr h) { ask = h; new Thread(() => { if (!Veil.Put(h, () => !over && ask == h)) return; Mind.Tell(); }) { IsBackground = true }.Start(); }
    internal void AskShown(IntPtr h) { if (h != ask) return; if (handing) asks.Set(); else new Thread(() => End("it asks something by itself")) { IsBackground = true }.Start(); } internal void AskGone(IntPtr h) { if (h == ask) ask = IntPtr.Zero; } internal IntPtr Ask => ask;

    /* ---- its own thread: reads it while it is being made, then waits for what we want from it ---- */
    void Live()
    {
        try { if (!(tree ? ReadTree() : Read())) return; } catch (Exception x) { App.Note(x); End("reading failed"); return; }
        while (!over) { try { if (work.Take(out var a, 400)) a!(); else if (!Far.IsWindow(Dialog)) Died(); else if (told && !Veil.Marked(Dialog)) End("the guard has brought it back"); } catch (Exception x) { if (!over) { App.Note(x); End("handing over failed"); } } }
    }
    /** a machine under full load is slow with Windows' own window as well, so ours gets its time; before the guard would bring the other one back it is done */ async void Late() { for (long t0 = Environment.TickCount64; !over && !Picker.Stands(this); await Task.Delay(40)) if (Environment.TickCount64 - t0 > 1900) { End("our window came too late"); return; } }
    bool Read()
    {
        /* which of its three shapes it takes is known as soon as the parts it does not need are gone, long before it would be seen */
        bool sort = false, met = false; long t0 = Environment.TickCount64, since = 0; Wish? like = null; IntPtr ok = IntPtr.Zero, no = IntPtr.Zero; void Words() { ok = Child(Dialog, "Button", 1); no = Child(Dialog, "Button", 2); Title = Far.Name(Dialog); Do = Far.Plain(Far.Name(ok)); No = Far.Plain(Far.Name(no)); } while (!over)
        {
            var kids = Far.Kids(Dialog); bool bar = kids.Any(k => Native.ClassOf(k) is "ReBarWindow32"), one = kids.Any(k => Far.GetDlgCtrlID(k) == 1152 && Native.ClassOf(k) == "Edit"), two = kids.Any(k => Native.ClassOf(k) == "ComboBoxEx32" && Far.GetDlgCtrlID(k) == 1148); Wish? now = kids.Count == 0 || one && two && !shown ? null : two ? Wish.Open : one ? Wish.Folder : Wish.Save; if (now != like) { like = now; since = Environment.TickCount64; }
            /* our window is made ready as soon as it looks like one of them, and seen once that is sure: the bar with the path is there, which older ones do not have */
            if (like is { } l && (bar || !met && Environment.TickCount64 - since > 14)) { if (met && l != Wish) { Wish = l; Tell("wish"); } Wish = l; if (!met) { met = told = true; Words(); ui.BeginInvoke(() => { if (over) return; try { Picker.Meet(this); } catch (Exception x) { App.Note(x); End("our window failed"); } }); } if (bar) { sort = true; break; } }
            if (Environment.TickCount64 - t0 > 2500 || shown || !Far.IsWindow(Dialog)) break; Thread.Sleep(5);
        }
        if (over) return false; if (!sort) { End("not of a shape we know"); return false; } Words(); if (Asks.Left(this)) { End(null); return false; } sure = true; Tell("title"); Tell("sure"); if (Wish == Wish.Open) new Thread(Several) { IsBackground = true, Name = "several" }.Start(); Late();
        /* where it opens stands in its line of the path */
        bool place = false; while (!over && !place) { if (Place() is { } p && p != "") { Folder = PathOf(p) ?? ""; place = true; Tell("folder"); } else if (seen.IsSet && Environment.TickCount64 - t0 > 3000) { Folder = ""; place = true; Tell("folder"); } else Thread.Sleep(8); }
        if (Wish == Wish.Save) { while (!over && !seen.IsSet && NameField() == IntPtr.Zero) seen.Wait(12); }
        if (over) return false; edit = NameField(); if (edit != IntPtr.Zero) { Name = Wish == Wish.Folder ? "" : Far.Text(edit, 2500) ?? ""; Tell("name"); }
        Combo(); var t = Far.Name(Dialog); var d = Far.Plain(Far.Name(ok)); if (t != Title || d != Do) { Title = t; Do = d; Tell("title"); }
        /* once it stands: whether the program has put things of its own into it */
        while (!over && !seen.Wait(100)) if (!Far.IsWindow(Dialog) || Environment.TickCount64 - born > 15000) { Died(); return false; }
        if (over) return false; if (NameField() == IntPtr.Zero) { End("no field for the name"); return false; } edit = NameField(); D("own"); if (!Own()) { Asks.Leave(this); End("it has parts of its own"); return false; } if (Extras.Count > 0) Tell("extras"); /* read while it was still being made they may have been others */ var early = Types; int at = Type; if (early == null) Combo(); else if (combo != IntPtr.Zero && Far.Lines(combo) is { } now && (now.at != at || !now.lines.SequenceEqual(early))) { Types = now.lines; Type = now.at; Tell("types"); }
        if (Far.Text(edit) is { } n && n != Name && Wish == Wish.Save && Name == "") { Name = n; Tell("name"); } t = Far.Name(Dialog); d = Far.Plain(Far.Name(ok)); if (t != Title || d != Do) { Title = t; Do = d; Tell("title"); }
        return true;
    }
    static IntPtr Child(IntPtr h, string cls, int id) { for (IntPtr k = Native.FindWindowEx(h, IntPtr.Zero, cls, null); k != IntPtr.Zero; k = Native.FindWindowEx(h, k, cls, null)) if (Far.GetDlgCtrlID(k) == id) return k; return IntPtr.Zero; }
    IntPtr View() => Native.FindWindowEx(Native.FindWindowEx(Dialog, IntPtr.Zero, "DUIViewWndClassName", null), IntPtr.Zero, "DirectUIHWND", null);
    IEnumerable<IntPtr> Sinks() { var v = View(); if (v == IntPtr.Zero) yield break; for (var s = Native.FindWindowEx(v, IntPtr.Zero, "FloatNotifySink", null); s != IntPtr.Zero; s = Native.FindWindowEx(v, s, "FloatNotifySink", null)) yield return s; }
    IntPtr NameField()
    {
        if (Wish == Wish.Folder) return Child(Dialog, "Edit", 1152); if (Wish == Wish.Open) return Native.FindWindowEx(Native.FindWindowEx(Child(Dialog, "ComboBoxEx32", 1148), IntPtr.Zero, "ComboBox", null), IntPtr.Zero, "Edit", null);
        foreach (var s in Sinks()) { var c = Native.FindWindowEx(s, IntPtr.Zero, "ComboBox", null); if (c != IntPtr.Zero && Child(c, "Edit", 1001) is var e && e != IntPtr.Zero) return e; } return IntPtr.Zero;
    }
    /// <summary>The list of the types. In the window for saving it is the first list below the name; what comes after it are the program's own.</summary>
    bool Combo()
    {
        if (Wish == Wish.Folder) return true; if (Wish == Wish.Open) combo = Child(Dialog, "ComboBox", 1136); else { combo = IntPtr.Zero; bool name = false; foreach (var s in Sinks()) { var c = Native.FindWindowEx(s, IntPtr.Zero, "ComboBox", null); if (c == IntPtr.Zero) continue; if (Child(c, "Edit", 1001) != IntPtr.Zero) { name = true; continue; } if (name && Wide(c)) { combo = c; break; } } }
        if (combo == IntPtr.Zero || (Native.GetWindowLong(combo, -16).ToInt64() & 0x10000000) == 0 && shown) { combo = IntPtr.Zero; if (shown) { Types = []; Tell("types"); } return false; } if (Far.Lines(combo) is not { } l) return false; Types = l.lines; Type = l.at; Tell("types"); return true;
    }
    /* the list of types is as long as the field for the name; a program's own lists are short */ bool Wide(IntPtr c) { var e = NameField(); if (!shown || !Far.GetWindowRect(c, out var a) || !Far.GetWindowRect(Native.GetAncestor(e, 1), out var b)) return true; return a.R - a.L > (b.R - b.L) * .6; }
    /// <summary>Everything in it that can be seen and that we do not know belongs to the program. Ticks and short lists we can show as well; with anything else the dialog is left to Windows.</summary>
    bool Own()
    {
        var l = new List<Extra>(); foreach (var k in Far.Kids(Dialog)) if (Native.ClassOf(k) == "#32770" && Far.IsWindowVisible(k)) return false; foreach (var c in new[] { 1040, 1038 }) if (Child(Dialog, "Button", c) is var b && b != IntPtr.Zero && Far.IsWindowVisible(b) && c == 1040) return false; if (Child(Dialog, "ComboBox", 1137) is var look && look != IntPtr.Zero && Far.IsWindowVisible(look)) return false;
        foreach (var s in Sinks())
        {
            if (!Far.IsWindowVisible(s)) continue; foreach (var k in Far.Kids(s))
            {
                if (Native.GetAncestor(k, 1) != s || !Far.IsWindowVisible(k)) continue; var cls = Native.ClassOf(k); long style = Native.GetWindowLong(k, -16).ToInt64(); if (cls == "ComboBox") { if (k == combo || Child(k, "Edit", 1001) != IntPtr.Zero) continue; if ((style & 3) != 3 || Far.Lines(k) is not { } v) return false; l.Add(new() { At = k, Lines = v.lines, Chosen = v.at }); }
                else if (cls == "Button" && (style & 15) is 2 or 3) l.Add(new() { At = k, Tick = true, Text = Far.Plain(Far.Text(k) ?? ""), On = Far.Say(k, 0xF0) == 1 }); else if (cls == "Static") { } else return false;
            }
        }
        if (l.Count > 6) return false; Extras = l; return true;
    }
    [DllImport("user32")] static extern IntPtr GetDlgItem(IntPtr h, int id);
    /// <summary>What stands in its line of the path, without the word before it.</summary>
    string? Place() { foreach (var k in Far.Kids(Dialog)) if (Far.GetDlgCtrlID(k) == 1001 && Native.ClassOf(k) == "ToolbarWindow32" && Native.ClassOf(Native.GetAncestor(k, 1)) == "Breadcrumb Parent") { var s = Far.Name(k); if (s == "") return null; int d = s.IndexOf(":\\", StringComparison.Ordinal), n = s.IndexOf("\\\\", StringComparison.Ordinal); if (d > 0) return s[(d - 1)..]; if (n >= 0) return s[n..]; int c = s.IndexOf(": ", StringComparison.Ordinal); if (c < 0) c = s.IndexOf('：'); return c > 0 ? s[(c + 1)..].Trim() : s.Trim(); } return null; }
    static readonly Lazy<Dictionary<string, string>> names = new(() =>
    {
        /* places of the person stand there by their name, not by their path */
        var d = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase); void Add(string? p) { if (string.IsNullOrEmpty(p)) return; try { Shell.Item(p).GetDisplayName(0, out var q); var s = Marshal.PtrToStringUni(q); Marshal.FreeCoTaskMem(q); if (!string.IsNullOrEmpty(s)) d.TryAdd(s, p); } catch { } }
        foreach (var f in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.MyPictures, Environment.SpecialFolder.MyVideos, Environment.SpecialFolder.MyMusic, Environment.SpecialFolder.UserProfile }) Add(Environment.GetFolderPath(f)); Add(Native.Downloads); foreach (var v in new[] { "OneDrive", "OneDriveConsumer", "OneDriveCommercial" }) Add(Environment.GetEnvironmentVariable(v)); foreach (var f in new[] { Environment.SpecialFolder.CommonDocuments, Environment.SpecialFolder.CommonPictures, Environment.SpecialFolder.CommonVideos, Environment.SpecialFolder.CommonMusic, Environment.SpecialFolder.CommonDesktopDirectory, Environment.SpecialFolder.MyComputer }) Add(Environment.GetFolderPath(f)); return d;
    });
    internal static void Warm() { Task.Run(() => { _ = names.Value; try { _ = AutomationElement.RootElement.Current.Name; } catch { } }); } static string? PathOf(string s) => s.Length > 2 && (s[1] == ':' || s.StartsWith("\\\\")) ? s : names.Value.GetValueOrDefault(s);
    IntPtr List() { foreach (var k in Far.Kids(Dialog)) if (Native.ClassOf(k) == "SHELLDLL_DefView" && Native.FindWindowEx(k, IntPtr.Zero, "DirectUIHWND", null) is var l && l != IntPtr.Zero) return l; return IntPtr.Zero; }
    static AutomationElement? Rows(IntPtr list) { var e = AutomationElement.FromHandle(list); return e.Current.ControlType == ControlType.List ? e : e.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List)); }
    /// <summary>May several be chosen? Only its list knows, and it is asked as soon as it is there, before it would be seen.</summary>
    void D(string s) { if (Picker.Times is { } t) lock (t) t.Add($"[{s} {Age}]"); }
    void Several()
    {
        long t0 = Environment.TickCount64; while (!over && Environment.TickCount64 - t0 < 6000) { try { var l = List(); D($"list {l != IntPtr.Zero}"); if (l == IntPtr.Zero) { Thread.Sleep(20); continue; } var e = Rows(l); D($"rows {e != null}"); if (e != null && e.TryGetCurrentPattern(SelectionPattern.Pattern, out var p)) { Many = ((SelectionPattern)p).Current.CanSelectMultiple; Tell("many"); return; } } catch (Exception x) { D(x.GetType().Name + x.Message); } Thread.Sleep(25); } if (!over) { Many = false; Tell("many"); }
    }
    /// <summary>Which files it lets through: only its own list knows.</summary>
    void Reach(int later = 0) { int mine = ++reach; /* on its own: whoever has chosen meanwhile does not wait for it */ new Thread(() => { if (later > 0) Thread.Sleep(later); Reached(mine); }) { IsBackground = true, Name = "reach" }.Start(); } volatile int reach;
    void Reached(int mine)
    {
        bool Late() => over || handing || mine != reach; try
        {
            if (Late()) return; Sieve = null; var list = List(); if (list == IntPtr.Zero || Rows(list) is not { } e || over || Folder is not { Length: > 0 } dir) return;
            /* the endings of what lies there, against what it shows of it */
            var here = new DirectoryInfo(dir).EnumerateFiles("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = Ends.Unseen }).Select(f => f.Name).Take(401).ToList(); if (here.Count is 0 or > 400) return; var ask = new CacheRequest(); ask.Add(AutomationElement.NameProperty); HashSet<string> shows = new(StringComparer.CurrentCultureIgnoreCase); using (ask.Activate()) /* it fills little by little: what is not there yet would count as not let through. So it has to say the same three times, and longer when it says nothing */ for (int i = 0, same = 0; same < 2 && i < 14; i++) { if (i > 0) Thread.Sleep(140); if (Late()) return; HashSet<string> now = new(StringComparer.CurrentCultureIgnoreCase); foreach (AutomationElement x in e.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem))) now.Add(x.Cached.Name); same = i > 0 && now.SetEquals(shows) && (now.Count > 0 || i > 6) ? same + 1 : 0; shows = now; } if (Late()) return;
            D($"shows {shows.Count} of {here.Count}");
            /* it may show the names without their endings: a name that something else there has as well proves nothing */ var names = here.Select(Ends.Name).Concat(new DirectoryInfo(dir).EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = 0 }).Select(d => d.Name)).GroupBy(n => n, StringComparer.CurrentCultureIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.CurrentCultureIgnoreCase);
            /* of a long list only what is on the screen is told: what is further down has to be asked for by its name */ bool full = !(e.TryGetCurrentPattern(ScrollPattern.Pattern, out var r) && (((ScrollPattern)r).Current.VerticallyScrollable || ((ScrollPattern)r).Current.HorizontallyScrollable)); var hold = !full && e.TryGetCurrentPattern(ItemContainerPattern.Pattern, out var c) ? (ItemContainerPattern)c : null; D($"full {full}, by name {hold != null}");
            bool? Has(List<string> l) { if (full) return false; if (hold == null) return null; foreach (var n in l.Take(2)) foreach (var s in new[] { n, Ends.Name(n) }.Distinct()) if (hold.FindItemByProperty(null, AutomationElement.NameProperty, s) != null) return true; return false; }
            HashSet<string> yes = new(StringComparer.OrdinalIgnoreCase), no = new(StringComparer.OrdinalIgnoreCase); foreach (var g in here.GroupBy(n => Path.GetExtension(n).ToLowerInvariant())) { if (g.Key == "") continue; var l = g.Where(n => !names.Contains(Ends.Name(n))).ToList(); if (g.Any(n => Ends.Name(n) != n && shows.Contains(n)) || l.Any(n => shows.Contains(Ends.Name(n)))) yes.Add(g.Key); else if (l.Count > 0 && Has(l) is { } has) (has ? yes : no).Add(g.Key); } if (Late()) return; no.ExceptWith(yes); /* nothing at all is shown: it may still be looking */ if (yes.Count == 0 && shows.Count == 0 && here.Count > 0 && no.Count == 0) return; Sieve = (dir, yes, no);
        }
        catch (Exception x) { if (!Late()) App.Note(x); } finally { /* also when nothing was found out: then a guess is no longer good */ if (!Late()) Tell("sieve"); }
    }

    /* ---- the answer ---- */
    [DllImport("user32")] static extern bool RedrawWindow(IntPtr h, IntPtr r, IntPtr g, uint f);
    void Press(int id) => Native.PostMessage(Dialog, 0x111, id, GetDlgItem(Dialog, id));
    /// <summary>The line is written the way a hand would write it, so that the dialog takes notice, and read back.</summary>
    bool Write(string s)
    {
        edit = NameField(); if (edit == IntPtr.Zero) return false; if (Wish == Wish.Save) { Far.Say(edit, 0xB1, 0, -1); if (!Far.Put(edit, 0xC2, 1, s)) return false; var c = Native.GetAncestor(edit, 1); Far.Say(Native.GetAncestor(c, 1), 0x111, 6 << 16 | (Far.GetDlgCtrlID(c) & 0xFFFF), c); } else if (!Far.Put(edit, 0xC, 0, s, 6000)) return false;
        return Far.Text(edit, 3000) == s;
    }
    /// <summary>Another type is chosen in our window.</summary>
    public void Kind_(int i) => work.Add(() => { Type = i; if (combo == IntPtr.Zero || i < 0) return; Far.Say(combo, 0x14E, i); var p = Native.GetAncestor(combo, 1); int id = Far.GetDlgCtrlID(combo) & 0xFFFF; Far.Say(p, 0x111, 9 << 16 | id, combo); Far.Say(p, 0x111, 1 << 16 | id, combo); if (Wish == Wish.Save && edit != IntPtr.Zero && Far.Text(edit) is { } n && n != Name) { Name = n; Tell("name"); } if (Wish == Wish.Open) Reach(350); });
    /// <summary>One of the program's own parts was changed in our window.</summary>
    /// <summary>What a hand typed before our window had the keyboard stands in the unseen line. It is taken out of there.</summary>
    public string? Loose; bool gave; string[] given = []; /** the file its question is about */ public string? Meant; public void Stray() => work.Add(() => { if (over || handing || Wish == Wish.Folder || edit == IntPtr.Zero || gave || !told || Name == null || Far.Text(edit, 400) is not { } n || n == Name) return; if (!Far.Put(edit, 0xC, 0, Name, 400)) return; Loose = n; Tell("stray"); });
    public void Set(Extra e) => work.Add(() => { if (e.Tick) { if ((Far.Say(e.At, 0xF0) == 1) != e.On) Far.Say(e.At, 0xF5); if (e.On != (Far.Say(e.At, 0xF0) == 1)) End("a part of the program did not take it"); return; } Far.Say(e.At, 0x14E, e.Chosen); var p = Native.GetAncestor(e.At, 1); int id = Far.GetDlgCtrlID(e.At) & 0xFFFF; Far.Say(p, 0x111, 9 << 16 | id, e.At); Far.Say(p, 0x111, 1 << 16 | id, e.At); });
    /// <summary>Hands over what was chosen. `sure`: a file of this name may be written over. The dialog must close; whatever else happens is shown.</summary>
    public void Give(string[] paths, bool sure) => work.Add(() =>
    {
        if (!seen.Wait(6000)) { End("it never stood"); return; } var clock = Stopwatch.StartNew(); handing = gave = true; given = paths; Meant = null; gone.Reset(); asks.Reset(); if (over || !Far.IsWindowVisible(Dialog)) { Died(); return; }
        if (tree) { if (Walk(paths[0]) is { } why) { if (gone.IsSet) Died(); else End(why); return; } Press(1); Close(true, paths); return; }
        if (Wish == Wish.Folder)
        {
            /* first it goes there, and only standing there it gives the folder back */
            var to = paths[0]; bool There() => Place() is { } p && PathOf(p) is { } q && Same(q, to); if (!There()) { var was = Place(); if (!Write(to)) { End("the name was not taken"); return; } Press(1); while (!There() && clock.ElapsedMilliseconds < 5000 && !gone.IsSet && ask == IntPtr.Zero) Thread.Sleep(15); if (gone.IsSet) { Died(); return; } if (ask != IntPtr.Zero || !There() && Place() == was) { End("it did not go to the folder"); return; } Thread.Sleep(60); /* a place of the person stands there by its name in the language of Windows. Whatever else is left there is taken out: with nothing in the field it gives back where it stands */ bool Other() => edit != IntPtr.Zero && Far.Text(edit) is { Length: > 0 } left && !Same(Path.Combine(Path.GetDirectoryName(to) ?? "", left), to) && !(PathOf(left) is { } q && Same(q, to)); if (Other() && (!Write("") || !There() || Other())) { End("another folder stands in the field"); return; } }
            Press(1); Close(sure, paths); return;
        }
        var line = paths.Length == 1 ? paths[0] : string.Join(' ', paths.Select(p => "\"" + p + "\"")); if (paths.Length > 1 && Place() is { } at && PathOf(at) is { } here && paths.All(p => Same(Path.GetDirectoryName(p) ?? "", here))) line = string.Join(' ', paths.Select(p => "\"" + Path.GetFileName(p) + "\""));
        if (!Write(line)) { End("the name was not taken"); return; } Press(1); Close(sure, paths);
    });
    static bool Same(string a, string b) => string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
    void Close(bool sure, string[] paths, bool answered = false)
    {
        /* either it closes, or it asks */
        int n = 0; while (true)
        {
            int w = WaitHandle.WaitAny([gone.WaitHandle, asks], 5000); if (w == 0) { Died(); return; } if (w == WaitHandle.WaitTimeout) { if (Far.IsWindowVisible(Dialog)) End("it did not close"); else Died(); return; } var q = ask; if (q == IntPtr.Zero || ++n > 1 || answered) { End("it asks once more"); return; }
            if (Names(q, paths) is not { } named) { if (Wish == Wish.Open && paths.Select(Path.GetDirectoryName).Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any()) { /* some programs take files from one folder only: its complaint is taken back and said in our window */ Far.Say(q, 0x10, 0, 0, 1500); for (int i = 0; i < 40 && Far.IsWindow(q); i++) Thread.Sleep(20); if (!Far.IsWindow(q)) { handing = false; Tell("apart"); return; } } if (Reads(q) is { } what) { Asking = what; handing = false; Tell("query"); return; } End("it asks something"); return; }
            if (!sure) { Meant = named; handing = false; Tell("replace"); return; } /* only what was agreed to is written over */ if (!Same(named, paths[0])) { End("it asks about another file"); return; } Native.PostMessage(q, 0x466, 6, 0); for (int i = 0; i < 60 && Far.IsWindow(q) && !gone.IsSet; i++) Thread.Sleep(20); if (Far.IsWindow(q) && Far.IsWindowVisible(q)) { End("its question stays"); return; }
        }
    }
    /// <summary>What it asks or says, in Windows' own words, with its buttons.</summary>
    public sealed record Query(string Text, (string label, int id)[] Keys); public Query? Asking;
    static Query? Reads(IntPtr q)
    {
        try
        {
            for (int i = 0; i < 12; i++, Thread.Sleep(40))
            {
                var text = new List<string>(); var keys = new List<(string, int)>(); foreach (AutomationElement e in AutomationElement.FromHandle(q).FindAll(TreeScope.Descendants, new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text), new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button))))
                {
                    var c = e.Current; if (c.ControlType == ControlType.Text) { var s = c.Name.Trim(); if (s != "" && !text.Contains(s)) text.Add(s); } else if (c.AutomationId.StartsWith("CommandButton_") && int.TryParse(c.AutomationId.AsSpan(14), out int id) && c.IsEnabled) keys.Add((c.Name.Replace("&", ""), id));
                }
                if (text.Count > 0 && keys.Count is > 0 and < 4) return new(string.Join("\n", text), keys.ToArray());
            }
        }
        catch (Exception x) { App.Note(x); } return null;
    }
    /// <summary>One of its buttons is pressed. After that it closes, asks something else, or goes on as before.</summary>
    public void Reply(int id) => work.Add(() =>
    {
        var q = ask; handing = true; gone.Reset(); asks.Reset(); if (q != IntPtr.Zero && Far.IsWindow(q)) { Native.PostMessage(q, 0x466, id, 0); for (int i = 0; i < 60 && Far.IsWindow(q) && !gone.IsSet; i++) Thread.Sleep(20); if (Far.IsWindow(q) && Far.IsWindowVisible(q)) { End("its question stays"); return; } }
        int w = WaitHandle.WaitAny([gone.WaitHandle, asks], 700); if (w == 0) { Died(); return; } if (w == 1) { asks.Set(); Close(false, given); return; } handing = false; if (Far.IsWindowVisible(Dialog)) Tell("back"); else Died();
    });
    /// <summary>The answer to its question whether to write over the file.</summary>
    public void Replace(bool yes) => work.Add(() => { var q = ask; if (q == IntPtr.Zero || !Far.IsWindow(q)) { if (yes) End("its question is gone"); return; } if (yes && !(Meant is { } f && Names(q, given) is { } now && Same(now, f))) { End("its question is another one"); return; } handing = yes; if (yes) gone.Reset(); Native.PostMessage(q, 0x466, yes ? 6 : 7, 0); for (int i = 0; i < 60 && Far.IsWindow(q) && !gone.IsSet; i++) Thread.Sleep(20); if (yes) Close(true, given, true); else if (Far.IsWindow(q) && Far.IsWindowVisible(q)) End("its question stays"); });
    /// <summary>Which file its question is about, or null when it is not the question whether to write over one, or when that is not certain. It writes either to the very name it was given or to that with an ending of its own added; of those files the one counts whose name stands in the text. Endings may be left out there, so two of them can look the same: then nobody knows.</summary>
    static string? Names(IntPtr q, string[] paths)
    {
        try
        {
            if (paths.Length != 1 || Path.GetDirectoryName(paths[0]) is not { } dir || Far.Kids(q).Count(k => Native.ClassOf(k) == "Button" && Far.IsWindowVisible(k)) != 2) return null; var leaf = Path.GetFileName(paths[0]);
            var may = new DirectoryInfo(dir).EnumerateFiles().Select(f => f.Name).Where(n => n.Equals(leaf, StringComparison.OrdinalIgnoreCase) || n.StartsWith(leaf + ".", StringComparison.OrdinalIgnoreCase)).ToList(); if (may.Count == 0) return null;
            for (int i = 0; i < 12; i++)
            {
                foreach (AutomationElement t in AutomationElement.FromHandle(q).FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text)))
                {
                    var text = t.Current.Name; int Says(string n) => new[] { n, Ends.Name(n) }.Where(x => text.Contains(x, StringComparison.CurrentCultureIgnoreCase)).Select(x => x.Length).DefaultIfEmpty(0).Max(); var hits = may.Select(n => (n, much: Says(n))).Where(x => x.much > 0).ToList(); if (hits.Count == 0) continue;
                    int most = hits.Max(x => x.much); return hits.Count(x => x.much == most) == 1 ? Path.Combine(dir, hits.First(x => x.much == most).n) : null;
                }
                Thread.Sleep(30);
            }
        }
        catch (Exception x) { App.Note(x); } return null;
    }
    public void Cancel() => work.Add(() => { handing = true; gone.Reset(); if (!Far.IsWindowVisible(Dialog) && !seen.IsSet) seen.Wait(4000); Press(2); if (gone.Wait(2500)) Died(); else if (Far.IsWindowVisible(Dialog)) End("it did not close"); else Died(); });
}

/// <summary>Hears when a program opens Windows' dialog for files, before that one can be seen.</summary>
public static class Asks
{
    static readonly string settings = Path.Combine(Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"), "settings.txt"); static Dispatcher ui = null!; static uint tid; static readonly Dictionary<IntPtr, long> begun = new(); static readonly Dictionary<IntPtr, Asked> live = new(); static readonly Native.Seen heard = Heard; static volatile bool on; static FileSystemWatcher? eye;
    [DllImport("user32")] static extern bool PostThreadMessage(uint id, uint m, IntPtr w, IntPtr l); [DllImport("user32", CharSet = CharSet.Unicode)] static extern unsafe int GetClassNameW(IntPtr h, char* s, int n);
    /// <summary>Is our window for choosing files switched on: `dialogs=0` in the settings puts Windows' own back.</summary>
    public static bool On { get => on; set { if (on == value) return; on = value; PostThreadMessage(tid, 0x8001, IntPtr.Zero, IntPtr.Zero); Heat(); } }
    /* the window is made once the start is over, when nothing else is being done */ static void Heat() { if (on) _ = Task.Delay(Environment.GetEnvironmentVariable("ONYX_HOME") == null ? 1800 : 300).ContinueWith(_ => { void Warm() { if (on) Picker.Warm(); } ui.BeginInvoke(Warm, DispatcherPriority.ApplicationIdle); /* where it is never quiet it is made all the same */ Task.Delay(2500).ContinueWith(_ => ui.BeginInvoke(Warm, DispatcherPriority.Background)); }); }
    static bool Wanted() { try { foreach (var l in File.ReadLines(settings)) if (l.Trim() == "dialogs=0") return false; } catch { } return true; }
    public static void Keep(bool yes) { try { /* written beside it and then put in its place: whatever happens in between, there is a whole one */ var l = File.Exists(settings) ? File.ReadAllLines(settings).Where(x => !x.StartsWith("dialogs=")).ToList() : []; l.Add("dialogs=" + (yes ? 1 : 0)); Directory.CreateDirectory(Path.GetDirectoryName(settings)!); var to = settings + ".dialogs"; using (var f = new FileStream(to, FileMode.Create)) { f.Write(Encoding.UTF8.GetBytes(string.Join("\r\n", l) + "\r\n")); f.Flush(true); } File.Move(to, settings, true); } catch (Exception x) { App.Note(x); } On = yes; }
    public static void Begin(Dispatcher d)
    {
        ui = d; /* when we fall, Windows' dialogs are there before anything else is done about it */ AppDomain.CurrentDomain.UnhandledException += (_, _) => { foreach (var h in Veil.All()) Veil.Off(h); }; /* whatever was left out of sight by one of us that is no more */ foreach (var h in Veil.All()) Veil.Off(h); on = Wanted(); Heat(); using var up = new ManualResetEventSlim(); var t = new Thread(() =>
        {
            IntPtr one = IntPtr.Zero, two = IntPtr.Zero; void Set() { if (on == (one != IntPtr.Zero)) return; if (on) { one = Native.SetWinEventHook(0x8000, 0x8003, IntPtr.Zero, heard, 0, 0, 0); two = Native.SetWinEventHook(3, 3, IntPtr.Zero, heard, 0, 0, 0); } else { Native.UnhookWinEvent(one); Native.UnhookWinEvent(two); one = two = IntPtr.Zero; begun.Clear(); } }
            tid = Native.GetCurrentThreadId(); Set(); up.Set(); while (Native.GetMessage(out var m, IntPtr.Zero, 0, 0) > 0) { if (m.Message == 0x8001) Set(); else DispatchMessageW(ref m); }
        }) { IsBackground = true, Name = "asks", Priority = ThreadPriority.AboveNormal }; t.Start(); up.Wait();
        new Thread(() => { while (true) { /* it also brings the icons of the desktop back */ while (!on && !Board.On) Thread.Sleep(2000); if (Mind.Keep()) Mind.Wait(); else Thread.Sleep(20000); /* the guard is gone: what is out of sight comes back, until there is another */ foreach (var a in Now()) a.End("the guard is gone"); Thread.Sleep(300); } }) { IsBackground = true, Name = "guard" }.Start();
        try { Directory.CreateDirectory(Path.GetDirectoryName(settings)!); eye = new FileSystemWatcher(Path.GetDirectoryName(settings)!, "settings.txt") { NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size }; void Look() { Thread.Sleep(80); On = Wanted(); } eye.Changed += (_, _) => Look(); eye.Created += (_, _) => Look(); eye.Renamed += (_, _) => Look(); eye.EnableRaisingEvents = true; } catch (Exception x) { App.Note(x); }
    }
    [DllImport("user32")] static extern IntPtr DispatchMessageW(ref Native.Msg m);
    static Asked[] Now() { lock (live) return live.Values.ToArray(); } internal static void Forget(Asked a) { lock (live) live.Remove(a.Dialog); } public static void Quit() { foreach (var a in Now()) a.End(null); }
    static Asked? Of(IntPtr h) { lock (live) return live.GetValueOrDefault(h); } static bool Any { get { lock (live) return live.Count > 0; } }
    internal static bool Ours(IntPtr h) { Native.GetWindowThreadProcessId(h, out var p); return p == Environment.ProcessId; }
    /** only for tests: as if this machine were busy just when a dialog is made */ static readonly int late = int.TryParse(Environment.GetEnvironmentVariable("ONYX_LATE"), out int l) ? l : 0; static unsafe bool Class(IntPtr h, ReadOnlySpan<char> name) { char* s = stackalloc char[64]; int n = GetClassNameW(h, s, 64); return new ReadOnlySpan<char>(s, n).SequenceEqual(name); }
    static void Heard(IntPtr hook, uint what, IntPtr h, int ob, int ch, uint thread, uint time)
    {
        if (ob != 0 || ch != 0 || h == IntPtr.Zero) return; try
        {
            if (what == 0x8000)
            {
                if (Class(h, "#32770")) { if (Native.GetAncestor(h, 2) != h) return; var owner = Far.GetWindow(h, 4); if (owner != IntPtr.Zero && Of(owner) is { } a) { a.Asks_(h); return; } if (begun.Count > 40) begun.Clear(); begun[h] = Environment.TickCount64; if (late > 0) Thread.Sleep(late); return; }
                if (begun.Count == 0) return; /* the field for a folder is made first, but for opening and saving it is thrown away again at once: who listens a moment late never meets it. The ground its list lies on stays, and only this dialog has it */ bool tree = Class(h, Asked.Branches); if (!tree && !(Class(h, "Edit") && Far.GetDlgCtrlID(h) == 1152) && !Class(h, "DUIViewWndClassName")) return; var p = Native.GetAncestor(h, 1); if (!begun.Remove(p)) return; Take(p, tree, Environment.TickCount - (int)time); return;
            }
            if (what == 3) { if (Any) { if (Of(h) is { } a) ui.BeginInvoke(() => Picker.Forward(a)); else Picker.Beside(h); } return; }
            if (what == 0x8001) begun.Remove(h); if (!Any) return; if (Of(h) is { } b) { if (what == 0x8001) b.Died(); else if (what == 0x8002) b.Shown(); else b.Hidden(); return; } foreach (var a in Now()) if (a.Ask == h) { if (what == 0x8002) a.AskShown(h); else if (what == 0x8001) a.AskGone(h); }
        }
        catch (Exception x) { App.Note(x); }
    }
    static void Take(IntPtr h, bool tree, int late) { /* without somebody who would bring it back it stays where it is */ if (!on) return; bool stands = Far.IsWindowVisible(h); var why = !Mind.Here ? "the guard is not there" : /* the hand may already be at work in it */ stands && late > 1500 ? $"it was heard of {late} ms late" : !Picker.Ready && !Picker.Leaving ? "our window is not ready or serves another one" : null; if (why != null) { Task.Run(() => App.Note(new InvalidOperationException($"dialog of {Path.GetFileName(Asked.ExeOf(h) ?? "")} left to Windows: {why}"))); return; } if (late > 250) App.Line($"dialog of {Path.GetFileName(Asked.ExeOf(h) ?? "")} heard of {late} ms late, taken all the same"); var a = new Asked(h, ui, tree, stands); lock (live) live[h] = a; }

    /* ---- programs whose dialog has parts we cannot show: known the next time before anything is put on the screen ---- */
    static string Key(Asked a) => $"{Path.GetFileName(a.Exe).ToLowerInvariant()}|{a.Wish}|{a.Title}"; internal static void Leave(Asked a) { var d = Kept.Book("picker-leave.txt"); lock (d) { if (d.Count > 200) d.Clear(); d[Key(a)] = DateTime.Today.ToString("yyyy-MM-dd"); } Kept.Write("picker-leave.txt"); }
    /* asked anew after a month: programs change */ internal static bool Left(Asked a) { var d = Kept.Book("picker-leave.txt"); lock (d) return d.TryGetValue(Key(a), out var v) && DateTime.TryParse(v, out var t) && DateTime.Today - t < TimeSpan.FromDays(30); }
}
