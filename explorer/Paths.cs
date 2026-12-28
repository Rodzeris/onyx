using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using K = System.Windows.Input.Key;

namespace Onyx;

/// <summary>Which folders are gone to, and how often. Kept beside the settings, never written while the recent files are turned off.</summary>
public static class Went
{
    const string File_ = "went.txt"; static bool Off => Kept.Get("recent", "1") != "1"; static double Worth(string v) { var p = v.Split(','); return p.Length == 2 && double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && long.TryParse(p[1], out var t) ? n * Math.Pow(.5, (DateTime.UtcNow - new DateTime(t, DateTimeKind.Utc)).TotalDays / 10) : 0; }
    static long Last(string v) => v.Split(',') is { Length: 2 } p && long.TryParse(p[1], out var t) ? t : 0;
    /// <summary>One look into a folder. What was gone to long ago counts for less and less, and is forgotten in the end.</summary>
    public static void Note(string path)
    {
        if (Off || path == "" || path.StartsWith("::")) return; path = path.Length > 3 ? path.TrimEnd('\\') : path; var b = Kept.Book(File_); lock (b) { double n = b.TryGetValue(path, out var v) ? Worth(v) : 0; b[path] = $"{(n + 1).ToString("0.###", CultureInfo.InvariantCulture)},{DateTime.UtcNow.Ticks}"; if (b.Count > 260) foreach (var k in b.OrderBy(x => Worth(x.Value)).Take(60).Select(x => x.Key).ToArray()) b.Remove(k); Kept.Write(File_); }
    }
    public static void Drop(string path) { var b = Kept.Book(File_); lock (b) { b.Remove(path); Kept.Write(File_); } }
    /// <summary>The ones gone to most, of those that are still there. Not on the window's thread: a drive may be asleep.</summary>
    public static List<string> Most(int n, Func<string, bool>? but = null) => All(b => b.OrderByDescending(x => Worth(x.Value)), n, but);
    public static List<string> Latest(int n) => All(b => b.OrderByDescending(x => Last(x.Value)), n, null);
    static List<string> All(Func<Dictionary<string, string>, IEnumerable<KeyValuePair<string, string>>> order, int n, Func<string, bool>? but) { if (Off) return new(); var b = Kept.Book(File_); List<string> l; lock (b) l = order(b).Select(x => x.Key).ToList(); var r = new List<string>(); foreach (var p in l) { if (r.Count >= n) break; if (but?.Invoke(p) == true || p.StartsWith(@"\\")) continue; if (Directory.Exists(p)) r.Add(p); } return r; }
}

/// <summary>A short list that opens under something in the window: places to go to.</summary>
sealed class Drop : Grid
{
    public sealed record Item(string Name, string Path, string? Note = null, bool Folder = true, bool Here = false); readonly StackPanel rows = new(); readonly ScrollViewer roll; readonly Border pane; List<Item> items = new(); int at = -1; public event Action<Item>? Picked; public bool Open => Visibility == Visibility.Visible; public Item? Now => at >= 0 && at < items.Count ? items[at] : null; readonly TranslateTransform slide = new(); int life; bool walls;
    public Drop()
    {
        Visibility = Visibility.Collapsed; roll = new() { Content = rows, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false, MaxHeight = 11.5 * 36 }; pane = new Border { Child = roll, Padding = new Thickness(6), CornerRadius = new CornerRadius(16), BorderBrush = Look.Of("#24FFFFFF"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, RenderTransform = slide, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 34, ShadowDepth = 10, Direction = 270, Opacity = .5 } }; Children.Add(pane); WindowChrome.SetIsHitTestVisibleInChrome(this, true); MouseLeftButtonDown += (_, e) => { if (walls && !pane.IsMouseOver) { Close(); e.Handled = true; } }; MouseRightButtonDown += (_, e) => { if (walls && !pane.IsMouseOver) Close(); };
    }
    /// <summary>`walls`: a press anywhere else closes it, and does nothing more.</summary>
    public void Show(List<Item> l, Point p, double wide, bool walls)
    {
        if (l.Count == 0) { Close(); return; } this.walls = walls; Background = walls ? Brushes.Transparent : null; items = l; at = walls ? l.FindIndex(i => i.Here) : -1; rows.Children.Clear(); double need = wide; foreach (var i in l) need = Math.Max(need, Math.Min(380, 60 + Look.Wide(i.Name, 13.5) + (i.Note == null ? 0 : Math.Min(170, 24 + Look.Wide(i.Note, 11.5))))); for (int n = 0; n < l.Count; n++) rows.Children.Add(Row(l[n], n));
        pane.Background = Look.Of(Theme.Shade(.045)); pane.Width = need + 14; double most = Math.Max(need, ActualWidth > 0 ? ActualWidth : ((FrameworkElement)Parent).ActualWidth); pane.Margin = new Thickness(Math.Max(8, Math.Min(p.X, most - need - 26)), p.Y, 0, 0); bool first = !Open || life < 0; life = 0; Visibility = Visibility.Visible; IsHitTestVisible = true; if (first) { this.Go(OpacityProperty, 1, 130, 0); slide.Go(TranslateTransform.YProperty, 0, 240, -8); } Light(); Dispatcher.BeginInvoke(() => { if (at >= 0 && at < rows.Children.Count) roll.ScrollToVerticalOffset(Math.Max(0, at * 36 - 150)); else roll.ScrollToTop(); }, DispatcherPriority.Loaded);
    }
    public void Close() { if (!Open || life < 0) return; life = -1; IsHitTestVisible = false; if (Look.Still) { Visibility = Visibility.Collapsed; return; } var a = new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(110)); a.Completed += (_, _) => { if (life < 0) { Visibility = Visibility.Collapsed; rows.Children.Clear(); } }; BeginAnimation(OpacityProperty, a); }
    Border Row(Item i, int n)
    {
        var g = new Grid { Margin = new Thickness(10, 0, 12, 0) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(30) }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); var tone = Theme.ByKind ? Kept.Tone(i.Path) ?? Signs.ToneFor(i.Path) ?? Theme.FolderTone : Kept.Tone(i.Path) ?? Theme.FolderTone; if (i.Folder && i.Path.Length > 3 && Signs.Tinted(Signs.For(i.Path), tone) is { } s) { var p = new Image { Source = s, Width = 22, Height = 22, HorizontalAlignment = HorizontalAlignment.Left }; RenderOptions.SetBitmapScalingMode(p, BitmapScalingMode.HighQuality); g.Children.Add(p); } else { var k = Look.Icon(i.Folder ? "\uEDA2" : Kind.Of(i.Path).Glyph, 14, Look.Of(i.Folder ? Kind.Hex(0x7E9BC4) : Kind.ToneOf(i.Path))); k.HorizontalAlignment = HorizontalAlignment.Left; k.Margin = new Thickness(4, 0, 0, 0); g.Children.Add(k); }
        var t = Look.Say(i.Name, 13.5, i.Here ? Look.Ink : Look.Of("#DAF4F4F5"), i.Here ? FontWeights.SemiBold : null); Grid.SetColumn(t, 1); g.Children.Add(t); if (i.Note != null) { var m = Look.Say(i.Note, 11.5, Look.Faint); m.MaxWidth = 150; m.Margin = new Thickness(14, 0, 0, 0); Grid.SetColumn(m, 2); g.Children.Add(m); }
        var b = new Border { Height = 36, CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Child = g }; b.MouseEnter += (_, _) => { at = n; Light(); }; b.MouseLeftButtonDown += (_, e) => e.Handled = true; b.MouseLeftButtonUp += (_, e) => { e.Handled = true; Picked?.Invoke(i); }; return b;
    }
    void Light() { for (int i = 0; i < rows.Children.Count; i++) ((Border)rows.Children[i]).Background = i == at ? Look.Press : Brushes.Transparent; }
    public void Step(int d) { if (items.Count == 0) return; at = at < 0 ? d > 0 ? 0 : items.Count - 1 : Math.Clamp(at + d, 0, items.Count - 1); Light(); double y = at * 36, v = roll.ViewportHeight; if (y < roll.VerticalOffset) roll.ScrollToVerticalOffset(y); else if (y + 36 > roll.VerticalOffset + v) roll.ScrollToVerticalOffset(y + 36 - v); }
    /// <summary>A letter goes to the next one that begins with it.</summary>
    public void Letter(char c) { for (int i = 1; i <= items.Count; i++) { int n = (Math.Max(at, 0) + i) % items.Count; if (Browser.Begins(items[n].Name, c.ToString())) { at = n; Light(); Step(0); return; } } }
}

