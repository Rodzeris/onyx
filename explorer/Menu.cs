using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Onyx;

public sealed class Entry
{
    public string Text = "", Glyph = ""; public string? Keys; public ImageSource? Image; /** the colour of the lit part of the sign, when it means something */ public Color? Tint; /** what is chosen now, said quietly at the end of the line */ public string? Now; /** a few things that belong together, side by side in one strip */ public List<Entry>? Side; /** a round dot of this colour stands where the sign would */ public Color? Dot; public bool Separator, Enabled = true, Checked, Danger; public Action? Do; public Func<Task<List<Entry>>>? More;
    public static Entry Gap => new() { Separator = true };
}
/// <summary>What one menu shows: the thing it is about, its few main actions, and the rest as lines.</summary>
public sealed class MenuModel { public string? Title, Under; public BitmapSource? Picture; public Func<BitmapSource?>? Fetch; public Func<string?>? Facts; public List<Entry> Main = new(), Lines = new(); }

/// <summary>Our menu: a pane of glass that never takes the keyboard from the window it was opened over.</summary>
public sealed class MenuWindow : Window
{
    const double Pad = 34; /** as wide as its words need, within reason */ double wide = 284; void Need(double w) => wide = Math.Clamp(Math.Ceiling(w), wide, 420); readonly double scale; readonly Border pane; readonly Image back = new() { Stretch = Stretch.Fill }; readonly StackPanel lines = new(); readonly List<(Entry e, Border box, int side)> rows = new(); int sides; int chosen = -1; MenuWindow? child; Entry? childOf; readonly MenuWindow? parent; readonly DispatcherTimer wait = new() { Interval = TimeSpan.FromMilliseconds(170) }; POINT at; Native.MonitorInfo screen; bool gone; readonly ScaleTransform grow = new(1, 1); byte[]? behind;
    public static MenuWindow? Current; static readonly List<MenuWindow> all = new(); public static bool Open => Current != null; public event Action? Gone;
    /// <summary>For pictures of the menu: this is behind it instead of the screen.</summary>
    public static Func<int, int, int, int, byte[]>? Backdrop;

