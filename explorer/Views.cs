using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Threading;

namespace Onyx;

/// <summary>A thread of its own for everything that asks Windows and other programs: whatever they take, our windows go on moving.</summary>
public static class Side
{
    /* what is short goes one after another on the first thread; while that one is held up (a long copy, a drive that does not answer) the next wish gets another */
    sealed class Hand { public Dispatcher D = null!; public int Jobs; public long Since; } static readonly List<Hand> hands = new();
    static Hand Free() { lock (hands) { foreach (var h in hands) if (Volatile.Read(ref h.Jobs) == 0 || Environment.TickCount64 - Volatile.Read(ref h.Since) < 400) return h; if (hands.Count < 12) { var n = Make(); hands.Add(n); return n; } return hands.MinBy(h => h.Jobs)!; } }
    static Hand Make() { var o = new Hand(); using var up = new ManualResetEventSlim(); var t = new Thread(() => { o.D = Dispatcher.CurrentDispatcher; up.Set(); Dispatcher.Run(); }) { IsBackground = true, Name = "shell" }; t.SetApartmentState(ApartmentState.STA); t.Start(); up.Wait(); o.D.UnhandledException += (_, e) => { App.Note(e.Exception); e.Handled = true; }; return o; }
    static Task<T> On<T>(Hand h, Func<T> f) { if (Interlocked.Increment(ref h.Jobs) == 1) Volatile.Write(ref h.Since, Environment.TickCount64); return h.D.InvokeAsync(() => { Volatile.Write(ref h.Since, Environment.TickCount64); try { return f(); } finally { Interlocked.Decrement(ref h.Jobs); } }).Task; }
    public static Task<T> Ask<T>(Func<T> f) => On(Free(), f);
    /// <summary>With an end to the patience: who does not answer in time is given up.</summary>
    public static async Task<T> Ask<T>(Func<T> f, int ms) { var t = On(Free(), f); if (await Task.WhenAny(t, Task.Delay(ms)) != t) { _ = t.ContinueWith(x => _ = x.Exception, TaskContinuationOptions.OnlyOnFaulted); throw new TimeoutException($"no answer in {ms} ms"); } return await t; }
    public static void Do(Action a) => On(Free(), () => { try { a(); } catch (Exception x) { App.Note(x); } return 0; });
    /// <summary>On the thread something of Windows was made on: its menus and views may be asked only there.</summary>
    public static void With(Dispatcher d, Action a) { Hand? h; lock (hands) h = hands.Find(x => x.D == d); if (h == null) { Do(a); return; } On(h, () => { try { a(); } catch (Exception x) { App.Note(x); } return 0; }); }
}

/// <summary>The files a menu is about, and what their window can do with them.</summary>
public abstract class Place
{
    public List<string> Files = new(); public string? Folder; /** which of the files are folders, when that is known already: then no disc is asked before the menu shows */ public HashSet<string>? Folders; public string? Title; public bool IsDir(string f) => Folders != null ? Folders.Contains(f) : System.IO.Directory.Exists(f); public bool Real => Folder != null && (Folders != null || System.IO.Directory.Exists(Folder)); /** they lie in different folders */ public bool Apart => Files.Count > 1 && Files.Select(System.IO.Path.GetDirectoryName).Distinct(StringComparer.OrdinalIgnoreCase).Skip(1).Any(); public bool Desktop; public IntPtr Owner;
    public virtual void Verb(string v) => Side.Do(() => { if (v is "copy" or "cut") Ops.Copy(Files, v == "cut"); else if (v == "delete") Carry.Away(Files, Native.GetAsyncKeyState(0x10) < 0, IntPtr.Zero); else Shell.Verb(Files, v, IntPtr.Zero, Folder); });
    public virtual void Paste() => Side.Do(() => Ops.Paste(Folder!));
    /** the colour a folder of this place is drawn in, when it is known */ public virtual System.Windows.Media.Color? InkOf(string folder) => null;
    public abstract void Rename(); public abstract void Refresh(); public abstract void Size(uint mode, int px); public abstract void Sort(string by); public abstract (uint mode, int px, string by) State { get; } /** only leads to the place: nothing of the place itself is cut, renamed or thrown away here */ public bool Still; /** can a name be written here */ public virtual bool Named => true; /** whether the desktop shows its files at all; null = not a question here */ public virtual bool? Icons { get => null; set { } }
}

