using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using K = System.Windows.Input.Key;

namespace Onyx;

/// <summary>The name a file is about to get, as it is shown under it while it is being thought of.</summary>
public sealed class Coming { /** with its ending */ public string Real = "", /** as it is written under the file */ Shown = ""; /** the letters that change; gone = they fall out */ public List<(int at, int n, bool gone)>? Marks; /** two would have it, or somebody has it already */ public bool Bad; /** nothing changes */ public bool Same; }

/// <summary>Many names at once: what is typed here is seen at once under the files themselves.</summary>
sealed class Namer : Border
{
    enum Way { Name, Swap, Letters }
    static string Own => "‹" + Say.T("vardas") + "›"; static string Day => "‹" + Say.T("data") + "›"; static readonly char[] never = Path.GetInvalidFileNameChars(); static readonly Regex parts = new("(‹[^‹›]*›)");
    readonly TextBox name = new(), seek = new(), put = new(); readonly Grid field = new() { Height = 46, Margin = new Thickness(4, 8, 4, 6) }; readonly StackPanel ways = new() { Orientation = Orientation.Horizontal }, chips = new() { Orientation = Orientation.Horizontal }; readonly TextBlock wrong = Look.Say("", 12.5, Look.Danger); readonly Border go; Way way; int letters = 0; bool exact, busy; Dictionary<string, DateTime>? days; bool asking;
    public const double High = 164; public readonly HashSet<string> Paths; /** what is shown now, in its order */ public Func<List<Thing>> Here = () => []; /** paths in the folder that stay */ public Func<IEnumerable<string>> Others = () => []; public Action Seen = () => { }; public Action<List<(Thing t, Coming c)>> Give = _ => { }; public Action Leave = () => { }; public bool Busy => busy;
    public Namer(IEnumerable<string> paths)
    {
        Paths = new(paths, StringComparer.OrdinalIgnoreCase); CornerRadius = new CornerRadius(26); Background = Look.Of("#F81F1F22"); BorderBrush = Look.Of("#22FFFFFF"); BorderThickness = new Thickness(1); HorizontalAlignment = HorizontalAlignment.Center; VerticalAlignment = VerticalAlignment.Bottom; Margin = new Thickness(0, 0, 0, 20); Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 30, ShadowDepth = 8, Direction = 270, Opacity = .5 }; WindowChrome.SetIsHitTestVisibleInChrome(this, true); MouseLeftButtonDown += (_, e) => e.Handled = true; MouseRightButtonUp += (_, e) => e.Handled = true; MouseWheel += (_, e) => e.Handled = false;
        foreach (var b in new[] { name, seek, put }) { Browser.Plain(b, 20); b.FontFamily = Look.Title; b.TextChanged += (_, _) => { if (b != seek && b.Text.IndexOfAny(never) >= 0) { /* a sign no name may have is not taken */ int at = b.CaretIndex; var t = string.Concat(b.Text.Where(c => !never.Contains(c))); at = Math.Max(0, at - (b.Text.Length - t.Length)); b.Text = t; b.CaretIndex = Math.Min(at, t.Length); return; } Reckon(); }; }
        name.PreviewKeyDown += (_, e) => { /* what stands for something goes as one */ if (e.Key != K.Back || name.SelectionLength > 0 || Keyboard.Modifiers != ModifierKeys.None) return; int i = name.CaretIndex; if (i < 2 || name.Text[i - 1] != '›') return; int a = name.Text.LastIndexOf('‹', i - 1); if (a < 0) return; name.Select(a, i - a); name.SelectedText = ""; e.Handled = true; };
        go = Quiet.Button(Say.T("Pervadinti"), Do, true); var close = Browser.Key("\uE8BB", () => Leave(), 34, 34, 10, null, 17, Look.Quiet); close.HorizontalAlignment = HorizontalAlignment.Right; var top = new Grid { Height = 34 }; ways.HorizontalAlignment = HorizontalAlignment.Left; top.Children.Add(new Border { Child = ways, Background = Look.Hover, CornerRadius = new CornerRadius(17), Padding = new Thickness(2), HorizontalAlignment = HorizontalAlignment.Left }); top.Children.Add(close);
        var foot = new DockPanel { Height = 36, LastChildFill = true }; DockPanel.SetDock(go, Dock.Right); DockPanel.SetDock(wrong, Dock.Right); wrong.Margin = new Thickness(10, 0, 6, 0); foot.Children.Add(go); foot.Children.Add(wrong); foot.Children.Add(new ScrollViewer { Content = chips, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, VerticalAlignment = VerticalAlignment.Center });
        var all = new StackPanel { Margin = new Thickness(16, 13, 16, 13) }; all.Children.Add(top); all.Children.Add(field); all.Children.Add(foot); Child = all; Turn(Way.Name);
    }
    /// <summary>The line of buttons grows into this; what is in it lies still while it grows.</summary>
    public void Grow(double from, double wide)
    {
        var all = (FrameworkElement)Child; all.Width = wide - 34; ClipToBounds = false; if (Look.Still) { Width = wide; Height = High; return; } this.Go(WidthProperty, wide, 300, Math.Min(from, wide)); this.Go(HeightProperty, High, 300, 46); all.Go(OpacityProperty, 1, 340, 0); this.Go(OpacityProperty, 1, 120, 0);
    }
    public void Room(double wide) { ((FrameworkElement)Child).Width = wide - 34; BeginAnimation(WidthProperty, null); Width = wide; }
    public void Ready() { var b = way == Way.Swap ? seek : name; b.Focus(); b.SelectAll(); }
    void Turn(Way w)
    {
        way = w; ways.Children.Clear(); foreach (var (v, text) in new[] { (Way.Name, Say.T("Naujas vardas")), (Way.Swap, Say.T("Keisti dalį")), (Way.Letters, Say.T("Raidės")) }) { bool on = v == w; var k = Browser.Key("", () => { if (v != way) Turn(v); }, double.NaN, 30, 13, on ? Look.Press : Look.Hover, 15); k.Child = Look.Say(text, 12.5, on ? Look.Ink : Look.Quiet, on ? FontWeights.SemiBold : null); k.Padding = new Thickness(14, 0, 14, 1); if (on) { k.Background = Look.Press; k.MouseLeave += (_, _) => k.Background = Look.Press; } ways.Children.Add(k); }
        field.Children.Clear(); field.ColumnDefinitions.Clear(); chips.Children.Clear();
        void Box(TextBox b, int col, string empty) { var g = new Grid(); var say = Look.Say(empty, 20, Look.Faint); say.IsHitTestVisible = false; say.Margin = new Thickness(2, 0, 0, 0); void Set() => say.Visibility = b.Text == "" ? Visibility.Visible : Visibility.Collapsed; Set(); b.TextChanged += (_, _) => Set(); if (b.Parent is Grid old) old.Children.Clear(); g.Children.Add(say); g.Children.Add(b); g.Background = Brushes.Transparent; g.Cursor = Cursors.IBeam; g.MouseLeftButtonDown += (_, _) => b.Focus(); Grid.SetColumn(g, col); field.Children.Add(g); }
        Border Chip(string glyph, string text, Action a, bool on = false) { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(11, 0, 13, 0) }; var i = Look.Icon(glyph, 11, on ? Look.Of(Look.Accent) : Look.Quiet); i.Margin = new Thickness(0, 0, 7, 0); s.Children.Add(i); s.Children.Add(Look.Say(text, 12.5, on ? Look.Ink : Look.Of("#C9F4F4F5"))); var fill = on ? Look.Press : Look.Hover; var b = Browser.Key("", a, double.NaN, 30, 12, Look.Press, 15); b.Child = s; b.Background = fill; b.MouseLeave += (_, _) => b.Background = fill; b.Margin = new Thickness(0, 0, 6, 0); chips.Children.Add(b); return b; }
        if (w == Way.Name) { Box(name, 0, Say.T("Naujas vardas")); Chip("\uE710", Say.T("Senas vardas"), () => Put(Own)); Chip("\uE710", Say.T("Numeris"), () => Put("‹1›")); Chip("\uE710", Say.T("Data"), () => Put(Day)); }
        else if (w == Way.Swap) { field.ColumnDefinitions.Add(new()); field.ColumnDefinitions.Add(new() { Width = new GridLength(48) }); field.ColumnDefinitions.Add(new()); Box(seek, 0, Say.T("Ieškoti")); var arrow = Look.Icon("\uE72A", 14, Look.Faint); Grid.SetColumn(arrow, 1); field.Children.Add(arrow); Box(put, 2, Say.T("Keisti į")); Chip("\uE8E9", Say.T("Skirti didžiąsias raides"), () => { exact = !exact; Turn(Way.Swap); }, exact); }
        else { var row = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(-8, 0, 0, 0) }; string[] l = [Say.T("mažosios raidės"), Say.T("DIDŽIOSIOS RAIDĖS"), Say.T("Kiekvienas Žodis"), Say.T("Pirma raidė")]; for (int i = 0; i < l.Length; i++) { int n = i; bool on = n == letters; var k = Browser.Key("", () => { letters = n; Turn(Way.Letters); }, double.NaN, 34, 15, on ? Look.Press : Look.Hover, 17); k.Child = Look.Say(l[n], 15, on ? Look.Ink : Look.Quiet, on ? FontWeights.SemiBold : null); k.Padding = new Thickness(14, 0, 14, 1); k.Margin = new Thickness(0, 0, 4, 0); if (on) { k.Background = Look.Press; k.MouseLeave += (_, _) => k.Background = Look.Press; } row.Children.Add(k); } field.Children.Add(row); }
        Reckon(); if (IsLoaded) Dispatcher.BeginInvoke(() => { if (way != Way.Letters) Ready(); else { Focusable = true; FocusVisualStyle = null; Focus(); } }, DispatcherPriority.Input);
    }
    /** a word that stands for something else in every name */ void Put(string s) { int at = name.SelectionStart; string before = name.Text[..at]; if (before != "" && !before.EndsWith(' ') && s != Own) s = " " + s; name.SelectedText = s; name.SelectionLength = 0; name.CaretIndex = at + s.Length; name.Focus(); }
    static (string stem, string end) Cut(Thing t) { var f = Path.GetFileName(t.Path.TrimEnd('\\')); var e = t.Folder ? "" : Path.GetExtension(f); if (e.Length == f.Length) e = ""; return (f[..^e.Length], e); }
    static readonly HashSet<string> taken = new("CON PRN AUX NUL COM1 COM2 COM3 COM4 COM5 COM6 COM7 COM8 COM9 LPT1 LPT2 LPT3 LPT4 LPT5 LPT6 LPT7 LPT8 LPT9".Split(' '), StringComparer.OrdinalIgnoreCase);
    /// <summary>All the names anew: a few thousandths of a second for thousands of files, so it is done with every letter.</summary>
    public void Reckon()
    {
        if (busy) return; var l = Here(); if (l.Count == 0) return; var new_ = new List<(Thing t, string stem, string end, string to, List<(int, int, bool)>? marks)>(l.Count); var info = Say.Culture.TextInfo;
        if (way == Way.Name)
        {
            var p = parts.Split(name.Text.TrimStart()).Where(x => x != "").ToList(); bool Number(string x) => x.Length > 2 && x[0] == '‹' && x[^1] == '›' && x[1..^1].All(char.IsAsciiDigit) && x.Length < 12; if (p.Count > 0 && l.Count > 1 && !p.Contains(Own) && !p.Any(Number)) { /* one name for all of them: they are told apart by numbers */ p[^1] = p[^1].TrimEnd() + " "; p.Add("‹1›"); } if (p.Contains(Day) && days == null) Days(l);
            var nth = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); foreach (var t in l) { var (stem, end) = Cut(t); if (p.Count == 0) { new_.Add((t, stem, end, stem, null)); continue; } /* a photo and its raw file keep one number */ var key = t.Folder ? "\\" + stem : stem; if (!nth.TryGetValue(key, out var n)) nth[key] = n = nth.Count; new_.Add((t, stem, end, n.ToString(), null)); }
            if (p.Count > 0) for (int i = 0; i < new_.Count; i++) { var (t, stem, end, at, _) = new_[i]; int n = int.Parse(at); var s = new StringBuilder(); foreach (var x in p) if (x == Own) s.Append(stem); else if (x == Day) s.Append((days?.GetValueOrDefault(t.Path) is { Year: > 1 } d ? d : Early(t)).ToString("yyyy-MM-dd")); else if (Number(x)) { var digits = x[1..^1]; long first = long.Parse(digits); s.Append((first + n).ToString(new string('0', Math.Max(digits.Length, (first + nth.Count - 1).ToString().Length)))); } else s.Append(x); new_[i] = (t, stem, end, s.ToString(), null); }
        }
        else if (way == Way.Swap)
        {
            var q = seek.Text; var how = exact ? StringComparison.Ordinal : StringComparison.CurrentCultureIgnoreCase; foreach (var t in l) { var (stem, end) = Cut(t); if (q == "") { new_.Add((t, stem, end, stem, null)); continue; } List<(int, int, bool)>? marks = null; var s = new StringBuilder(); int i = 0; while (i < stem.Length) { int j = stem.IndexOf(q, i, how); if (j < 0) break; s.Append(stem, i, j - i); (marks ??= new()).Add((s.Length, put.Text == "" ? q.Length : put.Text.Length, put.Text == "")); /* what falls out is still seen, struck through */ s.Append(put.Text == "" ? new string('\u0001', 1) + stem.Substring(j, Math.Min(q.Length, stem.Length - j)) + '\u0002' : put.Text); i = j + q.Length; } if (i < stem.Length) s.Append(stem, i, stem.Length - i); new_.Add((t, stem, end, s.ToString(), marks)); }
        }
        else foreach (var t in l) { var (stem, end) = Cut(t); new_.Add((t, stem, end, letters switch { 0 => info.ToLower(stem), 1 => info.ToUpper(stem), 2 => Words(info, stem), _ => First(info, stem) }, null)); }
        var names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase); foreach (var o in Others()) names[o] = 2; var made = new List<(Thing t, Coming c)>(new_.Count);
        foreach (var (t, stem, end, to, marks) in new_)
        {
            var real = to; var shown = to; var m = marks; if (to.Contains('\u0001')) { real = Regex.Replace(to, "\u0001[^\u0002]*\u0002", ""); shown = to.Replace("\u0001", "").Replace("\u0002", ""); /* the signs round it are not there any more */ m = marks!.Select((x, i) => (x.Item1 - i * 2, x.Item2, x.Item3)).ToList(); }
            real = real.Trim(); if (end == "") real = real.TrimEnd('.', ' '); bool hidden = end != "" && !t.Name.EndsWith(end, StringComparison.OrdinalIgnoreCase); var c = new Coming { Real = real + end, Shown = shown + (hidden ? "" : end), Marks = m, Same = real == stem, Bad = real == "" || real.Length + end.Length > 250 || taken.Contains(real) }; var full = Full(t, c); names[full] = names.GetValueOrDefault(full) + 1; made.Add((t, c));
        }
        int bad = 0, work = 0; foreach (var (t, c) in made) { if (!c.Bad && !c.Same && names[Full(t, c)] > 1) c.Bad = true; if (c.Bad) bad++; if (!c.Same) work++; } /* while nothing is written yet, they look as they always do */ foreach (var (t, c) in made) t.Next = work == 0 && bad == 0 ? null : c; now = made; count = work; wrong.Text = bad > 0 ? Say.N(bad, "{0} vardas netinka|{0} vardai netinka|{0} vardų netinka") : ""; Say_(Say.T("Pervadinti") + (work > 0 ? "  " + work.ToString("N0", Say.Culture) : "")); bool can = work > 0 && bad == 0; go.Opacity = can ? 1 : .35; go.IsHitTestVisible = can; Seen();
    }
    /** where it will lie: found by a search, they lie in several folders */ public static string Full(Thing t, Coming c) => Path.Combine(Path.GetDirectoryName(t.Path) ?? "", c.Real); List<(Thing t, Coming c)> now = new(); int count; void Say_(string s) => ((TextBlock)go.Child).Text = s;
    static string Words(System.Globalization.TextInfo info, string s) { var c = info.ToLower(s).ToCharArray(); for (int i = 0; i < c.Length; i++) if (i == 0 || c[i - 1] is ' ' or '-' or '_' or '(' or '.' or '[') c[i] = info.ToUpper(c[i]); return new string(c); }
    static string First(System.Globalization.TextInfo info, string s) { s = info.ToLower(s); for (int i = 0; i < s.Length; i++) if (char.IsLetter(s[i])) return s[..i] + info.ToUpper(s[i]) + s[(i + 1)..]; return s; }
    /* a file that was copied is younger than its own change */ static DateTime Early(Thing t) => t.Made.Year > 1601 && t.Made < t.When ? t.Made : t.When;
    /// <summary>When the photos were taken, looked up aside; until then the day of the file stands there.</summary>
    void Days(List<Thing> l) { if (asking) return; asking = true; var ask = l.Where(t => t.Photo && !t.Cloud).Select(t => t.Path).ToList(); Task.Run(() => { var d = new System.Collections.Concurrent.ConcurrentDictionary<string, DateTime>(); Parallel.ForEach(ask, new ParallelOptions { MaxDegreeOfParallelism = 4 }, p => { if (Taken(p) is { } x) d[p] = x; }); return new Dictionary<string, DateTime>(d); }).ContinueWith(t => Dispatcher.BeginInvoke(() => { days = t.IsCompletedSuccessfully ? t.Result : new(); Reckon(); })); }
    static DateTime? Taken(string p) { try { using var s = File.OpenRead(p); var m = BitmapFrame.Create(s, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Metadata as BitmapMetadata; if (m?.GetQuery("System.Photo.DateTaken") is System.Runtime.InteropServices.ComTypes.FILETIME f) { var t = DateTime.FromFileTime(((long)f.dwHighDateTime << 32) | (uint)f.dwLowDateTime); return t.Year > 1900 ? t : null; } } catch { } return null; }
    public void Do() { if (busy || !go.IsHitTestVisible) return; busy = true; field.IsEnabled = false; Give(now.Where(x => !x.c.Same).ToList()); }
    /** how many are done already */ public void Far(int n) { if (busy) Say_($"{n.ToString("N0", Say.Culture)} / {count.ToString("N0", Say.Culture)}"); }
    /// <summary>Some could not get their name: only they stay here.</summary>
    public void Left(IReadOnlyCollection<string> paths) { busy = false; field.IsEnabled = true; Paths.Clear(); foreach (var p in paths) Paths.Add(p); }
    public void Missed(int n) => wrong.Text = Say.F("{0} nepavyko", n);
    /** for a test */ internal void Hand(int w, string a, string b = "") { Turn((Way)w); if (w == 0) name.Text = a; else if (w == 1) { seek.Text = a; put.Text = b; } else { letters = int.Parse(a); Turn(Way.Letters); } }
}

