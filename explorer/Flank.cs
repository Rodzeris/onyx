using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Onyx;

/// <summary>The places at the side: they open into a tree, their parts fold away, and the whole can be narrowed to its signs.</summary>
public sealed partial class Browser
{
    const double Rail = 68, Narrowest = 190, Widest = 420; double wideSide = double.TryParse(Kept.Get("side.wide"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w) ? Math.Clamp(w, Narrowest, Widest) : 240;
    readonly StackPanel ends = new() { Margin = new Thickness(12, 6, 12, 10) }; Border grip = null!, flip = null!, flankGround = null!; bool wasRailed; /** the window is too narrow for words beside the files */ bool Tight => (root_.ActualWidth > 0 ? root_.ActualWidth : Width) < 820; bool Railed => host == null && (Tight || Kept.Get("side.rail") == "1"); /** how wide the side is */ double Flank => host != null ? 0 : Railed ? Rail : wideSide;
    void Fold() { if (Tight) return; Kept.Set("side.rail", Kept.Get("side.rail") == "1" ? "0" : "1"); foreach (var b in Application.Current.Windows.OfType<Browser>()) if (b.host == null && b.now != null) b.Sized(); }
    /// <summary>Takes the width that is meant for it now.</summary>
    void Flanked() { if (host != null) return; root_.ColumnDefinitions[0].Width = new GridLength(Flank); bool rail = Railed; flip.Visibility = rail ? Visibility.Collapsed : Visibility.Visible; if (rail != wasRailed) { wasRailed = rail; if (now != null) Sidebar(); } }
    /// <summary>The key that folds it, and its edge, which can be taken in the hand.</summary>
    void FlankParts(Grid all)
    {
        flip = Key("", Fold, 32, 32, 13, null, 11); flip.Child = Emblem.Line("side", 17, null, Color.FromArgb(0xA0, 0xF4, 0xF4, 0xF5)); flip.ToolTip = With(Say.T("Šoninė juosta"), Say.T("Ctrl+B")); flip.HorizontalAlignment = HorizontalAlignment.Right; flip.Margin = new Thickness(0, 0, 10, 0); all.Children.Add(flip);
        var line = new Border { Width = 2, CornerRadius = new CornerRadius(1), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center }; grip = new Border { Width = 9, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, -4, 16), Background = Brushes.Transparent, Cursor = Cursors.SizeWE, Child = line }; Grid.SetRow(grip, 1); Grid.SetRowSpan(grip, 2); Panel.SetZIndex(grip, 4); all.Children.Add(grip);
        grip.MouseEnter += (_, _) => line.Background = Look.Of(Look.Accent); grip.MouseLeave += (_, _) => { if (!grip.IsMouseCaptured) line.Background = Brushes.Transparent; }; grip.MouseLeftButtonDown += (_, e) => { e.Handled = true; if (e.ClickCount == 2) { Fold(); return; } if (!Tight) grip.CaptureMouse(); }; grip.MouseLeftButtonUp += (_, _) => { grip.ReleaseMouseCapture(); line.Background = Brushes.Transparent; };
        grip.MouseMove += (_, e) => { if (!grip.IsMouseCaptured) return; double x = e.GetPosition(root_).X; bool rail = x < 140; if (rail != (Kept.Get("side.rail") == "1")) Kept.Set("side.rail", rail ? "1" : "0"); if (!rail) { wideSide = Math.Clamp(x, Narrowest, Math.Min(Widest, root_.ActualWidth * .4)); Kept.Later("side.wide", wideSide.ToString("0", System.Globalization.CultureInfo.InvariantCulture)); } Sized(); };
    }

