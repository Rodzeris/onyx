using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;

namespace Onyx;

/// <summary>The line of a job: as long as what is done, and at every place as high as it went fast there.</summary>
sealed class Flow : FrameworkElement
{
    readonly Job j; public Flow(Job j) { this.j = j; IsHitTestVisible = false; }
    static readonly DependencyProperty ShareProperty = DependencyProperty.Register("Share", typeof(double), typeof(Flow), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); double Share => (double)GetValue(ShareProperty); double told = -1; bool still;
    public void Look() { bool rest = j.Paused || j.Asking; if (rest != still) { still = rest; InvalidateVisual(); } if (Math.Abs(j.Share - told) < .0004) return; told = j.Share; if (Onyx.Look.Still) { BeginAnimation(ShareProperty, null); SetValue(ShareProperty, told); return; } var a = new DoubleAnimation(told, TimeSpan.FromMilliseconds(j.Over ? 260 : 160)); Timeline.SetDesiredFrameRate(a, 30); BeginAnimation(ShareProperty, a); }
    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, foot = h - 3; if (w < 8 || h < 6) return; double x = Math.Clamp(Share, 0, 1) * w; var c = still ? Color.FromRgb(0x8A, 0x8A, 0x92) : Onyx.Look.Accent; var line = Onyx.Look.Of(c); d.DrawRoundedRectangle(Onyx.Look.Press, null, new Rect(0, foot, w, 3), 1.5, 1.5); if (x < 1) return;
        var l = j.Line; double most = l.Count > 1 ? l.Max(p => p.speed) : 0; if (most > 0 && h > 14)
        {
            double Y(double v) => foot - 1 - Math.Sqrt(Math.Max(0, v / most)) * (foot - 7); var p = new List<Point> { new(0, Y(l[0].speed)) }; foreach (var (at, speed) in l) { double q = at * w; if (q > x) break; if (q - p[^1].X >= 2) p.Add(new(q, Y(speed))); } p.Add(new(x, p[^1].Y));
            StreamGeometry Curve(bool closed) { var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(closed ? new Point(0, foot) : p[0], closed, closed); if (closed) o.LineTo(p[0], false, false); for (int i = 1; i < p.Count; i++) { var m = new Point((p[i - 1].X + p[i].X) / 2, (p[i - 1].Y + p[i].Y) / 2); o.QuadraticBezierTo(p[i - 1], m, !closed, true); } o.LineTo(p[^1], !closed, true); if (closed) o.LineTo(new Point(x, foot), false, false); } g.Freeze(); return g; }
            var fill = new LinearGradientBrush(Color.FromArgb(0x46, c.R, c.G, c.B), Color.FromArgb(0x10, c.R, c.G, c.B), 90); fill.Freeze(); d.DrawGeometry(fill, null, Curve(true)); var pen = new Pen(Onyx.Look.Of(Color.FromArgb(0xB4, c.R, c.G, c.B)), 1.3) { LineJoin = PenLineJoin.Round }; pen.Freeze(); d.DrawGeometry(null, pen, Curve(false));
        }
        d.DrawRoundedRectangle(line, null, new Rect(0, foot, Math.Max(3, x), 3), 1.5, 1.5);
    }
}