public static partial class Carry
{
    /// <summary>Gives many names at once. Names that wait for each other are given in the order in which they come free; a ring of them goes over a passing name.</summary>
    public static (List<(string was, string now)> done, List<string> missed) Rename(IReadOnlyList<(string from, string to)> l, Action<int>? far = null, bool remember = true)
    {
        var done = new List<(string was, string now)>(); var missed = new List<string>(); var ask = new List<(string from, string to)>(); var left = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var (f, t) in l) if (Fixed.Is(f)) missed.Add(f); else left[f] = t; var wait = left.Where(p => !string.Equals(p.Key, p.Value, StringComparison.OrdinalIgnoreCase) && left.ContainsKey(p.Value)).GroupBy(p => p.Value, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Key, StringComparer.OrdinalIgnoreCase); long told = 0;
        bool Move(string f, string t) { if (Directory.Exists(f)) Directory.Move(f, t); else File.Move(f, t); return true; }
        void One(string f) { /* the one that waited for this name is next */ string? at = f; while (at != null) { var from = at; at = null; if (!left.Remove(from, out var to)) return; try { Move(from, to); done.Add((from, to)); at = wait.GetValueOrDefault(from); } catch (Exception x) when (x is UnauthorizedAccessException || x.HResult == unchecked((int)0x80070005)) { ask.Add((from, to)); } catch (Exception x) { App.Note(x); missed.Add(from); } if (far != null && Environment.TickCount64 - told > 90) { told = Environment.TickCount64; far(done.Count); } } }
        foreach (var f in left.Where(p => !wait.ContainsValue(p.Key)).Select(p => p.Key).ToArray()) One(f);
        while (left.Count > 0) { var (from, to) = left.First(); if (!wait.TryGetValue(from, out var next) || !left.ContainsKey(next)) { One(from); continue; } var pass = Path.Combine(Path.GetDirectoryName(from)!, "~" + Guid.NewGuid().ToString("N")[..8] + Path.GetExtension(from)); try { Move(from, pass); } catch (Exception x) { left.Remove(from); if (x is UnauthorizedAccessException) ask.Add((from, to)); else { App.Note(x); missed.Add(from); } continue; } left.Remove(from); One(next); try { Move(pass, to); done.Add((from, to)); } catch (Exception x) { App.Note(x); try { Move(pass, from); } catch (Exception y) { App.Note(y); } missed.Add(from); } }
        /* where only an administrator may do it, Windows asks once for all of them */ if (ask.Count > 0) { try { Run(Undoable | Raise, ask.Select(a => a.from).ToList(), IntPtr.Zero, o => { foreach (var (f, t) in ask) { try { o.RenameItem(Shell.Item(f), Path.GetFileName(t), IntPtr.Zero); } catch (Exception x) { App.Note(x); } } }); } catch (Exception x) { App.Note(x); } foreach (var (f, t) in ask) if (There(t) && !There(f)) done.Add((f, t)); else missed.Add(f); }
        if (remember && done.Count > 0) Remember(new(What.Named, done, [])); /* what was chosen for a folder, or a place on the desktop, goes with the name */ var desk = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); foreach (var (f, t) in done) if (Directory.Exists(t) || string.Equals(Path.GetDirectoryName(t), desk, StringComparison.OrdinalIgnoreCase)) Kept.Moved(f, t); Told(); return (done, missed);
    }
}