    MenuWindow(double scale, MenuWindow? parent) { this.scale = scale; this.parent = parent; WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize; WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal); pane = new Border { Margin = new Thickness(Pad), Child = lines, Padding = new Thickness(7) }; var g = new Grid { RenderTransform = grow }; g.Children.Add(back); g.Children.Add(pane); Content = g; wait.Tick += (_, _) => { wait.Stop(); if (chosen >= 0) Unfold(rows[chosen].e, rows[chosen].box); }; }

    public static MenuWindow Show(MenuModel m, POINT p, bool visible = true) { CloseAll(); var w = new MenuWindow(ScaleAt(p, out var mi), null) { at = p, screen = mi }; w.Fill(m); if (visible) Hear(true); Current = w; w.Place(null, visible); return w; }
    /* the menu belongs to the window it was opened over: when another one comes to the front, it goes */ static volatile IntPtr over; public static IntPtr Over => over; static IntPtr hears; static long shownAt; static readonly Native.Seen seen = (_, _, _, _, _, _, _) => { if (Current == null) return; var f = Native.GetForegroundWindow(); if (f == IntPtr.Zero || f == over) return; /* that window may still be on its way to the front */ if (Environment.TickCount64 - shownAt < 450) { over = f; return; } CloseAll(); };
    static void Hear(bool on) { if (on) { over = Native.GetForegroundWindow(); shownAt = Environment.TickCount64; if (hears == IntPtr.Zero) hears = Native.SetWinEventHook(3, 3, IntPtr.Zero, seen, 0, 0, 0); } else if (hears != IntPtr.Zero) { Native.UnhookWinEvent(hears); hears = IntPtr.Zero; } }
    static double ScaleAt(POINT p, out Native.MonitorInfo mi) { var d = Displays.At(p); mi = new() { Size = 40, Monitor = d.Whole, Work = d.Free }; return d.Scale; }

    void Fill(MenuModel m)
    {
        if (m.Title != null)
        {
            var head = new Grid { Margin = new Thickness(5, 5, 8, 8) }; head.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); head.ColumnDefinitions.Add(new());
            var pic = new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(9), Background = Look.Hover, Margin = new Thickness(0, 0, 11, 0) }; void Put(BitmapSource? b) { if (b == null) return; bool photo = m.Picture == null; pic.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; if (!photo) pic.Background = new ImageBrush(b) { Stretch = Stretch.Uniform }; RenderOptions.SetBitmapScalingMode(pic, BitmapScalingMode.HighQuality); } Put(m.Picture); if (m.Fetch != null) Aside.Do(() => { var b = m.Fetch(); if (b != null) Dispatcher.BeginInvoke(() => { m.Picture = null; Put(b); }); });
            var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(Look.Say(m.Title, 13.5, null, FontWeights.SemiBold)); var under = Look.Say(m.Under ?? " ", 11.5, Look.Quiet); under.Margin = new Thickness(0, 2, 0, 0); if (m.Under != null) { Need(82 + Look.Wide(m.Under, 11.5)); under.TextWrapping = TextWrapping.Wrap; } t.Children.Add(under); if (m.Facts != null) Aside.Do(() => { var f = m.Facts(); if (f != null) Dispatcher.BeginInvoke(() => under.Text = f); });
            Grid.SetColumn(t, 1); head.Children.Add(pic); head.Children.Add(t); lines.Children.Add(head);
        }
        if (m.Main.Count > 0)
        {
            var row = new Grid { Margin = new Thickness(-2.5, 0, -2.5, m.Lines.Count > 0 ? 6 : 0) }; int i = 0; sides++; Need((m.Main.Max(e => Look.Wide(e.Text, 11)) + 19) * m.Main.Count); foreach (var e in m.Main) { row.ColumnDefinitions.Add(new()); var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(Emblem.Sign(e.Glyph, 20, Toned(e))); var n = Look.Say(e.Text, 11, Soft); n.HorizontalAlignment = HorizontalAlignment.Center; n.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(n); var b = Box(e, s, 60, Look.Card, sides); b.CornerRadius = new CornerRadius(11); b.Margin = new Thickness(2.5, 0, 2.5, 0); Grid.SetColumn(b, i++); row.Children.Add(b); } lines.Children.Add(row);
        }
        Lines(m.Lines);
    }
    static readonly Brush Soft = Look.Of("#C9C9CF"); static Color? Toned(Entry e) => e.Danger ? ((SolidColorBrush)Look.Danger).Color : e.Tint;
    /// <summary>Things that belong together, in one strip with a hair between them.</summary>
    UIElement Strip(List<Entry> list)
    {
        var g = new Grid(); int i = 0; sides++; Need((list.Max(e => Look.Wide(e.Text, 11.5)) + 42) * list.Count); foreach (var e in list) { g.ColumnDefinitions.Add(new()); var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; s.Children.Add(Emblem.Sign(e.Glyph, 17, Toned(e))); var n = Look.Say(e.Text, 11.5, Soft); n.Margin = new Thickness(7, 0, 0, 0); s.Children.Add(n); var b = Box(e, s, 34, null, sides); b.Margin = new Thickness(2); Grid.SetColumn(b, i); g.Children.Add(b); if (i++ > 0) { var hair = new Border { Width = 1, Background = Look.Line, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-.5, 11, 0, 11), IsHitTestVisible = false }; Grid.SetColumn(hair, i - 1); g.Children.Add(hair); } }
        return new Border { Background = Look.Card, CornerRadius = new CornerRadius(11), Margin = new Thickness(0, 6, 0, 6), Child = g };
    }
    static UIElement Spot(Color c, bool on) { var g = new Grid { Width = 18, Height = 18, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-1, 0, 0, 0) }; if (on) g.Children.Add(new System.Windows.Shapes.Ellipse { Stroke = Look.Of(c), StrokeThickness = 1.5 }); g.Children.Add(new System.Windows.Shapes.Ellipse { Width = on ? 10 : 14, Height = on ? 10 : 14, Fill = Look.Of(c) }); return g; }
    static Border Rule() => new() { Height = 1, Background = Look.Line, Margin = new Thickness(10, 4, 10, 4) };
    void Lines(List<Entry> list)
    {
        foreach (var e in list)
        {
            if (e.Separator) { lines.Children.Add(Rule()); continue; } if (e.Side != null) { lines.Children.Add(Strip(e.Side)); continue; }
            var g = new Grid { Margin = new Thickness(10, 0, 10, 0) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(30) }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
            if (e.Dot is { } dot) g.Children.Add(Spot(dot, e.Checked)); else if (e.Checked) { var i = Look.Icon("\uE73E", 13, Look.Of(Look.Accent)); i.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(i); } else if (e.Image != null) { var i = new Image { Source = e.Image, Width = 16, Height = 16, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); g.Children.Add(i); } else if (e.Glyph != "") { var i = Emblem.Sign(e.Glyph, 18, Toned(e)); i.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(i); }
            var t = Look.Say(e.Text, 13, e.Danger ? Look.Danger : null); Grid.SetColumn(t, 1); g.Children.Add(t); var r = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(12, 0, 0, 0) }; if ((e.Now ?? e.Keys) is { } end) r.Children.Add(Look.Say(end, 11.5, Look.Faint2)); if (e.More != null) { var more = Look.Icon("\uE76C", 9, Look.Faint2); more.Margin = new Thickness(e.Now != null ? 8 : 0, 1, 0, 0); r.Children.Add(more); } Grid.SetColumn(r, 2); g.Children.Add(r);
            Need(50 + 4 + Look.Wide(e.Text, 13) + (e.More != null ? 24 : 0) + ((e.Now ?? e.Keys) is { } said ? 22 + Look.Wide(said, 11.5) : 0)); lines.Children.Add(Box(e, g, 34));
        }
    }
    Border Box(Entry e, UIElement inside, double high, Brush? rest = null, int side = 0)
    {
        var b = new Border { Height = high, CornerRadius = new CornerRadius(9), Background = rest ?? Look.Clear, Tag = rest, Child = inside }; if (!e.Enabled) inside.Opacity = .34; if (!e.Enabled) return b; int n = rows.Count; rows.Add((e, b, side));
        b.MouseEnter += (_, _) => { Choose(n); wait.Stop(); if (e != childOf) wait.Start(); }; b.PreviewMouseLeftButtonDown += (_, _) => b.Background = Look.Press; b.PreviewMouseLeftButtonUp += (_, _) => Run(e, b); return b;
    }
    void Choose(int n) { if (chosen >= 0 && chosen < rows.Count) rows[chosen].box.Background = rows[chosen].box.Tag as Brush ?? Look.Clear; chosen = n; if (n >= 0) { rows[n].box.Background = Look.Chosen; rows[n].box.BringIntoView(); } }
    void Run(Entry e, Border b) { if (e.More != null) { Unfold(e, b); return; } if (e.Do == null) return; CloseAll(); Dispatcher.BeginInvoke(() => { try { e.Do(); } catch (Exception x) { App.Note(x); } }, DispatcherPriority.Background); }

    async void Unfold(Entry e, Border box, bool keys = false)
    {
        if (e == childOf && child != null) { if (keys) child.Choose(0); return; } child?.Leave(); child = null; childOf = e; if (e.More == null) return; List<Entry> list; try { list = await e.More(); } catch (Exception x) { App.Note(x); return; } if (gone || childOf != e || list.Count == 0) return;
        var w = new MenuWindow(scale, this) { screen = screen }; w.Lines(list); child = w; w.Place(box, IsVisible); if (keys) w.Choose(0);
    }
    /// <summary>Beside the pointer, or beside the line it unfolds from, and always whole on the screen.</summary>
    void Place(Border? from, bool visible)
    {
        double most = (screen.Work.B - screen.Work.T) / scale - 24; pane.Width = wide + 14; pane.Measure(new Size(wide + 14 + Pad * 2, double.PositiveInfinity)); double high = pane.DesiredSize.Height - Pad * 2;
        if (high > most) { high = most; pane.Child = null; pane.Child = new ScrollViewer { Content = lines, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false }; } pane.Height = high; int pw = (int)Math.Round((wide + 14) * scale), ph = (int)Math.Ceiling(high * scale), pad = (int)Math.Round(Pad * scale), x, y; bool left = false, up = false;
        if (from == null) { x = at.X + 2; y = at.Y + 2; if (x + pw > screen.Work.R) { x = at.X - pw - 2; left = true; } if (y + ph > screen.Work.B) { if (at.Y - ph > screen.Work.T) { y = at.Y - ph - 2; up = true; } else y = screen.Work.B - ph - 8; } }
        else { var o = from.TranslatePoint(new Point(0, 0), parent!.pane); var (qx, qy) = parent.corner; x = qx + parent.pwide - (int)(3 * scale); y = qy + (int)((o.Y - 7) * scale); if (x + pw > screen.Work.R) { x = qx - pw + (int)(3 * scale); left = true; } if (y + ph > screen.Work.B - 8) y = Math.Max(screen.Work.T + 8, screen.Work.B - ph - 8);
            /* no room on either side: under the line it comes from, or above it, never over it */
            if (x < screen.Work.L + 4) { left = false; x = Math.Min(qx + (int)(24 * scale), screen.Work.R - pw - 4); int under = qy + (int)((o.Y + from.ActualHeight + 4) * scale), above = qy + (int)((o.Y - 4) * scale) - ph; y = under + ph <= screen.Work.B - 4 || above < screen.Work.T + 4 ? Math.Min(under, screen.Work.B - ph - 4) : above; } }
        x = Math.Max(screen.Work.L + 4, x); y = Math.Max(screen.Work.T + 4, y); corner = (x, y); pwide = pw; phigh = (int)Math.Ceiling(high * scale); int w = pw + pad * 2, h = ph + pad * 2;
        behind = Backdrop?.Invoke(x - pad, y - pad, w, h) ?? Glass.Behind(x - pad, y - pad, w, h); if (behind != null) back.Source = Glass.Pane(behind, w, h, pad, 16, scale); Width = w / scale; Height = h / scale; ((Grid)Content).RenderTransformOrigin = new Point((left ? w - pad : pad) / (double)w, (up ? h - pad : pad) / (double)h);
        all.Add(this); Map(); if (!visible) return; var i = new WindowInteropHelper(this); i.EnsureHandle(); Native.SetWindowLong(i.Handle, -20, (IntPtr)(Native.GetWindowLong(i.Handle, -20).ToInt64() | 0x08000000 | 0x80)); HwndSource.FromHwnd(i.Handle)!.AddHook((IntPtr _, int m, IntPtr _, IntPtr _, ref bool done) => { if (m == 0x21) { done = true; return 3; } return IntPtr.Zero; });
        Native.SetWindowPos(i.Handle, new IntPtr(-1), x - pad, y - pad, w, h, 0x10); Opacity = 0; Show(); Native.SetWindowPos(i.Handle, new IntPtr(-1), x - pad, y - pad, w, h, 0x10); this.Go(OpacityProperty, 1, 110, 0); grow.Go(ScaleTransform.ScaleXProperty, 1, 190, .965); grow.Go(ScaleTransform.ScaleYProperty, 1, 190, .965);
    }
    (int x, int y) corner; int pwide, phigh;
    /* where our panes stand, for the thread that hears the mouse: it may not touch the windows themselves */
    static volatile (int l, int t, int r, int b)[] areas = []; static void Map() => areas = all.Select(w => (w.corner.x, w.corner.y, w.corner.x + w.pwide, w.corner.y + w.phigh)).ToArray();
    void Leave() { if (gone) return; gone = true; wait.Stop(); child?.Leave(); all.Remove(this); Map(); behind = null; Close(); Gone?.Invoke(); }
    public static void CloseAll() { var c = Current; Current = null; Hear(false); c?.Leave(); foreach (var w in all.ToArray()) w.Leave(); }
    /// <summary>Is this place on the screen one of our panes?</summary>
    public static bool Holds(POINT p) { foreach (var (l, t, r, b) in areas) if (p.X >= l && p.Y >= t && p.X < r && p.Y < b) return true; return false; }
    public static void Key(int vk)
    {
        var w = Current; if (w == null) return; while (w.child != null && w.child.chosen >= 0) w = w.child; int n = w.rows.Count; if (n == 0) return;
        switch (vk) { case 0x1B: CloseAll(); break; case 0x28: case 0x26: if (w.child != null) { w.child.Leave(); w.child = null; w.childOf = null; } { /* what stands side by side is one step */ int step = vk == 0x28 ? 1 : n - 1, to = w.chosen < 0 ? (vk == 0x28 ? 0 : n - 1) : (w.chosen + step) % n; if (w.chosen >= 0 && w.rows[w.chosen].side is > 0 and var s) for (int i = 0; i < n && w.rows[to].side == s; i++) to = (to + step) % n; if (vk == 0x26 && w.rows[to].side > 0) while (to > 0 && w.rows[to - 1].side == w.rows[to].side) to--; w.Choose(to); } break; case 0x27: if (w.chosen >= 0 && w.rows[w.chosen].side > 0) { if (w.chosen + 1 < n && w.rows[w.chosen + 1].side == w.rows[w.chosen].side) w.Choose(w.chosen + 1); break; } if (w.chosen >= 0 && w.rows[w.chosen].e.More != null) w.Unfold(w.rows[w.chosen].e, w.rows[w.chosen].box, true); break; case 0x25: if (w.chosen > 0 && w.rows[w.chosen].side > 0) { if (w.rows[w.chosen - 1].side == w.rows[w.chosen].side) w.Choose(w.chosen - 1); break; } if (w.parent != null) { var p = w.parent; w.Leave(); p.child = null; p.childOf = null; } break; case 0x0D: if (w.chosen >= 0) { var (e, b, _) = w.rows[w.chosen]; if (e.More != null) w.Unfold(e, b, true); else w.Run(e, b); } break; }
    }
    /// <summary>A picture of the menu as it would stand on the screen.</summary>
    public BitmapSource Shot() => Taken(this); /// <summary>What unfolds from one of its lines, for a picture.</summary>
    public async Task<BitmapSource?> Shot(int line) { var l = rows.Where(r => r.e.More != null).ToList(); if (line < 0 || line >= l.Count) return null; Choose(rows.IndexOf(l[line])); Unfold(l[line].e, l[line].box); for (int i = 0; i < 100 && child == null; i++) await Task.Delay(100); return child == null ? null : Taken(child); }
    static BitmapSource Taken(MenuWindow m) { double scale = m.scale, Width = m.Width, Height = m.Height; var root = (Grid)m.Content; m.Content = null; double w = Width, h = Height; root.Measure(new Size(w, h)); root.Arrange(new Rect(0, 0, w, h)); root.UpdateLayout(); var b = new RenderTargetBitmap((int)(w * scale), (int)(h * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32); b.Render(root); return b; }
}
