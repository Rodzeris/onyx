using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Onyx;

[StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
[StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; }

public static class Native
{
    public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct MouseHook { public POINT Pt; public uint Data, Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct KeyHook { public uint Vk, Scan, Flags, Time; public IntPtr Extra; }
    [StructLayout(LayoutKind.Sequential)] public struct Msg { public IntPtr Hwnd; public uint Message; public IntPtr W, L; public uint Time; public POINT Pt; }
    [DllImport("user32")] public static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr mod, uint thread);
    [DllImport("user32")] public static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32")] public static extern int GetMessage(out Msg m, IntPtr h, uint a, uint b);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string? name);
    [DllImport("user32")] public static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? cls, string? name);
    [DllImport("user32")] public static extern int GetSystemMetrics(int i);
    [DllImport("user32")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32")] public static extern short GetAsyncKeyState(int vk);
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32")] public static extern bool EnableWindow(IntPtr h, bool on);
    [DllImport("user32")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32")] public static extern bool AttachThreadInput(uint a, uint b, bool on);
    [DllImport("kernel32")] public static extern uint GetCurrentThreadId();
    [DllImport("user32")] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLong(IntPtr h, int i);
    [DllImport("user32", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLong(IntPtr h, int i, IntPtr v);
    [DllImport("user32")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint flags);
    [DllImport("dwmapi")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int size);
    [DllImport("dwmapi")] public static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref RECT m);

    [StructLayout(LayoutKind.Sequential)] public struct MonitorInfo { public int Size; public RECT Monitor, Work; public uint Flags; }
    [DllImport("user32")] public static extern IntPtr MonitorFromPoint(POINT p, uint flags);
    [DllImport("user32")] public static extern bool GetMonitorInfo(IntPtr m, ref MonitorInfo i);
    [DllImport("shcore")] public static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);

    [DllImport("user32")] public static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32")] public static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint rop);
    [StructLayout(LayoutKind.Sequential)] public struct BitmapInfo { public int Size, Width, Height; public short Planes, Bits; public int Compression, Image, Xp, Yp, Used, Important, Colors; }
    [StructLayout(LayoutKind.Sequential)] public struct Bitmap { public int Type, Width, Height, Stride; public short Planes, Bits; public IntPtr Data; }
    [DllImport("gdi32")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo i, uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32", EntryPoint = "GetObjectW")] public static extern int GetObject(IntPtr h, int n, out Bitmap b);
    [DllImport("gdi32")] public static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint start, uint lines, IntPtr bits, ref BitmapInfo i, uint usage);

    /* what follows the type begins at 8 and the whole is 40 bytes long, for the mouse and for a key alike: otherwise Windows takes nothing */ [StructLayout(LayoutKind.Explicit, Size = 40)] struct Input { [FieldOffset(0)] public uint Type; [FieldOffset(8)] public int Dx; [FieldOffset(12)] public int Dy; [FieldOffset(16)] public uint Data; [FieldOffset(20)] public uint Flags; [FieldOffset(24)] public uint Time; [FieldOffset(32)] public IntPtr Extra; }
    [DllImport("user32", SetLastError = true)] static extern uint SendInput(uint n, Input[] i, int size); static bool told; static void Sent(uint n) { if (n != 0 || told) return; told = true; int why = Marshal.GetLastWin32Error(); System.Threading.Tasks.Task.Run(() => App.Note(new InvalidOperationException($"SendInput took nothing, error {why}"))); }
    /// <summary>Marks what we send ourselves, so that the hook lets it through.</summary>
    public static readonly IntPtr Ours = new(0x0A1E);
    public static void RightClick() => Sent(SendInput(2, [new() { Flags = 8, Extra = Ours }, new() { Flags = 16, Extra = Ours }], Marshal.SizeOf<Input>())); /// <summary>The press that was held back, made where it was made, and the hand brought to where it is now.</summary>
    public static void RightDown(POINT from, POINT to) { int l = GetSystemMetrics(76), t = GetSystemMetrics(77), w = Math.Max(2, GetSystemMetrics(78)), h = Math.Max(2, GetSystemMetrics(79)); Input At(POINT p, uint f) => new() { Dx = (int)Math.Round((p.X - l) * 65535.0 / (w - 1)), Dy = (int)Math.Round((p.Y - t) * 65535.0 / (h - 1)), Flags = 0xC001 | f, Extra = Ours }; Sent(SendInput(2, [At(from, 8), At(to, 0)], Marshal.SizeOf<Input>())); }
    internal static string Sizes => $"{Marshal.SizeOf<Input>()} {Marshal.OffsetOf<Input>("Extra")} / {Marshal.SizeOf<KeyInput>()} {Marshal.OffsetOf<KeyInput>("Vk")} {Marshal.OffsetOf<KeyInput>("Extra")}";

    [StructLayout(LayoutKind.Explicit, Size = 40)] struct KeyInput { [FieldOffset(0)] public uint Type; [FieldOffset(8)] public ushort Vk; [FieldOffset(10)] public ushort Scan; [FieldOffset(12)] public uint Flags; [FieldOffset(16)] public uint Time; [FieldOffset(24)] public IntPtr Extra; }
    [DllImport("user32", EntryPoint = "SendInput", SetLastError = true)] static extern uint SendKeys(uint n, KeyInput[] i, int size);
    /// <summary>A key that means nothing: with it Windows does not take the released Windows key for a wish to see Start.</summary>
    public static void Blank() => Sent(SendKeys(2, [new() { Type = 1, Vk = 0xFF, Extra = Ours }, new() { Type = 1, Vk = 0xFF, Flags = 2, Extra = Ours }], Marshal.SizeOf<KeyInput>()));

    public delegate void Seen(IntPtr hook, uint what, IntPtr h, int o, int c, uint thread, uint time);
    [DllImport("user32")] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, Seen f, uint pid, uint thread, uint flags);
    [DllImport("user32")] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] public static extern int RegisterApplicationRestart(string args, uint flags);
    [DllImport("shell32")] static extern int SHGetKnownFolderPath(ref Guid id, uint flags, IntPtr token, out IntPtr path);
    /// <summary>Where downloads really are, also when they have been moved.</summary>
    public static readonly string Downloads = FindDownloads();
    static string FindDownloads() { var id = new Guid("374DE290-123F-4565-9164-39C4925E467B"); try { if (SHGetKnownFolderPath(ref id, 0, IntPtr.Zero, out var p) == 0) { var s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); if (!string.IsNullOrEmpty(s)) return s; } } catch { } return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"); }

    public static string ClassOf(IntPtr h) { var s = new StringBuilder(128); GetClassName(h, s, 128); return s.ToString(); }
    /// <summary>Brings a window of another program to the front, although the click that would have done it was ours.</summary>
    public static void Front(IntPtr h)
    {
        var now = GetForegroundWindow(); if (now == h) return; Blank();
        uint a = GetWindowThreadProcessId(now, out _), me = GetCurrentThreadId(); AttachThreadInput(me, a, true); BringWindowToTop(h); SetForegroundWindow(h); AttachThreadInput(me, a, false);
    }
}