/// <summary>A window of Windows' own explorer, or the desktop.</summary>
public sealed class ExplorerPlace : Place
{
    IFolderView2 view = null!; IShellView shell = null!; readonly Dispatcher home = Dispatcher.CurrentDispatcher;
    static readonly Dictionary<string, PropertyKey> Keys = new() { ["name"] = new() { Id = new("b725f130-47ef-101a-a5f1-02608c9eebac"), Pid = 10 }, ["date"] = new() { Id = new("b725f130-47ef-101a-a5f1-02608c9eebac"), Pid = 14 }, ["size"] = new() { Id = new("b725f130-47ef-101a-a5f1-02608c9eebac"), Pid = 12 }, ["type"] = new() { Id = new("b725f130-47ef-101a-a5f1-02608c9eebac"), Pid = 4 } };
    /// <summary>Chooses what lies under the point, the way a right click does, and reads what is chosen. On the shell thread.</summary>
    public static ExplorerPlace? At(POINT p, IntPtr root, bool desktop, bool touch)
    {
        bool onItem = false; try { var e = AutomationElement.FromPoint(new System.Windows.Point(p.X, p.Y)); for (int i = 0; e != null && i < 5; i++) { var t = e.Current.ControlType; if (t == ControlType.ListItem || t == ControlType.DataItem) { onItem = true; if (touch && e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var s) && !((SelectionItemPattern)s).Current.IsSelected) ((SelectionItemPattern)s).Select(); break; } if (t == ControlType.List || t == ControlType.Window) break; e = TreeWalker.RawViewWalker.GetParent(e); } } catch (Exception x) { App.Note(x); }
        var b = Browser(root, desktop); if (b == null) return null; b.QueryActiveShellView(out var o); var v = new ExplorerPlace { view = (IFolderView2)o, shell = (IShellView)o, Desktop = desktop, Owner = root }; var iid = typeof(IShellItem).GUID; v.view.GetFolder(ref iid, out var f); v.Folder = Shell.PathOf((IShellItem)f); v.Folders = new(StringComparer.OrdinalIgnoreCase);
        /* inside a zip, on a phone, in a library or on a page of Windows' own things are not files with a path: there Windows' own menu knows better */ uint At_(IShellItem i) { try { i.GetAttributes(0x60400000, out var a); return a; } catch { return 0; } } uint at = desktop ? 0x40000000 : At_((IShellItem)f); if ((at & 0x400000) != 0 || v.Folder == null || v.Folder.EndsWith(".library-ms", StringComparison.OrdinalIgnoreCase) || (at & 0x40000000) == 0 && !onItem) return null;
        if (desktop) v.Folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (onItem && v.view.GetSelection(false, out var a) == 0 && a != null) { a.GetCount(out var n); for (uint i = 0; i < n; i++) { a.GetItemAt(i, out var item); var path = Shell.PathOf(item); var is_ = At_(item); if (path == null || (is_ & 0x40000000) == 0) return null; v.Files.Add(path); if ((is_ & 0x20400000) == 0x20000000) v.Folders.Add(path); } } else if (touch) try { v.view.SelectItem(-1, 4); } catch { } if (v.Files.Count == 0) v.state = v.Now(); return v;
    }
    /// <summary>Where Windows has the files of the desktop, in points of the screen, and how far apart its columns and rows are.</summary>
    public static Dictionary<string, (int x, int y, int gx, int gy)> Spots(IntPtr list)
    {
        var d = new Dictionary<string, (int, int, int, int)>(StringComparer.OrdinalIgnoreCase); var b = Browser(IntPtr.Zero, true); if (b == null) return d; b.QueryActiveShellView(out var o); var v = (IFolderView2)o; var g = new POINT(); v.GetSpacing(ref g); if (g.X < 20 || g.Y < 20) return d; v.ItemCount(2, out var n); var iid = typeof(IShellItem).GUID;
        for (int i = 0; i < n && i < 1000; i++) { v.Item(i, out var id); try { v.GetItemPosition(id, out var p); v.GetItem(i, ref iid, out var q); if (q == IntPtr.Zero) continue; var item = (IShellItem)Marshal.GetObjectForIUnknown(q); Marshal.Release(q); var path = Shell.PathOf(item); if (path == null) continue; if (path.Contains("645FF040", StringComparison.OrdinalIgnoreCase)) path = Bin.Path; else if (path.Contains("F02C1A0D", StringComparison.OrdinalIgnoreCase)) path = "::net"; else if (path.Contains("5399E694", StringComparison.OrdinalIgnoreCase) || path.Contains("26EE0668", StringComparison.OrdinalIgnoreCase)) path = "::control"; else if (path.Contains("20D04FE0", StringComparison.OrdinalIgnoreCase)) path = "::pc"; d[path] = (p.X, p.Y, g.X, g.Y); } catch (Exception x) { App.Note(x); } finally { Marshal.FreeCoTaskMem(id); } } return d;
    }
    static IShellBrowser? Browser(IntPtr root, bool desktop)
    {
        var all = (IShellWindows)new ShellWindowsClass(); Guid top = new("4c96be40-915c-11cf-99d3-00aa004ae837"), iid = typeof(IShellBrowser).GUID; IShellBrowser? Of(object? w) { if (w == null) return null; ((IServiceProvider)w).QueryService(ref top, ref iid, out var o); return (IShellBrowser)o; }
        if (desktop) { object loc = 0, no = 0; return Of(all.FindWindowSW(ref loc, ref no, 8, out _, 1)); }
        var tab = Native.FindWindowEx(root, IntPtr.Zero, "ShellTabWindowClass", null); IShellBrowser? any = null; for (int i = 0; i < all.Count; i++) try { var w = all.Item(i); if (w == null || (long)((dynamic)w).HWND != root.ToInt64()) continue; var b = Of(w); if (b == null) continue; any ??= b; b.GetWindow(out var h); if (h == tab) return b; } catch { } return any;
    }
    public override void Verb(string v) => Side.With(home, () => { Native.Front(Owner); view.InvokeVerbOnSelection(v); });
    public override void Rename() => Side.With(home, () => { Native.Front(Owner); view.DoRename(); });
    public override void Refresh() => Side.With(home, () => shell.Refresh());
    public override void Size(uint mode, int px) => Side.With(home, () => view.SetViewModeAndIconSize(mode, px));
    public override void Sort(string by) => Side.With(home, () => { var now = new SortColumn[1]; view.GetSortColumns(now, 1); var k = Keys[by]; bool same = now[0].Key.Id == k.Id && now[0].Key.Pid == k.Pid; view.SetSortColumns([new() { Key = k, Direction = same ? -now[0].Direction : by is "date" or "size" ? -1 : 1 }], 1); });
    (uint, int, string) state; public override (uint, int, string) State => state; (uint, int, string) Now() { { try { view.GetViewModeAndIconSize(out var m, out var s); var c = new SortColumn[1]; view.GetSortColumns(c, 1); return (m, s, Keys.FirstOrDefault(k => k.Value.Id == c[0].Key.Id && k.Value.Pid == c[0].Key.Pid).Key ?? ""); } catch { return (0, 0, ""); } } }
}

