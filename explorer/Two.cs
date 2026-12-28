using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using K = System.Windows.Input.Key;

namespace Onyx;

/// <summary>A place that can show a folder beside itself.</summary>
interface IBeside { void Beside(string folder); }
/// <summary>A place whose files stand on the first page, and can be taken off it.</summary>
interface IFront { bool OnFront { get; } void Forget(); }

/// <summary>Two folders side by side. The second one is a whole explorer without a window of its own: it lives in the window of the first.</summary>
public sealed partial class Browser
{
    Grid root_ = null!, headRow = null!; FrameworkElement middle_ = null!; readonly Browser? host; Browser? twin; /** the second one was touched last */ bool lively; Border? split; static double Share => double.TryParse(Kept.Get("twoshare"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var s) ? Math.Clamp(s, .28, .72) : .5; const double TwoWide = 960;
    IntPtr Hand_ => host != null ? host.Hand_ : new WindowInteropHelper(this).Handle; /** the one the hand is in */ Browser Front_ { get { var h = host ?? this; return h.lively && h.twin is { } t ? t : h; } } Browser? Other_ => host ?? twin; /** the keys are in this one */ bool Held_ => root_.IsKeyboardFocusWithin;
    /// <summary>How much room the files have.</summary>
    double Room { get { if (host != null) return root_.ActualWidth; double w = (root_.ActualWidth > 0 ? root_.ActualWidth : Width) - 232; return twin != null ? w * Part : w; } }
    /** what is left for the name of the folder beside the arrows and the search */ double Tightly { get { double r = Room; return Math.Max(60, r - 46 - 112 - 16 - SeekWide - 14); } } /** where there is little room only its lens stands there, until it is used */ double SeekWide => Room is var r && r < 460 ? find.IsKeyboardFocusWithin || find.Text != "" ? 130 : 40 : Math.Clamp(r * .3, 104, 240);
    List<string> crumbNames = new(); (bool first, int count) crumbShape; double lastRoom = 380;
    /// <summary>How much of the path there is room for: the disc, a sign for what is left out, and the last folders; the one we are in always, shortened only when it stands alone.</summary>
    (bool first, int count) Fitting(List<string> names)
    {
        crumbNames = names; double room = Tightly; int n = names.Count; var wide = names.Select(s => Math.Min(380, CrumbWide(s)) + 12).ToList(); double Of(bool first, int count) { int left = n - (first ? 1 : 0) - count; return (first ? wide[0] + 18 : 0) + (left > 0 ? CrumbWide("…") + 12 + 18 : 0) + wide.Skip(n - count).Sum() + 18 * (count - 1); }
        var shapes = new List<(bool, int)>(); if (n <= 4) shapes.Add((false, n)); else shapes.Add((true, 2)); if (n > 2) shapes.Add((true, 1)); if (n > 1) shapes.Add((false, 1)); /* none of them fits: the name of the folder alone */ if (shapes.All(s => Of(s.Item1, s.Item2) > room) && (n == 1 || wide[^1] > room - 60)) { lastRoom = Math.Max(48, room - 12); return crumbShape = (false, 0); } var best = shapes.FirstOrDefault(s => Of(s.Item1, s.Item2) <= room, (false, 1)); lastRoom = Math.Max(48, room - (Of(best.Item1, best.Item2) - wide[^1]) - 12); return crumbShape = best;
    }
    static double CrumbWide(string s) { if (s != "" && wides.TryGetValue(s, out var w)) return w; var t = Look.Say(s, 22, null, FontWeights.SemiBold); t.FontFamily = Look.Title; t.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); if (wides.Count > 500) wides.Clear(); return wides[s] = Math.Ceiling(t.DesiredSize.Width); } static readonly Dictionary<string, double> wides = new();
    void Focus_() { root_.Focusable = true; root_.Focus(); }
    /// <summary>The parts of a window that the second one does not have.</summary>
    void Bare(params UIElement[] l) { foreach (var e in l) e.Visibility = Visibility.Collapsed; root_.ColumnDefinitions[0].Width = new GridLength(0); root_.RowDefinitions[0].Height = new GridLength(0); root_.Background = Brushes.Transparent; works.Stop(); me = new IntPtr(-1L - System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this)); root_.PreviewKeyDown += Keys; root_.TextInput += Letter; }
    public void Two(string? path = null)
    {
        if (host != null || twin != null) return; var g = twin = new Browser(path ?? now.Path, null, this); MinWidth = TwoWide; Halves(); Grid.SetColumnSpan(headRow, 1); Grid.SetColumn(g.root_, 2); Grid.SetRow(g.root_, 1); Grid.SetRowSpan(g.root_, 2); root_.Children.Add(g.root_); g.root_.Children.Remove(g.stage); Grid.SetColumnSpan(g.stage, 4); Grid.SetRowSpan(g.stage, 3); root_.Children.Add(g.stage);
        var line = new Border { Width = 1, Background = Look.Line, HorizontalAlignment = HorizontalAlignment.Center }; split = new Border { Width = 17, Margin = new Thickness(-8, 16, 0, 24), HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, Cursor = Cursors.SizeWE, Child = line }; Grid.SetColumn(split, 2); Grid.SetRow(split, 1); Grid.SetRowSpan(split, 2); Panel.SetZIndex(split, 5); root_.Children.Add(split);
        split.MouseEnter += (_, _) => line.Background = Look.Of(Look.Accent); split.MouseLeave += (_, _) => { if (split?.IsMouseCaptured != true) line.Background = Look.Line; }; split.MouseLeftButtonDown += (_, e) => { e.Handled = true; if (e.ClickCount == 2) { Kept.Set("twoshare", ".5"); Halves(); return; } split!.CaptureMouse(); }; split.MouseMove += (_, e) => { if (split?.IsMouseCaptured != true) return; double x = (e.GetPosition(root_).X - 232) / Math.Max(1, root_.ActualWidth - 232); if (Math.Abs(x - .5) < .015) x = .5; Kept.Later("twoshare", Math.Clamp(x, .28, .72).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)); Halves(); }; split.MouseLeftButtonUp += (_, _) => { split?.ReleaseMouseCapture(); line.Background = Look.Line; };
        var slide_ = new TranslateTransform(); g.root_.RenderTransform = slide_; slide_.Go(TranslateTransform.XProperty, 0, 320, 26); g.root_.Go(OpacityProperty, 1, 260, 0); lively = true; Sides(); Sized(); Strip(); Chose(); g.Strip(); Lit(); KeepNow(); Dispatcher.BeginInvoke(g.Focus_, System.Windows.Threading.DispatcherPriority.Input);
    }
    /** neither side becomes too narrow for its own keys */ double Part { get { double w = (root_.ActualWidth > 0 ? root_.ActualWidth : Width) - 232, least = Math.Min(.5, 350 / Math.Max(1, w)); return Math.Clamp(Share, least, 1 - least); } }
    void Halves() { root_.ColumnDefinitions[1].Width = new GridLength(Part, GridUnitType.Star); root_.ColumnDefinitions[2].Width = new GridLength(1 - Part, GridUnitType.Star); if (twin != null) Sized(); }
    public void One()
    {
        if (host != null) { host.One(); return; } if (twin is not { } g) return; twin = null; lively = false; if (g.now.Path != "") shut.Add((g.now.Path, g.now.Back, 99)); g.NamesOver(null); g.stage.End(); root_.Children.Remove(g.stage); root_.Children.Remove(g.root_); root_.Children.Remove(split); split = null; g.Over(); g.Close(); root_.ColumnDefinitions[1].Width = new GridLength(1, GridUnitType.Star); root_.ColumnDefinitions[2].Width = new GridLength(0); Grid.SetColumnSpan(headRow, 3); MinWidth = 640; headRow.Go(OpacityProperty, 1, 160); Sides(); Sized(); Strip(); Chose(); Sidebar(); Focus_(); KeepNow();
    }
    /// <summary>The side that is not in the hand steps back a little.</summary>
    void Lit() { if (twin is not { } g) return; headRow.Go(OpacityProperty, lively ? .45 : 1, 160); g.headRow.Go(OpacityProperty, lively ? 1 : .45, 160); Sidebar(); }
    void Touched(bool second) { if (twin == null || lively == second) return; lively = second; Lit(); }
    void Switch() { if (host != null) { host.Switch(); return; } if (twin is not { } g) { Two(); return; } Touched(!lively); Front_.Focus_(); }
    void Pressed(object o, MouseButtonEventArgs e)
    {
        var at = twin?.root_.IsMouseOver == true || twin?.stage.IsMouseOver == true ? twin : this; if (twin != null && (at != this || middle_.IsMouseOver || headRow.IsMouseOver)) Touched(at != this); if (e.ChangedButton == MouseButton.XButton1) at.Step(-1); if (e.ChangedButton == MouseButton.XButton2) at.Step(1);
    }
    void Letter(object o, TextCompositionEventArgs e)
    {
        if (e.Handled || namer != null || twin?.Held_ == true) return; if (Keyboard.FocusedElement is not TextBox && e.Text.Length == 1 && !char.IsControl(e.Text[0]) && (e.Text != " " || Typing)) { if (Jumps && !stage.On) { Jump(e.Text); e.Handled = true; } else { find.Focus(); find.Text += e.Text; find.CaretIndex = find.Text.Length; e.Handled = true; } }
    }
    /// <summary>What the chosen files here are taken to: the folder on the other side.</summary>
    void Across(bool move) { if (Other_ is not { Real: true } o || away) return; var to = o.now.Path; if (Box_ is { } box) { if (box.Shut) Ask_(); else if (files.Chosen.Count > 0) Taken(box, files.Chosen.Select(c => c.Path).ToList(), to, false); return; } var l = files.Chosen.Where(c => !move || !c.Fixed).Select(c => c.Path).Where(p => !string.Equals(p, to, StringComparison.OrdinalIgnoreCase) && !(move && string.Equals(Path.GetDirectoryName(p), to.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))).ToList(); if (l.Count > 0) Side.Do(() => Carry.Bring(l, to, move, string.Equals(Path.GetDirectoryName(l[0]), to.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))); }
    void ToOther(string folder) { if (Other_ is { } o) { o.Go(folder); (host ?? this).Touched(host == null); o.Focus_(); } else Two(folder); }
}
