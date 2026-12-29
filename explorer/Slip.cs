using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Onyx;

/// <summary>The bar at the right edge of a folder: always there while there is more than one sees, wider under the hand, and it can be taken and drawn as fast as one likes.</summary>
sealed class Slip : Grid
{
    readonly ScrollViewer roll; readonly Action<double> to; readonly Action<bool> held; readonly Border thumb; double grab = -1; bool lit; readonly DispatcherTimer calm = new() { Interval = TimeSpan.FromMilliseconds(70) };
    /** to = go there now; held = the hand took it, or let it go */ public Slip(ScrollViewer roll, Action<double> to, Action<bool>? hurry = null)
    {
        this.roll = roll; this.to = to; held = hurry ?? (_ => { }); Width = 18; HorizontalAlignment = HorizontalAlignment.Right; Background = Brushes.Transparent; Visibility = Visibility.Collapsed; thumb = new Border { Width = 4, CornerRadius = new CornerRadius(4), Background = Look.Of("#FFFFFFFF"), Opacity = .2, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false }; Children.Add(thumb);
        MouseEnter += (_, _) => Lit(true); MouseLeave += (_, _) => { if (grab < 0) Lit(false); }; calm.Tick += (_, _) => { calm.Stop(); held(false); };
        MouseLeftButtonDown += (_, e) => { e.Handled = true; double y = e.GetPosition(this).Y, top = thumb.Margin.Top; /* beside the bar: it comes under the hand at once */ grab = y >= top && y <= top + thumb.Height ? y - top : thumb.Height / 2; CaptureMouse(); Draw(y); };
        MouseMove += (_, e) => { if (grab >= 0) { e.Handled = true; Draw(e.GetPosition(this).Y); } }; MouseLeftButtonUp += (_, e) => { if (grab < 0) return; e.Handled = true; ReleaseMouseCapture(); }; LostMouseCapture += (_, _) => { grab = -1; if (!IsMouseOver) Lit(false); }; MouseRightButtonUp += (_, e) => e.Handled = true;
    }
    void Lit(bool on) { if (on == lit) return; lit = on; thumb.Width = on ? 8 : 4; thumb.Go(OpacityProperty, on ? .42 : .2, 120); }
    /** what flies past is not asked for: only what is there when the hand rests */ void Draw(double y) { double room = ActualHeight - 8 - thumb.Height; if (room < 1) return; double aim = Math.Clamp((y - grab - 4) / room, 0, 1) * roll.ScrollableHeight; if (Math.Abs(aim - roll.VerticalOffset) > roll.ViewportHeight * .5) held(true); calm.Stop(); calm.Start(); to(aim); }
    /// <summary>The folder was scrolled, or has another length now.</summary>
    public void Place() { double v = roll.ViewportHeight, e = roll.ExtentHeight; if (e <= v + 1) { Visibility = Visibility.Collapsed; return; } Visibility = Visibility.Visible; double h = Math.Max(36, v * v / e); thumb.Height = h; thumb.Margin = new Thickness(0, 4 + (v - h - 8) * roll.VerticalOffset / Math.Max(1, e - v), 6, 0); }
    /// <summary>For a test.</summary>
    internal double Pull(double share) { grab = thumb.Height / 2; Draw(4 + grab + share * (ActualHeight - 8 - thumb.Height)); grab = -1; return thumb.Margin.Top; }
}
