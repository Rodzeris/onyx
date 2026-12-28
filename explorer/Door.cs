using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Onyx;

/// <summary>A second start of the program only says what to open to the one that runs. This is done before anything of a window is loaded: nothing here may know WPF.</summary>
static class Door
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateFileW(string n, uint a, uint share, IntPtr s, uint how, uint f, IntPtr t); [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern bool WaitNamedPipeW(string n, uint ms); [DllImport("kernel32", SetLastError = true)] static extern bool WriteFile(IntPtr h, byte[] b, int n, out int done, IntPtr o); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h); [DllImport("user32")] static extern bool AllowSetForegroundWindow(int who); [DllImport("kernel32")] static extern bool ProcessIdToSessionId(uint p, out uint s); [DllImport("kernel32")] static extern uint GetCurrentProcessId();
    /// <summary>True when the running one has heard it and nothing is left to do here. Only a plain start, with one place or none, comes in here.</summary>
    public static bool Told(string[] a)
    {
        if (a.Length > 1 || a.Length == 1 && a[0].StartsWith("--")) return false; if (!ProcessIdToSessionId(GetCurrentProcessId(), out uint me)) return false; var s = a.Length == 0 ? "" : a[0].Trim().Trim('"'); if (s.Length == 2 && s[1] == ':') s += "\\"; else if (s != "" && !Path.IsPathFullyQualified(s) && (Directory.Exists(s) || File.Exists(s))) s = Path.GetFullPath(s); if (s.Contains('\n')) return false;
        var door = @"\\.\pipe\Onyx.One" + (Environment.GetEnvironmentVariable("ONYX_HOME") is null ? "" : ".test") + "." + me; for (int i = 0; i < 3; i++) { var h = CreateFileW(door, 0x40000000, 0, 0, 3, 0, 0); if (h == -1) { /* somebody else is just speaking */ if (Marshal.GetLastPInvokeError() != 231 || !WaitNamedPipeW(door, 900)) return false; continue; } AllowSetForegroundWindow(-1); var b = Encoding.UTF8.GetBytes(s + "\n"); bool ok = WriteFile(h, b, b.Length, out int n, 0) && n == b.Length; CloseHandle(h); return ok; } return false;
    }
}

/// <summary>Somebody waits for a window: until it stands there we go before whatever else keeps the computer busy.</summary>
static class Haste
{
    [DllImport("kernel32")] static extern bool SetPriorityClass(IntPtr p, uint c); static int round;
    public static void On(int ms = 3000) { int mine = Interlocked.Increment(ref round); SetPriorityClass(-1, 0x80); _ = Task.Delay(ms).ContinueWith(_ => { if (mine == Volatile.Read(ref round)) Off(); }); }
    public static void Off() { Interlocked.Increment(ref round); SetPriorityClass(-1, 0x20); }
}

/// <summary>What a window needs stays in memory while the program waits: a small number in the task manager is worth less than a window that is there at once.</summary>
static class Warmth
{
    [DllImport("kernel32", SetLastError = true)] static extern bool SetProcessWorkingSetSizeEx(IntPtr p, nint least, nint most, uint how); [DllImport("advapi32", SetLastError = true)] static extern bool OpenProcessToken(IntPtr p, uint a, out IntPtr t); [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValueW(string? s, string n, out long id); [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Right { public int Count; public long Id; public int How; } [DllImport("advapi32", SetLastError = true)] static extern bool AdjustTokenPrivileges(IntPtr t, bool none, ref Right r, int n, IntPtr was, IntPtr len); [DllImport("kernel32")] static extern bool CloseHandle(IntPtr h);
    static bool asked, once; const nint Mb = 1 << 20;
    /// <summary>What only the start needed goes, once. Later nothing is thrown out: Windows does it itself when others need the room.</summary>
    public static void Shake() { if (once) return; once = true; SetProcessWorkingSetSizeEx(-1, -1, -1, 0); }
    /// <summary>So much of what is in use now is not taken from us when others need room. Nothing on a computer that is short of memory.</summary>
    public static bool Hold(bool rich)
    {
        if (!rich) return SetProcessWorkingSetSizeEx(-1, 1 * Mb, 400 * Mb, 2 | 8); if (!asked) { asked = true; /* every user may, but has to say so */ if (OpenProcessToken(-1, 0x28, out var t)) { if (LookupPrivilegeValueW(null, "SeIncreaseWorkingSetPrivilege", out long id)) { var r = new Right { Count = 1, Id = id, How = 2 }; AdjustTokenPrivileges(t, false, ref r, 0, 0, 0); } CloseHandle(t); } }
        return SetProcessWorkingSetSizeEx(-1, 80 * Mb, 1024 * Mb, 1 | 8);
    }
}
