using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using Windows_ = Onyx.Lines;

namespace Onyx;

/// <summary>Which lines a menu has, for files and for the empty place between them.</summary>
public static class Menus
{
    /* one quiet colour for each sort of thing a line does */
    static readonly Color Go = Kind.Hex(0x8FBDF5), Make = Kind.Hex(0x86D3A4), Turned = Kind.Hex(0xF2B27A), Paint = Kind.Hex(0xEE9CC0), Move = Kind.Hex(0xB9A6F2), Pack = Kind.Hex(0xE2C274), Tool = Kind.Hex(0x7FCAD6), Plain = Kind.Hex(0xB4AFBC), Adobe = Kind.Hex(0x5DB8FF);
    static void Start(string what, string? args = null, string? dir = null) { Native.AllowSetForegroundWindow(-1); Process.Start(new ProcessStartInfo(what, args ?? "") { UseShellExecute = true, WorkingDirectory = dir ?? "" }); }
    static void Run(string exe, params string[] args) { var i = new ProcessStartInfo(exe) { UseShellExecute = false }; foreach (var a in args) i.ArgumentList.Add(a); Native.AllowSetForegroundWindow(-1); Process.Start(i); }
    /* not every Windows has the new terminal */
    static void Terminal(string dir) { /* its own words are parted by ";", which may stand in a name: so the folder is given beside them */ try { Start("wt.exe", "-d .", dir); } catch { Start("powershell.exe", "-NoLogo", dir); } }
    static string? photoshop; static bool looked;
    static string? Photoshop { get { if (looked) return photoshop; try { photoshop = Directory.GetDirectories(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Adobe"), "Adobe Photoshop 20*").OrderByDescending(d => d).Select(d => Path.Combine(d, "Photoshop.exe")).FirstOrDefault(File.Exists); } catch { } if (photoshop == null) try { using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\Photoshop.exe"); if (k?.GetValue(null) is string f && File.Exists(f.Trim('"'))) photoshop = f.Trim('"'); } catch { } looked = true; return photoshop; } }
    /// <summary>What takes a moment to find is found before it is asked for.</summary>
    public static void Warm() { _ = Photoshop; _ = Kind.Bar; }
    static ImageSource? stone; static ImageSource Stone => stone ??= Look.Stone();
    /// <summary>The program that sets the desktop's picture or film; it lies beside our other programs.</summary>
    static string? Wall => Kind.Wall;
    /// <summary>What Windows and other programs would offer, asked for once and only when wanted.</summary>
    static Func<Task<List<Entry>>> Rest(Place p, Func<ShellMenu, List<ShellEntry>> pick, Func<List<Entry>, List<Entry>>? then = null)
    {
        Task<List<Entry>>? got = null; return () => got is { IsFaulted: false } ? got : got = Ask(); async Task<List<Entry>> Ask() { var l = await Side.Ask(() => { var m = new ShellMenu(p.Files, p.Folder, IntPtr.Zero, true) { Home = System.Windows.Threading.Dispatcher.CurrentDispatcher }; return pick(m).Select(e => Of(m, e)).ToList(); }, 9000); return then == null ? l : then(l); }
    }
    static Entry Of(ShellMenu m, ShellEntry e) { var (g, c) = Sign(e); return new() { Separator = e.Separator, Text = e.Text, Enabled = e.Enabled, Checked = e.Checked, Image = g == "" ? e.Icon : null, Glyph = g, Tint = c, More = e.Children == null ? null : () => Task.FromResult(e.Children.Select(k => Of(m, k)).ToList()), Do = () => Side.With(m.Home!, () => { Native.AllowSetForegroundWindow(-1); m.Run(e); }) }; }

