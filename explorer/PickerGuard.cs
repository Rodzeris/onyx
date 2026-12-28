using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Onyx;

/// <summary>Where the program begins. The guard goes its own way before anything of a window is loaded.</summary>
public static class Start
{
    [STAThread] public static void Main(string[] a) { if (a.Length > 1 && a[0] == "--mind") { Mind.Go(a[1]); return; } /* a second start only says what to open */ if (Door.Told(a)) return; Program(a); }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)] static void Program(string[] a) => App.Main(a);
}

/// <summary>Takes a dialog of Windows out of sight and gives it back. What is out of sight carries a mark, so that whoever finds it can bring it back: we, our guard, or the next start.</summary>
static class Veil
{
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SetPropW(IntPtr h, string n, IntPtr v);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr GetPropW(IntPtr h, string n);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr RemovePropW(IntPtr h, string n);
    [DllImport("user32", SetLastError = true)] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte a, uint f);
    [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetLong(IntPtr h, int i);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW", SetLastError = true)] static extern IntPtr SetLong(IntPtr h, int i, IntPtr v);
    delegate bool Each(IntPtr h, IntPtr l); [DllImport("user32")] static extern bool EnumWindows(Each f, IntPtr l);
    const string Mark = "Onyx.Away", By = "Onyx.By"; const long Layered = 0x80000; static readonly object one = new();
    static int Now => (int)(Environment.TickCount64 & 0x3FFFFFFF) | 1;
    public static bool Marked(IntPtr h) => GetPropW(h, Mark) != IntPtr.Zero;
    /// <summary>How long it has been out of sight, in milliseconds.</summary>
    public static int Since(IntPtr h) => (int)((Now - GetPropW(h, Mark).ToInt64()) & 0x3FFFFFFF);
    /// <summary>Which window of ours stands for it.</summary>
    public static IntPtr Stand(IntPtr h) => GetPropW(h, By); public static void Stand(IntPtr h, IntPtr ours) => SetPropW(h, By, ours);
    /// <summary>Out of sight, but alive as before. It may wait until the other program listens; `still` is asked once more after that. False: it stays as it is.</summary>
    public static bool Put(IntPtr h, Func<bool> still)
    {
        long ex = GetLong(h, -20).ToInt64(); if ((ex & Layered) != 0) return false; /* the mark comes first: from here on it can always be found */ if (!SetPropW(h, Mark, Now)) return false; Marshal.SetLastPInvokeError(0);
        if (SetLong(h, -20, (IntPtr)(ex | Layered)) == IntPtr.Zero && Marshal.GetLastPInvokeError() != 0) { RemovePropW(h, Mark); return false; }
        lock (one) { if (Marked(h) && still() && SetLayeredWindowAttributes(h, 0, 0, 2)) return true; } Off(h, true); return false;
    }
    /// <summary>Back into sight at once: nothing is asked of the other program, so it also works while that one hangs.</summary>
    public static void Off(IntPtr h, bool sure = false) { lock (one) { if (!sure && !Marked(h)) return; if ((GetLong(h, -20).ToInt64() & Layered) != 0) SetLayeredWindowAttributes(h, 0, 255, 2); RemovePropW(h, By); RemovePropW(h, Mark); } }
    /// <summary>The icons of Windows' desktop, while ours lies in their place, carry a mark of their own.</summary>
    public static void Icons(IntPtr list, bool away) { if (away) SetPropW(list, "Onyx.Icons", 1); else RemovePropW(list, "Onyx.Icons"); }
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string? c, string? n);
    /// <summary>The list of those icons when we have put it away, and the window they lie in.</summary>
    public static (IntPtr list, IntPtr nest) Icons() { IntPtr nest = FindWindowExW(IntPtr.Zero, IntPtr.Zero, "Progman", null), v = FindWindowExW(nest, IntPtr.Zero, "SHELLDLL_DefView", null); if (nest == IntPtr.Zero) v = IntPtr.Zero; for (var w = IntPtr.Zero; v == IntPtr.Zero && (w = FindWindowExW(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero;) v = FindWindowExW(nest = w, IntPtr.Zero, "SHELLDLL_DefView", null); var l = v == IntPtr.Zero ? v : FindWindowExW(v, IntPtr.Zero, "SysListView32", null); return l != IntPtr.Zero && GetPropW(l, "Onyx.Icons") != IntPtr.Zero ? (l, nest) : default; }
    /// <summary>Is it switched on, whether or not what it lies in can be seen?</summary>
    public static bool Shown(IntPtr h) => (GetLong(h, -16).ToInt64() & 0x10000000) != 0;
    public static List<IntPtr> All() { var l = new List<IntPtr>(); EnumWindows((h, _) => { if (Marked(h)) l.Add(h); return true; }, IntPtr.Zero); return l; }
}

/// <summary>A second small process that only waits. While one of Windows' dialogs is out of sight it looks after us: if we end, hang or show nothing, the dialog is there again.</summary>
static class Mind
{
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h); [DllImport("user32")] static extern bool IsWindow(IntPtr h); [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr h, int how); [DllImport("user32")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int t, uint f);
    [DllImport("user32")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, nint w, nint l, uint f, uint ms, out nint r);
    [DllImport("kernel32", SetLastError = true)] static extern IntPtr OpenProcess(uint a, bool b, int pid); [DllImport("kernel32")] static extern uint WaitForMultipleObjects(uint n, IntPtr[] h, bool all, uint ms); [DllImport("kernel32")] static extern bool SetProcessWorkingSetSize(IntPtr h, nint a, nint b);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string? c, string? n);
    static string Bell(int pid) => "Onyx.Mind." + pid; static string Ready(int pid) => "Onyx.Mind.Up." + pid; static readonly IntPtr Self = new(-1);

    /* ---- the guard itself ---- */
    public static void Go(string s)
    {
        if (!int.TryParse(s, out int pid)) return; var them = OpenProcess(0x101000, false, pid); if (them == IntPtr.Zero) { foreach (var h in Veil.All()) Veil.Off(h); Desk(); return; } using var bell = new EventWaitHandle(false, EventResetMode.AutoReset, Bell(pid)); using var up = new EventWaitHandle(false, EventResetMode.ManualReset, Ready(pid)); up.Set(); GC.Collect(); SetProcessWorkingSetSize(Self, -1, -1);
        int deaf = 0; bool some = false; var blank = new Dictionary<IntPtr, long>(); while (true)
        {
            uint w = WaitForMultipleObjects(2, [them, bell.SafeWaitHandle.DangerousGetHandle()], false, some ? 600u : 0xFFFFFFFF); var l = Veil.All(); some = l.Count > 0; if (w == 0 || w == 0xFFFFFFFF) { foreach (var h in l) Veil.Off(h); try { Again(them); } catch { } Desk(); return; }
            if (!some) { if (w == 0x102) SetProcessWorkingSetSize(Self, -1, -1); deaf = 0; blank.Clear(); continue; } bool any = false;
            foreach (var h in l)
            {
                /* nobody stands for it after a while, or the one who does has gone out of sight, or does not answer any more */
                var by = Veil.Stand(h); if (by == IntPtr.Zero) { if (Veil.Since(h) > 2500 && IsWindowVisible(h)) Veil.Off(h); continue; } if (!IsWindow(by)) { Veil.Off(h); continue; }
                /* while the paths are handed over nothing is to be seen for a moment; longer than that nobody shall sit before nothing */ if (IsWindowVisible(by) || !IsWindowVisible(h)) blank.Remove(h); else if (!blank.TryGetValue(h, out var from)) blank[h] = Environment.TickCount64; else if (Environment.TickCount64 - from > 8000) { Veil.Off(h); blank.Remove(h); continue; }
                if (SendMessageTimeoutW(by, 0, 0, 0, 2, 900, out _) != IntPtr.Zero) continue; any = true; if (deaf >= 3) { Veil.Off(h); /* ours does not listen and cannot be put away: the other one comes in front of it */ SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x4013); ShowWindowAsync(by, 0); }
            }
            deaf = any ? deaf + 1 : 0;
        }
    }

    [DllImport("kernel32")] static extern bool GetExitCodeProcess(IntPtr h, out uint code); [DllImport("kernel32")] static extern bool GetProcessTimes(IntPtr h, out long born, out long end, out long a, out long b); [DllImport("user32")] static extern int GetSystemMetrics(int i);
    /// <summary>It fell by itself and nobody ended it: it is started once more, twice in ten minutes at most.</summary>
    static void Again(IntPtr them)
    {
        if (Environment.GetEnvironmentVariable("ONYX_HOME") != null || !GetExitCodeProcess(them, out var code) || !GetProcessTimes(them, out var born, out var end, out _, out _) || (code & 0x80000000) == 0 || code == 0xC000013A || GetSystemMetrics(0x2000) != 0) return;
        const long second = 10_000_000; var paper = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx", "fell-files.txt"); var was = new List<long>(); if (File.Exists(paper)) foreach (var l in File.ReadAllLines(paper)) if (long.TryParse(l, out var t) && t <= end && end - t < 600 * second) was.Add(t); if (was.Count >= 2 || end - born < 10 * second) return; was.Add(end); File.WriteAllLines(paper, was.ConvertAll(t => t.ToString()));
        var exe = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath!)!, "Onyx.exe"); if (File.Exists(exe)) Process.Start(new ProcessStartInfo(exe, "--quiet") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe)! })?.Dispose();
    }

    /// <summary>We have fallen while our desktop lay over that of Windows: its icons come back, unless the next of us is already there and lays its own, or the person has switched them off.</summary>
    static void Desk()
    {
        for (long t0 = Environment.TickCount64; ; Thread.Sleep(300))
        {
            var (l, nest) = Veil.Icons(); if (l == IntPtr.Zero) return; if (Veil.Shown(l) || Off()) { Veil.Icons(l, false); return; } long t = Environment.TickCount64 - t0; bool next = Mutex.TryOpenExisting("Onyx.One" + (Environment.GetEnvironmentVariable("ONYX_HOME") is null ? "" : ".test"), out var m); m?.Dispose();
            if (t < 1200) continue; if (FindWindowExW(nest, IntPtr.Zero, null, "Onyx.Board") != IntPtr.Zero) return; if (next && t < 20000) continue; ShowWindowAsync(l, 8); Veil.Icons(l, false); return;
        }
        static bool Off() { try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"); return k?.GetValue("HideIcons") is 1; } catch { return false; } }
    }

    /* ---- on our side ---- */
    static Process? twin; static EventWaitHandle? ring; static readonly object one = new(); static int tries; static long tried;
    /// <summary>Is somebody there who would bring a dialog back? Without one nothing is ever put out of sight.</summary>
    public static bool Here { get { lock (one) try { return twin is { HasExited: false }; } catch { return false; } } }
    /// <summary>Starts the guard and starts it again when it is gone. Not on the window's thread.</summary>
    public static bool Keep()
    {
        lock (one)
        {
            if (Here) return true; if (tries > 4 && Environment.TickCount64 - tried < 60000) return false; tries++; tried = Environment.TickCount64;
            try
            {
                /* the same program under another name: who ends "Onyx" by its name does not end its guard as well */
                int me = Environment.ProcessId; var dir = Path.GetDirectoryName(Environment.ProcessPath!)!; var own = Path.Combine(dir, "onyx-mind.exe"); if (!File.Exists(own)) own = Environment.ProcessPath!; ring ??= new EventWaitHandle(false, EventResetMode.AutoReset, Bell(me)); using var up = new EventWaitHandle(false, EventResetMode.ManualReset, Ready(me)); up.Reset();
                var p = Process.Start(new ProcessStartInfo(own, $"--mind {me}") { UseShellExecute = false, CreateNoWindow = true }); if (p == null) return false; twin = p; if (!up.WaitOne(4000)) return !p.HasExited && up.WaitOne(4000); return true;
            }
            catch (Exception x) { App.Note(x); return false; }
        }
    }
    /// <summary>Something went out of sight: from now on it looks at it.</summary>
    public static void Tell() { try { ring?.Set(); } catch { } }
    public static void Wait() { Process? p; lock (one) p = twin; try { p?.WaitForExit(); } catch { Thread.Sleep(1000); } }
}
