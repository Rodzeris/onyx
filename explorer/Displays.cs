using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Onyx;

/// <summary>One display: all of it, its free part, how large things are on it, and a name that stays the same when it is plugged in again.</summary>
public readonly record struct Display(RECT Whole, RECT Free, double Scale, string Id)
{
    /** the sort of display, whatever socket it hangs on */ public string Sort => Id.Split('#')[0];
}

/// <summary>The displays of this computer. Everything here is in points of the screen, never in units: the units of one display mean nothing on another.</summary>
public static class Displays
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Named { public int Size; public RECT Monitor, Work; public uint Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Device { public int Size; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Text; public uint Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key; }
    delegate bool Each(IntPtr m, IntPtr dc, IntPtr r, IntPtr l); [DllImport("user32")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr r, Each f, IntPtr l); [DllImport("user32", EntryPoint = "GetMonitorInfoW", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr m, ref Named i); [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplayDevicesW(string? on, uint n, ref Device d, uint how); [DllImport("user32")] static extern IntPtr MonitorFromWindow(IntPtr h, uint how); [DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    /* asked for every two seconds: the names are looked up only when something about the displays has changed */ static readonly Dictionary<string, string> names = new(); public static void Forget() { lock (names) names.Clear(); }

    /// <summary>For a test: "L,T,R,B,scale,name" of every made-up display, the main one first, with ; between them.</summary>
    internal static Display[]? Tried = Made(Environment.GetEnvironmentVariable("ONYX_SCREENS")); internal static Display[]? Made(string? s) { if (s == null || !s.Contains(',')) return null; return s.Split(';').Select(p => p.Split(',')).Select(a => { double N(int i) => double.Parse(a[i], CultureInfo.InvariantCulture); var r = new RECT { L = (int)N(0), T = (int)N(1), R = (int)N(2), B = (int)N(3) }; return new Display(r, r, N(4), a[5]); }).ToArray(); }

    static string Name(string device)
    {
        lock (names) if (names.TryGetValue(device, out var had)) return had; var id = device; try { var d = new Device { Size = Marshal.SizeOf<Device>() }; if (EnumDisplayDevicesW(device, 0, ref d, 1) && d.Id is { Length: > 8 } full) { /* \\?\DISPLAY#LGD0555#4&1a2b&0&UID8388688#{…} */ var p = full.Split('#'); if (p.Length > 2) id = p[1] + "#" + p[2]; } } catch (Exception x) { App.Note(x); } lock (names) return names[device] = id;
    }
    static Display Read(IntPtr m) { var i = new Named { Size = Marshal.SizeOf<Named>(), Device = "" }; GetMonitorInfo(m, ref i); return new(i.Monitor, i.Work, Native.GetDpiForMonitor(m, 0, out var x, out _) == 0 ? Math.Max(96, x) / 96.0 : 1, Name(i.Device ?? "")); }

    /// <summary>The main one first, the others from left to right.</summary>
    public static Display[] All()
    {
        if (Tried != null) return Tried; var first = Native.MonitorFromPoint(new POINT(), 1); var l = new List<Display>(); EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (m, _, _, _) => { if (m != first) l.Add(Read(m)); return true; }, IntPtr.Zero);
        return [Read(first), .. l.Where(d => d.Free.R - d.Free.L > 200 && d.Free.B - d.Free.T > 200).OrderBy(d => d.Free.L).ThenBy(d => d.Free.T)];
    }
    /// <summary>The one a point lies on, or the nearest to it.</summary>
    public static Display At(POINT p) => Tried is { } l ? l.MinBy(d => { long x = Math.Max(0, Math.Max(d.Whole.L - p.X, p.X - d.Whole.R + 1)), y = Math.Max(0, Math.Max(d.Whole.T - p.Y, p.Y - d.Whole.B + 1)); return x * x + y * y; }) : Read(Native.MonitorFromPoint(p, 2));
    public static Display Of(IntPtr h) => Tried != null && GetWindowRect(h, out var r) ? At(new POINT { X = (r.L + r.R) / 2, Y = (r.T + r.B) / 2 }) : Read(MonitorFromWindow(h, 2));
    /// <summary>The one the hand is on: what is opened now, opens there.</summary>
    public static Display Hand() { if (hand is { } q) return At(q); Native.GetCursorPos(out var p); return At(p); } /** for a test */ internal static POINT? hand;

    /// <summary>Lays a window down. On its way to a display of another scale Windows gives it another size, so it is said twice.</summary>
    public static void Lay(IntPtr h, int x, int y, int w, int high) { for (int i = 0; i < 2; i++) { Native.SetWindowPos(h, IntPtr.Zero, x, y, w, high, 0x14); if (GetWindowRect(h, out var r) && r.L == x && r.T == y && r.R - r.L == w && r.B - r.T == high) break; } }
    /// <summary>A small window in the middle of the display, or of the window it belongs to. Windows' own arithmetic for it is right only while every display has the same scale.</summary>
    public static void Centre(Window w)
    {
        try
        {
            var h = new WindowInteropHelper(w).Handle; if (h == IntPtr.Zero || All() is var all && all.All(d => d.Scale == all[0].Scale)) return; var o = w.Owner is { } own ? new WindowInteropHelper(own).Handle : IntPtr.Zero; var d_ = o != IntPtr.Zero ? Of(o) : Hand(); var mid = d_.Free; if (o != IntPtr.Zero && GetWindowRect(o, out var r)) mid = r;
            void Go() { if (!GetWindowRect(h, out var me)) return; int wide = me.R - me.L, high = me.B - me.T; Native.SetWindowPos(h, IntPtr.Zero, Math.Max(d_.Free.L, (mid.L + mid.R - wide) / 2), Math.Max(d_.Free.T, (mid.T + mid.B - high) / 2), 0, 0, 0x15); } Go(); /* there it may have grown or shrunk */ Go();
        }
        catch (Exception x) { App.Note(x); }
    }
}
