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
using System.Windows.Threading;
using K = System.Windows.Input.Key;

namespace Onyx;

/// <summary>A tab that was pulled out of its window, beside the pointer. No click ever lands on it.</summary>
sealed class Pulled : Window
{
    readonly IntPtr h; readonly int dx, dy;
    public Pulled(string name, double wide, Point held, double dpi)
    {
        var s = Look.Say(name, 12.5); s.Margin = new Thickness(14, 0, 14, 1); dx = (int)((held.X + 14) * dpi); dy = (int)((held.Y + 10) * dpi); WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; IsHitTestVisible = false; SizeToContent = SizeToContent.WidthAndHeight; Left = -9000; Top = 0;
        Content = new Border { Child = s, MinWidth = wide, Height = 34, Margin = new Thickness(14, 10, 14, 22), CornerRadius = new CornerRadius(17), Background = Look.Of("#FA2E2C33"), BorderBrush = Look.Edge, BorderThickness = new Thickness(1), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 18, ShadowDepth = 5, Direction = 270, Opacity = .45 } }; h = new WindowInteropHelper(this).EnsureHandle(); Native.SetWindowLong(h, -20, (IntPtr)(Native.GetWindowLong(h, -20).ToInt64() | 0x20 | 0x80 | 0x08000000)); Follow(); Show(); Follow();
    }
    public void Follow() { Native.GetCursorPos(out var p); Native.SetWindowPos(h, new IntPtr(-1), p.X - dx, p.Y - dy, 0, 0, 0x11); }
}

public sealed partial class Browser
{
    /* ---- they come back ---- */
    const string TabBook = "tabs.txt"; static bool KeepTabs => Kept.Get("keeptabs", "1") == "1"; static readonly HashSet<string> alive = new(); static readonly List<(string path, List<string> back, int at)> shut = new(); static bool ending; static DispatcherTimer? tabLater; readonly string id = DateTime.UtcNow.Ticks.ToString();
    /// <summary>The tabs that stood open when the computer was turned off or we were ended. A window that was closed by hand is closed.</summary>
    static (List<string> tabs, int at, string? twin)? LastTime()
    {
        var b = Kept.Book(TabBook); var old = b.Where(p => !alive.Contains(p.Key)).OrderBy(p => p.Key, StringComparer.Ordinal).ToList(); if (old.Count == 0) return null; foreach (var p in old) b.Remove(p.Key); Kept.Write(TabBook); if (!KeepTabs) return null;
        var all = new List<string>(); int at = 0; string? twin = null; foreach (var p in old) { var l = p.Value.Split('|'); if (l.Length < 3 || !int.TryParse(l[0], out var i)) continue; at = all.Count + Math.Clamp(i, 0, l.Length - 3); twin = l[1] == "-" ? null : l[1]; all.AddRange(l[2..]); } if (all.Count > 24) { all = all[^24..]; at = Math.Clamp(at, 0, 23); } return all.All(p => p == "") && twin == null ? null : (all, at, twin);
    }
    void KeepNow()
    {
        if (host != null || Spare || !KeepTabs) return; alive.Add(id); Kept.Book(TabBook)[id] = string.Join("|", new[] { tabs.IndexOf(now).ToString(), twin?.now.Path ?? "-" }.Concat(tabs.Select(t => t.Path))); if (tabLater == null) { tabLater = new() { Interval = TimeSpan.FromMilliseconds(900) }; tabLater.Tick += (_, _) => { tabLater!.Stop(); Kept.Write(TabBook); }; } tabLater.Stop(); tabLater.Start();
    }
    void KeepNot() { if (ending || host != null) return; if (Kept.Book(TabBook).Remove(id)) Kept.Write(TabBook); }
    /// <summary>What the window begins with.</summary>
    void Begin(string path)
    {
        if (path == "" && want == null && host == null && LastTime() is { } l) { foreach (var p in l.tabs) tabs.Add(new Tab { Path = p }); if (l.twin != null) { if (IsLoaded) Two(l.twin); else Loaded += (_, _) => Two(l.twin); } Pick(tabs[Math.Clamp(l.at, 0, tabs.Count - 1)]); return; } NewTab(path);
    }