    /* ---- the branches ---- */
    sealed record Twig(string Path, string Name, bool More); static readonly ConcurrentDictionary<string, (List<Twig> all, long at)> twigs = new(StringComparer.OrdinalIgnoreCase); static readonly ConcurrentDictionary<string, byte> asks = new(StringComparer.OrdinalIgnoreCase); readonly HashSet<string> opened = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>What lies under this place is looked up aside; whoever shows it is told only when it is something else than before.</summary>
    void Grow_(string path)
    {
        if (twigs.TryGetValue(path, out var had) && Environment.TickCount64 - had.at < 4000 || !asks.TryAdd(path, 0)) return; Task.Run(() =>
        {
            var l = new List<Twig>(); try { var how = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = Ends.Unseen | FileAttributes.System }; foreach (var d in new DirectoryInfo(path).EnumerateDirectories("*", how).Take(400)) { bool more = true; try { if ((d.Attributes & FileAttributes.ReparsePoint) == 0) more = Directory.EnumerateDirectories(d.FullName, "*", how).Any(); } catch { more = false; } l.Add(new(d.FullName, d.Name, more)); } l.Sort((a, b) => Shell.Compare(a.Name, b.Name)); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
            bool other = !twigs.TryGetValue(path, out var was) || !was.all.SequenceEqual(l); if (twigs.Count > 500) twigs.Clear(); twigs[path] = (l, Environment.TickCount64); asks.TryRemove(path, out _); if (other) Dispatcher.BeginInvoke(() => { if (!over_ && now != null) Sidebar(); });
        });
    }

