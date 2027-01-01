using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using K = System.Windows.Input.Key;

namespace Onyx;

public sealed partial class Picker
{
    /* ---- it comes and goes ---- */
    bool folderCame, typesCame, moved, firstLook; string[] was = [];
    void Begin(Asked a, bool anew = false)
    {
        ready = false; asked = a; clock.Restart(); given = guessed = touched = wasSeen = folderCame = moved = media = some = false; /* everything that lies there is shown; the types of the program are one press away. For saving they say what will be written */ any = a.Wish == Wish.Open; firstLook = true; wish = a.Wish; typesCame = wish == Wish.Folder; exe = a.Exe; key = $"{Path.GetFileName(exe).ToLowerInvariant()}|{wish}"; if (!anew) { a.Learnt += w => { if (asked == a) Learnt(w); }; a.Over += () => Ended(a); }
        basket.Clear(); back.Clear(); spots.Clear(); lit = cursor = anchor = null; here = label = ""; whole = new(); many = false; sieve = new Sieve(exe, ""); by = Kept.Get("pick.by", "date"); down = Kept.Get("pick.down") == "1"; find.Text = name.Text = none.Text = ""; ask.Visibility = Visibility.Collapsed; askB.Child = null; answer = null; told.Visibility = Visibility.Collapsed; extras.Children.Clear(); extras.Visibility = Visibility.Collapsed; Way(false); files.Put(new()); crumbs.Children.Clear();
        var d = Kept.Book("picker.txt"); lock (d) was = d.GetValueOrDefault(key)?.Split('\t') ?? []; if (was.Length > 4) { many = was[2] == "1" && wish == Wish.Open; label = was[3]; sieve = new Sieve(exe, label); }
        field.BorderBrush = Brushes.Transparent; hint.Text = Say.T("Pavadinimas"); name.Visibility = wish == Wish.Folder ? Visibility.Collapsed : Visibility.Visible; hint.Visibility = name.Visibility; placeLine.Visibility = wish == Wish.Folder ? Visibility.Visible : Visibility.Collapsed; Sign(); Words(); Kinds_(); Sidebar(); Tools(); Sides();
        if (was.Length > 4 && was[0] != "" && wish != Wish.Save) { guessed = true; Open(was[0]); } else { patience.Interval = TimeSpan.FromMilliseconds(wish == Wish.Open ? 700 : 5000); patience.Start(); } Chose(); Appear();
    }
    static readonly Dictionary<string, BitmapSource?> signs = new(StringComparer.OrdinalIgnoreCase);
    void Sign() { sign.Source = null; var e = exe; if (e == "") return; if (signs.TryGetValue(e, out var b)) { sign.Source = b; return; } Aside.Do(() => { var i = Images.Thumb(e, 48, 1); Dispatcher.BeginInvoke(() => { signs[e] = i; if (exe == e) sign.Source = i; }); }); }
    void Words() { if (asked == null) return; title.Text = Usual(asked.Title); doT.Text = asked.Do != "" ? Usual(asked.Do) : Say.T(asked.Wish == Wish.Folder ? "Pasirinkti aplanką" : "Atidaryti"); noT.Text = Say.T("Atšaukti"); }
    [System.Runtime.InteropServices.DllImport("kernel32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern IntPtr LoadLibraryExW(string n, IntPtr zero, uint f); [System.Runtime.InteropServices.DllImport("user32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int LoadStringW(IntPtr m, uint id, char[] s, int n); static Dictionary<string, string>? usual;
    /// <summary>The words of Windows' own dialog are said in our language; what the program has written there stays as it is.</summary>
    static string Usual(string s)
    {
        if (usual == null) { usual = new(); try { var m = LoadLibraryExW("comdlg32.dll", IntPtr.Zero, 0x822); var b = new char[200]; if (m != IntPtr.Zero) foreach (var (id, w) in new[] { (370u, Say.T("Atidaryti")), (384u, Say.T("Atidaryti")), (369u, Say.T("Įrašyti")), (385u, Say.T("Įrašyti kaip")), (439u, Say.T("Pasirinkti aplanką")) }) { int n = LoadStringW(m, id, b, 200); if (n > 0) usual[Far.Plain(new string(b, 0, n))] = w; } } catch { } }
        return usual.GetValueOrDefault(s, s);
    }
    /// <summary>In the middle of the window that asked, on its screen and in the size of that screen.</summary>
    void Put()
    {
        var o = asked?.Owner is { } w && w != IntPtr.Zero ? Native.GetAncestor(w, 2) : IntPtr.Zero; RECT r = default; bool has = o != IntPtr.Zero && Far.IsWindowVisible(o) && !IsIconic(o) && GetWindowRect(o, out r) && r.R - r.L > 160; POINT mid; if (has) mid = new() { X = (r.L + r.R) / 2, Y = (r.T + r.B) / 2 }; else Native.GetCursorPos(out mid);
        var on = Displays.At(mid); var i = new Native.MonitorInfo { Monitor = on.Whole, Work = on.Free }; double k = on.Scale; if (!has) mid = new() { X = (i.Work.L + i.Work.R) / 2, Y = (i.Work.T + i.Work.B) / 2 };
        double ww = 1100, hh = 740; var kept = Kept.Get("pick.window").Split(','); if (kept.Length == 2 && int.TryParse(kept[0], out var kw) && int.TryParse(kept[1], out var kh)) { ww = kw; hh = kh; } int edge = (int)(12 * k), wide = Math.Min((int)(Math.Max(MinWidth, ww) * k), i.Work.R - i.Work.L - edge * 2), high = Math.Min((int)(Math.Max(MinHeight, hh) * k), i.Work.B - i.Work.T - edge * 2);
        int l = Math.Clamp(mid.X - wide / 2, i.Work.L + edge, i.Work.R - edge - wide), t = Math.Clamp(mid.Y - high / 2, i.Work.T + edge, i.Work.B - edge - high); Native.SetWindowPos(me, IntPtr.Zero, l, t, wide, high, 0x14);
    }
    void Cloak(bool on) { int v = on ? 1 : 0; Native.DwmSetWindowAttribute(me, 13, ref v, 4); }
    int coming; EventHandler? frames;
    /// <summary>Drawn out of sight first, and seen from its first whole picture on.</summary>
    void Appear()
    {
        int mine = ++coming; Times?.Add($"begun {clock.ElapsedMilliseconds}, {asked?.Age}"); Cloak(true); if (WindowState != WindowState.Normal) WindowState = WindowState.Normal; Put(); Times?.Add($"put {clock.ElapsedMilliseconds}"); if (!IsVisible) Show(); Times?.Add($"shown {clock.ElapsedMilliseconds}"); /* on another screen it takes another size on the way */ Put(); UpdateLayout(); int n = 0; if (frames != null) CompositionTarget.Rendering -= frames; void Done() { if (frames != null) CompositionTarget.Rendering -= frames; frames = null; if (mine == coming) Here(); } Times?.Add($"laid {clock.ElapsedMilliseconds}"); frames = (_, _) => { Times?.Add($"frame {clock.ElapsedMilliseconds}"); if (++n == 2) Done(); }; CompositionTarget.Rendering += frames; _ = Task.Delay(140).ContinueWith(_ => Dispatcher.BeginInvoke(() => { if (mine == coming && frames != null) Done(); }));
    }
    void Here()
    {
        if (asked is not { } a || given || a.Ended || !a.Sure) return; bool first = stood != a; Veil.Stand(a.Dialog, me); Above(); above.Start(); Cloak(false); stood = a; if (first) FirstFrame = clock.Elapsed.TotalMilliseconds; sized = true; Front(first); Aim_();
    }
    void Aim_() { if (wish == Wish.Save) { name.Focus(); Stem(); } else Focus(); }
    /// <summary>The name without its ending is chosen, ready to be written over.</summary>
    void Stem() { int e = Path.GetExtension(name.Text) is { Length: > 1 and < 7 } x ? name.Text.Length - x.Length : name.Text.Length; name.Select(0, e); }
    /** the front goes back where it was taken from */ void Back_(Asked a) { holding++; Bar(false); Native.SetForegroundWindow(a.Dialog); }
    void Vanish() { above.Stop(); coming++; holding++; Bar(false); patience.Stop(); MenuWindow.CloseAll(); Cloak(true); if (IsVisible) { if (sized && WindowState == WindowState.Normal && ActualWidth > 100) { var s = $"{ActualWidth:0},{ActualHeight:0}"; if (Kept.Get("pick.window") != s) Kept.Later("pick.window", s); } /* the place for typing is not kept for the next one */ Focus(); Hide(); } if ((Native.GetWindowLong(me, -20).ToInt64() & 8) != 0) Native.SetWindowPos(me, -2, 0, 0, 0, 0, 0x213); }
    void Ended(Asked a)
    {
        if (asked != a) return; Vanish(); if (!a.Trial) Remember(false); asked = null; stood = null; version++; seekNow++; fill++; placed++; Eyes([]); tell.Stop(); changed.Stop(); seekLater.Stop(); Stop(); files.Put(new()); whole = new(); found = new(); basket.Clear(); order.Clear(); chips.Children.Clear(); lit = cursor = anchor = null; ready = true; Idle.Soon();
    }
    /// <summary>How it was here the last time for this program: where, which types, one or several. With that the next time begins right at once.</summary>
    void Remember(bool done, string? to = null) { if (asked == null || !typesCame && was.Length == 0) return; string place = done ? here : was.Length > 4 ? was[0] : "", last = done ? to ?? "" : was.Length > 4 ? was[4] : ""; var v = $"{place}\t{asked.Folder}\t{(many ? 1 : 0)}\t{label}\t{last}"; var d = Kept.Book("picker.txt"); lock (d) { if (d.GetValueOrDefault(key) == v) return; if (d.Count > 200) d.Clear(); d[key] = v; } was = v.Split('\t'); Aside.Do(() => Kept.Write("picker.txt")); }

    /* ---- what Windows' dialog tells little by little ---- */
    void Learnt(string what)
    {
        var a = asked!; Times?.Add($"{what} {clock.ElapsedMilliseconds}"); switch (what)
        {
            case "title": Words(); break; case "wish": var again = a; asked = null; Begin(again, true); break; case "sure": if (IsVisible && frames == null && stood != a) Here(); break;
            case "name": if (!touched && a.Name != null) { name.Text = wish == Wish.Save ? a.Name : ""; /* that was not the hand */ touched = false; if (name.IsKeyboardFocused) Stem(); Doing(); } break;
            case "folder":
                folderCame = true; if (!guessed) { if (here != "" && !moved && a.Folder is { Length: > 0 } late) Open(late); else Start(); break; } /* another folder than the last time: the program wants just that one */ var f = a.Folder ?? ""; if (f != "" && !moved && !SamePath(f, was[1]) && !SamePath(f, was[4]) && !SamePath(f, here)) { firstLook = true; Open(f); } break;
            case "types":
                typesCame = true; var t = a.Types is { Count: > 0 } l && a.Type >= 0 && a.Type < l.Count ? l[a.Type] : ""; if (t != label) { bool list = AsList; label = t; sieve = new Sieve(exe, t); if (here != "") { if (!any || here == New) { Sides(); Tools(); Read(any); } else if (list != AsList) { Sides(); Afresh(); Tools(); } } } Kinds_(); Start(); break;
            case "many": bool now = a.Many == true; if (now == many) break; many = now; if (!many && basket.Count > 1) basket.RemoveRange(0, basket.Count - 1); Chose(); break;
            case "sieve": if (a.Sieve is { } s && !any) { sieve = new Sieve(exe, label); sieve.Learn(s.yes, s.no); Read(true); } else if (sieve.Guess && !any) { sieve.Guess = false; Read(true); } break;
            case "extras": Extras(); break; case "stray": if (a.Loose is { } lost) { a.Loose = null; Strayed(lost); } break;
            case "sight": if (given) break; if (Far.IsWindowVisible(a.Dialog)) { wasSeen = true; if (!IsVisible) Appear(); else { if (Native.GetForegroundWindow() == a.Dialog) Front(false); a.Stray(); } } else if (wasSeen) Vanish(); break;
            case "replace": given = false; Appear(); /* ours stands for its question too, else the guard would bring that one back beside ours */ if (a.Ask != IntPtr.Zero && Veil.Marked(a.Ask)) Veil.Stand(a.Ask, me); Ask_(a.Meant ?? last.FirstOrDefault() ?? name.Text, yes => { if (yes) { given = true; Back_(a); Vanish(); } a.Replace(yes); }); break;
            case "query": given = false; Appear(); if (a.Ask != IntPtr.Zero && Veil.Marked(a.Ask)) Veil.Stand(a.Ask, me); if (a.Asking is { } says) Ask_(a, says); break; case "back": given = false; Appear(); if (wish == Wish.Save) { name.Focus(); Stem(); } break;
            case "apart": given = false; Appear(); Told(Say.T("Programa ima failus tik iš vieno aplanko")); break;
        }
    }
    void Start() { if (here != "" || !folderCame || !typesCame) return; Open(asked!.Folder is { Length: > 0 } f ? f : wish == Wish.Open ? New : Browser.Known.FirstOrDefault().path ?? @"C:\"); }
    static bool SamePath(string a, string b) => string.Equals(a.TrimEnd('\\'), b.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);

    /* ---- moving through the folders ---- */
    void Open(string p) { patience.Stop(); here = p; Where(); Read(false); }
    void Go(string p) { if (SamePath(p, here) || asked == null) return; sieve.Guess = false; if (here != "") { spots[here] = Offset; back.Add(here); } came = here != "" && here.StartsWith(p, StringComparison.OrdinalIgnoreCase) ? here : null; Leave(p); }
    void Leave(string p) { moved = true; firstLook = false; lit = cursor = anchor = null; Stop(); if (find.Text != "") find.Text = ""; here = p; Way(false); Where(); Chose(); Read(false); if (wish != Wish.Save || !name.IsKeyboardFocused) Focus(); }
    void Back() { if (back.Count == 0) return; var p = back[^1]; back.RemoveAt(back.Count - 1); spots[here] = Offset; came = here; Leave(p); }
    void Up() { if (!Real) return; if (Path.GetDirectoryName(here.TrimEnd('\\')) is { Length: > 0 } p) Go(p); }
    void Where() { backB.Opacity = back.Count > 0 ? 1 : .25; upB.Opacity = Real && Path.GetDirectoryName(here.TrimEnd('\\')) is { Length: > 0 } ? 1 : .25; Crumbs(); Sidebar(); Tools(); Target_(); }
    string Called(string p) => p == New ? Say.T("Naujausi") : Browser.NameOf(p);
    void Crumbs()
    {
        crumbs.Children.Clear(); if (here == "") return; var parts = new List<(string name, string path)>(); if (here == New) parts.Add((Called(New), New)); else for (var p = here; !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p.TrimEnd('\\'))) { parts.Insert(0, (Called(p), p)); if (Browser.Known.Any(k => SamePath(k.path, p))) break; } if (tight) parts = [parts[^1]]; if (parts.Count > 3) parts = [parts[0], ("…", parts[^2].path), parts[^1]];
        for (int i = 0; i < parts.Count; i++) { var (n, path) = parts[i]; bool last = i == parts.Count - 1; if (i > 0) { var c = Look.Icon("\uE76C", 9, Look.Faint); c.Margin = new Thickness(1, 4, 1, 0); crumbs.Children.Add(c); } var t = Look.Say(n, 20, last ? Look.Ink : Look.Quiet, FontWeights.SemiBold); t.FontFamily = Look.Title; t.MaxWidth = tight ? 190 : 300; var b = new Border { Child = t, Padding = new Thickness(6, 0, 6, 2), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent }; if (!last) { b.MouseEnter += (_, _) => t.Foreground = Look.Ink; b.MouseLeave += (_, _) => t.Foreground = Look.Quiet; b.MouseLeftButtonUp += (_, e) => { e.Handled = true; Go(path); }; } else b.MouseLeftButtonUp += (_, e) => { e.Handled = true; Way(true); }; crumbs.Children.Add(b); }
    }
    void Way(bool on) { if (on == (way.Visibility == Visibility.Visible)) return; crumbs.Visibility = on ? Visibility.Collapsed : Visibility.Visible; way.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (on) { way.Text = Real ? here : ""; way.Focus(); way.SelectAll(); } else if (way.IsKeyboardFocusWithin) Focus(); }
    string Whole(string s) { s = Environment.ExpandEnvironmentVariables(s.Trim('"', ' ', '\r', '\n')).Replace('/', '\\'); if (s.Length == 2 && s[1] == ':') s += "\\"; try { if (!Path.IsPathFullyQualified(s)) s = Path.Combine(Base, s); return Path.GetFullPath(s); } catch { return s; } }
    /** where a name without a folder belongs */ string Base => Real ? here : asked?.Folder is { Length: > 0 } f ? f : Browser.Known.FirstOrDefault().path ?? @"C:\";
    async void To(string s) { if (s.Trim() == "") { Way(false); return; } var p = Whole(s); int v = version; var there = await Task.Run(() => Directory.Exists(p) ? 1 : File.Exists(p) ? 2 : 0); if (v != version || way.Visibility != Visibility.Visible) return; if (there == 0) { way.Foreground = Look.Danger; return; } Way(false); if (there == 1) Go(p); else { want = p; var dir = Path.GetDirectoryName(p)!; if (SamePath(dir, here)) Read(true); else Go(dir); } }
    void Again() { if (asked != null) { Sidebar(); Crumbs(); } } string drawn = "";
    void Sidebar()
    {
        /* the same places as before: only the light moves */ var rows = new List<(string glyph, string name, string path, Color tone, double full, string? head)>(); if (wish == Wish.Open) rows.Add(("\uE823", Say.T("Naujausi"), New, Look.Accent, -1, null)); foreach (var (g, n, p) in Browser.Known) rows.Add((g, n, p, Signs.ToneFor(p) ?? Look.Accent, -1, null)); foreach (var c in Clouds.All) rows.Add(("\uE753", c.Name, c.Path, Kind.Hex(0x4F93F0), -1, null)); string? h = Say.T("Prisegta"); foreach (var p in Kept.Pins) { rows.Add(("\uE8B7", Browser.NameOf(p), p, Kept.Tone(p) ?? Theme.FolderTone, -1, h)); h = null; } h = Say.T("Kompiuteris"); foreach (var d in Discs.All) { rows.Add(("\uEDA2", d.Name, d.Path, Kind.Hex(0x7E9BC4), d.Full, h)); h = null; }
        var look = string.Join('|', rows.Select(r => $"{r.name}{r.path}{r.tone}{r.full:0.00}")); if (look != drawn) { drawn = look; side.Children.Clear(); foreach (var r in rows) { if (r.head != null) { var t = Look.Say(r.head, 11.5, Look.Faint, FontWeights.SemiBold); t.Margin = new Thickness(14, 14, 0, 7); side.Children.Add(t); } side.Children.Add(Row(r.glyph, r.name, r.path, r.tone, r.full)); } }
        Border? on = null; foreach (var b in side.Children.OfType<Border>()) { bool yes = here != "" && SamePath((string)b.Tag, here); if (yes) on = b; var t = Text(b); t.FontWeight = yes ? FontWeights.SemiBold : FontWeights.Normal; t.Foreground = yes ? Look.Ink : Look.Of("#DAF4F4F5"); b.Background = Brushes.Transparent; }
        Dispatcher.BeginInvoke(() => { var to = (TranslateTransform)pill.RenderTransform; if (on is not { } r || !side.Children.Contains(r)) { pill.Go(OpacityProperty, 0, 160); return; } double y = r.TranslatePoint(new Point(0, 0), side).Y; bool first = pill.Opacity < .05; pill.Height = r.Height; if (first) { to.BeginAnimation(TranslateTransform.YProperty, null); to.Y = y; } else to.Go(TranslateTransform.YProperty, y, 300); pill.Go(OpacityProperty, 1, 160); }, DispatcherPriority.Loaded);
    }
    static TextBlock Text(Border b) => (TextBlock)((StackPanel)((Grid)b.Child).Children[1]).Children[0];
    Border Row(string glyph, string name, string path, Color tone, double full)
    {
        var g = new Grid { Margin = new Thickness(10, 0, 12, 0) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(38) }); g.ColumnDefinitions.Add(new()); var i = Look.Badge(glyph, tone, 26); i.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(i); var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; Grid.SetColumn(words, 1); words.Children.Add(Look.Say(name, 13.5)); g.Children.Add(words);
        if (full >= 0) { var l = new Grid { Height = 4, Margin = new Thickness(0, 7, 0, 0) }; l.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(.03, full), GridUnitType.Star) }); l.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(0, 1 - full), GridUnitType.Star) }); var track = new Border { CornerRadius = new CornerRadius(2), Background = Look.Chosen }; Grid.SetColumnSpan(track, 2); l.Children.Add(track); l.Children.Add(new Border { CornerRadius = new CornerRadius(2), Background = full > .9 ? Look.Danger : Look.Of(full > .75 ? Kind.Hex(0xE9A23B) : Kind.Hex(0x4FB6C9)) }); words.Children.Add(l); }
        var b = new Border { Tag = path, Height = full >= 0 ? 54 : 40, Margin = new Thickness(0, 0, 0, 2), CornerRadius = new CornerRadius(13), Background = Brushes.Transparent, Child = g }; b.MouseEnter += (_, _) => { if (!SamePath(path, here)) b.Background = Look.Hover; }; b.MouseLeave += (_, _) => b.Background = Brushes.Transparent; b.MouseLeftButtonUp += (_, _) => { b.Background = Brushes.Transparent; if (SamePath(path, here)) Glide(0, true); else Go(path); }; return b;
    }
    void Tools()
    {
        tools.Children.Clear(); if (asked == null) return; void Add(string g, string tip, Action a, Brush? ink = null, double size = 14) { var k = Browser.Key(g, a, 34, 34, size, null, 17, ink); k.ToolTip = tip; tools.Children.Add(k); }
        if (wish == Wish.Open && (Pasted.Files || Pasted.Picture)) Add("\uE77F", Say.T("Įklijuoti"), Paste); if (Real) Add("\uE8F4", Say.T("Naujas aplankas"), Fresh, null, 15); Add("\uE8CB", Say.T("Rikiuoti"), Order);
        var two = new StackPanel { Orientation = Orientation.Horizontal }; bool list = AsList; void View(string g, string tip, bool l) { var k = Browser.Key(g, () => Lined(l), 34, 28, 13, null, 14, list == l ? Look.Ink : Look.Quiet); if (list == l) { k.Background = Look.Press; k.MouseLeave += (_, _) => k.Background = Look.Press; } k.ToolTip = tip; two.Children.Add(k); } View("\uF0E2", Say.T("Tinklelis"), false); View("\uE8FD", Say.T("Sąrašas"), true); tools.Children.Add(new Border { Child = two, Background = Look.Hover, CornerRadius = new CornerRadius(16), Padding = new Thickness(2), Height = 32, Margin = new Thickness(6, 0, 0, 0) });
        if (wish == Wish.Open && ActualWidth > 1000) { var k = Browser.Key("\uE946", () => { wantPane = !wantPane; Kept.Set("pick.pane", wantPane ? "1" : "0"); Sides(); Tools(); Tell(); }, 34, 34, 15, null, 17, wantPane ? Look.Of(Look.Accent) : Look.Quiet); k.ToolTip = Say.T("Informacija"); k.Margin = new Thickness(6, 0, 0, 0); tools.Children.Add(k); }
    }
    void Sides() { bool on = wantPane && ActualWidth > 1000 && wish == Wish.Open; if (on == pane.IsVisible && pane.Visibility == (on ? Visibility.Visible : Visibility.Collapsed)) return; pane.Visibility = on ? Visibility.Visible : Visibility.Collapsed; if (asked != null) { Tools(); if (on) { tell.Stop(); tell.Start(); } } }
    string ListKey => wish == Wish.Folder ? "pick.list.f" : Seen ? "pick.list.p" : "pick.list.d"; bool AsList => Kept.Get(ListKey, ListKey == "pick.list.d" ? "1" : "0") == "1";
    void Lined(bool list) { if (list == AsList) return; Kept.Set(ListKey, list ? "1" : "0"); Afresh(); Tools(); } void Afresh() { foreach (var t in files.All) if (!t.Folder && t.Pic != null && t.PicSize < 300) t.Asked = false; Show_(false); }
    void Order() { var m = new MenuModel(); void Set(string k) { if (k == by) down = !down; else { by = k; down = false; } Kept.Set("pick.by", by); Kept.Set("pick.down", down ? "1" : "0"); Show_(false); } foreach (var (t, k) in new[] { (Say.T("Data"), "date"), (Say.T("Pavadinimas"), "name"), (Say.T("Dydis"), "size"), (Say.T("Tipas"), "type") }) m.Lines.Add(new() { Text = t, Checked = by == k, Do = () => { if (by != k) Set(k); } }); m.Lines.Add(Entry.Gap); m.Lines.Add(new() { Text = Say.T("Atvirkščiai"), Checked = down, Do = () => Set(by) }); Native.GetCursorPos(out var p); MenuWindow.Show(m, p); }
    void Fresh() { if (!Real) return; if (Menus.MakeFolder(new Mine(this) { Folder = here }) is { } f) { fresh = f; Read(true); } }

    /* ---- what is here ---- */
    void Busy(bool on) { var t = (TranslateTransform)wait.RenderTransform; if (!on) { if (wait.Opacity > 0 || t.HasAnimatedProperties) { wait.Go(OpacityProperty, 0, 160); t.BeginAnimation(TranslateTransform.XProperty, null); } return; } wait.Go(OpacityProperty, 1, 200); if (Look.Still) return; t.BeginAnimation(TranslateTransform.XProperty, new System.Windows.Media.Animation.DoubleAnimation(0, Math.Max(60, files.ActualWidth - 56 - wait.Width), TimeSpan.FromMilliseconds(1100)) { AutoReverse = true, RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever, EasingFunction = new System.Windows.Media.Animation.SineEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseInOut } }); }
    int fill, hits; bool reading; async void Slow(int v) { await Task.Delay(380); if (v == version && reading) Busy(true); }
    /** how many files lie there, also those that are not shown */ int beside;
    async void Read(bool again)
    {
        int v = ++version; var path = here; if (path == "" || asked == null) return; var s = sieve; bool all = any, dirs = wish == Wish.Folder; Func<string, bool>? first = all && s.Names ? s.Named : null; Func<string, bool> lets = dirs ? _ => false : all ? _ => true : s.Lets; reading = true;
        if (!again) { away = true; if (files.All.Count > 0 && !Look.Still) files.Leave(80); Eyes(path == New ? Browser.Known.Select(k => k.path).ToArray() : [path]); Tint(path == New ? null : Kept.Tone(path) ?? Signs.ToneFor(path)); Busy(false); Slow(v); }
        List<Thing> list; string? wrong = null; int files_ = 0; try { list = await Task.Run(() => path == New ? Finds.Newest(lets, first, () => v != version, l => Dispatcher.BeginInvoke(() => { if (v == version) _ = Fill(l, v, null); })) : Browser.Scan(path).Where(t => { if (t.Folder) return true; files_++; return lets(t.Path); }).ToList()); } catch (UnauthorizedAccessException) { list = new(); wrong = Say.T("Neturite teisės atverti šio aplanko"); } catch (Exception x) { if (x is not IOException) App.Note(x); list = new(); wrong = await Task.Run(() => Directory.Exists(path)) ? Say.T("Nepavyko atverti šio aplanko") : Say.T("Šio aplanko nebėra"); }
        if (v != version) return; beside = files_; reading = false; Busy(false); /* nothing of what the program wants lies where it begins: the newest of it from everywhere */ if (firstLook && path != New && wish == Wish.Open && Seen && (wrong != null || list.All(t => t.Folder)) && !moved) { firstLook = false; Open(New); return; } firstLook = false; try { await Fill(list, v, wrong); } catch (Exception x) { App.Note(x); }
    }
    async Task Fill(List<Thing> list, int v, string? wrong)
    {
        int f = ++fill; bool Old() => v != version || f != fill; { bool before = Seen; int n = 0, m = 0; foreach (var t in list) if (!t.Folder) { n++; if (Kind.Of(t.Path) is var k && (k == Kind.Photo || k == Kind.Film)) m++; } media = m * 2 > n; some = m > 0; if (before != Seen) { Sides(); Tools(); } } var had = new Dictionary<string, Thing>(StringComparer.OrdinalIgnoreCase); foreach (var t in whole) had.TryAdd(t.Path, t); for (int i = 0; i < list.Count; i++) if (had.TryGetValue(list[i].Path, out var o) && o.Size == list[i].Size && o.When == list[i].When && o.Name == list[i].Name) list[i] = o; var ask = list.Where(t => t.Photo && !t.Cloud && t.Aspect == 1.5).ToList(); Task? shape = null; if (ask.Count > 0 && !AsList) { shape = Finds.Shapes(ask, Old); await Task.WhenAny(shape, Task.Delay(away ? 150 : 60)); if (Old()) return; }
        bool enter = away; away = false; whole = list; none.Text = wrong ?? ""; this.wrong = wrong != null; Show_(!enter); if (enter) { roll.ScrollToVerticalOffset(goal = spots.GetValueOrDefault(here)); files.Go(OpacityProperty, 1, 200, 0); }
        if (fresh != null && files.All.FirstOrDefault(t => string.Equals(t.Path, fresh, StringComparison.OrdinalIgnoreCase)) is { } made) { fresh = null; lit = cursor = anchor = made; Chose(); Into(made); _ = Dispatcher.BeginInvoke(() => Rename(made), DispatcherPriority.Input); }
        if (want != null && files.All.FirstOrDefault(t => string.Equals(t.Path, want, StringComparison.OrdinalIgnoreCase)) is { } it) { want = null; Take(it, many, false); Into(it); } if (enter && came != null) { cursor = files.All.FirstOrDefault(t => t.Folder && SamePath(t.Path, came)); if (cursor != null && wish != Wish.Save) { lit = cursor; Chose(); if (spots.GetValueOrDefault(here) == 0) Into(cursor); } came = null; }
        if (shape is { IsCompleted: false }) { await shape; if (!Old()) { files.Lay(); marks.InvalidateVisual(); } }
    }
    bool wrong; void Show_(bool again)
    {
        var q = find.Text.Trim(); IEnumerable<Thing> l = whole; var quest = q != "" ? new Quest(q) : null; foreach (var t in whole) t.Sought = quest; if (quest != null) { l = whole.Where(t => quest.Fits(t.Name) || quest.Fits(Path.GetFileName(t.Path))); var have = l.Select(t => t.Path).ToHashSet(StringComparer.OrdinalIgnoreCase); l = l.Concat(found.Where(t => !have.Contains(t.Path))); } int s = down ? -1 : 1; var name = Comparer<string>.Create((a, b) => s * Shell.Compare(a, b));
        var o = l.OrderBy(t => t.Within).ThenBy(t => t.Folder ? 0 : 1); /* among the newest from everywhere what the program asks for stands first */ if (any && here == New && sieve is { Names: true } first) o = o.ThenBy(t => first.Named(t.Path) ? 0 : 1); if (quest != null && by == "name" && !down) o = o.ThenBy(t => quest.Rank(t.Name)); var all = (by switch { "date" => o.ThenBy(t => t.Folder ? 0 : -t.When.Ticks * s).ThenBy(t => t.Name, name), "size" => o.ThenByDescending(t => t.Size * s).ThenBy(t => t.Name, name), "type" => o.ThenBy(t => Path.GetExtension(t.Path), StringComparer.OrdinalIgnoreCase).ThenBy(t => t.Name, name), _ => o.ThenBy(t => t.Name, name) }).ToList();
        foreach (var t in all) t.Group = t.Within ? Say.T("Rasta tekste") : null; files.List = AsList; files.High = double.TryParse(Kept.Get("pick.high"), out var h) ? Math.Clamp(h, 90, 460) : 190; if (again) files.Swap(all); else { files.Put(all); if (q != "" || !away) { goal = 0; roll.ScrollToTop(); } }
        if (!wrong) none.Text = all.Count > 0 || away || here == "" ? "" : q != "" ? reading || seeking ? "" : Say.T("Nieko nerasta") : beside == 0 ? Say.T("Tuščia") : wish == Wish.Folder ? Menus.Apart(Say.N(beside, "{0} failas|{0} failai|{0} failų"), beside) : Say.T("Nieko nerasta"); if (cursor != null) cursor = files.All.FirstOrDefault(t => Same(t, cursor)); if (lit != null) lit = files.All.FirstOrDefault(t => Same(t, lit)); Chose();
    }
    bool seeking; async void Deeper()
    {
        int mine = ++seekNow; var q = find.Text.Trim(); if (q == "" || asked == null) return; var roots = here == New || here == "" ? Browser.Known.Select(k => k.path).Concat(Clouds.All.Select(c => c.Path)).ToArray() : [here]; var s = sieve; bool dirs = wish == Wish.Folder; Func<string, bool> lets = dirs ? _ => false : any ? _ => true : s.Lets; seeking = true; Busy(true);
        void Tell(List<Thing> l) => Dispatcher.BeginInvoke(() => { if (mine == seekNow) { found = l; Show_(true); } }); var got = await Task.Run(() => Finds.Below(roots, q, lets, dirs || here != New, () => mine != seekNow, Tell)); if (mine != seekNow) return; seeking = false; Busy(false); found = got; var ask = got.Where(t => t.Photo && !t.Cloud && t.Aspect == 1.5).ToList(); if (ask.Count > 0 && !AsList) await Task.WhenAny(Finds.Shapes(ask, () => mine != seekNow), Task.Delay(400)); if (mine == seekNow) Show_(true);
    }
    /// <summary>What comes into the folder is seen at once. A stick or a card is not held open.</summary>
    readonly List<FileSystemWatcher> eyes = new(); void Eyes(string[] paths)
    {
        int mine = ++placed; var old = eyes.ToArray(); eyes.Clear(); if (old.Length > 0) Task.Run(() => { foreach (var o in old) o.Dispose(); }); if (paths.Length == 0) return; void Hit() { if (Interlocked.Exchange(ref hits, 1) == 0) Dispatcher.BeginInvoke(() => { if (mine == placed) { if (!changed.IsEnabled) changed.Start(); } else hits = 0; }); } hits = 0;
        Task.Run(() => { foreach (var p in paths) try { if (Discs.Loose(p) || !Directory.Exists(p)) continue; var w = new FileSystemWatcher(p) { NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size }; w.Created += (_, _) => Hit(); w.Deleted += (_, _) => Hit(); w.Changed += (_, _) => Hit(); w.Renamed += (_, _) => Hit(); w.EnableRaisingEvents = true; Dispatcher.BeginInvoke(() => { if (mine == placed) eyes.Add(w); else Task.Run(w.Dispose); }); } catch { } });
    }
    int washed; Color? shade; BitmapSource? ground;
    void Tint(Color? c) { if (ground != null && shade == c) return; shade = c; int mine = ++washed; Task.Run(() => Theme.Back(c)).ContinueWith(w => { if (mine != washed || w.IsFaulted) return; ground = w.Result; (glow, glowOld) = (glowOld, glow); Panel.SetZIndex(glow, -1); Panel.SetZIndex(glowOld, -2); if (Theme.Style == "glass") glowOld.Go(OpacityProperty, 0, 420); glow.Background = new ImageBrush(w.Result) { Stretch = Stretch.Fill }; glow.Go(OpacityProperty, 1, 380, 0); tint.Color = Theme.Style == "glass" ? Colors.Transparent : Theme.Shade(0); }, TaskScheduler.FromCurrentSynchronizationContext()); }

    /* ---- rolling ---- */
    double goal; bool rolling; TimeSpan? lastAt; double Offset => rolling ? goal : roll.VerticalOffset; void Stop() { if (rolling) { rolling = false; CompositionTarget.Rendering -= Roll; } }
    void Wheel(object o, MouseWheelEventArgs e) { Tips.Stop(); e.Handled = true; if (Keyboard.Modifiers == ModifierKeys.Control) { Zoom(files.High * (e.Delta > 0 ? 1.15 : 1 / 1.15)); return; } Glide(Offset - e.Delta * 1.1, true); }
    void Glide(double to, bool near) { goal = Math.Clamp(to, 0, roll.ScrollableHeight); if (Look.Still || !near) { Stop(); roll.ScrollToVerticalOffset(goal); return; } if (!rolling) { rolling = true; lastAt = null; CompositionTarget.Rendering += Roll; } }
    void Roll(object? o, EventArgs e) { var t = ((RenderingEventArgs)e).RenderingTime; if (t == lastAt) return; double dt = lastAt is { } l ? Math.Min(.05, (t - l).TotalSeconds) : .016; lastAt = t; double at = roll.VerticalOffset, to = at + (goal - at) * (1 - Math.Exp(-dt * 16)); if (Math.Abs(goal - to) < .6) { to = goal; Stop(); } files.Rolls(); roll.ScrollToVerticalOffset(to); }
    void Zoom(double h) { h = Math.Clamp(h, 90, 460); Kept.Later("pick.high", h.ToString("0", System.Globalization.CultureInfo.InvariantCulture)); files.High = h; if (files.List) return; files.Lay(); marks.InvalidateVisual(); }
    void Into(Thing t) { double top = Offset, v = roll.ViewportHeight; if (t.Box.Y < top + 10) Glide(t.Box.Y - 40, Math.Abs(t.Box.Y - top) < v * 2); else if (t.Box.Bottom > top + v - 14) Glide(t.Box.Bottom - v + 20, Math.Abs(t.Box.Bottom - top) < v * 3); }

    /* ---- the hand ---- */
    readonly Dictionary<string, int> order = new(StringComparer.OrdinalIgnoreCase); Tile? hover; Point? press; bool dragging, sweeps; List<Thing> before = new(); (Thing t, int at)? left;
    void Over(Thing? t) { Tips.Over(t, () => IsVisible && press == null && !given); var n = t == null ? null : files.Of(t); if (marks.Hover != t) { marks.Hover = t; marks.InvalidateVisual(); } if (n == hover) return; if (hover != null) { hover.Over = false; hover.InvalidateVisual(); } hover = n; if (n != null) { n.Over = true; n.InvalidateVisual(); } }
    Thing? At(Point p, out bool ring) { ring = files.List && many && p.X < 28; return ring ? files.At(new Point(44, p.Y)) : files.At(p); }
    void Down(object o, MouseButtonEventArgs e)
    {
        slow.Stop(); Tips.Stop(); if (away || asked == null || given) return; bool here = Renamer.Open == null && Environment.TickCount64 - front > 350; if (wish != Wish.Save || Keyboard.FocusedElement != name) Focus(); var p = e.GetPosition(files); var t = At(p, out var ring); slow.Down(t, here && !ring && e.ClickCount == 1 && Keyboard.Modifiers == ModifierKeys.None && t is { Fixed: false } && (t.Folder || wish == Wish.Save ? lit == t : !Loose && basket.Count == 1 && Same(basket[0], t)) && files.Of(t) is { } on && on.OnName(new(p.X - t.Box.X, p.Y - t.Box.Y))); if (e.ClickCount == 2 && t != null && !ring) { if (t.Folder) { Go(t.Path); return; } if (many && !order.ContainsKey(t.Path)) { basket.Insert(left is { } l && l.t == t ? Math.Min(l.at, basket.Count) : basket.Count, t); Chose(); } Finish(); return; }
        bool ctrl = ring || Keyboard.Modifiers.HasFlag(ModifierKeys.Control), shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift); if (t != null) { left = order.TryGetValue(t.Path, out var at) ? (t, at) : null; Take(t, ctrl, shift); } press = p; dragging = false; sweeps = many && (t == null || !t.Folder); before = basket.ToList(); ((UIElement)o).CaptureMouse();
    }
    /// <summary>One of them was pressed.</summary>
    void Take(Thing t, bool ctrl, bool shift)
    {
        cursor = t; if (t.Folder) { lit = lit == t && ctrl ? null : t; anchor = t; if (!many) basket.Clear(); Chose(); return; } lit = null; if (wish == Wish.Save) { lit = t; touched = true; name.Text = Path.GetFileName(t.Path); }
        else if (!many) { basket.Clear(); basket.Add(t); anchor = t; } else if (shift && anchor != null) Range(t); else if (Loose || ctrl) { int i = basket.FindIndex(b => Same(b, t)); if (i >= 0) basket.RemoveAt(i); else basket.Add(t); anchor = t; } else { OutOfHere(); basket.Add(t); anchor = t; } Chose();
    }
    /** in a list a plain press begins anew, but only among what is seen here */ void OutOfHere() { var here = files.All.Select(t => t.Path).ToHashSet(StringComparer.OrdinalIgnoreCase); basket.RemoveAll(b => here.Contains(b.Path)); }
    void Range(Thing t) { int a = files.All.FindIndex(x => Same(x, anchor!)), b = files.All.IndexOf(t); if (a < 0) a = b; if (!Loose) OutOfHere(); int step = b >= a ? 1 : -1; for (int i = a; ; i += step) { var x = files.All[i]; if (!x.Folder && !basket.Any(y => Same(x, y))) basket.Add(x); if (i == b) break; } }
    void Move(object o, MouseEventArgs e)
    {
        var p = e.GetPosition(files); if (press is not { } s || e.LeftButton != MouseButtonState.Pressed) { Over(At(p, out _)); return; } if (!sweeps || !dragging && (p - s).Length < 6) return; dragging = true; var r = new Rect(s, p); basket.Clear(); basket.AddRange(before); var have = basket.Select(b => b.Path).ToHashSet(StringComparer.OrdinalIgnoreCase); foreach (var t in files.All) if (!t.Folder && r.IntersectsWith(t.Box) && have.Add(t.Path)) basket.Add(t);
        var at = files.TranslatePoint(r.TopLeft, over); Canvas.SetLeft(lasso, at.X); Canvas.SetTop(lasso, at.Y); lasso.Width = r.Width; lasso.Height = r.Height; lasso.Visibility = Visibility.Visible; Chose();
    }
    void Lift(object o, MouseButtonEventArgs e) { ((UIElement)o).ReleaseMouseCapture(); lasso.Visibility = Visibility.Collapsed; if (press is { } s && !dragging && (e.GetPosition(files) - s).Length < 5 && At(s, out _) is { } t) slow.Up(true, () => { if (IsActive && !given && !MenuWindow.Open) Rename(t); }); press = null; dragging = false; }
    readonly Unhurried slow = new(); long front; protected override void OnActivated(EventArgs e) { front = Environment.TickCount64; base.OnActivated(e); }
    void Menu_(Thing? t, POINT p)
    {
        Tips.Stop(); if (away || asked == null || given || here == New && t == null) return; if (t != null && !order.ContainsKey(t.Path) && lit != t) { if (t.Folder || !many) Take(t, false, false); else { cursor = t; } } var place = new Mine(this) { Folders = t is { Folder: true } ? new(StringComparer.OrdinalIgnoreCase) { t.Path } : new(StringComparer.OrdinalIgnoreCase), Files = t == null ? new() : [t.Path], Folder = t == null || Real ? (Real ? here : null) : Path.GetDirectoryName(t.Path) };
        MenuWindow.Show(t == null ? Menus.ForPlace(place, Fresh) : Menus.ForFiles(place, Go), p);
    }
    void Rename(Thing t) { if (!away && !t.Fixed && files.All.Contains(t)) Renamer.Begin(files, t, () => Focus()); }
    sealed class Mine(Picker b) : Place { public override void Rename() { if (Files.Count == 1 && b.files.All.FirstOrDefault(t => t.Path == Files[0]) is { } t) b.Rename(t); } public override void Refresh() { foreach (var t in b.files.All) if (t.Folder) { t.Ink = null; t.Sort = Kind.Other; t.Asked = false; } b.Read(true); } public override void Size(uint m, int px) { b.Lined(m == 4); if (m != 4) b.Zoom(px); } public override void Sort(string s) { b.by = s; b.down = false; Kept.Set("pick.by", s); b.Show_(false); } public override (uint, int, string) State => (b.files.List ? 4u : 1u, b.files.List ? 16 : (int)b.files.High, b.by); }

    /* ---- what is chosen ---- */
    void Chose()
    {
        order.Clear(); for (int i = 0; i < basket.Count; i++) order[basket[i].Path] = i; files.Chosen = files.All.Where(t => order.ContainsKey(t.Path) || lit != null && t == lit).ToHashSet(); files.Mark(); marks.On = many; { /* in a list the numbers stand before the names, on the same ground */ double hem = many ? 27 : 8; if (files.Hem != hem) { files.Hem = hem; if (files.List) files.Lay(); } } marks.InvalidateVisual(); if (told.Visibility == Visibility.Visible) { unsay.Stop(); told.Visibility = Visibility.Collapsed; } Tray(); Doing(); Target_(); tell.Stop(); if (pane.IsVisible) tell.Start();
    }
    void Tray()
    {
        bool strip_ = wish == Wish.Open && many && basket.Count > 0 && told.Visibility != Visibility.Visible; strip.Visibility = strip_ ? Visibility.Visible : Visibility.Collapsed; if (wish != Wish.Folder) { bool words = !strip_ && told.Visibility != Visibility.Visible; name.Visibility = words ? Visibility.Visible : Visibility.Collapsed; hint.Visibility = words && name.Text == "" ? Visibility.Visible : Visibility.Collapsed; } if (wish == Wish.Open && !many && !name.IsKeyboardFocused) name.Text = basket.Count > 0 ? basket[0].Name : ""; if (strip_ && name.Text != "" && !name.IsKeyboardFocused) name.Text = "";
        /* only what is new comes, the rest stays where it is */ if (!strip_) { chips.Children.Clear(); return; } const int most = 40; var show = basket.Skip(Math.Max(0, basket.Count - most)).ToList(); var old = new Dictionary<string, FrameworkElement>(StringComparer.OrdinalIgnoreCase); foreach (FrameworkElement e in chips.Children) if (e.Tag is Thing t) old.TryAdd(t.Path, e); int was = old.Count; chips.Children.Clear(); if (basket.Count > most) { var m = Look.Say("+" + (basket.Count - most), 12.5, Look.Quiet, FontWeights.SemiBold); m.Margin = new Thickness(9, 0, 10, 0); chips.Children.Add(m); } bool more = false; foreach (var t in show) { if (!old.TryGetValue(t.Path, out var e)) { e = Chip(t); more = true; if (was > 0 || basket.Count == 1) { e.Go(OpacityProperty, 1, 180, 0); } } chips.Children.Add(e); } if (more) Dispatcher.BeginInvoke(strip.ScrollToRightEnd, DispatcherPriority.Loaded);
    }
    /// <summary>One chosen file at the bottom: its picture, or its sign and name. Pressed, it is let go.</summary>
    FrameworkElement Chip(Thing t)
    {
        var g = new Grid { Height = 32, Margin = new Thickness(0, 0, 6, 0), Tag = t, Background = Brushes.Transparent, ToolTip = t.Name }; bool pic = t.Photo || Images.IsFilm(t.Path); var face = new Border { CornerRadius = new CornerRadius(8), Background = Look.Chosen }; g.Children.Add(face); void Put(BitmapSource b) { double a = Math.Clamp(b.PixelWidth / (double)b.PixelHeight, .7, 1.8); g.Width = 32 * a; face.Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; RenderOptions.SetBitmapScalingMode(face, BitmapScalingMode.HighQuality); }
        if (pic) { g.Width = 40; if (t.Pic != null) Put(t.Pic); else Aside.Do(() => { if (Images.Thumb(t.Path, 96, 2) is { } b) Dispatcher.BeginInvoke(() => Put(b)); }); } else { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(11, 0, 12, 0) }; var i = Look.Icon(t.Sort.Glyph, 13, Look.Of(Kind.ToneOf(t.Path))); i.Margin = new Thickness(0, 0, 8, 0); s.Children.Add(i); var n = Look.Say(t.Name, 12.5); n.MaxWidth = 170; s.Children.Add(n); g.Children.Add(s); }
        var off = new Border { CornerRadius = new CornerRadius(8), Background = Look.Of("#B8141416"), Child = Look.Icon("\uE711", 10), Opacity = 0, IsHitTestVisible = false }; g.Children.Add(off); g.MouseEnter += (_, _) => off.Go(OpacityProperty, 1, 90); g.MouseLeave += (_, _) => off.Go(OpacityProperty, 0, 120); g.MouseLeftButtonDown += (_, e) => e.Handled = true; g.MouseLeftButtonUp += (_, e) => { e.Handled = true; basket.RemoveAll(b => Same(b, t)); Chose(); }; return g;
    }
    void Doing() { if (asked == null) return; count.Text = many && basket.Count > 0 ? basket.Count.ToString(Say.Culture) : ""; count.Visibility = count.Text == "" ? Visibility.Collapsed : Visibility.Visible; bool can = wish == Wish.Folder ? lit != null || Real : wish == Wish.Save ? name.Text.Trim() != "" : basket.Count > 0 || lit != null || name.Text.Trim() != ""; doB.IsEnabled = can; doB.Opacity = can ? 1 : .38; }
    /** in choosing a folder: the one that would be given */ void Target_() { if (wish != Wish.Folder) return; var p = lit?.Path ?? here; placeT.Text = p is "" or New ? "" : Called(p); placeSign.Source = p is "" or New ? null : Signs.Tinted(Signs.For(p), Kept.Tone(p) ?? Signs.ToneFor(p) ?? Theme.FolderTone); Doing(); }
    void Tell() { if (!pane.IsVisible || asked == null || here == "") return; var t = cursor is { } c && (order.ContainsKey(c.Path) || c == lit || basket.Count == 0) ? c : basket.LastOrDefault(); info.Visibility = t != null || Real ? Visibility.Visible : Visibility.Hidden; if (t != null) info.Show([t.Path], here, $"{t.When.Ticks} {t.Size}"); else if (Real) info.Show([], here, whole.Count.ToString()); }
    /// <summary>Said for a while where the name stands.</summary>
    void Told(string s) { told.Text = s; told.Visibility = Visibility.Visible; Tray(); unsay.Stop(); unsay.Start(); }
    /// <summary>There is such a file already. It is shown as it lies there, and the careful answer is the one the keyboard stands on.</summary>
    async void Ask_(string file, Action<bool> then)
    {
        askB.Visibility = Path.IsPathFullyQualified(file) ? Visibility.Visible : Visibility.Collapsed; Card(Say.F("„{0}“ jau yra", Path.GetFileName(file)), false, then, 0, (Say.T("Atšaukti"), false, () => Answer(false)), (Say.T("Pakeisti"), true, () => Answer(true))); if (askB.Visibility != Visibility.Visible) return;
        var i = await Task.Run(() => { try { var f = new FileInfo(file); return f.Exists && f.Length >= 0 ? f : null; } catch { return null; } }); if (answer != then) return; if (i == null) { askB.Visibility = Visibility.Collapsed; return; } askB.Child = Quiet.Picture(i.FullName, 200, 128); askN.Visibility = Visibility.Visible; askN.Text = Questions.Date(i.LastWriteTime) + "     " + Shell.Size(i.Length);
    }
    /// <summary>Something Windows asks or says that we have no words of our own for: its text and its buttons, as they stand there.</summary>
    void Ask_(Asked a, Asked.Query q)
    {
        void Key(int id) { Shut(); given = true; if (id is 6 or 4 || id == 1 && q.Keys.Length > 1) { Back_(a); Vanish(); } a.Reply(id); } int out_ = Array.FindIndex(q.Keys, k => k.id is 2 or 7 or 8); if (out_ < 0) out_ = q.Keys.Length - 1; var main = Array.FindIndex(q.Keys, k => k.id is 6 or 1 or 4); if (main < 0) main = out_;
        askB.Visibility = Visibility.Collapsed; Card(q.Text, true, yes => Key(q.Keys[yes ? main : out_].id), 0, /* the careful one first, as in our own question */ q.Keys.OrderBy(k => k.id == q.Keys[out_].id ? 0 : 1).Select(k => (k.label, false, (Action)(() => Key(k.id)))).ToArray());
    }
    void Card(string text, bool long_, Action<bool> then, int at, params (string label, bool red, Action go)[] keys)
    {
        askT.Text = text; askT.FontSize = long_ ? 14.5 : 17; askT.FontWeight = long_ ? FontWeights.Normal : FontWeights.SemiBold; askT.MaxHeight = long_ ? 260 : 48; askT.LineHeight = long_ ? 22 : double.NaN; askN.Text = ""; askN.Visibility = Visibility.Collapsed; askB.Child = null; answer = then; askKeys.Clear(); askRow.Children.Clear(); askRow.ColumnDefinitions.Clear();
        foreach (var (label, red, go) in keys)
        {
            if (askKeys.Count > 0) askRow.ColumnDefinitions.Add(new() { Width = new GridLength(6) }); var t = Look.Say(label, 13.5, red ? Brushes.White : null, FontWeights.SemiBold); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 0, 0, 1); var b = Press(t, () => { if (answer != null) go(); }, red ? Look.Of("#C93F4F") : Look.Hover, red ? Look.Of("#D94F5F") : Look.Press); b.Margin = new Thickness(0);
            var r = new Border { CornerRadius = new CornerRadius(17), BorderThickness = new Thickness(1.5), Padding = new Thickness(2), Child = b }; Grid.SetColumn(r, askRow.ColumnDefinitions.Count); askRow.ColumnDefinitions.Add(new()); askRow.Children.Add(r); askKeys.Add((r, go));
        }
        Stand(at); ask.Visibility = Visibility.Visible; ask.Go(OpacityProperty, 1, 130, 0); var z = (ScaleTransform)askCard.RenderTransform; z.Go(ScaleTransform.ScaleXProperty, 1, 200, .96); z.Go(ScaleTransform.ScaleYProperty, 1, 200, .96); Focus();
    }
    void Stand(int at) { askAt = Math.Clamp(at, 0, askKeys.Count - 1); for (int i = 0; i < askKeys.Count; i++) askKeys[i].ring.BorderBrush = i == askAt ? Look.Of("#8CFFFFFF") : Brushes.Transparent; }
    void Shut() { answer = null; ask.Visibility = Visibility.Collapsed; askB.Child = null; }
    void Answer(bool yes) { var a = answer; Shut(); if (!yes && wish == Wish.Save) { name.Focus(); Stem(); } a?.Invoke(yes); }
    void Kinds_() { kindB.Visibility = wish != Wish.Folder && (asked?.Types is { Count: > 0 } || asked?.Types == null && label != "") ? Visibility.Visible : Visibility.Collapsed; kindT.Text = any ? Say.T("Visi failai") : Plain(label); kindB.ToolTip = kindT.Text.Length > 26 ? kindT.Text : null; }
    static string Plain(string s) { var p = Regex.Replace(s, @"\s*\((\*[^)]*)\)\s*$", "").Trim(); return p == "" ? s : p; }
    void Kinds()
    {
        if (asked?.Types is not { Count: > 0 } l) return; var m = new MenuModel(); int whole_ = l.FindIndex(x => new Sieve(exe, x).All); for (int i = 0; i < l.Count; i++) { int n = i; m.Lines.Add(new() { Text = Plain(l[i]), Checked = any ? i == whole_ : l[i] == label, Do = () => Sort(l[n], n, wish == Wish.Open && n == whole_) }); } if (wish == Wish.Open && whole_ < 0) { m.Lines.Add(Entry.Gap); m.Lines.Add(new() { Text = Say.T("Visi failai"), Checked = any, Do = () => Sort(label, -1, true) }); }
        var q = kindB.PointToScreen(new Point(0, 0)); MenuWindow.Show(m, new POINT { X = (int)q.X, Y = (int)q.Y - 4 }); void Sort(string s, int n, bool all) { if (asked == null) return; bool list = AsList; label = s; any = all; sieve = new Sieve(exe, s); if (n >= 0) asked.Kind_(n); Kinds_(); Sides(); Tools(); Read(false); }
    }
    /// <summary>Ticks and lists that the program has put into its dialog stand here as well.</summary>
    void Extras()
    {
        extras.Children.Clear(); if (asked == null) return; foreach (var e in asked.Extras)
        {
            var s = new StackPanel { Orientation = Orientation.Horizontal, Height = 32, Margin = new Thickness(8, 0, 22, 0), Background = Brushes.Transparent }; if (e.Tick) { var mark = Look.Icon("\uE73E", 11, Marks.InkOn(Look.Accent)); var box = new Border { Width = 20, Height = 20, CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1.4), Child = mark, VerticalAlignment = VerticalAlignment.Center }; void Show() { box.Background = e.On ? Look.Of(Look.Accent) : Brushes.Transparent; box.BorderBrush = e.On ? Brushes.Transparent : Look.Quiet; mark.Visibility = e.On ? Visibility.Visible : Visibility.Collapsed; } Show(); s.Children.Add(box); var t = Look.Say(e.Text, 13); t.Margin = new Thickness(10, 0, 0, 1); s.Children.Add(t); s.MouseLeftButtonUp += (_, a) => { a.Handled = true; e.On = !e.On; Show(); asked?.Set(e); }; }
            else { if (e.Text != "") { var t = Look.Say(e.Text, 13, Look.Quiet); t.Margin = new Thickness(0, 0, 10, 1); s.Children.Add(t); } var words = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(13, 0, 11, 0) }; var now = Look.Say(e.Chosen >= 0 && e.Chosen < e.Lines.Count ? e.Lines[e.Chosen] : "", 13); words.Children.Add(now); var fold = Look.Icon("\uE70D", 9, Look.Quiet); fold.Margin = new Thickness(9, 1, 0, 0); words.Children.Add(fold); Border b = null!; b = Press(words, () => { var m = new MenuModel(); for (int i = 0; i < e.Lines.Count; i++) { int n = i; m.Lines.Add(new() { Text = e.Lines[i], Checked = e.Chosen == i, Do = () => { e.Chosen = n; now.Text = e.Lines[n]; asked?.Set(e); } }); } var q = b.PointToScreen(new Point(0, 0)); MenuWindow.Show(m, new POINT { X = (int)q.X, Y = (int)q.Y - 4 }); }, Look.Hover, Look.Press); b.Height = 32; b.CornerRadius = new CornerRadius(11); b.Margin = new Thickness(0); s.Children.Add(b); } extras.Children.Add(s);
        }
        extras.Visibility = extras.Children.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /* ---- the end ---- */
    string[] last = []; void Give(string[] paths, bool sure) { if (asked is not { } a || given) return; given = true; last = paths; Remember(true, wish == Wish.Folder ? paths[0] : Path.GetDirectoryName(paths[0])); /* the front goes back to the program, and through its dialog to its window */ Back_(a); Vanish(); a.Give(paths, sure); }
    void Cancel() { if (asked is not { } a || given) return; if (answer != null) { Answer(false); return; } given = true; Back_(a); Vanish(); a.Cancel(); }
    async void Finish()
    {
        if (asked is not { } a || given || answer != null) return; if (wish == Wish.Folder) { var p = lit?.Path ?? here; if (p is not ("" or New)) Give([p], false); return; } if (wish == Wish.Save) { Save(); return; } if (basket.Count == 0) { if (name.Text.Trim() != "") Written(); else if (lit != null) Go(lit.Path); else if (cursor is { Folder: false } c) { basket.Add(c); Chose(); Finish(); } return; }
        var l = basket.Select(b => b.Path).ToArray(); var gone = await Task.Run(() => l.Where(p => !File.Exists(p)).ToHashSet()); if (asked != a || given) return; if (gone.Count > 0) { basket.RemoveAll(b => gone.Contains(b.Path)); Chose(); Told(Say.T("Failo nebėra")); Read(true); return; } Give(l, false);
    }
    /// <summary>A name or a path written by hand.</summary>
    async void Written()
    {
        var s = name.Text.Trim(); var a = asked; var l = (s.Contains('"') ? Regex.Matches(s, "\"([^\"]+)\"").Select(m => m.Groups[1].Value) : [s]).Select(Whole).ToArray(); if (l.Length == 0) return; if (!many) l = [l[0]]; var there = await Task.Run(() => l.Select(p => Directory.Exists(p) ? 1 : File.Exists(p) ? 2 : 0).ToArray()); if (asked != a || given) return;
        if (l.Length == 1 && there[0] == 1) { name.Text = ""; Go(l[0]); return; } if (there.All(t => t == 2)) { Give(l, false); return; } /* names may stand here without their endings */ if (l.Length == 1 && whole.FirstOrDefault(t => !t.Folder && (t.Name.Equals(s, StringComparison.CurrentCultureIgnoreCase) || Path.GetFileNameWithoutExtension(t.Path).Equals(s, StringComparison.CurrentCultureIgnoreCase))) is { } hit) { Give([hit.Path], false); return; } name.Foreground = Look.Danger; name.Focus();
    }
    bool saves; async void Save()
    {
        var s = name.Text.Trim(); var a = asked; if (s == "") return; if (here == "" && !Path.IsPathFullyQualified(s)) { /* where it would go to is not known yet */ if (saves) return; saves = true; try { for (int i = 0; i < 300 && asked == a && !given && here == ""; i++) await Task.Delay(20); } finally { saves = false; } if (asked == a && !given && here != "") Save(); return; } if (s.TrimEnd('\\').Split('\\', '/')[^1].IndexOfAny(['<', '>', '"', '|', '?', '*']) >= 0) { name.Foreground = Look.Danger; name.Focus(); return; } var p = Whole(s); var end = any ? null : sieve.End; var (dir, home, file) = await Task.Run(() => { bool d = Directory.Exists(p); return (d, Directory.Exists(Path.GetDirectoryName(p) ?? p), /* the one with the ending first: that is the one the program will write */ d ? null : end != null && !p.EndsWith(end, StringComparison.OrdinalIgnoreCase) && File.Exists(p + end) ? p + end : File.Exists(p) && !(end == null && Directory.EnumerateFiles(Path.GetDirectoryName(p)!, Path.GetFileName(p) + ".*").Any(f => f.Length > p.Length)) ? p : /* two that could be meant: Windows asks, and only it knows about which */ null); }); if (asked != a || given) return;
        if (dir) { name.Text = asked?.Name ?? ""; Go(p); return; } if (!home) { name.Foreground = Look.Danger; name.Focus(); return; } if (file == null) { Give([p], false); return; } Ask_(file, yes => { if (yes) Give([file], true); });
    }
    async void Paste() { var a = asked; var (f, words) = await Side.Ask(Pasted.Take); if (asked != a || a == null || given) return; if (f.Length > 0) { Bring(f); return; } if (words == null) return; var l = words.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(500).Select(x => x.Trim('"')).Where(Path.IsPathFullyQualified).ToArray(); if (l.Length > 0) Bring(l); }
    /// <summary>Files that come from outside: dropped here, or copied before.</summary>
    async void Bring(string[] f)
    {
        var a = asked; var l = await Task.Run(() => f.Take(2000).Select(p => (p, what: Directory.Exists(p) ? 1 : File.Exists(p) ? 2 : 0)).Where(x => x.what > 0).ToArray()); if (asked != a || a == null || given || l.Length == 0) return; var dir = l.FirstOrDefault(x => x.what == 1).p; var files_ = l.Where(x => x.what == 2).Select(x => x.p).ToArray(); if (wish == Wish.Folder) { Go(dir ?? Path.GetDirectoryName(l[0].p)!); return; } if (files_.Length == 0) { Go(dir!); return; }
        if (wish == Wish.Save) { touched = true; name.Text = Path.GetFileName(files_[0]); Go(Path.GetDirectoryName(files_[0])!); return; } if (!many) files_ = files_[..1]; var made = await Task.Run(() => files_.Select(p => { try { return Browser.Make(new FileInfo(p)); } catch { return null; } }).OfType<Thing>().ToList()); if (asked != a || given) return; if (!many) basket.Clear(); foreach (var t in made) if (!basket.Any(b => Same(b, t))) basket.Add(t); lit = null; cursor = made.LastOrDefault(); Focus(); Chose(); if (pane.IsVisible) Tell();
    }

    /* ---- the keys ---- */
    string typed = ""; long typedAt; void Typed(object o, TextCompositionEventArgs e)
    {
        if (asked == null || given || answer != null || Keyboard.FocusedElement is TextBox || e.Text.Length == 0 || char.IsControl(e.Text[0])) return; /* counted from when the keys were pressed: on a busy machine they come late, but not slower */ long now = e.Timestamp != 0 ? (uint)e.Timestamp : (uint)Environment.TickCount; if (now - typedAt is > 1100 or < 0) typed = ""; if (e.Text == " " && typed == "") return; typedAt = now; typed += e.Text; e.Handled = true; if (typed is "\\" or "/" or "%" || typed.Length == 2 && typed[1] == ':') { Way(true); way.Text = typed; way.CaretIndex = typed.Length; typed = ""; return; }
        if (wish == Wish.Save) { name.Focus(); name.Text = typed; name.CaretIndex = typed.Length; touched = true; typed = ""; return; } Jump();
    }
    /// <summary>True when a space belongs to the name being typed ("Akmuo 4142"): the letters came just now and a name goes on with a space there.</summary>
    bool Going(int at) => typed != "" && !typed.EndsWith(' ') && (at != 0 ? (uint)at : (uint)Environment.TickCount) - typedAt is >= 0 and <= 1100 && files.All.Any(t => t.Name.StartsWith(typed + " ", true, Say.Culture));
    void Jump()
    {
        /* the same letter again and again goes from one to the next */ var a = files.All; int from = typed.Length > 1 && typed.Distinct().Count() == 1 && cursor != null ? a.IndexOf(cursor) + 1 : 0; var q = typed.Distinct().Count() == 1 ? typed[..1] : typed; var hit = a.Skip(from).Concat(a.Take(from)).FirstOrDefault(t => t.Name.StartsWith(q, true, Say.Culture)) ?? (q.Length > 1 ? a.FirstOrDefault(t => t.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)) : null); if (hit != null) Step(hit, false);
    }
    void Step(Thing t, bool shift) { cursor = t; if (t.Folder) { lit = t; if (!many) basket.Clear(); if (!shift) anchor = t; } else { lit = null; if (Loose) { if (shift && anchor != null) Range(t); else anchor = t; } else { Take(t, false, shift); } } Chose(); if (Loose) Over(t); Into(t); }
    void Keys(object o, KeyEventArgs e)
    {
        Tips.Stop(); if (asked == null || given) { e.Handled = true; return; } var k = e.Key == K.System ? e.SystemKey : e.Key; bool ctrl = Keyboard.Modifiers == ModifierKeys.Control, alt = Keyboard.Modifiers == ModifierKeys.Alt, shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift); var at = Keyboard.FocusedElement as TextBox; e.Handled = true; if (at != null && at != way && at != find && at != name) { /* a name of a file is being written */ e.Handled = false; return; }
        if (answer != null) { e.Handled = true; if (k is K.Enter or K.Space) { if (!e.IsRepeat) askKeys[askAt].go(); } else if (k == K.Escape) Answer(false); else if (k == K.Tab) Stand((askAt + 1) % askKeys.Count); else if (k is K.Left or K.Right) Stand(askAt + (k == K.Right ? 1 : -1)); return; } if (Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift) && k == K.N) Fresh(); else if (ctrl && k == K.F) find.Focus(); else if (ctrl && k == K.L || alt && k == K.D) Way(true); else if (alt && k == K.Left) Back(); else if (alt && k == K.Up) Up(); else if (k == K.F5) Read(true); else if (alt && k == K.N && wish != Wish.Folder) { if (name.IsVisible) name.Focus(); }
        else if (k == K.Escape) { if (at == way) Way(false); else if (find.Text != "") { find.Text = ""; Focus(); } else Cancel(); }
        else if (at == way) { if (k == K.Enter) To(way.Text); else e.Handled = false; }
        else if (at == find) { if (k is K.Enter or K.Down && files.All.Count > 0) { Focus(); if (cursor == null) Step(files.All.FirstOrDefault(t => !t.Folder) ?? files.All[0], false); } else e.Handled = false; }
        else if (at == name) { if (k == K.Enter) Finish(); else if (ctrl && k == K.V && (Pasted.Files || Pasted.Picture && !Ops.HasText)) Paste(); else if (k == K.Down && wish != Wish.Save && files.All.Count > 0) { Focus(); Step(files.All[0], false); } else e.Handled = false; }
        else if (k == K.Enter) { if (lit != null && basket.Count == 0 && wish != Wish.Save && !(wish == Wish.Folder && ctrl)) Go(lit.Path); else if (many && cursor is { Folder: false } c && basket.Count == 0) { basket.Add(c); Chose(); Finish(); } else Finish(); }
        else if (k == K.Space && Going(e.Timestamp)) e.Handled = false; else if (k == K.Space) { if (cursor is { Folder: false } c && wish == Wish.Open) Take(c, true, false); } else if (k == K.Back) Up(); else if (k == K.F2) { if (cursor != null) Rename(cursor); } else if (ctrl && k == K.A) { if (many) { var have = basket.Select(b => b.Path).ToHashSet(StringComparer.OrdinalIgnoreCase); foreach (var t in files.All) if (!t.Folder && have.Add(t.Path)) basket.Add(t); Chose(); } } else if (ctrl && k == K.D) { basket.Clear(); lit = null; Chose(); } else if (ctrl && k == K.V) Paste();
        else if (k is K.Apps || shift && k == K.F10) { var q = files.PointToScreen(cursor == null ? new Point(40, roll.VerticalOffset + 40) : new Point(cursor.Box.X + 40, cursor.Box.Y + 30)); Menu_(cursor, new POINT { X = (int)q.X, Y = (int)q.Y }); }
        else if (k is K.Left or K.Right or K.Up or K.Down or K.Home or K.End or K.PageUp or K.PageDown && files.All.Count > 0)
        {
            typed = ""; var a = files.All; int i = cursor == null ? -1 : a.IndexOf(cursor), n = i; if (k == K.Home) n = 0; else if (k == K.End) n = a.Count - 1; else if (i < 0) n = 0; else if (k is K.PageUp or K.PageDown) { var b = a[i].Box; double y = b.Y + (k == K.PageDown ? 1 : -1) * Math.Max(60, roll.ViewportHeight - b.Height), x = b.X + b.Width / 2; n = a.IndexOf(a.MinBy(t => Math.Abs(t.Box.Y - y) * 4 + Math.Abs(t.Box.X + t.Box.Width / 2 - x))!); } else if (k == K.Left) n = Math.Max(0, i - 1); else if (k == K.Right) n = Math.Min(a.Count - 1, i + 1); else { var b = a[i].Box; double x = b.X + b.Width / 2; var rows = a.Where(t => k == K.Down ? t.Box.Y > b.Y + 1 : t.Box.Y < b.Y - 1).ToList(); if (rows.Count > 0) { double y = k == K.Down ? rows.Min(t => t.Box.Y) : rows.Max(t => t.Box.Y); n = a.IndexOf(rows.Where(t => Math.Abs(t.Box.Y - y) < 1).MinBy(t => Math.Abs(t.Box.X + t.Box.Width / 2 - x))!); } } Step(a[n], shift);
        }
        else e.Handled = false;
    }
}
