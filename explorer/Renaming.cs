using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Onyx;

/// <summary>A name written where it stands: as wide as its own tile, the letters where they were, one more line when it needs one.</summary>
public sealed class NameField : Border
{
    static readonly Brush Well = Look.Of("#FF1F1E23"); const double In = 3, Side = 6; readonly TextBlock wrong; readonly bool row, card; readonly double least, most;
    public readonly TextBox Box = new();
    public NameField(Thing t, Tile? v, string text)
    {
        row = t.Row; card = t.Card; double size = row ? 13 : t.Free ? 12 : 12.5; Browser.Plain(Box, size); Box.Text = text; Box.TextAlignment = row || t.Card ? TextAlignment.Left : TextAlignment.Center; Box.TextWrapping = row ? TextWrapping.NoWrap : TextWrapping.Wrap; Box.MaxHeight = size * 7.2; Box.VerticalAlignment = VerticalAlignment.Top; 
        wrong = new TextBlock { FontFamily = Look.Text, FontSize = 11.5, Foreground = Look.Danger, TextWrapping = TextWrapping.Wrap, TextAlignment = Box.TextAlignment, Margin = new Thickness(2, 2, 2, 1), Visibility = Visibility.Collapsed };
        var all = new StackPanel(); all.Children.Add(Box); all.Children.Add(wrong); Child = all; Background = Well; CornerRadius = new CornerRadius(row || card ? 7 : 11); BorderThickness = new Thickness(1); BorderBrush = Look.Of(Look.Accent); Padding = row || card ? new Thickness(5, In, 5, In) : new Thickness(1, In, 1, In); SnapsToDevicePixels = true;
        MouseLeftButtonDown += (_, e) => e.Handled = true; most = row ? Math.Max(120, (v?.Called.room ?? t.Box.Width - 70) + 12) : card ? Math.Max(96, (v?.Called.room ?? t.Box.Width - 24) + 16) : Math.Max(88, t.Box.Width + Side); least = Math.Min(most, 120); Fit();
    }
    /** as wide as what is written in it, up to the place there is */ void Fit() { var w = new FormattedText(Box.Text, Say.Culture, FlowDirection.LeftToRight, new Typeface(Look.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Box.FontSize, Brushes.White, 1).WidthIncludingTrailingWhitespace; Width = wrong.Visibility == Visibility.Visible ? most : Math.Clamp(w + 28, least, most); }
    public void Typed() { if (wrong.Visibility == Visibility.Visible || BorderBrush == Look.Danger) { wrong.Visibility = Visibility.Collapsed; BorderBrush = Look.Of(Look.Accent); } Fit(); }
    public void Wrong(string why) { BorderBrush = Look.Danger; wrong.Text = why; wrong.Visibility = why == "" ? Visibility.Collapsed : Visibility.Visible; if (!row) Fit(); }
    /// <summary>Where it lies over the tile, so that no letter moves when the writing begins.</summary>
    public Point At(Thing t, Tile v) { var a = v.Called.at; return row || card ? new Point(t.Box.X + a.X - 8, t.Box.Y + a.Y - In - 1) : new Point(t.Box.X + (t.Box.Width - Width) / 2, t.Box.Y + a.Y - In - 1); }
}

/// <summary>A second, unhurried press on the name of what is already chosen means that the name is to be written. A quicker one opens it, as everywhere.</summary>
public sealed class Unhurried
{
    [DllImport("user32")] static extern uint GetDoubleClickTime(); readonly DispatcherTimer wait = new(DispatcherPriority.Input); Action? go; Thing? on;
    public Unhurried() => wait.Tick += (_, _) => { wait.Stop(); var g = go; go = null; g?.Invoke(); };
    /** pressed: is this the press that may ask for it? */ public void Down(Thing? t, bool may) { Stop(); on = may ? t : null; }
    /** let go where it was pressed */ public void Up(bool still, Action a) { if (on == null || !still) { on = null; return; } on = null; go = a; wait.Interval = TimeSpan.FromMilliseconds(GetDoubleClickTime()); wait.Start(); }
    public void Stop() { wait.Stop(); go = null; on = null; }
}

public static class Renamer
{
    /** the one being written now */ public static NameField? Open { get; private set; }
    public static void Begin(Surface files, Thing t, Action back, Action<Thing>? next = null)
    {
        if (files.Of(t) is not { } v) return; NameField f = null!; Thing Now() => files.All.Contains(t) ? t : files.All.FirstOrDefault(x => string.Equals(x.Path, t.Path, StringComparison.OrdinalIgnoreCase)) ?? t;
        /* the folder may be read anew meanwhile: it stays with its file */ void Follow() { var q = Now(); if (files.Of(q) is not { } n) return; if (n != v) { v.Writing = 0; v.InvalidateVisual(); v = n; } var at = f.At(q, v); Canvas.SetLeft(f, Math.Max(2, Math.Min(at.X, files.ActualWidth - f.Width - 2))); Canvas.SetTop(f, at.Y); double h = Math.Max(1, f.ActualHeight); if (v.Writing != h) { v.Writing = h; v.InvalidateVisual(); } }
        f = Make(t, v, () => { files.Laid -= Follow; files.Children.Remove(f); v.Writing = 0; v.InvalidateVisual(); back(); }, null, next == null ? null : d => { int i = files.All.IndexOf(Now()) + d; if (i < 0 || i >= files.All.Count || files.All[i].Fixed) return null; var n = files.All[i]; return () => next(n); }); Panel.SetZIndex(f, 9); files.Laid += Follow; f.SizeChanged += (_, _) => Follow(); files.Children.Add(f); Follow(); Ready(t, f.Box);
    }
    public static void Ready(Thing t, TextBox box) { box.Focus(); int dot = t.Folder || End(t) != "" ? -1 : box.Text.LastIndexOf('.'); box.Select(0, dot > 0 ? dot : box.Text.Length); }
    /* an ending that is not shown is not asked about either */
    static string End(Thing t) => !t.Folder && Path.GetFileName(t.Path) is var n && n.Length > t.Name.Length && t.Name != "" && n.StartsWith(t.Name, StringComparison.Ordinal) ? n[t.Name.Length..] : "";
    /// <summary>Gives the name; where only an administrator may, Windows asks for one and the answer comes later.</summary>
    static bool Give(Thing t, string n, string end, Action<string, string>? done, out Exception? bad)
    {
        bad = null; string from = t.Path, to = Path.Combine(Path.GetDirectoryName(from)!, n); void Said() { t.Path = to; t.Name = n[..^end.Length]; Kept.Moved(from, to); Carry.Named(from, to); Carry.Told(); done?.Invoke(from, to); }
        try { if (t.Folder) Directory.Move(from, to); else File.Move(from, to); Said(); return true; }
        catch (Exception x) when (x is UnauthorizedAccessException || x.HResult == unchecked((int)0x80070005)) { var d = Dispatcher.CurrentDispatcher; Side.Do(() => { if (Carry.Name(from, n)) d.BeginInvoke(Said); }); return true; }
        catch (Exception x) { App.Note(x); /* a name that is taken says so by itself */ if ((x.HResult & 0xFFFF) is not (80 or 183)) bad = x; return false; }
    }
    internal static MenuModel Ask(Thing t, string n, Action yes) { var m = new MenuModel { Title = n, Under = Say.T("Pakeitus galūnę failas gali nebeatsidaryti"), Fetch = () => Images.Thumb(t.Path, 128) }; m.Lines.AddRange([new() { Glyph = "\uE73E", Text = Say.T("Keisti"), Do = yes }, new() { Glyph = "\uE711", Text = Say.T("Atšaukti"), Do = () => { } }]); return m; }
    static readonly char[] never = Path.GetInvalidFileNameChars();
    /// <summary><paramref name="beside"/> names the file one step on: Tab goes there, as in Windows.</summary>
    public static NameField Make(Thing t, Tile? v, Action close, Action<string, string>? done, Func<int, Action?>? beside = null)
    {
        var end = End(t); var was = Path.GetFileName(t.Path); var hold = new NameField(t, v, was[..^end.Length]); var box = hold.Box; box.MaxLength = Math.Max(1, 255 - end.Length); bool over = false, said = false; Open = hold; void Close() { over = true; if (Open == hold) Open = null; close(); }
        void Taken(string n) => hold.Wrong(Say.F("„{0}“ jau yra", n));
        void Leave(bool save)
        {
            if (over) return; var text = (box.Text.Trim() + end).TrimEnd('.', ' '); var n = !save || Fixed.Is(t.Path) || box.Text.Trim() == "" || text == "" ? was : text; if (n == was) { Close(); return; }
            var to = Path.Combine(Path.GetDirectoryName(t.Path)!, n); if (!string.Equals(to, t.Path, StringComparison.OrdinalIgnoreCase) && (File.Exists(to) || Directory.Exists(to))) { Taken(n); return; }
            /* another ending makes another sort of file of it: that is asked once more */
            if (!t.Folder && end == "" && !string.Equals(Path.GetExtension(n), Path.GetExtension(was), StringComparison.OrdinalIgnoreCase)) { var at = box.PointToScreen(new Point(0, box.ActualHeight + 6)); Close(); MenuWindow.Show(Ask(t, n, () => { if (!Give(t, n, end, done, out var bad) && bad != null) Packs.Fell(Say.T("Nepavyko pervadinti"), bad); }), new POINT { X = (int)at.X, Y = (int)at.Y }); return; }
            if (!Give(t, n, end, done, out var bad)) { if (bad == null) Taken(n); else hold.Wrong(""); if (bad != null && !said) { said = true; Packs.Fell(Say.T("Nepavyko pervadinti"), bad); } return; } Close();
        }
        /* first the name, then its ending, then all of it */ void Round_() { int dot = t.Folder || end != "" ? -1 : box.Text.LastIndexOf('.'), n = box.Text.Length; if (dot <= 0) box.SelectAll(); else if (box.SelectionStart == 0 && box.SelectionLength == dot) box.Select(dot + 1, n - dot - 1); else if (box.SelectionStart == dot + 1) box.SelectAll(); else box.Select(0, dot); }
        box.TextChanged += (_, _) => { if (box.Text.IndexOfAny(never) >= 0) { /* what no name may hold is not taken in */ int at = box.CaretIndex; var before = box.Text; box.Text = string.Concat(before.Split(never)); box.CaretIndex = Math.Clamp(at - before.Take(at).Count(c => never.Contains(c)), 0, box.Text.Length); return; } hold.Typed(); };
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; Leave(true); } else if (e.Key == Key.Escape) { e.Handled = true; Leave(false); } else if (e.Key == Key.F2) { e.Handled = true; Round_(); }
            else if (e.Key == Key.Tab && beside != null) { e.Handled = true; var go = beside(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? -1 : 1); Leave(true); if (over && go != null) box.Dispatcher.BeginInvoke(go, DispatcherPriority.Input); }
        };
        box.LostKeyboardFocus += (_, e) => { if (e.NewFocus is ContextMenu) return; Leave(true); if (!over) Close(); }; return hold;
    }
}