/// <summary>One job as the person sees it: what, from where to where, how far, how fast, how long still, and the hand on it.</summary>
public sealed class JobCard : StackPanel
{
    public readonly Job J; readonly Flow flow; readonly TextBlock title, way, name, share, rest, size; readonly TextBlock sign; readonly Border hold, stop; string was = ""; bool alone;
    public JobCard(Job j, bool alone)
    {
        J = j; static void Even(TextBlock t) => System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular); static Grid Two(UIElement l, UIElement r) { var g = new Grid(); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); Grid.SetColumn(r, 1); g.Children.Add(l); g.Children.Add(r); return g; }
        sign = Look.Icon(J.Kind switch { Job.Sort.Copy => "\uE8C8", Job.Sort.Move => "\uE8DE", Job.Sort.Back => "\uE7A7", Job.Sort.Unpack or Job.Sort.Pack => "\uF012", _ => "\uE74D" }, 16, Look.Ink); var disc = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = Look.Hover, Child = sign, Margin = new Thickness(0, 0, 13, 0) }; title = Look.Say("", 14.5, null, FontWeights.SemiBold); way = Look.Say("", 12.5, Look.Quiet); way.Margin = new Thickness(0, 2, 0, 0); var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; words.Children.Add(title); words.Children.Add(way);
        head = new DockPanel { Height = 42 }; DockPanel.SetDock(disc, Dock.Left); head.Children.Add(disc); head.Children.Add(words); Children.Add(head);
        share = Look.Say("", 30, null, FontWeights.SemiBold); rest = Look.Say("", 13, Look.Quiet); rest.VerticalAlignment = VerticalAlignment.Bottom; rest.Margin = new Thickness(12, 0, 0, 6); Even(share); Even(rest); var far = Two(share, rest); far.Margin = new Thickness(0, 10, 0, 0); Children.Add(far); flow = new Flow(j) { Height = 52, Margin = new Thickness(0, 2, 0, 12) }; Children.Add(flow);
        name = Look.Say("", 12.5, Look.Ink); size = Look.Say("", 12.5, Look.Quiet); size.Margin = new Thickness(0, 3, 0, 0); Even(size); var said = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; said.Children.Add(name); said.Children.Add(size);
        hold = Hand("\uE769", () => J.Paused = !J.Paused); stop = Hand("\uE711", () => Halt(J)); stop.ToolTip = Say.T("Atšaukti"); var hands = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 0, 0, 0) }; hands.Children.Add(hold); hands.Children.Add(stop); var foot = Two(said, hands); foot.Height = 38; Children.Add(foot); Alone(alone); Fresh();
    }
    readonly DockPanel head; /** alone in a window, the window's own corner stands beside its head, and the cross there stops it */ public void Alone(bool on) { alone = on; head.Margin = new Thickness(0, 0, on ? 74 : 0, 0); stop.Visibility = on ? Visibility.Collapsed : Visibility.Visible; }
    internal static void Halt(Job j) { j.Stop = true; j.Paused = false; }
    static Border Hand(string glyph, Action a) { var b = new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(17), Margin = new Thickness(6, 0, 0, 0), Background = Look.Hover, Child = Look.Icon(glyph, 12, Look.Ink) }; b.MouseEnter += (_, _) => b.Background = Look.Press; b.MouseLeave += (_, _) => b.Background = Look.Hover; b.MouseLeftButtonDown += (_, e) => e.Handled = true; b.MouseLeftButtonUp += (_, e) => { e.Handled = true; a(); }; return b; }
    internal static string What(Job J) => J.Over ? J.Left > 0 ? Questions.Left(J.Kind, J.Left) : J.Kind switch { Job.Sort.Copy => Say.T("Nukopijuota"), Job.Sort.Move => Say.T("Perkelta"), Job.Sort.Back => Say.T("Grąžinta"), Job.Sort.Unpack => Say.T("Išskleista"), Job.Sort.Pack => Say.T("Suspausta"), _ => Say.T("Ištrinta") } : J.Paused ? Say.T("Pristabdyta") : J.Kind switch { Job.Sort.Copy => Say.T("Kopijuojama"), Job.Sort.Move => Say.T("Perkeliama"), Job.Sort.Back => Say.T("Grąžinama"), Job.Sort.Unpack => Say.T("Išskleidžiama"), Job.Sort.Pack => Say.T("Suspaudžiama"), _ => Say.T("Trinama") };
    static string Left_(double s) => s < 0 ? "" : s < 55 ? Say.F("Liko {0} s", Math.Max(5, (int)Math.Ceiling(s / 5) * 5)) : s < 3570 ? Say.F("Liko {0} min.", (int)Math.Ceiling(s / 60)) : Say.F("Liko {0} val. {1} min.", (int)(s / 3600), (int)(s % 3600 / 60));
    /** the folder it comes from, an arrow, the folder it goes to */ void Way() { way.Inlines.Clear(); string from = J.From == "" ? "" : Browser.NameOf(J.From), to = J.To == "" || J.To == J.From ? "" : Browser.NameOf(J.To); if (from != "") way.Inlines.Add(new System.Windows.Documents.Run(from)); if (to != "") { way.Inlines.Add(new System.Windows.Documents.Run((from == "" ? "" : "   ") + "\uE72A") { FontFamily = Look.Icons, FontSize = way.FontSize * .78, Foreground = Look.Faint, BaselineAlignment = BaselineAlignment.Center }); way.Inlines.Add(new System.Windows.Documents.Run("   " + to)); } way.Visibility = from == "" && to == "" ? Visibility.Collapsed : Visibility.Visible; }
    long restAt; string restSay = "", fromWas = "\n"; /** nobody knows yet how much there is */ bool Blind => J.AllItems == 0 && J.AllBytes == 0 && !J.Over;
    public void Fresh()
    {
        flow.Look(); if (J.From != fromWas) { fromWas = J.From; Way(); } var w = What(J); if (w != was) { was = w; title.Text = w; ((TextBlock)hold.Child).Text = J.Paused ? "\uE768" : "\uE769"; hold.ToolTip = J.Paused ? Say.T("Tęsti") : Say.T("Pristabdyti"); if (J.Over) { hold.Visibility = Visibility.Collapsed; stop.Visibility = Visibility.Collapsed; sign.Text = J.Left > 0 ? "\uE7BA" : "\uE73E"; sign.Foreground = J.Left > 0 ? Look.Danger : Look.Of(Look.Accent); } }
        name.Text = J.Over ? "" : J.Now; name.Visibility = J.Over ? Visibility.Collapsed : Visibility.Visible; share.Text = Blind ? "" : Say.F("{0} %", (int)(J.Share * 100)); bool count = !J.Heavy, whole = J.Over && J.Left == 0, quiet = J.Over || J.Paused || J.Asking; var s = count ? J.AllItems > 0 ? whole ? Menus.Count(J.AllItems) : Say.F("{0} iš {1}", J.Items.ToString("N0", Say.Culture), J.AllItems.ToString("N0", Say.Culture)) : "" : whole ? Shell.Size(J.AllBytes) : Say.F("{0} iš {1}", Shell.Size(J.Bytes), Shell.Size(J.AllBytes)); size.Text = quiet || count || J.Speed < 1 ? s : s + "   ·   " + Say.F("{0}/s", Shell.Size((long)J.Speed));
        /* the time left is said anew only every second and a half: a number that dances says nothing */ long now = Environment.TickCount64; if (quiet) { restSay = J.Asking ? Say.T("Laukia atsakymo") : ""; restAt = 0; } else if (Blind) restSay = Say.T("Skaičiuojama"); else if (now - restAt > 1500) { restAt = now; restSay = Left_(J.Rest); } rest.Text = restSay;
    }
}