    /* Windows' own lines have no signs: they get ours, other programs keep theirs */
    static readonly Dictionary<string, (string, Color)> signs = new() { ["print"] = ("\uE749", Plain), ["windows.modernshare"] = ("\uE72D", Go), ["previousversions"] = ("\uE81C", Turned), ["link"] = ("\uE8AD", Move), ["edit"] = ("\uE70F", Paint), ["runas"] = ("\uEA18", Pack), ["runasuser"] = ("\uE7EE", Plain), ["openas"] = ("\uE7AC", Go), ["install"] = ("\uE896", Make), ["play"] = ("\uE768", Make), ["format"] = ("\uEDA2", Plain), ["eject"] = ("\uF847", Plain), ["preview"] = ("\uE8FF", Go), ["troubleshootcompatibility"] = ("\uE90F", Plain), ["opencontainingfolder"] = ("\uE838", Go), ["mount"] = ("\uE958", Tool), ["burn"] = ("\uE958", Turned), ["properties"] = ("\uE946", Go), ["newfolder"] = ("\uE8F4", Make), ["newlink"] = ("\uE71B", Move) };
    static (string, Color?) Sign(ShellEntry e)
    {
        if (e.Verb != null && signs.TryGetValue(e.Verb, out var s)) return s; if (e.Icon != null || e.Separator) return ("", null);
        if (e.Children != null) { if (Is(e, Windows_.SendTo)) return ("\uE724", Go); if (Is(e, Windows_.Access)) return ("\uE716", Tool); if (Is(e, Windows_.Cast)) return ("\uE7F4", Tool); } return ("", null);
    }
    static bool Is(ShellEntry e, params string[] starts) => starts.Any(s => e.Text.StartsWith(s, StringComparison.CurrentCultureIgnoreCase));
    /* what the first list already has, or what only leads back into Windows' own folders and lists */
    static readonly HashSet<string> Known = ["open", "onyxopen", "opennewprocess", "opennewwindow", "opennewtab", "cut", "copy", "paste", "pastelink", "delete", "rename", "properties", "copyaspath", "windows.share", "refresh", "undo", "redo", "rotate90", "rotate270", "setdesktopwallpaper", "pintohome", "pintohomefile", "unpinfromhome", "pintostartscreen", "extract", "powershell", "cmd", "wsl", "find", "opencontaining", "personalize", "display", /* the photo program's and the terminal's own lines: ours do the same */ "{bfe0e2a4-c70c-4ad7-ac3d-10d1ecebb5b4}", "{9f156763-7844-4dc4-b2b1-901f640f5155}"];
    static bool Mine(ShellEntry e) => e.Verb != null && Known.Contains(e.Verb) || Is(e, Windows_.Rest) || e.Children != null && (e.Children.All(c => !c.Enabled || c.Separator) || Has(e, "openas") || Has(e, "newfolder") || Is(e, Windows_.OpenWith));
    static bool Has(ShellEntry e, string verb) => e.Children?.Any(c => c.Verb == verb) == true;
    static List<ShellEntry> Others(List<ShellEntry> all)
    {
        var l = all.Where(e => !e.Separator && !Mine(e)).ToList(); foreach (var e in l) if (e.Children != null && Is(e, Windows_.SendTo)) e.Children.RemoveAll(c => c.Text.StartsWith('.') || Windows_.Zip.Contains(c.Text));
        /* first what other programs add, then what Windows does with the file, last who else may have it */
        int Rank(ShellEntry e) => e.Verb is "windows.modernshare" or "previousversions" or "link" || e.Children != null && Sign(e).Item1 != "" ? 2 : e.Verb is "print" or "edit" or "runas" or "runasuser" or "troubleshootcompatibility" ? 1 : 0; int Late(ShellEntry e) => e.Verb == "windows.modernshare" ? 0 : Is(e, Windows_.SendTo) ? 1 : e.Verb == "link" ? 2 : e.Verb == "previousversions" ? 4 : 3;
        var o = new List<ShellEntry>(); foreach (var part in l.GroupBy(Rank).OrderBy(g => g.Key)) { if (o.Count > 0) o.Add(new() { Separator = true }); o.AddRange(part.Key == 2 ? part.OrderBy(Late) : part); } return o;
    }
    static List<Entry> OpenWith(string one, List<Entry> l)
    {
        l.RemoveAll(e => e.Text.StartsWith("Onyx ") || e.Text.Contains("Microsoft Store")); var o = new List<Entry>(); void Ours(string? exe, string name) { if (exe != null) o.Add(new() { Image = Stone, Text = name, Do = () => Run(exe, one) }); }
        var k = Kind.Of(one); if (k == Kind.Film || k == Kind.Music) Ours(Kind.Player, Say.T("Onyx Grotuvas")); if (k == Kind.Film || k == Kind.Photo) Ours(Kind.Viewer, Say.T("Onyx Nuotraukos")); if (o.Count > 0 && l.Any(e => !e.Separator)) o.Add(Entry.Gap); o.AddRange(l); while (o.Count > 0 && o[^1].Separator) o.RemoveAt(o.Count - 1); return o;
    }
    static readonly HashSet<string> turns = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".tif", ".tiff", ".heic", ".heif" }, walls = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".jfif", ".png", ".bmp", ".tif", ".tiff" };
    static bool Can(HashSet<string> s, string f) => s.Contains(Path.GetExtension(f));
    /// <summary>The colours a folder can be given.</summary>
    public static readonly (string name, uint tone)[] Tones = [(Say.T("Rožinė"), 0xE8609F), (Say.T("Raudona"), 0xE5535F), (Say.T("Oranžinė"), 0xF0894A), (Say.T("Geltona"), 0xE3B341), (Say.T("Žalia"), 0x55B873), (Say.T("Žydra"), 0x36B3C9), (Say.T("Mėlyna"), 0x4F93F0), (Say.T("Violetinė"), 0x8C7BF2), (Say.T("Ruda"), 0xA98467), (Say.T("Pilka"), 0x8D8896)];

    /// <summary>Opens what is chosen: in our own programs what they know, everything else the way Windows would.</summary>
    internal static void OpenAll(Place p, Action<string>? open)
    {
        var rest = new List<string>(); var done = new HashSet<string>(); foreach (var f in p.Files) { if (p.IsDir(f)) { if (p.Files.Count == 1 && open != null) open(f); else App.Browse(f); } else if (p.Files.Count == 1 && Box.Takes(f)) (open ?? (x => App.Browse(x)))(f); /* our programs show the neighbours themselves: one start is enough */ else if (Kind.Ours(f) is { } exe) { if (done.Add(exe)) Kind.Open(f); } else rest.Add(f); }
        if (rest.Count > 0) Native.AllowSetForegroundWindow(-1); if (rest.Count > 0) Side.Do(() => Shell.Verb(rest, "open", IntPtr.Zero, p.Folder));
    }
    public static MenuModel ForFiles(Place p, Action<string>? open = null)
    {
        var one = p.Files.Count == 1 ? p.Files[0] : null; bool folder = one != null && p.IsDir(one), real = true; var files = new List<string>(); int asked = 0; foreach (var f in p.Files) { /* of many files the first few hundred tell what they are */ if (asked++ > 300) { if (files.Count + 1 == asked) files = p.Files.ToList(); break; } if (p.Folders != null) { if (!p.Folders.Contains(f)) files.Add(f); } else if (File.Exists(f)) files.Add(f); else if (!Directory.Exists(f)) { real = false; files = []; break; } } var kind = files.Count == p.Files.Count && files.Count > 0 && files.All(f => Kind.Of(f) == Kind.Of(files[0])) ? Kind.Of(files[0]) : null; var m = new MenuModel(); var up = real ? Path.GetDirectoryName(p.Files[0]) : null; bool disc = folder && up == null, still = p.Still || p.Files.Any(Fixed.Is);
        m.Title = one != null ? (Path.GetFileName(one.TrimEnd('\\')) is { Length: > 0 } n && !one.StartsWith("::") ? n : p.Title ?? one) : Count(p.Files.Count); var lead = one ?? p.Files[0]; if (folder && !disc && Info.Sign(one!) is System.Windows.Media.Imaging.BitmapSource sign) m.Picture = sign; else if (disc && Signs.Get("drive") is { } drive) { m.Title = Info.Disc(one!); m.Picture = drive; } else m.Fetch = () => Images.Thumb(lead, 128);
        m.Facts = () => { try { if (disc) { var d = new DriveInfo(one!); return Say.F("laisva {0}", Shell.Size(d.AvailableFreeSpace)); } if (folder) { int k = Directory.EnumerateFileSystemEntries(one!).Take(1000).Count(); return k == 0 ? Say.T("Tuščias aplankas") : Count(k) + (k == 1000 ? "+" : ""); } if (one == null) { long all = p.Files.Where(File.Exists).Sum(f => new FileInfo(f).Length); return Shell.Size(all); } var i = new FileInfo(one); if (!i.Exists) return null; var z = Images.IsPhoto(one) ? Images.Dimensions(one) : null; var e = i.Extension.TrimStart('.').ToUpperInvariant(); return (e == "" ? Say.T("Failas") : e) + "   " + Shell.Size(i.Length) + (z is { } v ? $"   {v.w} × {v.h}" : ""); } catch { return null; } };
        if (real && !still) m.Main.AddRange(((Entry[])[new() { Glyph = "\uE8C6", Text = Say.T("Iškirpti"), Tint = Turned, Do = () => p.Verb("cut") }, new() { Glyph = "\uE8C8", Text = Say.T("Kopijuoti"), Tint = Go, Do = () => p.Verb("copy") }, new() { Glyph = "\uE8AC", Text = Say.T("Pervadinti"), Tint = Move, Enabled = p.Named, Do = p.Rename }, new() { Glyph = "\uE74D", Text = Say.T("Šalinti"), Danger = true, Do = () => p.Verb("delete") }]).Where(e => e.Enabled));
        var with = one != null && real && !folder ? Kind.Ours(one) : null; m.Lines.Add(new() { Glyph = folder ? "\uE838" : "\uE8E5", Tint = Go, Image = with != null ? Stone : null, Text = Say.T("Atidaryti"), Keys = Say.T("Enter"), Do = () => { if (real) OpenAll(p, open); else p.Verb("open"); } });
        if (folder && open != null) m.Lines.Add(new() { Glyph = "\uE8A7", Tint = Go, Text = Say.T("Atidaryti naujame lange"), Do = () => App.Browse(one!) }); if (folder && open != null && p is IBeside two) m.Lines.Add(new() { Glyph = "\uE89A", Tint = Go, Text = Say.T("Atidaryti kitoje pusėje"), Do = () => two.Beside(one!) });
        if (one != null && !folder && real && Path.GetExtension(one).ToLowerInvariant() is not (".exe" or ".msi" or ".com" or ".scr" or ".lnk" or ".url" or "")) m.Lines.Add(new() { Glyph = "\uE7AC", Tint = Go, Text = Say.T("Atidaryti su"), More = Rest(p, s => { var all = s.Read(); return all.FirstOrDefault(e => Has(e, "openas") || e.Children != null && Is(e, Windows_.OpenWith))?.Children ?? [.. all.Where(e => e.Verb == "openas")]; }, l => OpenWith(one, l)) });
        if (kind == Kind.Photo && Photoshop != null) m.Lines.Add(new() { Glyph = "\uE70F", Tint = Adobe, Text = Say.T("Redaguoti su „Photoshop“"), Do = () => Run(Photoshop!, [.. files]) });
        if (kind == Kind.Photo && files.All(f => Can(turns, f))) { void Turn(string v) => Side.Do(() => { foreach (var f in files) Shell.Verb([f], v, IntPtr.Zero); Application.Current?.Dispatcher.BeginInvoke(p.Refresh); }); m.Lines.Add(new() { Glyph = "\uE7AD", Tint = Turned, Text = Say.T("Pasukti"), More = () => Task.FromResult<List<Entry>>([new() { Glyph = "\uE7A7", Tint = Turned, Text = Say.T("Į kairę"), Do = () => Turn("rotate270") }, new() { Glyph = "\uE7A6", Tint = Turned, Text = Say.T("Į dešinę"), Do = () => Turn("rotate90") }]) }); }
        if (one != null && (kind == Kind.Photo && (Can(walls, one) || Wall != null) || kind == Kind.Film && Wall != null)) m.Lines.Add(new() { Glyph = "\uE91B", Tint = Paint, Text = Say.T("Nustatyti fonu"), Do = () => { if (Wall is { } w) Run(w, "--set", one); else Task.Run(() => { try { Desk.Set(one); } catch (Exception x) { App.Note(x); } }); } });
        if (folder && !disc && p is not ExplorerPlace) m.Lines.Add(new() { Glyph = "\uE790", Tint = Kept.Tone(one!) ?? Paint, Text = Say.T("Spalva"), More = () => { var now = Kept.Tone(one!); Entry Dot(string name, Color? c) => new() { Text = name, Dot = c ?? Look.Accent, Checked = now == c, Do = () => { Kept.Tone(one!, c); p.Refresh(); } }; var l = Tones.Select(t => Dot(t.name, Kind.Hex(t.tone))).ToList(); l.Insert(0, Dot(Say.T("Įprasta"), null)); l.Insert(1, Entry.Gap); return Task.FromResult(l); } });
        if (folder) { bool pinned = Kept.Pinned(one!); m.Lines.Add(new() { Glyph = pinned ? "\uE77A" : "\uE718", Tint = Pack, Text = pinned ? Say.T("Atsegti") : Say.T("Prisegti"), Do = () => Kept.Pin(one!, !pinned) }); m.Lines.Add(new() { Glyph = "\uE756", Tint = Make, Text = Say.T("Atidaryti terminale"), Do = () => Terminal(one!) }); } if (p is IFront { OnFront: true } front) m.Lines.Add(new() { Glyph = "\uED1A", Tint = Plain, Text = Say.T("Nerodyti pradžioje"), Do = front.Forget });
        if (real)
        {
            m.Lines.Add(Entry.Gap); if (one != null && !folder && Box.Can(one)) m.Lines.Add(new() { Glyph = "\uE838", Tint = Pack, Text = Say.T("Išskleisti čia"), Do = () => Packs.Do(() => { try { return Packs.Unpack(one); } catch (InvalidDataException x) when (x.Message == "locked" && Box.On) { /* there it is asked for the word */ Application.Current?.Dispatcher.BeginInvoke(() => App.Browse(one)); return ""; } }, Say.T("Nepavyko išskleisti")) }); else if (!disc && !p.Files.Any(Fixed.Is)) m.Lines.Add(new() { Glyph = "\uF012", Tint = Pack, Text = Say.T("Suspausti į ZIP"), Do = () => Packs.Do(() => Packs.Pack(p.Files.ToList()), Say.T("Nepavyko suspausti")) });
            if (still && !disc) m.Lines.Add(new() { Glyph = "\uE8C8", Tint = Go, Text = Say.T("Kopijuoti"), Do = () => p.Verb("copy") }); m.Lines.Add(new() { Glyph = "\uE71B", Tint = Plain, Text = Say.T("Kopijuoti kelią"), Do = () => Ops.Text(string.Join(Environment.NewLine, p.Files)) }); m.Lines.Add(Entry.Gap); m.Lines.Add(new() { Glyph = "\uE946", Tint = Plain, Text = Say.T("Ypatybės"), Keys = Say.T("Alt+Enter"), Do = () => InfoWindow.Open(p.Files.ToList()) });
        }
        /* Windows has no menu for what lies in different folders */ if (!p.Apart) m.Lines.Add(new() { Glyph = "\uE712", Tint = Plain, Text = Say.T("Daugiau"), More = Rest(p, s => Others(s.Read())) }); return m;
    }
    /* a bar from before it had pages would only start once more */
    static bool KnowsPages(string exe) { try { return File.ReadAllBytes(exe).AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes("--settings\0")) >= 0; } catch { return false; } }
    public static void Settings(string page, string old) { if (Kind.Bar is { } b && KnowsPages(b)) Run(b, "--settings", page); else Start(old); }
    public static MenuModel ForPlace(Place p, Action? newFolder = null)
    {
        var m = new MenuModel(); var s = p.State; bool real = p.Real;
        m.Main.AddRange([new() { Glyph = "\uE8F4", Tint = Make, Text = Say.T("Aplankas"), Enabled = real, Do = newFolder ?? (() => MakeFolder(p)) }, new() { Glyph = "\uE77F", Tint = Go, Text = Say.T("Įklijuoti"), Enabled = real && CanPaste(), Do = p.Paste }, new() { Glyph = "\uE72C", Tint = Tool, Text = Say.T("Atnaujinti"), Do = p.Refresh }, new() { Glyph = "\uE756", Tint = Move, Text = Say.T("Terminalas"), Enabled = real, Do = () => Terminal(p.Folder!) }]);
        Entry View(string t, uint mode, int px) => new() { Text = t, Checked = s.mode == mode && (mode != 1 || Math.Abs(s.px - px) < 12), Do = () => p.Size(mode, px) };
        m.Lines.Add(new() { Glyph = "\uE8A9", Tint = Go, Text = Say.T("Rodinys"), More = () => Task.FromResult<List<Entry>>(p.Desktop ? [View(Say.T("Didelės piktogramos"), 1, 96), View(Say.T("Vidutinės piktogramos"), 1, 48), View(Say.T("Mažos piktogramos"), 1, 32), .. p.Icons is { } shown ? new Entry[] { Entry.Gap, new() { Text = Say.T("Rodyti piktogramas"), Checked = shown, Do = () => p.Icons = !shown } } : []] : p is ExplorerPlace ? [View(Say.T("Labai didelės"), 1, 256), View(Say.T("Didelės"), 1, 96), View(Say.T("Vidutinės"), 1, 48), Entry.Gap, View(Say.T("Sąrašas"), 3, 16), View(Say.T("Išsamiai"), 4, 16), View(Say.T("Išklotinės"), 6, 48)] : [View(Say.T("Sąrašas"), 4, 16), Entry.Gap, View(Say.T("Didelės nuotraukos"), 1, 300), View(Say.T("Vidutinės nuotraukos"), 1, 200), View(Say.T("Mažos nuotraukos"), 1, 130)]) });
        Entry By(string t, string k) => new() { Text = t, Checked = s.by == k, Do = () => p.Sort(k) }; m.Lines.Add(new() { Glyph = "\uE8CB", Tint = Move, Text = Say.T("Rikiuoti"), More = () => Task.FromResult<List<Entry>>([By(Say.T("Pavadinimas"), "name"), By(Say.T("Data"), "date"), By(Say.T("Dydis"), "size"), By(Say.T("Tipas"), "type")]) });
        if (real) m.Lines.Add(new() { Glyph = "\uE710", Tint = Make, Text = Say.T("Naujas"), More = Rest(p, x => x.Read().LastOrDefault(e => Has(e, "newfolder"))?.Children ?? []) });
        m.Lines.Add(Entry.Gap); if (real && p is ExplorerPlace && !p.Desktop) m.Lines.Add(new() { Glyph = "\uE8A7", Tint = Go, Text = Say.T("Atidaryti „Onyx“ lange"), Do = () => App.Browse(p.Folder!) });
        if (p.Desktop) { m.Lines.Add(new() { Glyph = "\uE91B", Tint = Paint, Text = Say.T("Fonas"), Do = () => { if (Wall is { } w) Run(w, "--pick"); else Settings("look", "ms-settings:personalization-background"); } }); m.Lines.Add(new() { Glyph = "\uE7F4", Tint = Tool, Text = Say.T("Ekranas"), Do = () => Settings("screen", "ms-settings:display") }); m.Lines.Add(new() { Glyph = "\uE771", Tint = Turned, Text = Say.T("Išvaizda"), Do = () => Settings("look", "ms-settings:personalization") }); m.Lines.Add(Entry.Gap); }
        else if (real) m.Lines.Add(new() { Glyph = "\uE946", Tint = Plain, Text = Say.T("Ypatybės"), Do = () => InfoWindow.Open([p.Folder!]) }); m.Lines.Add(new() { Glyph = "\uE712", Tint = Plain, Text = Say.T("Daugiau"), More = Rest(p, x => Others(x.Read())) }); return m;
    }
    /// <summary>In the bin: bring back, throw away for good, or empty it all. Windows itself asks before anything is lost.</summary>
    public static MenuModel ForBin(ICollection<string> chosen, Action refresh, IntPtr owner, string? name = null, long count = -1)
    {
        var m = new MenuModel(); var l = chosen.ToList(); void Then(Action a) => Side.Do(() => { try { a(); } finally { Application.Current?.Dispatcher.BeginInvoke(refresh); } });
        if (l.Count > 0) { m.Title = l.Count == 1 && name != null ? name : Count(l.Count); if (l.Count == 1) { m.Fetch = () => Images.Thumb(l[0], 128); } else m.Picture = Signs.Get("binfull"); m.Facts = () => { try { long all = l.Where(File.Exists).Sum(f => new FileInfo(f).Length); return all > 0 ? Shell.Size(all) : null; } catch { return null; } }; m.Lines.Add(new() { Glyph = "\uE7A7", Tint = Make, Text = Say.T("Atkurti"), Do = () => Then(() => Bin.Verb(l, "undelete")) }); m.Lines.Add(new() { Glyph = "\uE74D", Danger = true, Text = Say.T("Ištrinti visam laikui"), Do = () => Then(() => Bin.Verb(l, "delete")) }); m.Lines.Add(Entry.Gap); }
        long n = count >= 0 ? count : Bin.Count; m.Lines.Add(new() { Glyph = "\uE72C", Tint = Tool, Text = Say.T("Atnaujinti"), Do = refresh }); m.Lines.Add(new() { Glyph = "\uE75C", Danger = n > 0, Enabled = n > 0, Text = Say.T("Išvalyti šiukšlinę"), Do = () => Then(() => Bin.Empty(owner)) }); return m;
    }
    static bool CanPaste() => Ops.CanPaste;
    public static string? MakeFolder(Place p, Action? later = null) { string? made = null; try { string n = Say.T("Naujas aplankas"), f = Path.Combine(p.Folder!, n); for (int i = 2; Directory.Exists(f) || File.Exists(f); i++) f = Path.Combine(p.Folder!, $"{n} ({i})"); made = f; Directory.CreateDirectory(f); Carry.Made(f); return f; } catch (UnauthorizedAccessException) when (made != null) { /* Windows asks for an administrator */ Side.Do(() => { if (Carry.New(p.Folder!, Path.GetFileName(made), true)) Application.Current?.Dispatcher.BeginInvoke(later ?? p.Refresh); }); return null; } catch (Exception x) { Packs.Fell(Say.T("Nepavyko sukurti"), x); return null; } }
    public static string Count(long n) => Apart(Say.N(n, "{0} elementas|{0} elementai|{0} elementų"), n);
    /// <summary>A large count is written in threes, the way the person's region does it.</summary>
    public static string Apart(string s, long n) => n < 10000 ? s : s.Replace(n.ToString(Say.Culture), n.ToString("N0", Say.Culture));
}