    /* ---- the line of them ---- */
    public void NewTab(string path) { var t = new Tab { Path = path, New = true }; tabs.Add(t); Pick(t); }
    void Pick(Tab t) { if (now != null) now.Scroll = goal_; now = t; only = null; find.Text = ""; Tabs(); Read(false); }
    void CloseTab(Tab t) { int i = tabs.IndexOf(t); if (i < 0) return; shut.Add((t.Path, t.Back, i)); if (shut.Count > 30) shut.RemoveAt(0); Without(t, i); }
    void Without(Tab t, int i) { tabs.Remove(t); if (tabs.Count == 0) { Close(); return; } if (t == now) Pick(tabs[Math.Min(i, tabs.Count - 1)]); else Tabs(); }
    void Reopen() { if (shut.Count == 0) return; var (path, back_, at) = shut[^1]; shut.RemoveAt(shut.Count - 1); var t = new Tab { Path = path, New = true }; t.Back.AddRange(back_); tabs.Insert(Math.Min(at, tabs.Count), t); Pick(t); }
    void Tabs()
    {
        /* the window is called what it shows: so it stands in the bar, in its previews and under Alt+Tab */ if (host == null && NameOf(now.Path) is { Length: > 0 } called && Title != called) Title = called; KeepNow(); if (host == null && !lifted)
        {
            /* many of them grow narrower together; when even that is not enough they scroll, and the plus stays in reach */ double all = Math.Max(200, (ActualWidth > 0 ? ActualWidth : Width) - Flank - 20 - 130 - 60), each = Math.Clamp(all / tabs.Count - 52, 44, 150); tabRoll.MaxWidth = all; Border? shown = null; var twice = tabs.GroupBy(t => NameOf(t.Path)).Where(g => g.Select(t => t.Path).Distinct().Count() > 1).Select(g => g.Key).ToHashSet();
            tabRow.Children.Clear(); foreach (var t in tabs)
            {
                var g = new Grid { Margin = new Thickness(14, 0, 5, 0) }; g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); var name = NameOf(t.Path); var s = Look.Say(name, 12.5, t == now ? Look.Ink : Look.Quiet); /* two of one name are told apart by where they lie */ if (twice.Contains(name) && Path.GetDirectoryName(t.Path.TrimEnd('\\')) is { Length: > 0 } up) s.Inlines.Add(new System.Windows.Documents.Run("  " + NameOf(up)) { Foreground = Look.Faint }); s.MaxWidth = each; g.Children.Add(s); var x = Key("\uE8BB", () => CloseTab(t), 22, 22, 8, null, 11, Look.Quiet); x.Margin = new Thickness(7, 0, 0, 0); Grid.SetColumn(x, 1); g.Children.Add(x);
                var b = new Border { Height = 32, CornerRadius = new CornerRadius(16), Background = t == now ? Look.Chosen : Brushes.Transparent, Child = g, Margin = new Thickness(0, 0, 4, 0), RenderTransform = new TranslateTransform(), AllowDrop = true, ToolTip = t.Path.StartsWith("::") || t.Path == "" ? null : t.Path }; ToolTipService.SetInitialShowDelay(b, 900); b.MouseEnter += (_, _) => { if (t != now) b.Background = Look.Hover; }; b.MouseLeave += (_, _) => { if (t != now) b.Background = Brushes.Transparent; };
                b.MouseLeftButtonDown += (_, e) => { e.Handled = true; if (t != now) Pick(t); Hold(t, e); }; b.MouseUp += (_, e) => { if (e.ChangedButton == MouseButton.Middle) CloseTab(t); if (e.ChangedButton == MouseButton.Right) { e.Handled = true; TabMenu(t); } }; Land(b, t); WindowChrome.SetIsHitTestVisibleInChrome(b, true); tabRow.Children.Add(b); if (t == now) shown = b; if (t.New) { t.New = false; if (tabs.Count > 1) b.Go(OpacityProperty, 1, 260, 0); }
            }
            if (tabs.Count > 3) Dispatcher.BeginInvoke(() => { if (shown != null && tabRow.Children.Contains(shown) && held == null) shown.BringIntoView(); }, DispatcherPriority.Loaded);
        }
        back.Opacity = now.Back.Count > 0 ? 1 : .25; fore.Opacity = now.Fore.Count > 0 ? 1 : .25; upB.Opacity = now.Path != "" ? 1 : .25; Sidebar(); Crumbs();
    }
    void TabMenu(Tab t)
    {
        var m = new MenuModel(); m.Lines.Add(new() { Glyph = "\uE710", Text = Say.T("Nauja kortelė"), Keys = Say.T("Ctrl+T"), Do = () => NewTab("") }); m.Lines.Add(new() { Glyph = "\uE8C8", Text = Say.T("Dubliuoti"), Do = () => Beside_(t) }); if (tabs.Count > 1) m.Lines.Add(new() { Glyph = "\uE8A7", Text = Say.T("Perkelti į naują langą"), Do = () => Apart(t, null) }); m.Lines.Add(Entry.Gap);
        if (shut.Count > 0) m.Lines.Add(new() { Glyph = "\uE7A7", Text = Say.T("Grąžinti uždarytą"), Keys = Say.T("Ctrl+Shift+T"), Do = Reopen }); if (tabs.Count > 1) m.Lines.Add(new() { Text = Say.T("Uždaryti kitas"), Do = () => { foreach (var x in tabs.Where(x => x != t).ToArray()) { shut.Add((x.Path, x.Back, 99)); tabs.Remove(x); } if (now != t) Pick(t); else Tabs(); } }); m.Lines.Add(new() { Glyph = "\uE8BB", Text = Say.T("Uždaryti"), Keys = Say.T("Ctrl+W"), Do = () => CloseTab(t) }); Native.GetCursorPos(out var p); MenuWindow.Show(m, p);
    }
    void Beside_(Tab t) { var n = new Tab { Path = t.Path, New = true }; n.Back.AddRange(t.Back); tabs.Insert(tabs.IndexOf(t) + 1, n); Pick(n); }

    /* ---- files over a tab: it opens after a moment, and takes what is let go on it ---- */
    void Land(Border b, Tab t)
    {
        DispatcherTimer? soon = null; void Off() { soon?.Stop(); soon = null; b.Background = t == now ? Look.Chosen : Brushes.Transparent; }
        b.DragOver += (_, e) => { e.Handled = true; e.Effects = t.Path == "" || t.Path.StartsWith("::") ? DragDropEffects.None : Wants(e, t.Path); b.Background = Look.Press; if (soon == null && t != now) { soon = new() { Interval = TimeSpan.FromMilliseconds(650) }; soon.Tick += (_, _) => { Off(); if (tabs.Contains(t) && t != now) Pick(t); }; soon.Start(); } }; b.DragLeave += (_, _) => Off(); b.Drop += (_, e) => { e.Handled = true; Off(); if (t.Path != "" && !t.Path.StartsWith("::")) Into(e, t.Path); };
    }

    /* ---- carried along the line, out of it, and into another window ---- */
    Tab? held; Point heldFrom; double heldIn; (double x, double w)[] spots_ = []; int heldAt, heldTo; bool lifted; Pulled? pulled;
    void Holding() { tabRow.MouseMove += (_, e) => { if (held != null) Carry_(e.GetPosition(tabRow)); }; tabRow.MouseLeftButtonUp += (_, _) => { if (held != null) tabRow.ReleaseMouseCapture(); }; tabRow.LostMouseCapture += (_, _) => LetGo(); }
    void Hold(Tab t, MouseButtonEventArgs e) { held = t; heldFrom = e.GetPosition(tabRow); lifted = false; tabRow.CaptureMouse(); }
    void Lift_()
    {
        lifted = true; tabRow.UpdateLayout(); heldAt = heldTo = tabs.IndexOf(held!); spots_ = tabRow.Children.OfType<Border>().Select(b => (b.TranslatePoint(new Point(0, 0), tabRow).X, b.ActualWidth + 4)).ToArray(); heldIn = heldFrom.X - spots_[heldAt].x; var b = (Border)tabRow.Children[heldAt]; Panel.SetZIndex(b, 1); b.Background = Look.Of("#FF3A3741"); ToolTipService.SetIsEnabled(b, false);
    }
    static void Slide_(Border b, double x, double ms) { var t = (TranslateTransform)b.RenderTransform; if (ms <= 0) { t.BeginAnimation(TranslateTransform.XProperty, null); t.X = x; } else t.Go(TranslateTransform.XProperty, x, ms); }
    void Carry_(Point p)
    {
        if (!lifted) { if ((p - heldFrom).Length < 6) return; Lift_(); if (spots_.Length != tabs.Count) { held = null; return; } } var b = (Border)tabRow.Children[heldAt]; bool out_ = p.Y < -26 || p.Y > 62 || p.X < -60 || p.X > tabRoll.ActualWidth + tabRoll.HorizontalOffset + 120; double wide = spots_[heldAt].w;
        if (out_) { /* it hangs on the pointer, and the others close the gap */ if (pulled == null) { pulled = new Pulled(NameOf(held!.Path), wide - 4, new Point(heldIn, 17), VisualTreeHelper.GetDpi(this).DpiScaleX); b.Go(OpacityProperty, 0, 90); Aside_(tabs.Count); } pulled.Follow(); return; }
        if (pulled != null) { pulled.Close(); pulled = null; b.Go(OpacityProperty, 1, 90); heldTo = -1; } double last = spots_[^1].x + spots_[^1].w, x = Math.Clamp(p.X - heldIn, 0, Math.Max(0, last - wide)); Slide_(b, x - spots_[heldAt].x, 0);
        /* where its middle is, there it will stand */ double mid = x + wide / 2; int to = 0; for (int i = 0; i < spots_.Length; i++) if (i != heldAt && mid > spots_[i].x + spots_[i].w / 2) to++; if (to != heldTo) { heldTo = to; Aside_(to); }
        if (p.X - tabRoll.HorizontalOffset < 30) tabRoll.ScrollToHorizontalOffset(tabRoll.HorizontalOffset - 8); else if (p.X - tabRoll.HorizontalOffset > tabRoll.ActualWidth - 30) tabRoll.ScrollToHorizontalOffset(tabRoll.HorizontalOffset + 8);
    }
    /** the others make room at this place */ void Aside_(int to) { double w = spots_[heldAt].w; for (int i = 0; i < spots_.Length; i++) if (i != heldAt) Slide_((Border)tabRow.Children[i], i > heldAt && i <= to ? -w : i < heldAt && i >= to ? w : 0, 190); }
    void LetGo()
    {
        if (held is not { } t) return; held = null; if (!lifted) return; lifted = false; if (pulled != null) { pulled.Close(); pulled = null; Native.GetCursorPos(out var p); if (Application.Current.Windows.OfType<Browser>().FirstOrDefault(w => w != this && w.host == null && w.TabsAt(p)) is { } there) { there.Take(t, p); Gone_(t); } else if (tabs.Count > 1) Apart(t, p); else Tabs(); return; }
        int to = Math.Clamp(heldTo, 0, tabs.Count - 1); double end = to == heldAt ? 0 : to > heldAt ? spots_[to].x + spots_[to].w - spots_[heldAt].w - spots_[heldAt].x : spots_[to].x - spots_[heldAt].x; Slide_((Border)tabRow.Children[heldAt], end, 150); if (to == heldAt) { Later_(170, () => { if (held == null) Tabs(); }); return; } tabs.Remove(t); tabs.Insert(to, t); Later_(170, () => { if (held == null) Tabs(); });
    }
    void Later_(int ms, Action a) { if (Look.Still) { a(); return; } var c = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; c.Tick += (_, _) => { c.Stop(); if (shown.ContainsKey(me)) a(); }; c.Start(); }
    /** it went to another window: here it is no more, and it does not count as closed */ void Gone_(Tab t) { int i = tabs.IndexOf(t); if (i >= 0) Without(t, i); }
    bool TabsAt(POINT p) { try { if (!IsVisible || WindowState == WindowState.Minimized) return false; var at = PointFromScreen(new Point(p.X, p.Y)); return at.Y is >= 0 and <= 56 && at.X >= 232 && at.X <= ActualWidth - 140; } catch (InvalidOperationException) { return false; } }
    void Take(Tab t, POINT p) { double x = tabRow.PointFromScreen(new Point(p.X, p.Y)).X; int at = tabRow.Children.OfType<Border>().Count(b => b.TranslatePoint(new Point(b.ActualWidth / 2, 0), tabRow).X < x); t.New = true; tabs.Insert(Math.Min(at, tabs.Count), t); Pick(t); Activate(); }
    /// <summary>A tab becomes a window of its own, where it was let go.</summary>
    void Apart(Tab t, POINT? p)
    {
        var b = new Browser(t.Path) { WindowState = WindowState.Normal, Width = RestoreBounds.Width is > 100 and < 5000 and var w ? w : Width, Height = RestoreBounds.Height is > 100 and < 5000 and var h ? h : Height }; b.now.Back.AddRange(t.Back); b.now.Fore.AddRange(t.Fore); b.now.Scroll = t == now ? goal_ : t.Scroll; if (p != null) b.WindowStartupLocation = WindowStartupLocation.Manual; b.Show(); if (p is { } at) { double k = Displays.At(at).Scale; Native.SetWindowPos(new WindowInteropHelper(b).Handle, IntPtr.Zero, at.X - (int)(320 * k), at.Y - (int)(26 * k), 0, 0, 0x15); } b.Tabs(); b.Activate(); Gone_(t);
    }
    /// <summary>The keys that are the window's own, whichever side the hand is in; true = it was one of them.</summary>
    bool WindowKeys(K k, Browser at)
    {
        var mods = Keyboard.Modifiers; bool ctrl = mods == ModifierKeys.Control; if (k == K.F6 && mods == ModifierKeys.None) { Switch(); return true; } if (ctrl && k == K.N) { App.Browse(at.now.Path); return true; } if (ctrl && k == K.T) { NewTab(""); Touched(false); Focus_(); return true; } if (ctrl && k == K.W) { if (at != this) One(); else CloseTab(now); return true; } if ((ctrl || mods == (ModifierKeys.Control | ModifierKeys.Shift)) && k == K.Tab) { Pick(tabs[(tabs.IndexOf(now) + (ctrl ? 1 : tabs.Count - 1)) % tabs.Count]); return true; }
        if (mods == (ModifierKeys.Control | ModifierKeys.Shift) && k == K.T) { Reopen(); return true; } if (mods == ModifierKeys.Control && k is >= K.D1 and <= K.D9) { int i = k == K.D9 ? tabs.Count - 1 : k - K.D1; if (i < tabs.Count && tabs[i] != now) Pick(tabs[i]); return true; } return false;
    }
}