/// <summary>The cards of all jobs, one over another; a new one grows out of nothing and an ended one folds away.</summary>
public sealed class JobList : StackPanel
{
    /** with a cross on every card, also when there is one only */ readonly bool own; public JobList(bool own) { this.own = own; Jobs.Changed += Look_; Jobs.Tick += Fresh; Look_(); } public void Stop() { Jobs.Changed -= Look_; Jobs.Tick -= Fresh; } public int Count { get; private set; }
    void Look_()
    {
        var l = Jobs.All.Where(j => j.Shown).ToList(); Count = l.Count; bool alone = !own && Count == 1; foreach (var b in Children.OfType<Border>().ToArray()) if (b.Tag is JobCard c) { if (l.Contains(c.J)) c.Alone(alone); /* the last one goes with its window */ else if (Count > 0 || own) { b.Tag = null; b.IsHitTestVisible = false; Fold(b, false); } }
        foreach (var j in l) if (!Children.OfType<Border>().Any(b => b.Tag is JobCard c && c.J == j)) { var card = new JobCard(j, alone); var b = new Border { Tag = card, ClipToBounds = true, Child = new Border { Child = card, Padding = new Thickness(22, 18, 22, 18), BorderBrush = Look.Hover, BorderThickness = new Thickness(0, Children.Count > 0 ? 1 : 0, 0, 0) } }; Children.Add(b); if (IsLoaded) Fold(b, true); }
        /* above the first of them there is no line */ bool first = true; foreach (var b in Children.OfType<Border>()) if (b.Tag is JobCard) { ((Border)b.Child).BorderThickness = new Thickness(0, first ? 0 : 1, 0, 0); first = false; }
    }
    void Fold(Border b, bool open) { var c = (FrameworkElement)b.Child; c.Measure(new Size(ActualWidth > 40 ? ActualWidth : 400, 1000)); double h = c.DesiredSize.Height; if (Onyx.Look.Still) { if (!open) Children.Remove(b); return; } var a = new DoubleAnimation(open ? 0 : h, open ? h : 0, TimeSpan.FromMilliseconds(open ? 300 : 240)) { EasingFunction = Onyx.Look.Ease }; a.Completed += (_, _) => { if (open) { b.BeginAnimation(HeightProperty, null); b.Height = double.NaN; } else Children.Remove(b); }; b.BeginAnimation(HeightProperty, a); b.Go(OpacityProperty, open ? 1 : 0, open ? 300 : 160, open ? 0 : null); }
    void Fresh() { foreach (var b in Children.OfType<Border>()) if (b.Tag is JobCard c) c.Fresh(); }
}

