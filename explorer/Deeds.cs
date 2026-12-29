using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Onyx;

/// <summary>The buttons above the files. In a folder they stand always in the same places, and what cannot be done just now is only paler. On the first page there is little to do before something is chosen: there they stand beside its name, and only those that can be pressed.</summary>
public sealed partial class Browser
{
    readonly DockPanel strip = new() { Margin = new Thickness(0, 12, 0, 0), Height = 36, LastChildFill = false }; readonly StackPanel deeds = new() { Orientation = Orientation.Horizontal }, modes = new() { Orientation = Orientation.Horizontal }; readonly ScrollViewer sortRoll = new() { Height = 32, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false, Margin = new Thickness(24, 0, 28, 10) };
    readonly Dictionary<string, Border> deed = new(); string deedsOf = ""; [DllImport("user32")] static extern bool AddClipboardFormatListener(IntPtr h);

    /// <summary>A button with one of our signs, a word beside it, and a small arrow when it opens a menu.</summary>
    Border Deed(Panel to, string key, string sign, string tip, Action<Border> a, string? word = null, bool menu = false, Color? tone = null, bool on = false)
    {
        Border b = null!; b = Key("", () => a(b), double.NaN, 34, 13, null, 11); b.MinWidth = 36; var s = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(word == null ? 0 : 10, 0, word == null ? 0 : 11, 0) }; s.Children.Add(Emblem.Line(sign, 19, tone)); if (word != null) { var t = Look.Say(word, 12.5, Look.Of("#E2F4F4F5")); t.Margin = new Thickness(8, 0, 0, 1); s.Children.Add(t); }
        if (menu) { var v = Look.Icon("\uE70D", 8, Look.Quiet); v.Margin = new Thickness(word == null ? 3 : 7, 1, 0, 0); s.Children.Add(v); if (word == null) s.Margin = new Thickness(7, 0, 7, 0); } b.Child = s; b.ToolTip = tip; b.Margin = new Thickness(0, 0, 2, 0); System.Windows.Automation.AutomationProperties.SetName(b, tip); if (on) { b.Background = Look.Chosen; b.MouseLeave += (_, _) => b.Background = Look.Chosen; } to.Children.Add(b); deed[key] = b; return b;
    }
    void Part_(Panel to) { if (now.Path != "") to.Children.Add(new Border { Width = 1, Height = 18, Background = Look.Edge, Margin = new Thickness(6, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center }); }
    bool raised; /// <summary>On the first page they go up beside its name, where there is room for them.</summary>
    void Raise_()
    {
        bool up = now?.Path == "" && Room >= 640; if (up == raised) return; raised = up; Grid.SetRow(strip, up ? 0 : 1); Grid.SetColumn(strip, up ? 1 : 0); Grid.SetColumnSpan(strip, up ? 1 : 3); strip.Margin = up ? new Thickness(CrumbWide(HomeName) + 36, 1, 0, 1) : new Thickness(0, 12, 0, 0); DockPanel.SetDock(deeds, up ? Dock.Right : Dock.Left);
    }
    static string With(string what, string keys) => what + "   " + keys;
    /// <summary>The buttons are made anew only when other ones are needed.</summary>
    void Deeds()
    {
        Raise_(); bool unpack = Box_ is { } b and not Phone, wide = host == null && twin == null && now.Path != "" && (root_.ActualWidth > 1000 || !root_.IsLoaded); var look = $"{Bin_}|{unpack}|{Other_ != null}|{wide}|{wantPane}|{now.Path == ""}|{Look.Accent}"; if (look == deedsOf) { Can(); return; } deedsOf = look; deeds.Children.Clear(); tools.Children.Clear(); deed.Clear(); var red = Kind.Hex(0xFF6B7A);
        if (Bin_) { Deed(deeds, "restore", "back", Say.T("Atkurti"), _ => { var l = files.Chosen.Select(c => c.Path).ToList(); if (l.Count > 0) Side.Do(() => { Bin.Verb(l, "undelete"); Dispatcher.BeginInvoke(() => { Read(true); CountBin(); }); }); }, Say.T("Atkurti")); Deed(deeds, "delete", "delete", Say.T("Ištrinti visam laikui"), _ => Verb("delete"), null, false, red); Part_(deeds); Deed(deeds, "empty", "delete", Say.T("Išvalyti šiukšlinę"), _ => { var h = Hand_; Side.Do(() => { Bin.Empty(h); Dispatcher.BeginInvoke(() => { Read(true); CountBin(); }); }); }, Say.T("Išvalyti šiukšlinę"), false, red); }
        else
        {
            var add = Deed(deeds, "new", "new", Say.T("Naujas"), New, Say.T("Naujas"), true); var fill = Look.Of("#1AFFFFFF"); add.Background = fill; add.MouseEnter += (_, _) => add.Background = Look.Of("#2AFFFFFF"); add.MouseLeave += (_, _) => add.Background = fill; Part_(deeds);
            Deed(deeds, "cut", "cut", With(Say.T("Iškirpti"), Say.T("Ctrl+X")), _ => Verb("cut")); Deed(deeds, "copy", "copy", With(Say.T("Kopijuoti"), Say.T("Ctrl+C")), _ => Verb("copy")); Deed(deeds, "paste", "paste", With(Say.T("Įklijuoti"), Say.T("Ctrl+V")), _ => Lay_()); Deed(deeds, "rename", "rename", With(Say.T("Pervadinti"), "F2"), _ => Rename()); Deed(deeds, "share", "share", Say.T("Bendrinti"), _ => Hand_over()); Deed(deeds, "delete", "delete", With(Say.T("Šalinti"), "Del"), _ => Verb("delete"), null, false, red); Part_(deeds);
            if (unpack) Deed(deeds, "unpack", "unpack", Say.T("Išskleisti"), _ => Unfold(files.Chosen.Count == 0), Say.T("Išskleisti")); if (Other_ != null) { Deed(deeds, "copyover", "over", Say.T("Kopijuoti į kitą pusę"), _ => Across(false)); }
            Deed(deeds, "look", "look", Say.T("Peržiūrėti"), _ => Look_(!stage.On));
        }
        Deed(deeds, "more", "more", Say.T("Daugiau"), b => { var t = focus != null && files.Chosen.Contains(focus) ? focus : files.Chosen.FirstOrDefault(); Menu_(t, Foot(b)); });
        if (now.Path != "") Deed(tools, "sort", "sort", Say.T("Rikiuoti"), Order, Say.T("Rikiuoti"), true); Deed(tools, "view", "grid", Say.T("Rodinys"), Views_, Say.T("Rodinys"), true);
        if (wide || Other_ != null) Part_(tools); if (wide) Deed(tools, "pane", "pane", Say.T("Informacija"), _ => Paned(), null, false, null, wantPane); if (now.Path != "" || host != null) Deed(tools, "two", host != null ? "close" : "two", host != null ? Say.T("Uždaryti") : With(Say.T("Dvi pusės"), "F6"), _ => { if (Other_ != null) One(); else Two(); }, null, false, null, twin != null); Can(); Snug();
    }
    void Paned() { wantPane = !wantPane; Kept.Set("pane", wantPane ? "1" : "0"); Sides(); Strip(); Chose(); }
    /// <summary>Which of them can be pressed.</summary>
    void Can()
    {
        if (now == null || deed.Count == 0) return; var c = files.Chosen; int n = c.Count; var box = Box_; bool real = Real && !wrong && !away, home = now.Path == ""; void Set(string key, bool on) { if (!deed.TryGetValue(key, out var b) || b.IsEnabled == on) return; b.IsEnabled = on; b.Opacity = on ? 1 : .32; if (!on) b.Background = Brushes.Transparent; }
        Set("cut", n > 0 && real && c.Any(t => !t.Fixed)); Set("copy", n > 0 && !Bin_ && box is null or { Shut: false } && c.All(t => !t.Disc)); Set("paste", (real || box is Phone) && Ops.CanPaste); Set("rename", real && (n == 1 && !c.First().Fixed || n > 1 && Many)); Set("share", n is > 0 and <= 100 && box == null && !Bin_ && c.All(t => !t.Folder)); Set("delete", n > 0 && (Bin_ || real && c.Any(t => !t.Fixed)));
        Set("look", n > 0 && !Bin_); Set("restore", n > 0); Set("empty", whole.Count > 0); Set("unpack", box is { Shut: false } && whole.Count > 0); Set("copyover", n > 0 && Other_ is { Real: true }); Set("more", !home || n > 0); if (home) Snug();
    }
    /// <summary>Where there is little room the words go first, then what also stands in the menu.</summary>
    void Snug()
    {
        double room = strip.ActualWidth; if (room < 1 || deed.Count == 0) return; static TextBlock? Word(Border b) => ((StackPanel)b.Child).Children.OfType<TextBlock>().FirstOrDefault(t => t.FontFamily != Look.Icons); foreach (var b in deed.Values) { b.Visibility = now.Path != "" || b.IsEnabled ? Visibility.Visible : Visibility.Collapsed; if (Word(b) is { } w) w.Visibility = Visibility.Visible; }
        bool Fits() { var all = new Size(double.PositiveInfinity, double.PositiveInfinity); foreach (var b in deed.Values) { ((UIElement)b.Child).InvalidateMeasure(); b.InvalidateMeasure(); } deeds.InvalidateMeasure(); tools.InvalidateMeasure(); deeds.Measure(all); tools.Measure(all); return deeds.DesiredSize.Width + tools.DesiredSize.Width + 10 <= room; }
        foreach (var k in new[] { "view", "sort", "unpack", "new" }) { if (Fits()) return; if (deed.TryGetValue(k, out var b) && Word(b) is { } w) w.Visibility = Visibility.Collapsed; } foreach (var k in new[] { "share", "look", "cut", "rename", "sort", "pane", "copyover", "paste", "copy" }) { if (Fits()) return; if (deed.TryGetValue(k, out var b)) b.Visibility = Visibility.Collapsed; }
    }
    /** under a button, where its menu opens */ static POINT Foot(FrameworkElement e) { var p = e.PointToScreen(new Point(0, e.ActualHeight + 5)); return new POINT { X = (int)p.X, Y = (int)p.Y }; }

    void Lay_() { if (Box_ is Phone far) { Laid(far); return; } if (!Real) return; var f = now.Path; Side.Do(() => Ops.Paste(f)); }
    /// <summary>The pane of Windows for giving files to people and to other programs.</summary>
    void Hand_over()
    {
        var l = files.Chosen.Where(t => !t.Folder).Select(t => t.Path).ToList(); if (l.Count == 0) return; var h = Hand_; try
        {
            var m = Windows.ApplicationModel.DataTransfer.DataTransferManagerInterop.GetForWindow(h); void Wanted(Windows.ApplicationModel.DataTransfer.DataTransferManager s, Windows.ApplicationModel.DataTransfer.DataRequestedEventArgs e)
            {
                m.DataRequested -= Wanted; var r = e.Request; var wait = r.GetDeferral(); r.Data.Properties.Title = l.Count == 1 ? Path.GetFileName(l[0]) : Menus.Count(l.Count);
                Task.Run(async () => { try { var all = new List<Windows.Storage.IStorageItem>(); foreach (var p in l) all.Add(await Windows.Storage.StorageFile.GetFileFromPathAsync(p)); r.Data.SetStorageItems(all); } catch (Exception x) { App.Note(x); } finally { wait.Complete(); } });
            }
            m.DataRequested += Wanted; try { Windows.ApplicationModel.DataTransfer.DataTransferManagerInterop.ShowShareUIForWindow(h); } catch { m.DataRequested -= Wanted; throw; }
        }
        catch (Exception x) { App.Note(x); }
    }

    /* ---- the line above the files ---- */
    void Strip()
    {
        bool home = now.Path == "" && find.Text == ""; Deeds(); var among = found ?? whole; var kinds = among.Where(t => !t.Disc).GroupBy(t => t.Folder ? Kind.Folder : t.Sort).Select(g => (kind: g.Key, n: g.Count())).ToList(); if (only != null && kinds.All(k => k.kind != only)) kinds.Add((only, 0)); kinds = kinds.OrderBy(k => Array.IndexOf(Kind.All, k.kind)).ToList(); bool some = kinds.Count > 1 && (now.Path != "" || found != null); var mark = some ? $"{among.Count}|{only?.Name}|{Look.Accent}|" + string.Join("|", kinds.Select(k => k.kind.Name + k.n)) : "";
        /* while a search goes on they stand still as long as nothing in them changes */ if (mark != chipsOf || mark == "") { chipsOf = mark; chips.Children.Clear(); if (some) { Chip(null, Say.T("Visi"), among.Count); foreach (var (kind, n) in kinds) Chip(kind, kind.Name, n); } } sortRoll.Visibility = some ? Visibility.Visible : Visibility.Collapsed;
        modes.Children.Clear(); void Mode(string sign, string tip, bool list) { bool on = files.List == list; var k = Key("", () => AsList(list), 32, 28, 13, null, 9); k.Child = Emblem.Line(sign, 17, on ? null : Color.FromArgb(0x90, 0xF4, 0xF4, 0xF5), on ? null : Color.FromArgb(0x90, 0xF4, 0xF4, 0xF5)); if (on) { k.Background = Look.Chosen; k.MouseLeave += (_, _) => k.Background = Look.Chosen; } k.ToolTip = tip; k.Margin = new Thickness(2, 0, 0, 0); modes.Children.Add(k); } Mode("grid", Say.T("Tinklelis"), false); Mode("list", Say.T("Sąrašas"), true); modes.Visibility = home ? Visibility.Collapsed : Visibility.Visible;
        sizer.Visibility = files.Home ? Visibility.Collapsed : Visibility.Visible; sizer.At(files.List ? SliderOf(Line) : files.High); bool rows = files.List && !home; cols.Visibility = rows && files.All.Count > 0 ? Visibility.Visible : Visibility.Collapsed; if (rows) Heads();
    }
    void Order(Border from)
    {
        var m = new MenuModel(); foreach (var (t, k) in Columns.Known.Select(k => (k.name, k.key)).Prepend((Say.T("Pavadinimas"), "name"))) m.Lines.Add(new() { Text = t, Checked = by == k, Do = () => { if (by != k) Sort(k); } });
        m.Lines.Add(Entry.Gap); m.Lines.Add(new() { Text = Say.T("Atvirkščiai"), Checked = down, Do = () => Sort(by) }); m.Lines.Add(new() { Text = Say.T("Grupuoti"), Checked = Parts, Do = () => { Kept.Set("groups", Parts ? "0" : "1"); Show_(false); } }); MenuWindow.Show(m, Foot(from));
    }
    void Views_(Border from)
    {
        var m = new MenuModel(); bool home = now.Path == ""; if (!home)
        {
            void Size(string t, double high) => m.Lines.Add(new() { Text = t, Checked = !files.List && Math.Abs(files.High - high) < 30, Do = () => { AsList(false); Zoom(high); } }); Size(Say.T("Didelės piktogramos"), 300); Size(Say.T("Vidutinės piktogramos"), 190); Size(Say.T("Mažos piktogramos"), 100); m.Lines.Add(new() { Text = Say.T("Sąrašas"), Checked = files.List, Do = () => AsList(true) }); if (files.List) m.Lines.Add(new() { Text = Say.T("Stulpeliai"), More = () => Task.FromResult(ColumnLines()) }); m.Lines.Add(Entry.Gap);
        }
        var h = host ?? this; m.Lines.Add(new() { Text = Say.T("Šoninė juosta"), Keys = Say.T("Ctrl+B"), Checked = !h.Railed, Enabled = !h.Tight, Do = h.Fold }); if (!home && host == null && twin == null && root_.ActualWidth > 1000) m.Lines.Add(new() { Text = Say.T("Informacija"), Checked = wantPane, Do = Paned }); if (!home || Other_ != null) m.Lines.Add(new() { Text = Say.T("Dvi pusės"), Keys = "F6", Checked = Other_ != null, Do = () => { if (Other_ != null) One(); else Two(); } });
        m.Lines.Add(Entry.Gap); m.Lines.Add(new() { Text = Say.T("Failų galūnės"), Checked = Ends.Endings, Do = () => Ends.Turn("HideFileExt", Ends.Endings ? 1 : 0) }); m.Lines.Add(new() { Text = Say.T("Paslėpti failai"), Keys = Say.T("Ctrl+H"), Checked = Ends.Hidden, Do = Veiled }); MenuWindow.Show(m, Foot(from));
    }
    void New(Border from)
    {
        var dir = now.Path; var m = new MenuModel(); if (Real && !wrong)
        {
            m.Lines.Add(new() { Glyph = "\uE8F4", Text = Say.T("Aplankas"), Keys = Say.T("Ctrl+Shift+N"), Do = NewFolder }); m.Lines.Add(new() { Glyph = "\uE8A5", Text = Say.T("Teksto dokumentas"), Do = () => NewText(dir) });
            /* what other programs can make: Windows keeps the list */ if (Menus.ForPlace(new Mine(this) { Folder = dir }).Lines.FirstOrDefault(l => l.Text == Say.T("Naujas"))?.More is { } others) m.Lines.Add(new() { Glyph = "\uE712", Text = Say.T("Daugiau"), More = others }); m.Lines.Add(Entry.Gap);
        }
        var h = host ?? this; m.Lines.Add(new() { Glyph = "\uE737", Text = Say.T("Nauja kortelė"), Keys = Say.T("Ctrl+T"), Do = () => h.NewTab("") }); m.Lines.Add(new() { Glyph = "\uE8A7", Text = Say.T("Naujas langas"), Keys = Say.T("Ctrl+N"), Do = () => App.Browse("") }); MenuWindow.Show(m, Foot(from));
    }
    void NewText(string dir)
    {
        string? made = null; try { string n = Say.T("Naujas tekstas"), f = Path.Combine(dir, n + ".txt"); for (int i = 2; File.Exists(f) || Directory.Exists(f); i++) f = Path.Combine(dir, $"{n} ({i}).txt"); made = f; File.WriteAllText(f, ""); Carry.Made(f); fresh = f; Read(true); }
        catch (UnauthorizedAccessException) when (made != null) { Side.Do(() => { if (Carry.New(dir, Path.GetFileName(made), false)) Dispatcher.BeginInvoke(() => { if (now.Path == dir) { fresh = made; Read(true); } }); }); }
        catch (Exception x) { Packs.Fell(Say.T("Nepavyko sukurti"), x); }
    }
}