public sealed partial class Browser
{
    /* ---- the line of the path ---- */
    readonly Drop drop = new(); bool filling; int asked; List<Drop.Item> given = []; Action<Drop.Item>? chose; string typed = "", kept_ = "";
    static readonly CompareInfo letters = Say.Culture.CompareInfo; const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    /// <summary>Does the name begin so? Large and small letters and the marks over them are one: "s" finds "Šeima".</summary>
    internal static bool Begins(string name, string with) => letters.IsPrefix(name, with, Loose);
    void PathLine(Grid all)
    {
        Grid.SetColumnSpan(drop, 4); Grid.SetRowSpan(drop, 3); Panel.SetZIndex(drop, 8); all.Children.Add(drop); drop.Picked += i => { var c = chose; drop.Close(); c?.Invoke(i); };
        way.TextChanged += (_, e) => { if (filling || way.Visibility != Visibility.Visible) return; bool more = way.Text.Length > kept_.Length && way.CaretIndex == way.Text.Length; kept_ = way.Text; Offer(more); };
        way.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is K.Down or K.Up && drop.Open) { drop.Step(e.Key == K.Down ? 1 : -1); if (drop.Now is { } n) Fill(n.Path); e.Handled = true; } else if (e.Key == K.Tab) { e.Handled = true; if (way.SelectionLength > 0) { way.CaretIndex = way.Text.Length; } if (drop.Now == null) drop.Step(1); if (drop.Now is { } n) Fill(n.Path); if (way.Text != "" && !way.Text.EndsWith('\\') && Directory.Exists(way.Text)) Fill(way.Text + "\\"); kept_ = way.Text; Offer(false); }
        };
    }
    void Fill(string s) { filling = true; way.Text = s; way.CaretIndex = s.Length; filling = false; }
    /// <summary>What can follow what is written so far. The first of them is written on at once, chosen, so that one goes on typing over it.</summary>
    async void Offer(bool more)
    {
        given = []; int mine = ++asked; string s = way.Text, here = now.Path; int caret = way.CaretIndex; if (way.SelectionLength == way.Text.Length) s = ""; var l = await Task.Run(() => Offers(s, here)); if (mine != asked || way.Visibility != Visibility.Visible || !way.IsKeyboardFocusWithin && !NightHand) return;
        chose = i => { Way(false); if (i.Folder) Go(i.Path); else { want = i.Path; var d = Path.GetDirectoryName(i.Path)!; if (d == now.Path) Read(true); else Go(d); } }; var p = way.TranslatePoint(new Point(-6, 40), (UIElement)drop.Parent); given = l; drop.Show(l, p, Math.Min(440, Math.Max(280, way.ActualWidth)), false);
        if (more && s.Contains('\\') && /* after a \ nothing is written on by itself: Enter goes to what is written */ !s.EndsWith('\\') && l.FirstOrDefault(i => i.Folder) is { } first && first.Path.StartsWith(s, StringComparison.OrdinalIgnoreCase) && way.Text == s) { filling = true; way.Text = s + first.Path[s.Length..]; way.Select(s.Length, first.Path.Length - s.Length); filling = false; }
    }
    /// <summary>By their names, and those that Windows keeps out of sight after all the others.</summary>
    static IEnumerable<DirectoryInfo> Sorted(IEnumerable<DirectoryInfo> l) => l.OrderBy(d => (d.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0 || d.Name[0] is '$' or '.').ThenBy(d => d.Name, Comparer<string>.Create(Shell.Compare));
    /** for a picture of it without a keyboard */ internal static bool NightHand;
    static List<Drop.Item> Offers(string s, string here)
    {
        var l = new List<Drop.Item>(); void Add(string path, string? name = null, string? note = null, bool folder = true) { if (l.Count < 40 && !l.Any(i => string.Equals(i.Path.TrimEnd('\\'), path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))) l.Add(new(name ?? NameOf(path), path, note, folder)); } string? Of(string p) => Path.GetDirectoryName(p.TrimEnd('\\')) is { } d ? NameOf(d) : null;
        try
        {
            s = Environment.ExpandEnvironmentVariables(s.TrimStart('"', ' ')).Replace('/', '\\'); if (s == "") { foreach (var p in Went.Latest(9)) if (!string.Equals(p, here.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) Add(p, null, Of(p)); return l; } if (s.Length == 2 && s[1] == ':') s += "\\";
            int cut = s.LastIndexOf('\\'); string dir = cut < 0 ? here : s[..(cut + 1)], part = s[(cut + 1)..]; if (cut < 0) { foreach (var k in Known) if (Begins(k.name, part)) Add(k.path, k.name); foreach (var d in Discs.All) if (Begins(d.Path, part) || Begins(d.Name, part)) Add(d.Path, d.Name); }
            if (dir != "" && !dir.StartsWith("::")) { if (!Path.IsPathFullyQualified(dir)) dir = Path.Combine(here, dir); var o = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = part.StartsWith('.') || part.StartsWith("App", StringComparison.OrdinalIgnoreCase) ? 0 : Ends.Unseen }; foreach (var d in Sorted(new DirectoryInfo(dir).EnumerateDirectories("*", o).Where(d => Begins(d.Name, part)).Take(400)).Take(40)) Add(Path.Combine(dir, d.Name), d.Name); if (part != "" && l.Count < 8) foreach (var f in Directory.EnumerateFiles(dir, "*", o).Where(f => Begins(Path.GetFileName(f), part)).Take(8)) Add(f, Path.GetFileName(f), null, false); }
            if (cut < 0) foreach (var p in Went.Most(40)) if (l.Count < 12 && letters.IndexOf(Path.GetFileName(p), part, Loose) >= 0) Add(p, null, Of(p));
        }
        catch (Exception) { } return l;
    }
    /// <summary>The places beside this one: what else lies in the folder it lies in.</summary>
    async void Beside(FrameworkElement by, string parent, string here)
    {
        int mine = ++asked; var l = await Task.Run(() => { try { if (Box.Of(parent) is { } box) return box.Folders(parent).OrderBy(Path.GetFileName, Comparer<string?>.Create((a, b) => Shell.Compare(a!, b!))).Select(d => new Drop.Item(NameOf(d), d, null, true, string.Equals(d, here.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))).ToList(); return Sorted(new DirectoryInfo(parent).EnumerateDirectories("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = Ends.Unseen })).Select(d => d.FullName).Take(400).Select(d => new Drop.Item(NameOf(d), d, null, true, string.Equals(d, here.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))).ToList(); } catch { return new List<Drop.Item>(); } }); if (mine != asked) return; Unfold(by, l);
    }
    void Unfold(FrameworkElement by, List<Drop.Item> l) { if (!by.IsVisible && !NightHand) return; chose = i => Go(i.Path); drop.Show(l, by.TranslatePoint(new Point(-22, by.ActualHeight + 6), (UIElement)drop.Parent), 200, true); }
    /// <summary>The keys while such a list is open.</summary>
    bool DropKeys(K k) { if (!drop.Open || way.Visibility == Visibility.Visible) return false; if (k is K.Down or K.Up) drop.Step(k == K.Down ? 1 : -1); else if (k == K.Escape) drop.Close(); else if (k == K.Enter && drop.Now is { } n) { drop.Close(); chose?.Invoke(n); } else return false; return true; }

    /* ---- typing goes to the file ---- */
    static bool Jumps => Kept.Get("typejump", "1") == "1"; readonly DispatcherTimer typeRest = new() { Interval = TimeSpan.FromMilliseconds(1100) }; readonly TextBlock typeSay = Look.Say("", 20, null, FontWeights.SemiBold); Border typePill = null!; bool Typing => typeRest.IsEnabled;
    void Typed(Grid body) { typePill = new Border { Child = typeSay, CornerRadius = new CornerRadius(21), Height = 42, Padding = new Thickness(20, 0, 20, 2), Background = Look.Of("#F61F1F22"), BorderBrush = Look.Of("#22FFFFFF"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 78), Opacity = 0, IsHitTestVisible = false }; body.Children.Add(typePill); typeRest.Tick += (_, _) => { typeRest.Stop(); typed = ""; typePill.Go(OpacityProperty, 0, 240); }; Closed += (_, _) => typeRest.Stop(); }
    void Jump(string s)
    {
        if (drop.Open && way.Visibility != Visibility.Visible) { drop.Letter(s[0]); return; } if (away || files.All.Count == 0) return; bool again = typed.Length > 0 && typed.All(c => char.ToLower(c) == char.ToLower(s[0])); typed += s; typeRest.Stop(); typeRest.Start(); var a = files.All; int from = focus == null ? 0 : Math.Max(0, a.IndexOf(focus)); Thing? hit = null;
        Thing? Find(string q, int first) { for (int i = 0; i < a.Count; i++) { var t = a[(first + i) % a.Count]; if (Begins(t.Name, q)) return t; } return null; }
        /* the first letter goes on to the next such one, more letters stay on what fits them all; the same letter over and over walks through all that begin with it */ hit = Find(typed, typed.Length == 1 && focus != null ? from + 1 : from) ?? (again ? Find(s, from + 1) : null) ?? a.FirstOrDefault(t => letters.IndexOf(t.Name, typed, Loose) >= 0); typeSay.Text = again && hit != null && !Begins(hit.Name, typed) ? s : typed; typeSay.Foreground = hit == null ? Look.Faint : Look.Ink; typePill.Go(OpacityProperty, 1, 90); if (hit != null) Choose(hit);
    }
    /** a folder one only passes through is not one gone to */ async void Later_(string path) { await Task.Delay(1800); if (now?.Path == path && root_.IsVisible) await Task.Run(() => Went.Note(path)); }
    void Choose(Thing t) { files.Chosen.Clear(); files.Chosen.Add(t); anchor = focus = t; Chose(); Reach(t); }
    /// <summary>Brings it into view, without a move where it is seen already.</summary>
    void Reach(Thing to) { double top = roll.VerticalOffset, v = roll.ViewportHeight; if (to.Box.Y < top + 10) Glide(to.Box.Y - 14, Math.Abs(to.Box.Y - top) < v * 2); else if (to.Box.Bottom > top + v - 80) Glide(to.Box.Bottom - v + 84, Math.Abs(to.Box.Bottom - top) < v * 3); }
}