/// <summary>The window in which all work with files is seen. It opens over the explorer window the work was begun in, like Windows' own, but never takes the keyboard; it can be moved, laid down on the bar and stopped.</summary>
public sealed class JobWindow : Window
{
    internal static JobWindow? One; static bool hears; internal readonly JobList List; bool going;
    internal static void Begin() { if (hears) return; hears = true; Jobs.Tick += Watch_; Jobs.Changed += Watch_; }
    static void Watch_() { var first = Jobs.All.FirstOrDefault(j => j.Shown); if (first == null) { if (One is { } w) { One = null; w.Leave(); } return; } if (One == null) { One = new JobWindow(first.Over_); One.Show(); } One.Name_(first); }
    JobWindow(IntPtr over)
    {
        this.over = over; List = new JobList(false) { MinHeight = 60 }; Quiet.Dress(this, 420); WindowStartupLocation = WindowStartupLocation.Manual; ResizeMode = ResizeMode.CanMinimize; Title = Say.T("Failai"); ShowActivated = false; var shade = Theme.Shade(.015); var g = new Grid { Background = Look.Of(Color.FromArgb(0xF6, shade.R, shade.G, shade.B)) }; g.Children.Add(List);
        cross = Info.Press("\uE8BB", 32, 10); cross.ToolTip = Say.T("Atšaukti"); cross.MouseLeftButtonUp += (_, _) => Close(); var down = Info.Press("\uE921", 32, 10); down.MouseLeftButtonUp += (_, _) => WindowState = WindowState.Minimized; corner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 14, 14, 0) }; corner.Children.Add(down); corner.Children.Add(cross); g.Children.Add(corner); Content = g;
        /* the cross is the careful end of one job; of several each has its own, and the window only steps aside */ Closing += (_, e) => { if (going || Leave_) return; e.Cancel = true; var l = Jobs.All.Where(j => j.Shown && !j.Over).ToList(); if (l.Count == 1) JobCard.Halt(l[0]); else if (l.Count > 1) WindowState = WindowState.Minimized; };
        Closed += (_, _) => { if (One == this) One = null; List.Stop(); Idle.Soon(); }; Opacity = 0; Loaded += (_, _) => { Place(); /* seen above the others once, without taking the keyboard and without staying there */ var h = new WindowInteropHelper(this).Handle; Native.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13); Native.SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13); this.Go(OpacityProperty, 1, 200, 0); };
    }
    static bool Leave_ => Onyx.Leave.Going; readonly FrameworkElement cross; readonly StackPanel corner; readonly IntPtr over; /** the display on which the work was asked for */ readonly Display on = Displays.Hand();
    /** what the bar says of it: what is done and how far it is */ void Name_(Job j) { bool one = List.Count == 1; var v = one ? Visibility.Visible : Visibility.Collapsed; if (cross.Visibility != v) cross.Visibility = v; var t = JobCard.What(j) + (j.Over || j.Share <= 0 ? "" : " " + Say.F("{0} %", (int)(j.Share * 100))); if (t != Title) Title = t; }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { base.OnMouseLeftButtonDown(e); if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }
    [System.Runtime.InteropServices.DllImport("user32")] static extern bool GetWindowRect(IntPtr h, out RECT r); [System.Runtime.InteropServices.DllImport("user32")] static extern bool IsIconic(IntPtr h);
    /* in the middle of that window, or of the display; on another display it may have another size there, so it is said twice */
    void Place() { var h = new WindowInteropHelper(this).Handle; bool there = over != IntPtr.Zero && !IsIconic(over) && GetWindowRect(over, out _); var d = there ? Displays.Of(over) : on; var mid = d.Free; if (there && GetWindowRect(over, out var r)) mid = r; for (int i = 0; i < 2; i++) { if (!GetWindowRect(h, out var me)) return; int w = me.R - me.L, t = me.B - me.T; Native.SetWindowPos(h, IntPtr.Zero, Math.Clamp((mid.L + mid.R - w) / 2, d.Free.L, Math.Max(d.Free.L, d.Free.R - w)), Math.Clamp((mid.T + mid.B - t) / 2, d.Free.T, Math.Max(d.Free.T, d.Free.B - t)), 0, 0, 0x15); } }
    void Leave() { going = true; if (Look.Still || WindowState == WindowState.Minimized) { Close(); return; } IsHitTestVisible = false; var a = new DoubleAnimation(0, TimeSpan.FromMilliseconds(180)); a.Completed += (_, _) => Close(); BeginAnimation(OpacityProperty, a); }

    /// <summary>For a test, on a desktop nobody sees: made-up work runs through it, its pictures are taken and its corner is tried.</summary>
    internal static async Task<string> Trial(string to)
    {
        var o = new List<string>(); var q = new Random(5); async Task Run(Job j, long items, long bytes, double from, double till, int ms) { var names = new[] { "IMG_2031.jpg", "Monolith at dawn.jpg", "package-lock.json", "Sutartis 2026.pdf" }; for (int t = 0; t < ms && !j.Stop; t += 50) { if (!j.Paused) { double k = from + (till - from) * t / ms + q.NextDouble() * .004; j.Now = names[t / 700 % 4]; j.At((ulong)(k * 1000), 1000, (ulong)(k * bytes), (ulong)bytes, (ulong)(k * items), (ulong)items); } await Task.Delay(50); } }
        void Shot(string n) { if (One is not { } w) { o.Add(n + ": no window"); return; } var g = (FrameworkElement)w.Content; var b = new System.Windows.Media.Imaging.RenderTargetBitmap((int)(g.ActualWidth * 1.75), (int)(g.ActualHeight * 1.75), 168, 168, PixelFormats.Pbgra32); var u = new DrawingVisual(); using (var d = u.RenderOpen()) d.DrawRectangle(Look.Of("#2C2C2C"), null, new Rect(0, 0, g.ActualWidth, g.ActualHeight)); b.Render(u); b.Render(g); App.Save(b, Path.Combine(to, n + ".png")); GetWindowRect(new WindowInteropHelper(w).Handle, out var r); o.Add($"{n}: {w.Title} | {r.L},{r.T} {r.R - r.L}x{r.B - r.T} active {w.IsActive}"); }
        /* the made-up part, unless only the real one is asked for */ if (Environment.GetEnvironmentVariable("ONYX_WORK_ONLY") != "1") {
        var quick = Jobs.Begin(Job.Sort.Copy, "", 1); await Task.Delay(400); Jobs.End(quick); await Task.Delay(700); o.Add("quick work opens nothing: " + (One == null));
        var a = Jobs.Begin(Job.Sort.Delete, "", 1); a.From = @"C:\Projektai\Senas archyvas"; await Task.Delay(1100); Shot("blind"); await Run(a, 200845, 0, 0, .38, 5000); Shot("delete"); a.Paused = true; await Task.Delay(400); Shot("paused"); a.Paused = false;
        var c = Jobs.Begin(Job.Sort.Copy, @"D:\Foto\2026 vasara", 3); c.From = @"C:\Users\Public\Downloads"; var ra = Run(a, 200845, 0, .38, 1, 6500); await Run(c, 412, 7L << 30, 0, .55, 4500); Shot("two"); One!.Close(); await Task.Delay(300); o.Add($"closed with two: {One?.WindowState}, stopped {a.Stop} {c.Stop}"); if (One != null) One.WindowState = WindowState.Normal; await ra; Jobs.End(a); await Task.Delay(400); Shot("one done"); await Task.Delay(1300); Shot("again one"); One!.Close(); await Task.Delay(200); o.Add($"closed with one: stopped {c.Stop}, window {One != null}"); Jobs.End(c); await Task.Delay(700); o.Add("gone: " + (One == null));
        var m = Jobs.Begin(Job.Sort.Move, @"D:\Foto", 3); m.From = @"C:\Users\Public\Downloads"; await Run(m, 12, 1 << 30, 0, 1, 1800); m.Left = 2; Jobs.End(m); await Task.Delay(300); Shot("left"); await Task.Delay(2200); o.Add("gone: " + (One == null));
        }
        /* and real work: ONYX_WORK = a folder with many files, copied beside the pictures and deleted there */ if (Environment.GetEnvironmentVariable("ONYX_WORK") is { Length: > 0 } real)
        {
            var into = Path.Combine(to, "copied"); Directory.CreateDirectory(into); async Task Do(string n, Action act) { var seen = new List<string>(); var t = new Thread(() => { try { act(); } catch (Exception x) { lock (seen) seen.Add(x.ToString()); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); var w = System.Diagnostics.Stopwatch.StartNew(); t.Start(); long shot = 1500; while (t.IsAlive) { await Task.Delay(100); if (One != null) { lock (seen) if (seen.Count == 0 || !seen[^1].EndsWith(One.Title)) seen.Add(w.ElapsedMilliseconds + ": " + One.Title); if (w.ElapsedMilliseconds > shot) { shot = long.MaxValue; Shot(n); } } } o.Add($"{n}: {w.ElapsedMilliseconds} ms, {string.Join(" | ", seen.Take(60))}, now {Directory.EnumerateFiles(into, "*", SearchOption.AllDirectories).Count()} files"); await Task.Delay(1500); }
            await Do("real copy", () => Carry.Bring([real], into, false)); await Do("real delete", () => Carry.Away(Directory.GetDirectories(into), true, IntPtr.Zero)); o.Add("gone: " + (One == null));
        }
        return string.Join("\n", o);
    }
}

/// <summary>How our small windows are made: dark, round, without a line of title, moved by any empty place in them.</summary>
static class Quiet
{
    public static void Dress(Window w, double wide)
    {
        w.Width = wide; w.SizeToContent = SizeToContent.Height; w.ResizeMode = ResizeMode.NoResize; w.Background = Brushes.Transparent; w.FontFamily = Look.Text; w.UseLayoutRounding = true; TextOptions.SetTextFormattingMode(w, TextFormattingMode.Ideal); w.FocusVisualStyle = null; w.WindowStartupLocation = WindowStartupLocation.CenterScreen; w.Loaded += (_, _) => { if (w is not JobWindow) Displays.Centre(w); };
        WindowChrome.SetWindowChrome(w, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(-1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false, CornerRadius = new CornerRadius(0) });
        w.SourceInitialized += (_, _) => { var h = new WindowInteropHelper(w).Handle; int on = 1, rim = 0x3A3338, round = 2; Native.DwmSetWindowAttribute(h, 34, ref rim, 4); Native.SetWindowLong(h, -16, (IntPtr)(Native.GetWindowLong(h, -16).ToInt64() & ~0x80000L)); Native.DwmSetWindowAttribute(h, 20, ref on, 4); Native.DwmSetWindowAttribute(h, 33, ref round, 4); Theme.Behind(h); };
    }
    /// <summary>A button with words on it. `main` = the one the eye should find.</summary>
    public static Border Button(string text, Action a, bool main = false, bool red = false)
    {
        Brush rest = main ? Look.Of(Look.Accent) : red ? Look.Of("#2EFF6B7A") : Look.Hover, over = main ? Look.Of(Color.FromRgb((byte)(Look.Accent.R + (255 - Look.Accent.R) * .35), (byte)(Look.Accent.G + (255 - Look.Accent.G) * .35), (byte)(Look.Accent.B + (255 - Look.Accent.B) * .35))) : red ? Look.Of("#48FF6B7A") : Look.Press; var b = new Border { Height = 36, MinWidth = 92, CornerRadius = new CornerRadius(18), Padding = new Thickness(18, 0, 18, 1), Margin = new Thickness(8, 0, 0, 0), Background = rest, Child = new TextBlock { Text = text, FontFamily = Look.Text, FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = main ? Look.Of("#17171A") : red ? Look.Danger : Look.Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        b.MouseEnter += (_, _) => b.Background = over; b.MouseLeave += (_, _) => b.Background = rest; b.MouseLeftButtonDown += (_, e) => e.Handled = true; b.MouseLeftButtonUp += (_, e) => { e.Handled = true; a(); }; return b;
    }
    /// <summary>One file drawn as the explorer draws it.</summary>
    public static FrameworkElement Picture(string path, double w, double h) { try { return Picture(Browser.Make(Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path)), w, h); } catch (Exception x) { App.Note(x); return new Border { Width = w, Height = h }; } }
    public static FrameworkElement Picture(Thing t, double w, double h)
    {
        var s = new Surface { Width = w, Height = h, ClipToBounds = false, HorizontalAlignment = HorizontalAlignment.Center }; try { var box = new Rect(0, 0, w, h + Tile.Label); s.Seen = () => new Rect(0, 0, w, h); s.Place = _ => box; t.Name = ""; t.Hidden = false; s.Loaded += (_, _) => { if (s.All.Count == 0) s.Put([t]); }; } catch (Exception x) { App.Note(x); } return s;
    }
}

/// <summary>A window that asks one thing. Closing it is the careful answer.</summary>
sealed class AskWindow : Window
{
    public readonly StackPanel Body = new() { Margin = new Thickness(30, 26, 30, 26) }; public readonly StackPanel Feet = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 24, 0, 0) }; public Action? Yes;
    public AskWindow(string title, double wide, string? note = null)
    {
        Quiet.Dress(this, wide); Title = title; var ground = Theme.Shade(.012); var g = new Grid { Background = Look.Of(Color.FromArgb(0xF6, ground.R, ground.G, ground.B)) }; var s = new StackPanel(); s.Children.Add(Body); g.Children.Add(s); Content = g; var t = Look.Say(title, 21, null, FontWeights.SemiBold); t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(0, 0, 44, 0); Body.Children.Add(t); if (note != null) { var n = Look.Say(note, 13, Look.Quiet); n.Margin = new Thickness(0, 5, 44, 0); Body.Children.Add(n); }
        var x = Info.Press("\uE8BB", 34, 10); x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Top; x.Margin = new Thickness(0, 16, 16, 0); x.MouseLeftButtonUp += (_, _) => Close(); g.Children.Add(x);
        MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }; Focusable = true; PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); else if (e.Key == Key.Enter && Yes != null) { e.Handled = true; Yes(); } }; Loaded += (_, _) => { Focus(); if (!Look.Still) { g.RenderTransform = new TranslateTransform(); ((TranslateTransform)g.RenderTransform).Go(TranslateTransform.YProperty, 0, 260, 12); g.Go(OpacityProperty, 1, 200, 0); } }; Closed += (_, _) => Idle.Soon();
    }
    public void Done() => Body.Children.Add(Feet);
}