/// <summary>The picture on the desktop, set the way Windows' own settings do it.</summary>
static class Desk
{
    [ComImport, Guid("c2cf3110-460e-4fc1-b9d0-8a1c0c9cc4bd")] class DeskClass { }
    [ComImport, Guid("b92b56a9-8b55-4e14-9a89-0199bbb6f93b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDesk { void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string? screen, [MarshalAs(UnmanagedType.LPWStr)] string file); void GetWallpaper(); void GetScreenAt(); void GetScreens(); void GetRect(); void SetColor(uint c); void GetColor(); void SetPosition(int p); }
    public static void Set(string file) { var d = (IDesk)new DeskClass(); d.SetPosition(4); d.SetWallpaper(null, file); Marshal.FinalReleaseComObject(d); }
}

/// <summary>Packs things into a zip and takes them out again. What is not finished yet carries another name, and nothing that is there is ever written over.</summary>
public static class Packs
{
    /// <summary>The names in old zips do not say in which letters they are written: those that are not UTF-8 are read in the ones this computer used before Windows.</summary>
    internal static readonly System.Text.Encoding Letters = new Old(); sealed class Old : System.Text.Encoding
    {
        [DllImport("kernel32")] static extern uint GetOEMCP(); static readonly System.Text.Encoding strict = new System.Text.UTF8Encoding(false, true), oem = Page();
        static System.Text.Encoding Page() { RegisterProvider(System.Text.CodePagesEncodingProvider.Instance); int n = Environment.GetEnvironmentVariable("ONYX_HOME") != null && int.TryParse(Environment.GetEnvironmentVariable("ONYX_OEM"), out var t) ? t : (int)GetOEMCP(); if (n == 65001) n = System.Globalization.CultureInfo.CurrentCulture.TextInfo.OEMCodePage; try { return GetEncoding(n < 2 ? 437 : n); } catch { return Latin1; } }
        static System.Text.Encoding Of(byte[] b, int i, int n) { try { strict.GetCharCount(b, i, n); return strict; } catch (System.Text.DecoderFallbackException) { return oem; } }
        public override string GetString(byte[] b, int i, int n) => Of(b, i, n).GetString(b, i, n); public override int GetCharCount(byte[] b, int i, int n) => Of(b, i, n).GetCharCount(b, i, n); public override int GetChars(byte[] b, int i, int n, char[] c, int j) => Of(b, i, n).GetChars(b, i, n, c, j);
        public override int GetByteCount(char[] c, int i, int n) => strict.GetByteCount(c, i, n); public override int GetBytes(char[] c, int i, int n, byte[] b, int j) => strict.GetBytes(c, i, n, b, j); public override int GetMaxByteCount(int n) => strict.GetMaxByteCount(n); public override int GetMaxCharCount(int n) => n + 1;
    }
    /// <summary>Done aside; if it cannot be done, a small pane says why.</summary>
    public static void Do(Func<string> work, string failed) => Task.Factory.StartNew(() => { try { work(); Carry.Told(); } catch (Exception x) { Fell(failed, x); } }, TaskCreationOptions.LongRunning);
    /// <summary>What did not work, and why: nothing the person asked for ends without a word.</summary>
    public static void Fell(string failed, Exception x) { App.Note(x); var why = Why(x); Application.Current?.Dispatcher.BeginInvoke(() => { Native.GetCursorPos(out var p); MenuWindow.Show(new MenuModel { Title = failed, Under = why, Picture = Signs.Get("folder") }, p); }); }
    internal static string? Why(Exception x) => x switch { Phone.Torn => x.Message, InvalidDataException { Message: "locked" } => Say.T("Archyvas apsaugotas slaptažodžiu"), InvalidDataException => Say.T("Archyvas sugadintas arba apsaugotas slaptažodžiu"), UnauthorizedAccessException => Say.T("Nėra teisės rašyti į šį aplanką"), FileNotFoundException or DirectoryNotFoundException => Say.T("Jo čia nebėra"), PathTooLongException => Say.T("Per ilgas pavadinimas"), IOException { Message: "full" } => Say.T("Diske per mažai vietos"), IOException when (x.HResult >> 16 & 0x7FF) == 7 => (x.HResult & 0xFFFF) switch { 19 => Say.T("Diskas apsaugotas nuo įrašymo"), 32 or 33 => Say.T("Failą naudoja kita programa"), 39 or 112 => Say.T("Diske per mažai vietos"), 111 or 206 => Say.T("Per ilgas pavadinimas"), 223 => Say.T("Failas šiam diskui per didelis"), 21 or 53 or 55 or 59 or 64 or 67 or 121 or 433 or 1167 or 1231 => Say.T("Nutrūko ryšys"), _ => null }, _ => null };
    static bool There(string p) => File.Exists(p) || Directory.Exists(p);
    static string Free(string dir, string name, string end = "") { var f = Path.Combine(dir, name + end); for (int i = 2; There(f); i++) f = Path.Combine(dir, $"{name} ({i}){end}"); return f; }
    static void Put(string from, Func<string> to) { for (int i = 0; ; i++) try { var t = to(); if (Directory.Exists(from)) Directory.Move(from, t); else File.Move(from, t, false); last = t; return; } catch (IOException) when (i < 5) { System.Threading.Thread.Sleep(60 * (i + 1)); } }
    [ThreadStatic] static string? last;
    /// <summary>Everything chosen into one zip beside it; returns its path, or nothing when it was given up.</summary>
    public static string Pack(List<string> what)
    {
        var dir = Path.GetDirectoryName(what[0])!; var name = what.Count > 1 ? Path.GetFileName(dir) is { Length: > 0 } d ? d : Say.T("Archyvas") : Directory.Exists(what[0]) ? Path.GetFileName(what[0]) : Path.GetFileNameWithoutExtension(what[0]); var part = Free(dir, name + ".zip", Carry.Mark); var job = Jobs.Begin(Job.Sort.Pack, dir, what.Count); Carry.Note(job, [new('P', dir, part, "")]);
        try
        {
            /* first how much there is, then the packing */ var all = new List<(FileInfo? file, string at)>(); void All(DirectoryInfo d, string at) { bool any = false; foreach (var i in d.EnumerateFileSystemInfos()) { any = true; if (i.Attributes.HasFlag(FileAttributes.ReparsePoint) && i is DirectoryInfo) continue; if (i is DirectoryInfo sub) All(sub, at + sub.Name + "/"); else all.Add(((FileInfo)i, at + i.Name)); } if (!any) all.Add((null, at)); } foreach (var w in what) if (Directory.Exists(w)) All(new DirectoryInfo(w), Path.GetFileName(w.TrimEnd('\\')) + "/"); else all.Add((new FileInfo(w), Path.GetFileName(w)));
            long sum = all.Sum(a => a.file?.Length ?? 0), done = 0; int n = 0; var b = new byte[1 << 18]; void Told() => job.At((ulong)done, (ulong)Math.Max(sum, done), (ulong)done, (ulong)Math.Max(sum, done), (ulong)n, (ulong)all.Count); Told();
            using (var z = new ZipArchive(new FileStream(part, FileMode.CreateNew), ZipArchiveMode.Create)) foreach (var (f, at) in all)
            {
                if (job.Stop) break; if (f == null) { z.CreateEntry(at); continue; } job.Now = f.Name; var k = Kind.Of(f.Name); /* what is packed already gains nothing from more work */ var e = z.CreateEntry(at, k == Kind.Film || k == Kind.Music || k == Kind.Pack || k == Kind.Photo && f.Extension.ToLowerInvariant() is not (".bmp" or ".tif" or ".tiff" or ".psd" or ".psb") ? CompressionLevel.NoCompression : CompressionLevel.Optimal); var t = f.LastWriteTime; if (t.Year is >= 1980 and <= 2107) e.LastWriteTime = t;
                using var from = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1); using var to = e.Open(); int r; while ((r = from.Read(b, 0, b.Length)) > 0) { while (job.Paused && !job.Stop) System.Threading.Thread.Sleep(60); if (job.Stop) break; to.Write(b, 0, r); done += r; Told(); } n++; Told();
            }
            if (job.Stop) { File.Delete(part); return ""; } Put(part, () => Free(dir, name, ".zip")); Carry.Made(last!); return last!;
        }
        catch { try { File.Delete(part); } catch { } throw; }
        finally { Carry.Note(job, null); Jobs.End(job); }
    }
    /// <summary>Takes everything out beside the archive: one thing as it is, several into a folder of its name; returns what has come.</summary>
    public static string Unpack(string pack) => Carry.Unfold(Box.At(pack), null, Path.GetDirectoryName(pack)!) is { Count: > 0 } l ? l[0] : "";
}