public sealed partial class Browser
{
    Namer? namer; Grid ground_ = null!; List<string> chosenThen = new(), given_ = new(); static bool Many => Kept.Get("manynames", "1") == "1";
    /// <summary>Only the chosen ones stay in sight, and the line of buttons under them grows into the place where their names are thought of.</summary>
    void NameThem()
    {
        var l = files.Chosen.Where(t => !t.Fixed).Select(t => t.Path).ToList(); if (namer != null || l.Count < 2) return; if (stage.On) Look_(false); double from = bar.ActualWidth, was = goal_; var n = namer = new Namer(l) { Here = () => files.All, Others = () => whole.Where(t => namer?.Paths.Contains(t.Path) != true).Select(t => t.Path), Leave = () => NamesOver(given_.Count > 0 ? given_.ToList() : null), Give = Named_ }; n.Seen = () => { foreach (var v in files.Alive) v.InvalidateVisual(); }; chosenThen = l; given_.Clear(); now.Spots["\0"] = was;
        files.Tall = true; files.Below = Namer.High + 50; Quiet_(true); Show_(true); files.Chosen.Clear(); anchor = null; Chose(); if (rolling) { rolling = false; System.Windows.Media.CompositionTarget.Rendering -= Roll; } roll.ScrollToVerticalOffset(goal = 0); files.Go(OpacityProperty, 1, 220, 0); ground_.Children.Add(n); n.Grow(Math.Max(120, from), NameWide()); n.Reckon(); Dispatcher.BeginInvoke(n.Ready, DispatcherPriority.Input);
    }
    double NameWide() => Math.Clamp(ground_.ActualWidth - 48, 330, 680);
    /** the line above the files has nothing to do meanwhile */ void Quiet_(bool on) { var strip = (FrameworkElement)tools.Parent; strip.IsHitTestVisible = !on; strip.Go(OpacityProperty, on ? .3 : 1, 200); sizer.IsHitTestVisible = !on; }
    /// <summary>Everything is as it was, with the new names or without them.</summary>
    void NamesOver(List<string>? made)
    {
        if (namer is not { } n) return; namer = null; files.Tall = false; files.Below = 84; Quiet_(false); foreach (var t in whole) t.Next = null; foreach (var t in files.All) t.Next = null; void Gone() => ground_.Children.Remove(n); n.IsHitTestVisible = false; if (Look.Still) Gone(); else { var a = new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromMilliseconds(150)); a.Completed += (_, _) => Gone(); n.BeginAnimation(OpacityProperty, a); } if (away) return;
        var keep = (made ?? chosenThen).ToHashSet(StringComparer.OrdinalIgnoreCase); Show_(true); files.Chosen = files.All.Where(t => keep.Contains(t.Path)).ToHashSet(); anchor = focus = files.All.FirstOrDefault(files.Chosen.Contains); foreach (var v in files.Alive) v.InvalidateVisual(); Chose(); roll.UpdateLayout(); double at = now.Spots.GetValueOrDefault("\0"); now.Spots.Remove("\0"); roll.ScrollToVerticalOffset(goal = at); if (made != null && focus != null) { Reach(focus); roll.ScrollToVerticalOffset(goal); if (rolling) { rolling = false; System.Windows.Media.CompositionTarget.Rendering -= Roll; } } files.Go(OpacityProperty, 1, 220, .2); Focus_(); if (made != null) Read(true);
    }
    async void Named_(List<(Thing t, Coming c)> l)
    {
        if (namer is not { } n) return; var ask = l.Select(x => (x.t.Path, Namer.Full(x.t, x.c))).ToList(); List<(string was, string now)> done; List<string> missed; try { (done, missed) = await Side.Ask(() => Carry.Rename(ask, i => Dispatcher.BeginInvoke(() => n.Far(i)))); } catch (Exception x) { App.Note(x); done = new(); missed = ask.Select(a => a.Path).ToList(); }
        var new_ = done.ToDictionary(d => d.was, d => d.now, StringComparer.OrdinalIgnoreCase); /* the same things under their new names: their pictures stay */ foreach (var (t, _) in l) if (new_.TryGetValue(t.Path, out var to)) { t.Path = to; t.Name = t.Folder ? Path.GetFileName(to) : Ends.Name(Path.GetFileName(to)); t.Next = null; } if (namer != n) return; given_.AddRange(done.Select(d => d.now));
        if (missed.Count == 0) { NamesOver(given_.ToList()); return; } n.Left(missed); chosenThen = missed; Show_(true); n.Reckon(); n.Missed(missed.Count);
    }
}