/// <summary>What must be asked while files are carried. Asked from the thread that carries them, which waits for the answer.</summary>
public static class Questions
{
    /** for a test: answers instead of a person */ public static Func<string, object, object>? Hand; static readonly bool dry = Environment.GetEnvironmentVariable("ONYX_HOME") != null;
    static readonly System.Collections.Generic.List<AskWindow> asked = new(); /** all of them are answered with care */ internal static void Drop() { foreach (var w in asked.ToArray()) w.Close(); }
    static T Ask<T>(string what, object about, T careful, T dryly, Func<Action<T>, AskWindow> make)
    {
        if (Leave.Going) return careful; if (Hand != null) return (T)Hand(what, about); if (dry) return dryly; if (Application.Current?.Dispatcher is not { } d) return careful; var answer = careful; using var up = new ManualResetEventSlim(); d.BeginInvoke(() =>
        {
            try { AskWindow w = null!; w = make(a => { answer = a; w.Close(); }); var over = Application.Current.Windows.OfType<Browser>().FirstOrDefault(b => b.IsActive); if (over != null) { w.Owner = over; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; w.ShowInTaskbar = false; } asked.Add(w); w.Closed += (_, _) => { asked.Remove(w); up.Set(); }; w.Show(); w.Activate(); Native.Front(new WindowInteropHelper(w).Handle); } catch (Exception x) { App.Note(x); up.Set(); }
        }); up.Wait(); return answer;
    }

