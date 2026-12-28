using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Onyx;

/// <summary>Which kind of window Windows really shows on its desktop: small green panes for a second, looked at the way the compositor shows them.</summary>
static class Probe
{
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowW(string? c, string? n);
    [DllImport("user32", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowExW(uint ex, string c, string n, uint style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr mod, IntPtr p);
    [DllImport("user32")] static extern bool DestroyWindow(IntPtr h);
    [DllImport("user32")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte a, uint f);
    /// <summary>One pixel of the desktop with everything that lies in it, other windows left out.</summary>
    public static async Task<string> Go()
    {
        Glow.Ready(); var p = FindWindowW("Progman", null); var o = "raised " + ((Native.GetWindowLong(p, -20).ToInt64() & 0x200000) != 0) + "\n"; int y = 300;
        foreach (var (name, ex, set) in new (string, uint, bool)[] { ("plain", 0, false), ("no bitmap", 0x200000, false), ("no bitmap + layered", 0x280000, true), ("layered", 0x80000, true) })
        {
            var h = CreateWindowExW(ex, "Static", "", 0x54000000, 1200, y, 60, 60, p, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); int err = Marshal.GetLastWin32Error(); if (h == IntPtr.Zero) { o += $"{name}: no window {err}\n"; continue; } if (set) SetLayeredWindowAttributes(h, 0, 255, 2); Native.SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x53);
            try { var root = Glow.Comp.CreateContainerVisual(); var v = Glow.Comp.CreateSpriteVisual(); v.Size = new(30, 60); v.Brush = Glow.Comp.CreateColorBrush(Windows.UI.Color.FromArgb(255, 20, 230, 90)); root.Children.InsertAtTop(v); using var t = Glow.Target(h, root); await Task.Delay(500); using var b = Seen(p); o += $"{name}: painted half {b.GetPixel(1215, y + 30)}, clear half {b.GetPixel(1245, y + 30)}, beside {b.GetPixel(1300, y + 30)}; {Real(h, 1215, y + 30)}\n"; } catch (Exception x) { o += $"{name}: {x.Message}\n"; }
            DestroyWindow(h); y += 80;
        }
        foreach (var full in new[] { false, true })
        {
            var g = new System.Windows.Controls.Grid { Background = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(1, 0, 0, 0)) }; g.Children.Add(new System.Windows.Controls.Border { Width = 17, Background = System.Windows.Media.Brushes.Lime, HorizontalAlignment = System.Windows.HorizontalAlignment.Left }); Board.Client(p, out var all); g.Margin = new(0); int w = full ? all.R : 60, hh = full ? all.B : 60, x = full ? 0 : 1200, at = full ? 0 : y; if (full) ((System.Windows.FrameworkElement)g.Children[0]).Margin = new(1200 / 1.75, 0, 0, 0);
            using var s = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("Onyx.Probe") { ParentWindow = p, WindowStyle = 0x54000000, PositionX = x, PositionY = at, Width = w, Height = hh, UsesPerPixelTransparency = true }) { SizeToContent = System.Windows.SizeToContent.Manual }; s.CompositionTarget!.BackgroundColor = System.Windows.Media.Colors.Transparent; s.RootVisual = g; Native.SetWindowPos(s.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x53); await Task.Delay(700); using var b = Seen(p); o += $"wpf {(full ? "whole" : "small")}: painted half {b.GetPixel(1210, y + 30)}, clear half {b.GetPixel(1245, y + 30)}; {Real(s.Handle, 1210, y + 30)}\n"; y += 80;
        }
        return o;
    }
    [DllImport("gdi32")] static extern uint GetPixel(IntPtr dc, int x, int y);
    /* the screen itself, only where our own pane is what one sees there */
    static string Real(IntPtr h, int x, int y) { if (Native.WindowFromPoint(new POINT { X = x, Y = y }) != h) return "covered"; var dc = Native.GetDC(IntPtr.Zero); var c = GetPixel(dc, x, y); Native.ReleaseDC(IntPtr.Zero, dc); return $"on screen {c & 255},{c >> 8 & 255},{c >> 16 & 255}"; }
    [DllImport("user32")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    public static System.Drawing.Bitmap Seen(IntPtr h) { Board.Client(h, out var r); var b = new System.Drawing.Bitmap(r.R, r.B); using var g = System.Drawing.Graphics.FromImage(b); var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); return b; }
}