    void Sidebar()
    {
        if (host != null) { host.Sidebar(); return; } var at = Front_.now; bool rail = Railed; side.Children.Clear(); ends.Children.Clear(); onRow = null; Border? low = null; side.Margin = ends.Margin = new Thickness(rail ? 10 : 12, ends.Margin.Top, rail ? 10 : 8, ends.Margin.Bottom); side.Margin = new Thickness(side.Margin.Left, 0, side.Margin.Right, 12); pill.Margin = new Thickness(side.Margin.Left, 0, side.Margin.Right, 0);
        /* the head of a part: a click folds it, and pinned things can be let go over theirs */
        bool Head(string name, string key, bool pins = false)
        {
            if (rail) { side.Children.Add(new Border { Height = 1, Background = Look.Line, Margin = new Thickness(12, 9, 12, 9) }); return true; } bool shut = Kept.Get("fold." + key) == "1"; var g = new Grid { Margin = new Thickness(9, 0, 4, 0) }; var line = new StackPanel { Orientation = Orientation.Horizontal }; line.Children.Add(Look.Say(name, 11.5, Look.Faint, FontWeights.SemiBold)); var v = Look.Icon(shut ? "\uE76C" : "\uE70D", 7.5, Look.Faint); v.Margin = new Thickness(7, 1, 0, 0); v.Opacity = shut ? 1 : 0; line.Children.Add(v); g.Children.Add(line);
            var b = new Border { Height = 28, Margin = new Thickness(0, 12, 0, 2), CornerRadius = new CornerRadius(9), Background = Brushes.Transparent, Child = g }; b.MouseEnter += (_, _) => v.Opacity = 1; b.MouseLeave += (_, _) => v.Opacity = shut ? 1 : 0; b.MouseLeftButtonUp += (_, _) => { Kept.Set("fold." + key, shut ? "0" : "1"); Sidebar(); };
            if (pins) { var here = Front_; if (here.Real && !Kept.Pinned(here.now.Path) && Known.All(k => !Same_(k.path, here.now.Path))) { var add = Key("\uE710", () => Kept.Pin(here.now.Path, true), 26, 24, 9.5, null, 8, Look.Quiet); add.HorizontalAlignment = HorizontalAlignment.Right; add.ToolTip = Say.T("Prisegti") + "   " + NameOf(here.now.Path); g.Children.Add(add); } b.AllowDrop = true; string[] Dirs(DragEventArgs e) => e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] f ? f.Where(Directory.Exists).ToArray() : []; b.DragOver += (_, e) => { e.Handled = true; bool yes = (e.AllowedEffects & DragDropEffects.Link) != 0 && Dirs(e).Length > 0; e.Effects = yes ? DragDropEffects.Link : DragDropEffects.None; b.Background = yes ? Look.Press : Brushes.Transparent; }; b.DragLeave += (_, _) => b.Background = Brushes.Transparent; b.Drop += (_, e) => { e.Handled = true; e.Effects = DragDropEffects.Link; foreach (var d in Dirs(e)) Kept.Pin(d, true); }; }
            side.Children.Add(b); return !shut;
        }
        void Row(Panel to, string glyph, string name, string path, Color tone, double full = -1, string? note = null, Action? pull = null, int deep = 0, bool more = false)
        {
            bool on = at != null && Same_(at.Path, path) && (to == ends || onRow == null), open = more && !rail && opened.Contains(path); if (open) Grow_(path); if (more && twigs.TryGetValue(path, out var kids) && kids.all.Count == 0) more = false; var icon = Look.Badge(glyph, tone, deep > 0 ? 19 : 22); FrameworkElement all; Border? arrow = null; TextBlock? t = null;
            if (rail) { icon.HorizontalAlignment = HorizontalAlignment.Center; all = icon; }
            else
            {
                var g = new Grid { Margin = new Thickness(2 + deep * 13, 0, 10, 0) }; foreach (var w in new[] { 18.0, 32 }) g.ColumnDefinitions.Add(new() { Width = new GridLength(w) }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); icon.HorizontalAlignment = HorizontalAlignment.Left; Grid.SetColumn(icon, 1); g.Children.Add(icon);
                if (more) { arrow = Key(open ? "\uE70D" : "\uE76C", () => { if (!opened.Remove(path)) opened.Add(path); Sidebar(); }, 18, 26, 7.5, null, 7, Look.Quiet); arrow.Opacity = open ? 1 : 0; g.Children.Add(arrow); }
                t = Look.Say(name, deep > 0 ? 13 : 13.5, on ? Look.Ink : Look.Of("#DAF4F4F5"), on ? FontWeights.SemiBold : null); FrameworkElement words = t; if (full >= 0)
                {
                    /* a disc also shows how full it is, and how much is free */ var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var first = new DockPanel(); if (note != null) { var k = Look.Say(note, 11.5, Look.Faint); k.ToolTip = Say.F("laisva {0}", note); k.Margin = new Thickness(8, 1, 0, 0); DockPanel.SetDock(k, Dock.Right); first.Children.Add(k); note = null; } first.Children.Add(t); s.Children.Add(first); var line = new Grid { Height = 3, Margin = new Thickness(0, 6, 0, 0) }; line.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(.03, full), GridUnitType.Star) }); line.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(0, 1 - full), GridUnitType.Star) }); var track = new Border { CornerRadius = new CornerRadius(1.5), Background = Look.Chosen }; Grid.SetColumnSpan(track, 2); line.Children.Add(track); line.Children.Add(new Border { CornerRadius = new CornerRadius(1.5), Background = full > .9 ? Look.Danger : Look.Of(full > .75 ? Kind.Hex(0xE9A23B) : Kind.Hex(0x4FB6C9)) }); s.Children.Add(line); words = s;
                }
                Grid.SetColumn(words, 2); g.Children.Add(words); if (note != null) { var k = Look.Say(note, 11.5, Look.Quiet); var round = new Border { Child = k, Background = Look.Hover, CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 0, 7, 1), Height = 18, Margin = new Thickness(6, 0, 0, 0) }; Grid.SetColumn(round, 3); g.Children.Add(round); } if (pull != null) { var k = Key("\uF847", pull, 28, 28, 11, null, 14, Look.Quiet); k.ToolTip = Say.T("Saugiai atjungti"); k.Margin = new Thickness(4, 0, -6, 0); Grid.SetColumn(k, 3); g.Children.Add(k); } all = g;
            }
            var b = new Border { Height = rail ? 42 : full >= 0 ? 50 : deep > 0 ? 32 : 36, Margin = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(11), Background = Brushes.Transparent, Child = all, AllowDrop = true }; if (rail) { b.ToolTip = name; ToolTipService.SetInitialShowDelay(b, 250); } System.Windows.Automation.AutomationProperties.SetName(b, name); if (on) { if (to == ends) low = b; else onRow = b; } var rest = on && to == ends ? Look.Chosen : Brushes.Transparent; b.Background = rest;
            b.MouseEnter += (_, _) => { if (!on) b.Background = Look.Hover; if (arrow != null) arrow.Opacity = 1; }; b.MouseLeave += (_, _) => { b.Background = rest; if (arrow != null && !open) arrow.Opacity = 0; }; b.MouseLeftButtonUp += (_, _) => { if (path == "::look") Menus.Settings("look", "ms-settings:personalization"); else if (path == "::flip") Fold(); else Front_.Go(path); };
            b.MouseUp += (_, e) => { if (path is "::look" or "::flip") return; if (e.ChangedButton == MouseButton.Middle) NewTab(path); if (e.ChangedButton == MouseButton.Right && path != "" && !Phone.Is(path)) { e.Handled = true; Native.GetCursorPos(out var p); MenuWindow.Show(path == Bin.Path ? Menus.ForBin([], () => { if (Bin_) Read(true); CountBin(); }, Hand_, null, binCount) : Menus.ForFiles(new Mine(this) { Files = [path], Folders = [path], Still = true }, Go), p); } };
            b.DragOver += (_, e) => { e.Handled = true; e.Effects = path is "" or "::look" or "::flip" or Bin.Path ? DragDropEffects.None : Wants(e, path); b.Background = Look.Press; }; b.DragLeave += (_, _) => b.Background = rest; b.Drop += (_, e) => { e.Handled = true; b.Background = rest; Into(e, path); }; to.Children.Add(b);
            if (open && twigs.TryGetValue(path, out var under)) foreach (var k in under.all) Row(side, "\uE8B7", k.Name, k.Path, Kept.Tone(k.Path) ?? Signs.ToneFor(k.Path) ?? Theme.FolderTone, -1, null, null, deep + 1, k.More);
        }
        Row(side, "\uE80F", HomeName, "", Look.Accent); if (Head(Say.T("Vietos"), "places")) { foreach (var (g, n, p) in Known) Row(side, g, n, p, Signs.ToneFor(p) ?? Look.Accent, more: true); foreach (var c in Clouds.All) Row(side, "\uE753", c.Name, c.Path, Kind.Hex(0x4F93F0), more: true); }
        var pins = Kept.Pins; if ((pins.Count > 0 || !rail && Front_.Real) && Head(Say.T("Prisegta"), "pins", true)) foreach (var p in pins) Row(side, "\uE8B7", NameOf(p), p, Kept.Tone(p) ?? Theme.FolderTone, more: true);
        if (Head(Say.T("Kompiuteris"), "pc")) { foreach (var d in Discs.All) Row(side, d.Shut ? "\uE72E" : "\uEDA2", d.Name, d.Path, Kind.Hex(0x7E9BC4), d.Full, d.Full >= 0 ? Shell.Size(d.Free) : null, d.Loose ? () => Unplug(d.Path) : null, 0, !d.Shut && d.Full >= 0); foreach (var p in Phone.Joined) Row(side, "\uE8EA", p.Name, p.Root, Kind.Hex(0x5FAE8B)); }
        ends.Children.Add(new Border { Height = 1, Background = Look.Line, Margin = new Thickness(10, 0, 10, 7) }); Row(ends, "\uE74D", Names.Bin, Bin.Path, Kind.Hex(0x9A95A6), -1, binCount > 0 ? binCount.ToString() : null); Row(ends, "\uE771", Say.T("Išvaizda"), "::look", Kind.Hex(0xD9A5C2)); if (rail && !Tight) { Row(ends, "\uE76C", Say.T("Šoninė juosta"), "::flip", Look.Accent); ((Border)ends.Children[^1]).Child = Emblem.Line("side", 18, null, Color.FromArgb(0xA0, 0xF4, 0xF4, 0xF5)); } if (binCount < 0) { binCount = 0; CountBin(); }
        /* the light on the chosen place glides to the next one */ ((Border)pill.Child).Background = Look.Of(Look.Accent);
        Dispatcher.BeginInvoke(() => { var to = (TranslateTransform)pill.RenderTransform; if (onRow is not { } r || !side.Children.Contains(r)) { if (onRow == null) pill.Go(OpacityProperty, 0, 160); return; } double y = r.TranslatePoint(new Point(0, 0), side).Y; bool first = pill.Opacity < .05; pill.Height = r.Height; if (first) { to.BeginAnimation(TranslateTransform.YProperty, null); to.Y = y; } else to.Go(TranslateTransform.YProperty, y, 300); pill.Go(OpacityProperty, 1, 160); }, DispatcherPriority.Loaded);
    }
    static bool Same_(string a, string b) => string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
}