    /* ---- the same name ---- */
    public static (Choice, bool) Clash(Clash c, int i, int n) => Ask("clash", c, (Choice.Stop, true), (Choice.Replace, true), done => ClashWindow(c, i, n, done));
    internal static string Date(DateTime t) => t.Date == DateTime.Today ? Say.F("Šiandien {0}", t.ToString("t", Say.Culture)) : t.Date == DateTime.Today.AddDays(-1) ? Say.F("Vakar {0}", t.ToString("t", Say.Culture)) : t.ToString("g", Say.Culture);
    internal static AskWindow ClashWindow(Clash c, int i, int n, Action<(Choice, bool)> done)
    {
        var w = new AskWindow(Path.GetFileName(c.To), 640, n > 1 ? Say.F("Jau yra aplanke {0}", Browser.NameOf(c.Dir)) + "     " + Say.F("{0} iš {1}", i + 1, n) : Say.F("Jau yra aplanke {0}", Browser.NameOf(c.Dir))); bool rest = false; void Say_(Choice x) => done((x, rest));
        var two = new Grid { Margin = new Thickness(-14, 18, -14, 0) }; two.ColumnDefinitions.Add(new()); two.ColumnDefinitions.Add(new()); Border Half(int col, string path, bool folder, long size, DateTime when, long other, DateTime than, string head, Action a, bool can)
        {
            var s = new StackPanel { Margin = new Thickness(14, 16, 14, 16) }; s.Children.Add(Quiet.Picture(path, 236, 152)); var h = Look.Say(head, 12, Look.Quiet); h.HorizontalAlignment = HorizontalAlignment.Center; h.Margin = new Thickness(0, 14, 0, 6); s.Children.Add(h); /* what is larger and what is newer stands out: that is what one looks for */
            var d = Look.Say(Date(when), 14, when > than ? Look.Ink : Look.Quiet, when > than ? FontWeights.SemiBold : null); d.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(d); if (!folder) { var b = Look.Say(Shell.Size(size), 14, size > other ? Look.Ink : Look.Quiet, size > other ? FontWeights.SemiBold : null); b.HorizontalAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 3, 0, 0); s.Children.Add(b); }
            var box = new Border { CornerRadius = new CornerRadius(18), Background = Brushes.Transparent, Child = s }; if (can) { box.Cursor = Cursors.Hand; box.MouseEnter += (_, _) => box.Background = Look.Hover; box.MouseLeave += (_, _) => box.Background = Brushes.Transparent; box.MouseLeftButtonDown += (_, e) => e.Handled = true; box.MouseLeftButtonUp += (_, e) => { e.Handled = true; a(); }; } Grid.SetColumn(box, col); two.Children.Add(box); return box;
        }
        Half(0, c.From, c.FromFolder, c.FromSize, c.FromWhen, c.ToSize, c.ToWhen, Say.T("Atkeliaujantis"), () => Say_(Choice.Replace), c.Same); Half(1, c.To, c.ToFolder, c.ToSize, c.ToWhen, c.FromSize, c.FromWhen, Say.T("Esamas"), () => Say_(Choice.Skip), true); w.Body.Children.Add(two);
        if (n > i + 1) { var all = Tick(Say.F("Visiems likusiems ({0})", n - i), v => rest = v); all.Margin = new Thickness(0, 14, 0, 0); all.HorizontalAlignment = HorizontalAlignment.Center; w.Body.Children.Add(all); }
        var both = Quiet.Button(Say.T("Palikti abu"), () => Say_(Choice.Both), true); if (n > i + 1 && c.Same) w.Feet.Children.Add(Quiet.Button(Say.T("Palikti naujesnius"), () => { rest = true; Say_(Choice.Newer); })); w.Feet.Children.Add(Quiet.Button(Say.T("Praleisti"), () => Say_(Choice.Skip))); if (c.Same) w.Feet.Children.Add(Quiet.Button(Say.T("Pakeisti"), () => Say_(Choice.Replace))); w.Feet.Children.Add(both); w.Yes = () => Say_(Choice.Both); w.Done(); return w;
    }
    /// <summary>A small box to tick, with words beside it.</summary>
    static Border Tick(string text, Action<bool> set)
    {
        bool on = false; var sign = Look.Icon("\uE73E", 10, Look.Of("#17171A")); sign.Opacity = 0; var box = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1.4), BorderBrush = Look.Quiet, Child = sign, Margin = new Thickness(0, 0, 9, 0) }; var s = new StackPanel { Orientation = Orientation.Horizontal }; s.Children.Add(box); s.Children.Add(Look.Say(text, 13)); var b = new Border { Child = s, Background = Brushes.Transparent, Padding = new Thickness(8, 5, 10, 5) };
        b.MouseLeftButtonDown += (_, e) => e.Handled = true; b.MouseLeftButtonUp += (_, e) => { e.Handled = true; on = !on; set(on); sign.Opacity = on ? 1 : 0; box.Background = on ? Look.Of(Look.Accent) : Brushes.Transparent; box.BorderBrush = on ? Look.Of(Look.Accent) : Look.Quiet; }; return b;
    }

    /* ---- not enough room ---- */
    public static bool Room(string dir, long need, long free) => Ask("room", need, false, true, done => RoomWindow(dir, need, free, done));
    internal static AskWindow RoomWindow(string dir, long need, long free, Action<bool> done)
    {
        var w = new AskWindow(Say.T("Diske per mažai vietos"), 460, Discs.NameOf(Path.GetPathRoot(dir) ?? dir)); double k = Math.Clamp(free / (double)Math.Max(1, need), 0, 1); void Bar(string head, long bytes, double share, Brush b) { var g = new Grid { Margin = new Thickness(0, 18, 0, 0) }; var l = Look.Say(head, 13, Look.Quiet); var r = Look.Say(Shell.Size(bytes), 13, null, FontWeights.SemiBold); r.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(l); g.Children.Add(r); w.Body.Children.Add(g); var t = new Grid { Height = 8, Margin = new Thickness(0, 8, 0, 0) }; t.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = Look.Hover }); t.Children.Add(new Border { CornerRadius = new CornerRadius(4), Background = b, HorizontalAlignment = HorizontalAlignment.Left, Width = Math.Max(8, 400 * share) }); w.Body.Children.Add(t); }
        Bar(Say.T("Reikia"), need, 1, Look.Danger); Bar(Say.T("Laisva"), free, k, Look.Of(Look.Accent)); w.Feet.Children.Add(Quiet.Button(Say.T("Vis tiek tęsti"), () => done(true))); w.Feet.Children.Add(Quiet.Button(Say.T("Atšaukti"), () => done(false), true)); w.Yes = () => done(false); w.Done(); return w;
    }

    /* ---- gone for good ---- */
    public static bool Forever(IReadOnlyList<string> files, bool noBin) => Ask("forever", files, false, true, done => ForeverWindow(files, noBin, done));
    internal static AskWindow ForeverWindow(IReadOnlyList<string> files, bool noBin, Action<bool> done)
    {
        var note = files.Count == 1 ? Path.GetFileName(files[0].TrimEnd('\\')) : Menus.Count(files.Count); var w = new AskWindow(Say.T("Ištrinti visam laikui?"), 460, note); var about = (TextBlock)w.Body.Children[1]; Task.Run(() => { long n = 0; int seen = 0; var till = Environment.TickCount64 + 1500; try { foreach (var f in files) { if (File.Exists(f)) { n += new FileInfo(f).Length; seen++; } else if (Directory.Exists(f)) foreach (var i in new DirectoryInfo(f).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 })) { n += i.Length; if (Environment.TickCount64 > till) return (0L, 0); seen++; } } } catch { } return (n, seen); }).ContinueWith(t => w.Dispatcher.BeginInvoke(() => { if (t.IsCompletedSuccessfully && t.Result.Item1 > 0) about.Text = note + "     " + Shell.Size(t.Result.Item1); }), TaskScheduler.Default);
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(-4, 20, 0, 0) }; foreach (var f in files.Take(files.Count > 4 ? 3 : 4)) { var p = Quiet.Picture(f, 88, 74); p.Margin = new Thickness(4, 0, 8, 0); row.Children.Add(p); } if (files.Count > 4) { var more = Look.Say("+" + (files.Count - 3), 15, Look.Quiet, FontWeights.SemiBold); more.Margin = new Thickness(10, 0, 0, 0); row.Children.Add(more); } w.Body.Children.Add(row);
        w.Feet.Children.Add(Quiet.Button(Say.T("Atšaukti"), () => done(false))); w.Feet.Children.Add(Quiet.Button(Say.T("Ištrinti"), () => done(true), false, true)); w.Yes = () => done(true); w.Done(); return w;
    }

    public static bool Bin(long n, long bytes) => Ask("bin", n, false, true, done => BinWindow(n, bytes, done));
    internal static AskWindow BinWindow(long n, long bytes, Action<bool> done)
    {
        var w = new AskWindow(Say.T("Išvalyti šiukšlinę?"), 420, Menus.Count(n) + (bytes > 0 ? "     " + Shell.Size(bytes) : "")); w.Feet.Children.Add(Quiet.Button(Say.T("Atšaukti"), () => done(false))); w.Feet.Children.Add(Quiet.Button(Say.T("Išvalyti"), () => done(true), false, true)); w.Yes = () => done(true); w.Done(); return w;
    }

    /* ---- what was left behind ---- */
    internal static string Left(Job.Sort k, int n) => k switch { Job.Sort.Copy => Say.F("Nenukopijuota: {0}", n), Job.Sort.Move or Job.Sort.Back => Say.F("Neperkelta: {0}", n), _ => Say.F("Neištrinta: {0}", n) };
    /// <summary>True: they are tried once more.</summary>
    public static bool Missed(Job.Sort k, List<Carry.Miss> l) { /* who holds a file is asked here, not on the window's thread */ var why = l.Take(200).Select(Carry.Because).ToList(); return Ask("missed", l, false, false, done => MissedWindow(k, l, why, done)); }
    internal static AskWindow MissedWindow(Job.Sort k, List<Carry.Miss> l, List<string> why, Action<bool> done)
    {
        var w = new AskWindow(Left(k, l.Count), 520); var s = new StackPanel(); for (int i = 0; i < why.Count; i++) { var g = new Grid { Height = 50 }; g.ColumnDefinitions.Add(new() { Width = new GridLength(54) }); g.ColumnDefinitions.Add(new()); var p = Quiet.Picture(l[i].Path, 42, 38); p.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(p); var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(Look.Say(Path.GetFileName(l[i].Path.TrimEnd('\\')), 13)); var b = Look.Say(why[i], 12, Look.Danger); b.Margin = new Thickness(0, 2, 0, 0); t.Children.Add(b); Grid.SetColumn(t, 1); g.Children.Add(t); s.Children.Add(g); }
        w.Body.Children.Add(new ScrollViewer { Content = s, MaxHeight = 304, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(0, 16, 0, 0) }); w.Feet.Children.Add(Quiet.Button(Say.T("Praleisti"), () => done(false))); w.Feet.Children.Add(Quiet.Button(Say.T("Bandyti dar kartą"), () => done(true), true)); w.Yes = () => done(true); w.Done(); return w;
    }
}