/// <summary>Watches for the right button over files, and for clicks beside an open menu.</summary>
public static class Watch
{
    static Native.HookProc? mouse, keys; static bool swallow; static Dispatcher ui = null!; public static bool On = true, WinE = true; static bool eDown; static long eAt; static Thread? thread; static uint threadId; [DllImport("user32")] static extern bool PostThreadMessage(uint id, uint m, IntPtr w, IntPtr l); [DllImport("user32")] static extern IntPtr SetTimer(IntPtr h, IntPtr id, uint ms, IntPtr f);
    /* what is waiting for our own thread, and since when: one that does not answer must not swallow what the hand does */ static int queued; static long since; static void Post(Action a) { if (Interlocked.Increment(ref queued) == 1) Volatile.Write(ref since, Environment.TickCount64); ui.BeginInvoke(() => { Interlocked.Exchange(ref queued, 0); a(); }); } static bool Deaf => Volatile.Read(ref queued) > 0 && Environment.TickCount64 - Volatile.Read(ref since) > 500; static POINT downAt; static long downTime;
    /// <summary>Has the hand gone so far with the button held that it carries something?</summary>
    internal static bool Carries(POINT from, POINT to) { int most = Math.Max(8, Native.GetSystemMetrics(68) * 3); return Math.Abs(from.X - to.X) > most || Math.Abs(from.Y - to.Y) > most; }
    public static void Begin(Dispatcher d) { ui = d; thread = new Thread(() => { mouse = (c, w, l) => { try { return Mouse(c, w, l); } catch (Exception x) { App.Note(x); return Native.CallNextHookEx(IntPtr.Zero, c, w, l); } }; keys = (c, w, l) => { try { return Keys(c, w, l); } catch (Exception x) { App.Note(x); return Native.CallNextHookEx(IntPtr.Zero, c, w, l); } }; var m = Native.GetModuleHandle(null); IntPtr one = IntPtr.Zero, two = IntPtr.Zero; void Set() { if (swallow) return; if (one != IntPtr.Zero) Native.UnhookWindowsHookEx(one); if (two != IntPtr.Zero) Native.UnhookWindowsHookEx(two); one = Native.SetWindowsHookEx(14, mouse, m, 0); two = Native.SetWindowsHookEx(13, keys, m, 0); eDown = false; }
        /* Windows takes a hook away without a word when the computer was once too busy or asleep: now and then, and after every return, it is set anew */
        threadId = Native.GetCurrentThreadId(); Set(); SetTimer(IntPtr.Zero, IntPtr.Zero, 300000, IntPtr.Zero); while (Native.GetMessage(out var w, IntPtr.Zero, 0, 0) > 0) if (w.Message is 0x113 or 0x8001) Set(); }) { IsBackground = true, Priority = ThreadPriority.Highest }; thread.Start(); Microsoft.Win32.SystemEvents.PowerModeChanged += (_, e) => { if (e.Mode == Microsoft.Win32.PowerModes.Resume) PostThreadMessage(threadId, 0x8001, IntPtr.Zero, IntPtr.Zero); }; Microsoft.Win32.SystemEvents.SessionSwitch += (_, e) => { if (e.Reason is Microsoft.Win32.SessionSwitchReason.SessionUnlock or Microsoft.Win32.SessionSwitchReason.ConsoleConnect or Microsoft.Win32.SessionSwitchReason.RemoteConnect) PostThreadMessage(threadId, 0x8001, IntPtr.Zero, IntPtr.Zero); }; }
    static IntPtr Mouse(int code, IntPtr w, IntPtr l)
    {
        int m = (int)w; if (code >= 0 && m == 0x200 && swallow)
        {
            /* files can be carried with the right button too: then the press goes on to Windows after all, from where it was made */
            if (Environment.TickCount64 - downTime > 10000) swallow = false; else { var i = Marshal.PtrToStructure<Native.MouseHook>(l); if (i.Extra != Native.Ours && Carries(downAt, i.Pt)) { swallow = false; Native.RightDown(downAt, i.Pt); } }
        }
        if (code >= 0 && m != 0x200)
        {
            var i = Marshal.PtrToStructure<Native.MouseHook>(l); if (i.Extra == Native.Ours) return Native.CallNextHookEx(IntPtr.Zero, code, w, l);
            if (m is 0x201 or 0x204 or 0x207 && MenuWindow.Open && !MenuWindow.Holds(i.Pt)) Post(MenuWindow.CloseAll); if (m == 0x201) swallow = false;
            if (m == 0x204 && On && !Deaf && Files(i.Pt, out var root, out var desktop)) { swallow = true; downAt = i.Pt; downTime = Environment.TickCount64; Post(() => { }); return 1; }
            if (m == 0x205 && swallow) { swallow = false; if (Files(i.Pt, out var root2, out var desktop2)) { var p = i.Pt; if (Deaf) Native.RightClick(); else Post(() => App.MenuAt(p, root2, desktop2)); } return 1; }
        }
        return Native.CallNextHookEx(IntPtr.Zero, code, w, l);
    }
    static IntPtr Keys(int code, IntPtr w, IntPtr l)
    {
        if (code >= 0 && WinE) { var e = Marshal.PtrToStructure<Native.KeyHook>(l); if (e.Vk == 0x45 && e.Extra != Native.Ours) { if ((int)w == 0x100 && (Native.GetAsyncKeyState(0x5B) < 0 || Native.GetAsyncKeyState(0x5C) < 0) && /* with Shift, Ctrl or Alt it is another wish, not ours */ Native.GetAsyncKeyState(0x10) >= 0 && Native.GetAsyncKeyState(0x11) >= 0 && Native.GetAsyncKeyState(0x12) >= 0 && !Deaf) { /* held down it comes again every moment; after a longer pause it is a new press, and the release before it was lost */ long t = Environment.TickCount64; bool anew = !eDown || t - eAt > 1300; eAt = t; if (anew) { eDown = true; Native.Blank(); Post(() => App.Browse("")); } return 1; } if ((int)w == 0x101 && eDown) { eDown = false; return 1; } } }
        if (code >= 0 && (int)w is 0x100 or 0x101 && MenuWindow.Open && !Deaf && Native.GetForegroundWindow() == MenuWindow.Over) { var k = Marshal.PtrToStructure<Native.KeyHook>(l).Vk; if (k is 0x1B or 0x25 or 0x26 or 0x27 or 0x28 or 0x0D) { if ((int)w == 0x100) Post(() => MenuWindow.Key((int)k)); return 1; } }
        return Native.CallNextHookEx(IntPtr.Zero, code, w, l);
    }
    /// <summary>Over the files of an explorer window or of the desktop. With Shift or Ctrl held Windows keeps its own menu.</summary>
    public static bool Files(POINT p, out IntPtr root, out bool desktop)
    {
        root = IntPtr.Zero; desktop = false; if (Native.GetAsyncKeyState(0x10) < 0 || Native.GetAsyncKeyState(0x11) < 0) return false; var h = Native.WindowFromPoint(p); if (h == IntPtr.Zero) return false; if (Native.ClassOf(h) is not ("DirectUIHWND" or "SysListView32")) return false; if (Native.ClassOf(Native.GetAncestor(h, 1)) != "SHELLDLL_DefView") return false;
        root = Native.GetAncestor(h, 2); var c = Native.ClassOf(root); desktop = c is "Progman" or "WorkerW"; return desktop || c == "CabinetWClass";
    }
}
