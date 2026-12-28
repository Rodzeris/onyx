using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Onyx;

/// <summary>What Windows knows about a file, already put into words the way the person's own Windows writes them.</summary>
public static class Facts
{
    [StructLayout(LayoutKind.Sequential)] struct Variant { public ushort Type, A, B, C; public IntPtr P, Q; }
    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IStore { void GetCount(out uint n); void GetAt(uint i, out PropertyKey k); [PreserveSig] int GetValue(ref PropertyKey k, out Variant v); }
    [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHGetPropertyStoreFromParsingName(string p, IntPtr bc, uint flags, ref Guid iid, out IStore? s);
    [DllImport("propsys", CharSet = CharSet.Unicode)] static extern int PSGetPropertyKeyFromName(string n, out PropertyKey k);
    [DllImport("propsys")] static extern int PSFormatForDisplayAlloc(ref PropertyKey k, ref Variant v, uint f, out IntPtr s);
    [DllImport("ole32")] static extern int PropVariantClear(ref Variant v);
    [DllImport("shlwapi", CharSet = CharSet.Unicode)] static extern int AssocQueryStringW(uint f, uint what, string of, string? verb, System.Text.StringBuilder? s, ref uint n);
    public static Dictionary<string, string> Of(string path, params string[] names)
    {
        var d = new Dictionary<string, string>(); var iid = typeof(IStore).GUID; if (SHGetPropertyStoreFromParsingName(path, IntPtr.Zero, 0, ref iid, out var s) != 0 || s == null) return d;
        try { foreach (var n in names) { if (PSGetPropertyKeyFromName("System." + n, out var k) != 0 || s.GetValue(ref k, out var v) != 0) continue; if (v.Type != 0 && PSFormatForDisplayAlloc(ref k, ref v, 0, out var t) == 0) { var w = Marshal.PtrToStringUni(t)?.Replace("\u200e", "").Replace("\u200f", "").Trim(); Marshal.FreeCoTaskMem(t); if (!string.IsNullOrEmpty(w)) d[n] = w; } PropVariantClear(ref v); } } finally { Marshal.FinalReleaseComObject(s); } return d;
    }
    /// <summary>The program Windows would open such a file with, and what it calls such files.</summary>
    public static string? Opener(string path) => Assoc(path, 4); public static string? Sort(string path) => Assoc(path, 3);
    static string? Assoc(string path, uint what) { var e = Path.GetExtension(path); if (e == "") return null; uint n = 0; AssocQueryStringW(0x40, what, e, null, null, ref n); if (n < 2) return null; var s = new System.Text.StringBuilder((int)n); return AssocQueryStringW(0x40, what, e, null, s, ref n) == 0 ? s.ToString() : null; }
}

/// <summary>Everything worth knowing about what is chosen: how it looks, what it is, and what a folder holds.</summary>
public sealed class Info : StackPanel
{
    /// <summary>A folder in the path was pressed.</summary>
    public event Action<string>? Go; /** how long a folder may be counted, in seconds */ public double Patience = 3; /** how much room the picture has */ public double High { get => stage.Height; init => stage.Height = value; } public string? Leading { get; private set; }
    /// <summary>The sign of a folder; the window that colours folders may give its own.</summary>
    public static Func<string, ImageSource?> Sign = p => Signs.Get(Signs.For(p));
    int version; CancellationTokenSource? counting; string shown = ""; readonly Grid stage = new() { Height = 168, Margin = new Thickness(0, 0, 0, 14) }; readonly TextBlock name = Look.Say("", 17, null, FontWeights.SemiBold); readonly StackPanel chips = new() { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 9, 0, 12) }, facts = new(), inside = new(), place = new();
    static readonly BlockingCollection<Action> wishes = new(); static bool begun; static void Work(Action a) { if (!begun) { begun = true; for (int i = 0; i < 3; i++) { var t = new Thread(() => { foreach (var w in wishes.GetConsumingEnumerable()) try { w(); } catch (Exception x) { App.Note(x); } }) { IsBackground = true, Name = "facts" }; t.SetApartmentState(ApartmentState.STA); t.Start(); } } wishes.Add(a); }

    public Info() { name.TextWrapping = TextWrapping.Wrap; name.MaxHeight = 48; name.FontFamily = Look.Title; foreach (var c in new UIElement[] { stage, name, chips, facts, inside, place }) Children.Add(c); Unloaded += (_, _) => counting?.Cancel(); }

    public void Show(IReadOnlyList<string> paths, string? folder, string stamp = "")
    {
        var what = paths.Count > 0 ? string.Join('|', paths) : "/" + folder; var one = paths.Count == 1 ? paths[0] : paths.Count == 0 ? folder ?? "" : null; /* asked again about the same thing: only news are worth drawing anew */ what += "?" + stamp + (one is { Length: > 1 } && one[0] != ':' ? Kept.Tone(one) : null); if (what == shown && one != "" && one != Bin.Path) return; shown = what; Leading = one; room = Room(one is { Length: > 3 } && one[0] != ':' && Path.GetExtension(one) != "" ? Kind.Of(one) : Kind.Folder);
        int v = ++version; counting?.Cancel(); counting = null; foreach (var p in new Panel[] { stage, chips, facts, inside, place }) p.Children.Clear(); bool Old() => v != version; void Then(Action a) => Dispatcher.BeginInvoke(() => { if (!Old()) a(); });
        if (one == "") { Machine(Then); return; } if (one == Bin.Path) { TheBin(Then); return; }
        if (one == null) { Many(paths, Then, Old); return; }
        if (Box.In(one) is { } box) { InBox(one, box, Then); return; } if (Phone.NameOf(one) is { } called) { name.Text = called; name.ToolTip = null; var sign = Look.Badge("\uE8EA", Kind.Hex(0x5FAE8B), 84); sign.HorizontalAlignment = HorizontalAlignment.Center; sign.VerticalAlignment = VerticalAlignment.Center; stage.Children.Add(sign); return; } bool root = Path.GetPathRoot(one)?.TrimEnd('\\') == one.TrimEnd('\\'); name.Text = root ? Disc(one) : Path.GetFileName(one.TrimEnd('\\')); name.ToolTip = name.Text.Length > 44 ? name.Text : null;
        Task.Run(() =>
        {
            if (Old()) return; bool dir = Directory.Exists(one); if (!dir && !File.Exists(one)) { Then(() => { shown = ""; }); return; }
            if (dir) { var disc = root ? new DriveInfo(one) : null; long all = 0, free = 0; string sys = ""; DateTime born = default, last = default; try { if (disc != null) { all = disc.TotalSize; free = disc.AvailableFreeSpace; sys = disc.DriveFormat; } else { born = Directory.GetCreationTime(one); last = Directory.GetLastWriteTime(one); } } catch { } /* the same as among the others, with its photos looking out */ var own = root ? null : Browser.Make(new DirectoryInfo(one)); Then(() => { if (own == null) Put(Signs.Get("drive"), 148); else Sheet(own); if (root) Drive(all, free, sys); else { Chip(One(Kind.Folder), Kept.Tone(one) ?? Kind.Folder.Tone, "\uE8B7"); Fact(Say.T("Sukurta"), Date(born)); Fact(Say.T("Pakeista"), Date(last)); Count([one], v); } Way(one); }); return; }
            /* a file: what can be said at once; its picture and what Windows has to look up come each on their own, a slow one holds nothing back */
            var i = new FileInfo(one); var k = Kind.Of(one); var tone = Kind.ToneOf(one); var (size, made, when) = (i.Length, i.CreationTime, i.LastWriteTime); var sort = k == Kind.Other ? Facts.Sort(one) : null; var end = i.Extension.TrimStart('.').ToUpperInvariant(); (int w, int h)? dim = k == Kind.Photo && !Images.Away(i) ? Images.Dimensions(one) : null;
            Then(() => { Chip(One(k), tone, k.Glyph); if (end != "" && end.Length < 8) Chip(end, Kind.Other.Tone, null); /* our own programs call every file by their name: that says nothing */ if (sort != null && !sort.StartsWith("Onyx ")) Fact(Say.T("Tipas"), sort); Fact(Say.T("Dydis"), Shell.Size(size)); if (dim is { } d) { Fact(Say.T("Matmenys"), $"{d.w} × {d.h}"); Fact(Say.T("Taškai"), Say.F("{0} MP", (d.w * (double)d.h / 1e6).ToString("0.0", Say.Culture))); } Way(one); });
            /* a file without a picture is the same sheet as among the others, only larger */ bool page = Covers.Page(one) && !Images.Away(i), sheet = Sheeted(k) && k != Kind.Music && !page; if (k == Kind.Music || page) Work(() => { if (Old()) return; var b = page ? Covers.First(one, 512) : Images.Thumb(one, 512, 2); if (Old()) return; var own = b == null ? Browser.Make(i) : null; Then(() => { if (b != null) Picture(b, false); else Sheet(own!); }); }); else if (sheet) { var own = Browser.Make(i); Then(() => Sheet(own)); }
            else Work(() => { if (Old()) return; bool photo = k == Kind.Photo || k == Kind.Film; var b = photo ? Images.Seen(one, 512) : Images.Thumb(one, 256, k == Kind.App ? 1 : 0); if (b == null) { var own = Browser.Make(i); Then(() => Sheet(own)); return; } if (Old()) return; bool real = photo && b != null && Math.Max(b.PixelWidth, b.PixelHeight) > 60, dark = real && Images.DarkOnNothing(b!); Then(() => { if (real) Picture(b!, dark); else Put(b, 104); }); });
            Work(() => { if (Old()) return; Dictionary<string, string> Asked() => k == Kind.Photo ? Facts.Of(one, "Photo.DateTaken", "Photo.CameraManufacturer", "Photo.CameraModel", "Photo.LensModel", "Photo.ExposureTime", "Photo.FNumber", "Photo.ISOSpeed", "Photo.FocalLength") : k == Kind.Film || k == Kind.Music ? Facts.Of(one, "Media.Duration", "Video.FrameWidth", "Video.FrameHeight", "Video.FrameRate", "Video.TotalBitrate", "Audio.EncodingBitrate", "Audio.SampleRate", "Music.Artist", "Music.AlbumTitle", "Title", "Media.Year") : Facts.Of(one, "Document.PageCount", "Author", "Title", "Company", "FileVersion", "Link.TargetParsingPath"); var f = Asked(); if (f.Count == 0 && k is not null && (k == Kind.Film || k == Kind.Music)) { /* on a busy computer whoever reads them for Windows is not always there yet */ Thread.Sleep(600); if (Old()) return; f = Asked(); } if (Old()) return; int? held = null; /* a zip has a list at its end, the others are gone through from the front */ if (k == Kind.Pack && size < (end == "ZIP" ? 4L << 30 : 200L << 20)) try { if (Box.Can(one) && Box.At(one) is var inside && inside.Folders(inside.Root) != null && !inside.Shut) { var (n, d, _) = inside.Count(one); held = n; } } catch { } if (end == "PDF" && !f.ContainsKey("Document.PageCount") && !Images.Away(i)) try { var t = Task.Run(async () => { var (doc, file) = await Covers.Open(one); using (file) return doc.PageCount; }); if (t.Wait(4000)) f["Document.PageCount"] = t.Result.ToString(); } catch { } if (Old()) return;
            Then(() =>
            {
                void Tell(string label, string key) { if (f.TryGetValue(key, out var t)) Fact(label, Neat(t)); }
                if (k == Kind.Film || k == Kind.Music) { Tell(Say.T("Trukmė"), "Media.Duration"); if (f.TryGetValue("Video.FrameWidth", out var w) && f.TryGetValue("Video.FrameHeight", out var h)) Fact(Say.T("Matmenys"), $"{w} × {h}"); if (f.TryGetValue("Video.FrameRate", out var rate) && System.Text.RegularExpressions.Regex.Match(rate, @"^\d+([.,]\d+)?") is { Success: true } many) Fact(Say.T("Kadrų dažnis"), Neat(many.Value + " fps")); if (k == Kind.Film) Tell(Say.T("Srautas"), "Video.TotalBitrate"); else Tell(Say.T("Kokybė"), "Audio.EncodingBitrate"); if (k == Kind.Music) { Tell(Say.T("Dažnis"), "Audio.SampleRate"); Tell(Say.T("Kūrinys"), "Title"); Tell(Say.T("Atlikėjas"), "Music.Artist"); Tell(Say.T("Albumas"), "Music.AlbumTitle"); Tell(Say.T("Metai"), "Media.Year"); } }
                else if (k == Kind.Photo) { Tell(Say.T("Fotografuota"), "Photo.DateTaken"); if (f.TryGetValue("Photo.CameraModel", out var cam)) Fact(Say.T("Fotoaparatas"), f.TryGetValue("Photo.CameraManufacturer", out var by) && !cam.StartsWith(by.Split(' ')[0], StringComparison.OrdinalIgnoreCase) ? by + " " + cam : cam); Tell(Say.T("Objektyvas"), "Photo.LensModel"); var shot = new[] { "Photo.ExposureTime", "Photo.FNumber", "Photo.ISOSpeed", "Photo.FocalLength" }.Where(f.ContainsKey).Select(x => f[x].TrimEnd('.')).ToList(); if (shot.Count > 0) Shot(shot); }
                else { if (held is { } h) Fact(Say.T("Viduje"), Menus.Count(h)); Tell(Say.T("Puslapiai"), "Document.PageCount"); Tell(Say.T("Autorius"), "Author"); Tell(Say.T("Versija"), "FileVersion"); Tell(Say.T("Gamintojas"), "Company"); Tell(Say.T("Rodo į"), "Link.TargetParsingPath"); }
                Fact(Say.T("Sukurta"), Date(made)); Fact(Say.T("Pakeista"), Date(when));
            }); });
        }).ContinueWith(t => App.Note(t.Exception!.InnerException!), TaskContinuationOptions.OnlyOnFaulted);
    }
    /// <summary>What lies in an archive: what the archive itself knows of it, and its picture.</summary>
    void InBox(string one, Box box, Action<Action> Then)
    {
        name.Text = Path.GetFileName(one); name.ToolTip = name.Text.Length > 44 ? name.Text : null; Task.Run(() =>
        {
            if (box.Find(one) is not { } i) { box.Things(box.Root); if ((i = box.Find(one)) == null) return; } var k = i.Folder ? Kind.Folder : Kind.Of(one); if (i.Folder) { var (f, d, n) = box.Count(one); var own = box.Make(i); Then(() => { Sheet(own); Chip(One(k), k.Tone, "\uE8B7"); Fact(Say.T("Viduje"), Menus.Count(f + d)); if (n >= 0) Fact(Say.T("Dydis"), Shell.Size(n)); if (i.When != default) Fact(Say.T("Pakeista"), Date(i.When)); }); return; }
            var end = Path.GetExtension(one).TrimStart('.').ToUpperInvariant(); (int w, int h)? dim = k == Kind.Photo ? box.Shape(one) : null; Then(() => { Chip(One(k), Kind.ToneOf(one), k.Glyph); if (end != "" && end.Length < 8) Chip(end, Kind.Other.Tone, null); Fact(Say.T("Dydis"), Shell.Size(i.Size)); if (dim is { } d) { Fact(Say.T("Matmenys"), $"{d.w} × {d.h}"); Fact(Say.T("Taškai"), Say.F("{0} MP", (d.w * (double)d.h / 1e6).ToString("0.0", Say.Culture))); } if (i.When != default) Fact(Say.T("Pakeista"), Date(i.When)); });
            if (Sheeted(k) && k != Kind.Music || box.Shut) { var own = box.Make(i); if (Covers.Page(one) && !box.Shut) Work(() => { var b = box.Lent(one, f => Covers.First(f, 512)); Then(() => { if (b != null) Picture(b, false); else Sheet(own); }); }); else Then(() => Sheet(own)); } else Work(() => { bool photo = k == Kind.Photo || k == Kind.Film; var b = (photo ? box.Picture(one, 512) : null) ?? box.Lent(one, f => photo ? Images.Seen(f, 512, true) : k == Kind.Music ? Images.Thumb(f, 512, 2) : Images.Thumb(f, 256, k == Kind.App ? 1 : 0)); if (b == null) { var own = box.Make(i); Then(() => Sheet(own)); return; } bool real = (photo || k == Kind.Music) && Math.Max(b.PixelWidth, b.PixelHeight) > 60, dark = real && Images.DarkOnNothing(b); Then(() => { if (real) Picture(b, dark); else Put(b, 104); }); });
        }).ContinueWith(t => { if (t.Exception!.InnerException is not Phone.Torn) App.Note(t.Exception.InnerException!); }, TaskContinuationOptions.OnlyOnFaulted);
    }
    /// <summary>One file of this kind.</summary>
    public static string One(Kind k) => k == Kind.Photo ? Say.T("Nuotrauka") : k == Kind.Film ? Say.T("Vaizdo įrašas") : k == Kind.Paper ? Say.T("Dokumentas") : k == Kind.Table ? Say.T("Lentelė") : k == Kind.Pack ? Say.T("Archyvas") : k == Kind.App ? Say.T("Programa") : k == Kind.Font ? Say.T("Šriftas") : k == Kind.Folder ? Say.T("Aplankas") : k == Kind.Other ? Say.T("Failas") : k.Name;
    /// <summary>00:01:35 is 1:35, 192Kb/s is 192 Kb/s, 30.00 is 30.</summary>
    internal static string Neat(string t) { if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^00:\d\d:\d\d$")) t = t[3] == '0' ? t[4..] : t[3..]; t = System.Text.RegularExpressions.Regex.Replace(t, @"^(\d+)[.,]0+(?=\s)", "$1"); t = System.Text.RegularExpressions.Regex.Replace(t, @"^(\d+[.,]\d*?[1-9])0+(?=\s)", "$1"); return System.Text.RegularExpressions.Regex.Replace(t, @"(\d)(?=[KMkm]?b/s|MB/s)", "$1 "); }
    static string Date(DateTime d) => d.ToString("g", Say.Culture); internal static string Disc(string p) => Discs.NameOf(p);

    /* ---- the picture ---- */
    void Put(ImageSource? b, double size) { stage.Children.Clear(); if (b == null) return; var i = new Image { Source = b, Width = size, Height = size, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); stage.Children.Add(i); }
    static bool Sheeted(Kind k) => k != Kind.Photo && k != Kind.Film && k != Kind.App && k != Kind.Folder;
    void Sheet(Thing t) { stage.Children.Clear(); double h = Math.Min(High, 200) - 22; var s = Quiet.Picture(t, t.Folder ? h * 1.2 : h * .86, h); s.IsHitTestVisible = false; s.VerticalAlignment = VerticalAlignment.Center; stage.Children.Add(s); }
    void Picture(BitmapSource b, bool dark)
    {
        stage.Children.Clear(); double room = double.IsNaN(Width) ? ActualWidth > 40 ? ActualWidth : 264 : Width, a = Math.Clamp(b.PixelWidth / (double)b.PixelHeight, .3, 4), h = Math.Min(room / a, High), w = h * a; var clip = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(12), Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }, BorderBrush = Look.Edge, BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }; RenderOptions.SetBitmapScalingMode(clip, BitmapScalingMode.HighQuality); if (dark) stage.Children.Add(new Border { Width = w, Height = h, CornerRadius = new CornerRadius(12), Background = Look.Of("#C9C6CD"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }); stage.Children.Add(clip);
    }

    /* ---- pieces ---- */
    static Color Light(Color c) => Color.FromRgb((byte)(c.R + (255 - c.R) * .42), (byte)(c.G + (255 - c.G) * .42), (byte)(c.B + (255 - c.B) * .42));
    void Chip(string text, Color tone, string? glyph) { var s = new StackPanel { Orientation = Orientation.Horizontal }; if (glyph != null) { var g = Look.Icon(glyph, 12, Look.Of(Light(tone))); g.Margin = new Thickness(0, 0, 6, 0); s.Children.Add(g); } s.Children.Add(Look.Say(text, 11.5, Look.Of(Light(tone)), FontWeights.SemiBold)); chips.Children.Add(new Border { Height = 24, CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 0, 11, 1), Margin = new Thickness(0, 0, 6, 0), Background = Look.Of(Color.FromArgb(0x30, tone.R, tone.G, tone.B)), Child = s }); }
    void Fact(string label, string value) => facts.Children.Add(Line(label, value));
    /* the words on the left stand in one column, as wide as the longest this sort of thing can have in this language: known at once, so nothing moves when more facts come */
    static readonly Dictionary<Kind, double> rooms = new(); double room = 92;
    static double Room(Kind k)
    {
        if (rooms.TryGetValue(k, out var r)) return r; string[] all = ["Sukurta", "Pakeista", "Dydis", .. k == Kind.Folder ? new[] { "Viduje", "Užimta", "Laisva", "Iš viso", "Failų sistema" } : k == Kind.Film ? ["Tipas", "Trukmė", "Matmenys", "Kadrų dažnis", "Srautas"] : k == Kind.Music ? ["Tipas", "Trukmė", "Kokybė", "Dažnis", "Kūrinys", "Atlikėjas", "Albumas", "Metai"] : k == Kind.Photo ? ["Tipas", "Matmenys", "Taškai", "Fotografuota", "Fotoaparatas", "Objektyvas"] : ["Tipas", "Viduje", "Puslapiai", "Autorius", "Versija", "Gamintojas", "Rodo į"]];
        return rooms[k] = Math.Clamp(all.Max(t => Look.Wide(Say.T(t), 12)) + 14, 92, 168);
    }
    Grid Line(string label, string value) { var g = new Grid { Margin = new Thickness(0, 0, 0, 7) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(room) }); g.ColumnDefinitions.Add(new()); var a = Look.Say(label, 12, Look.Quiet); a.Margin = new Thickness(0, 0, 8, 0); a.VerticalAlignment = VerticalAlignment.Top; a.TextWrapping = TextWrapping.Wrap; var b = Look.Say(value, 12); b.TextWrapping = TextWrapping.Wrap; b.MaxHeight = 50; Grid.SetColumn(b, 1); g.Children.Add(a); g.Children.Add(b); return g; }
    /// <summary>How a photo was taken, on one line of small boxes.</summary>
    void Shot(List<string> parts) { var g = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 4, 0, 11) }; foreach (var p in parts) { var t = Look.Say(p, 11.5, null, FontWeights.SemiBold); t.HorizontalAlignment = HorizontalAlignment.Center; g.Children.Add(new Border { Height = 32, CornerRadius = new CornerRadius(9), Background = Look.Hover, Margin = new Thickness(g.Children.Count == 0 ? 0 : 5, 0, 0, 0), Child = t }); } facts.Children.Add(g); }
    /// <summary>Where it lies: every folder can be pressed, the sign at the end copies the whole path.</summary>
    void Way(string path)
    {
        place.Children.Clear(); var row = new Grid { Margin = new Thickness(0, 8, 0, 0) }; row.ColumnDefinitions.Add(new()); row.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); var wrap = new WrapPanel(); var up = Path.GetDirectoryName(path.TrimEnd('\\')); var parts = new List<string>(); for (var p = up; !string.IsNullOrEmpty(p); p = Path.GetDirectoryName(p)) parts.Insert(0, p); if (parts.Count == 0) parts.Add(path);
        for (int i = 0; i < parts.Count; i++) { var p = parts[i]; var step = new StackPanel { Orientation = Orientation.Horizontal }; var t = Look.Say(Path.GetFileName(p.TrimEnd('\\')) is { Length: > 0 } n ? n : p.TrimEnd('\\'), 12, Look.Quiet); t.MaxWidth = 170; t.Padding = new Thickness(0, 1, 0, 2); t.Background = Brushes.Transparent; t.Cursor = Cursors.Hand; t.MouseEnter += (_, _) => t.Foreground = Look.Ink; t.MouseLeave += (_, _) => t.Foreground = Look.Quiet; t.MouseLeftButtonDown += (_, e) => e.Handled = true; t.MouseLeftButtonUp += (_, e) => { e.Handled = true; if (Go != null) Go(p); else App.Browse(p); }; step.Children.Add(t); if (i < parts.Count - 1) { var c = Look.Icon("\uE76C", 7, Look.Faint); c.Margin = new Thickness(5, 2, 5, 0); step.Children.Add(c); } wrap.Children.Add(step); }
        var copy = Press("\uE8C8", 30, 13); copy.VerticalAlignment = VerticalAlignment.Top; copy.Margin = new Thickness(6, -6, -7, 0); copy.ToolTip = Say.T("Kopijuoti kelią"); copy.MouseLeftButtonUp += (_, e) => { e.Handled = true; var sign = (TextBlock)copy.Child; try { Ops.Text(path); sign.Text = "\uE73E"; sign.Foreground = Look.Of(Look.Accent); } catch (Exception x) { App.Note(x); } }; copy.MouseLeave += (_, _) => { var sign = (TextBlock)copy.Child; sign.Text = "\uE8C8"; sign.Foreground = Look.Quiet; }; Grid.SetColumn(copy, 1); row.Children.Add(wrap); row.Children.Add(copy); place.Children.Add(new Border { Height = 1, Background = Look.Line, Margin = new Thickness(0, 5, 0, 5) }); place.Children.Add(row);
    }
    internal static Border Press(string glyph, double size, double sign) { var b = new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size / 2), Background = Brushes.Transparent, Child = Look.Icon(glyph, sign, Look.Quiet) }; b.MouseEnter += (_, _) => b.Background = Look.Hover; b.MouseLeave += (_, _) => b.Background = Brushes.Transparent; b.MouseLeftButtonDown += (_, e) => e.Handled = true; return b; }

    /* ---- what a folder holds ---- */
    sealed class Sum { public long Bytes, Files; }
    
    void Count(IReadOnlyList<string> what, int v)
    {
        var stop = counting = new CancellationTokenSource(); var quit = stop.Token; var sums = Kind.All.ToDictionary(k => k, _ => new Sum()); long folders = 0; double most = Patience; var size = Line(Say.T("Dydis"), "…"); var held = Line(Say.T("Viduje"), "…"); facts.Children.Insert(0, held); facts.Children.Insert(0, size);
        var bar = new Grid { Height = 10, Margin = new Thickness(0, 9, 0, 12), SnapsToDevicePixels = true }; bar.Children.Add(new Border { CornerRadius = new CornerRadius(5), Background = Look.Hover }); var part = new Shares { Height = 10 }; bar.Children.Add(part); var legend = new StackPanel(); inside.Children.Add(bar); inside.Children.Add(legend);
        void Tell(bool done, bool cut)
        {
            List<(Kind k, long bytes, long files)> l; long f; lock (sums) { l = sums.Where(s => s.Value.Files > 0).Select(s => (s.Key, s.Value.Bytes, s.Value.Files)).OrderByDescending(s => s.Bytes).ToList(); f = folders; } Dispatcher.BeginInvoke(() =>
            {
                if (v != version) return; long all = l.Sum(x => x.bytes), files = l.Sum(x => x.files); string more = cut ? " +" : ""; ((TextBlock)size.Children[1]).Text = done || all > 0 ? Shell.Size(all) + more : "…"; ((TextBlock)held.Children[1]).Text = files == 0 && f == 0 ? done ? Say.T("Tuščia") : "…" : string.Join(", ", new[] { files > 0 ? Menus.Apart(Say.N(files, "{0} failas|{0} failai|{0} failų"), files) : null, f > 0 ? Menus.Apart(Say.N(f, "{0} aplankas|{0} aplankai|{0} aplankų"), f) : null }.Where(x => x != null)) + more; bar.Visibility = files == 0 ? Visibility.Collapsed : Visibility.Visible;
                part.Put(l.Select(x => (x.k.Tone, all > 0 ? x.bytes / (double)all : x.files / (double)Math.Max(1, files))).ToList()); legend.Children.Clear(); foreach (var (k, bytes, n) in l.Take(7)) { var g = new Grid { Margin = new Thickness(0, 0, 0, 8) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(20) }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new() { Width = new GridLength(66) }); g.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(4.5), Background = Look.Of(k.Tone), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }); var t = Look.Say(k.Name, 12); Grid.SetColumn(t, 1); g.Children.Add(t); var c = Look.Say(n.ToString(), 12, Look.Quiet); Grid.SetColumn(c, 2); g.Children.Add(c); var z = Look.Say(Shell.Size(bytes), 12, Look.Quiet); z.HorizontalAlignment = HorizontalAlignment.Right; Grid.SetColumn(z, 3); g.Children.Add(z); legend.Children.Add(g); }
            });
        }
        Task.Factory.StartNew(() =>
        {
            Thread.CurrentThread.Priority = ThreadPriority.BelowNormal; try
            {
                var began = System.Diagnostics.Stopwatch.StartNew(); double told = 0; bool cut = false; var todo = new Stack<string>(); var rule = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }; void File_(string n, long b) { var k = Kind.Of(n); lock (sums) { sums[k].Bytes += b; sums[k].Files++; } }
                foreach (var w in what) if (Directory.Exists(w)) { todo.Push(w); if (what.Count > 1) folders++; } else if (File.Exists(w)) File_(w, new FileInfo(w).Length);
                while (todo.Count > 0 && !cut) { IEnumerable<FileSystemInfo> l; try { l = new DirectoryInfo(todo.Pop()).EnumerateFileSystemInfos("*", rule); foreach (var i in l) { if (quit.IsCancellationRequested) return; if (i is FileInfo f) File_(f.Name, f.Length); else { lock (sums) folders++; todo.Push(i.FullName); } double t = began.Elapsed.TotalSeconds; if (t > most) { cut = true; break; } if (t - told > .16) { told = t; Tell(false, false); } } } catch (IOException) { } catch (UnauthorizedAccessException) { } }
                Tell(true, cut);
            }
            catch (Exception x) { App.Note(x); }
            finally { Thread.CurrentThread.Priority = ThreadPriority.Normal; }
        }, quit, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }
    /// <summary>One bar cut into coloured shares.</summary>
    sealed class Shares : FrameworkElement
    {
        List<(Color c, double part)> l = new(); public void Put(List<(Color, double)> v) { l = v; InvalidateVisual(); }
        protected override void OnRender(DrawingContext d) { double w = ActualWidth, h = ActualHeight, x = 0; if (l.Count == 0 || w < 10) return; var seen = l.Where(s => s.part > .004).ToList(); if (seen.Count == 0) return; double gap = 2, room = w - gap * (seen.Count - 1), least = 5, big = seen.Sum(s => Math.Max(least, s.part * room)); d.PushClip(new RectangleGeometry(new Rect(0, 0, w, h), h / 2, h / 2)); foreach (var (c, p) in seen) { double q = Math.Max(least, p * room) * room / big; d.DrawRectangle(Look.Of(c), null, new Rect(x, 0, q, h)); x += q + gap; } d.Pop(); }
        protected override void OnRenderSizeChanged(SizeChangedInfo i) => InvalidateVisual();
    }

    void Many(IReadOnlyList<string> paths, Action<Action> then, Func<bool> old)
    {
        name.Text = Menus.Count(paths.Count); var box = Box.In(paths[0]); if (box == null) Count(paths, version); else Task.Run(() => { bool far = box is Phone; var l = far ? box.These(paths) : box.Below(box.These(paths)); int f = l.Count(i => !i.Folder); long n = l.Where(i => !i.Folder).Sum(i => i.Size); then(() => { if (!far || f > 0) Fact(Say.T("Dydis"), Shell.Size(n)); if (!far) Fact(Say.T("Viduje"), Menus.Count(f)); }); }); var first = paths.Take(60).ToList(); Work(() =>
        {
            var l = new List<(BitmapSource? b, bool photo, Thing? own)>(); foreach (var p in first.OrderByDescending(Images.IsPhoto).Take(3))
            {
                if (old()) return; bool photo = Images.IsPhoto(p); var b = photo ? box != null ? box.Lent(p, x => Images.Seen(x, 256, true)) : Images.Seen(p, 256) : box == null && Covers.Page(p) ? Covers.First(p, 256) : null; if (b != null) { l.Add((b, photo, null)); continue; }
                try { var own = box != null ? box.Find(p) is { } i ? box.Make(i) : null : Browser.Make(Directory.Exists(p) ? new DirectoryInfo(p) : new FileInfo(p)); if (own != null) l.Add((null, false, own)); } catch (Exception x) { App.Note(x); }
            }
            /* photos lie as photos, everything else as it lies among the others */
            then(() => { stage.Children.Clear(); double[] turn = l.Count == 1 ? [0] : l.Count == 2 ? [-6, 5] : [-9, 8, 0], shift = l.Count == 1 ? [0] : l.Count == 2 ? [-34, 34] : [-58, 58, 0]; for (int i = 0; i < l.Count; i++) { var (b, _, own) = l[i]; FrameworkElement e; if (b != null) { double a = Math.Clamp(b.PixelWidth / (double)b.PixelHeight, .7, 1.5), h = 116 / Math.Max(1, a / 1.1), w = h * a; e = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(9), Background = new ImageBrush(b) { Stretch = Stretch.UniformToFill }, BorderBrush = Look.Edge, BorderThickness = new Thickness(1) }; } else { e = Quiet.Picture(own!, own!.Folder ? 138 : 98, 116); e.IsHitTestVisible = false; } RenderOptions.SetBitmapScalingMode(e, BitmapScalingMode.HighQuality); e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; e.RenderTransformOrigin = new Point(.5, .5); e.RenderTransform = new TransformGroup { Children = { new RotateTransform(turn[i]), new TranslateTransform(shift[i], i == l.Count - 1 ? 0 : -6) } }; stage.Children.Add(e); } });
        });
    }
    void Drive(long all, long free, string sys) { if (all <= 0) return; double used = 1 - free / (double)all; Fact(Say.T("Užimta"), Shell.Size(all - free)); Fact(Say.T("Laisva"), Shell.Size(free)); Fact(Say.T("Iš viso"), Shell.Size(all)); Fact(Say.T("Failų sistema"), sys); inside.Children.Add(Full(used)); }
    static UIElement Full(double used) { var g = new Grid { Height = 10, Margin = new Thickness(0, 9, 0, 12) }; g.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(.03, used), GridUnitType.Star) }); g.ColumnDefinitions.Add(new() { Width = new GridLength(Math.Max(0, 1 - used), GridUnitType.Star) }); var back = new Border { CornerRadius = new CornerRadius(5), Background = Look.Hover }; Grid.SetColumnSpan(back, 2); g.Children.Add(back); g.Children.Add(new Border { CornerRadius = new CornerRadius(5), Background = used > .9 ? Look.Danger : Look.Of(Look.Accent) }); return g; }
    void Machine(Action<Action> then)
    {
        name.Text = Names.Pc; Put(Signs.Get("pc"), 148); Work(() => { var l = Discs.All.Where(d => d.All > 0).ToList(); then(() => { foreach (var (_, n, used, free, _, _) in l) { var g = new Grid(); g.Children.Add(Look.Say(n, 12.5, null, FontWeights.SemiBold)); var r = Look.Say(Say.F("laisva {0}", Shell.Size(free)), 12, Look.Quiet); r.HorizontalAlignment = HorizontalAlignment.Right; g.Children.Add(r); inside.Children.Add(g); inside.Children.Add(Full(used)); } }); });
    }
    void TheBin(Action<Action> then) { name.Text = Names.Bin; Work(() => { long n = Bin.Count; then(() => { Put(Signs.Get(n > 0 ? "binfull" : "bin"), 148); Fact(Say.T("Viduje"), n == 0 ? Say.T("Tuščia") : Menus.Count((int)Math.Min(n, int.MaxValue))); }); }); }
}

/// <summary>Our own window of what Windows calls properties.</summary>
public sealed class InfoWindow : Window
{
    readonly Info info = new() { Width = 344, Patience = 25, High = 196 }; readonly StackPanel more = new() { Margin = new Thickness(0, 12, 0, 0) }; readonly IReadOnlyList<string> paths;
    public static void Open(IReadOnlyList<string> paths) { if (paths.Count == 0) return; var w = new InfoWindow(paths); w.Show(); w.Activate(); Native.Front(new WindowInteropHelper(w).Handle); }
    public InfoWindow(IReadOnlyList<string> paths)
    {
        this.paths = paths; Title = Say.T("Ypatybės"); Width = 400; SizeToContent = SizeToContent.Height; var here = Displays.Hand(); MaxHeight = (here.Free.B - here.Free.T) / here.Scale - 60; WindowStartupLocation = WindowStartupLocation.CenterScreen; Loaded += (_, _) => Displays.Centre(this); ResizeMode = ResizeMode.CanMinimize; Background = Brushes.Transparent; FontFamily = Look.Text; UseLayoutRounding = true; TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal); FocusVisualStyle = null;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(-1), ResizeBorderThickness = new Thickness(0), UseAeroCaptionButtons = false, CornerRadius = new CornerRadius(0) });
        SourceInitialized += (_, _) => { var h = new WindowInteropHelper(this).Handle; HwndSource.FromHwnd(h)!.CompositionTarget!.BackgroundColor = Colors.Transparent; int on = 1, kind = 3, rim = 0x3A3338; Native.DwmSetWindowAttribute(h, 34, ref rim, 4); Native.SetWindowLong(h, -16, (IntPtr)(Native.GetWindowLong(h, -16).ToInt64() & ~0x80000L)); Native.DwmSetWindowAttribute(h, 20, ref on, 4); Native.DwmSetWindowAttribute(h, 38, ref kind, 4); };
        var ground = Theme.Shade(.012); var all = new Grid { Background = Look.Of(Color.FromArgb(0xF6, ground.R, ground.G, ground.B)) }; all.RowDefinitions.Add(new() { Height = new GridLength(50) }); all.RowDefinitions.Add(new()); var title = Look.Say(Say.T("Ypatybės"), 13.5, Look.Quiet, FontWeights.SemiBold); title.Margin = new Thickness(28, 6, 0, 0); all.Children.Add(title); var x = Info.Press("\uE8BB", 34, 10); x.HorizontalAlignment = HorizontalAlignment.Right; x.VerticalAlignment = VerticalAlignment.Center; x.Margin = new Thickness(0, 6, 12, 0); x.MouseLeftButtonUp += (_, _) => Close(); all.Children.Add(x);
        var s = new StackPanel { Margin = new Thickness(28, 8, 28, 24) }; s.Children.Add(info); s.Children.Add(more); var roll = new ScrollViewer { Content = s, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false }; Grid.SetRow(roll, 1); all.Children.Add(roll); Content = all; MouseLeftButtonDown += (_, e) => { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }; KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); }; Focusable = true; Loaded += (_, _) => Focus();
        info.Go += p => App.Browse(p); info.Show(paths, null); Extra(); Closed += (_, _) => Idle.Soon();
    }
    void Extra()
    {
        if (paths.Count == 1 && (File.Exists(paths[0]) || Directory.Exists(paths[0])) && Path.GetDirectoryName(paths[0]) != null)
        {
            var p = paths[0]; bool file = File.Exists(p); var card = new StackPanel(); void Rule() { if (card.Children.Count > 0) card.Children.Add(new Border { Height = 1, Background = Look.Line, Margin = new Thickness(14, 0, 14, 0) }); }
            if (file) { var g = Row(Say.T("Atidaro")); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new()); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); var by = Look.Say("", 12.5, Look.Quiet); by.HorizontalAlignment = HorizontalAlignment.Right; by.Margin = new Thickness(14, 0, 12, 0); Grid.SetColumn(by, 1); g.Children.Add(by); var change = Pill(Say.T("Keisti"), () => Side.Do(() => Shell.Verb([p], "openas", IntPtr.Zero))); Grid.SetColumn(change, 2); g.Children.Add(change); card.Children.Add(g); Task.Run(() => Facts.Opener(p)).ContinueWith(t => Dispatcher.BeginInvoke(() => by.Text = t.IsCompletedSuccessfully ? t.Result ?? Say.T("Nepasirinkta") : ""), TaskScheduler.Default); }
            if (file) { Rule(); card.Children.Add(Switch(Say.T("Tik skaityti"), p, FileAttributes.ReadOnly)); } Rule(); card.Children.Add(Switch(Say.T("Paslėptas"), p, FileAttributes.Hidden)); more.Children.Add(new Border { CornerRadius = new CornerRadius(15), Background = Look.Card, BorderBrush = Look.Edge, BorderThickness = new Thickness(1), Child = card });
        }
        var win = Pill(Say.T("Sauga ir kita"), () => { var h = new WindowInteropHelper(this).Handle; Side.Do(() => Shell.Verb(paths, "properties", h)); }); win.HorizontalAlignment = HorizontalAlignment.Left; win.Margin = new Thickness(0, 14, 0, 0); more.Children.Add(win);
    }
    static Grid Row(string name) { var g = new Grid { Height = 46, Margin = new Thickness(14, 0, 12, 0) }; g.Children.Add(Look.Say(name, 13)); return g; }
    static Border Pill(string text, Action a) { var b = new Border { Height = 30, CornerRadius = new CornerRadius(15), Padding = new Thickness(14, 0, 14, 1), Background = Look.Hover, Child = Look.Say(text, 12.5, null, FontWeights.SemiBold) }; b.MouseEnter += (_, _) => b.Background = Look.Press; b.MouseLeave += (_, _) => b.Background = Look.Hover; b.MouseLeftButtonDown += (_, e) => e.Handled = true; b.MouseLeftButtonUp += (_, e) => { e.Handled = true; a(); }; b.VerticalAlignment = VerticalAlignment.Center; return b; }
    /// <summary>Turns one mark of the file on or off; what Windows refuses stays as it was.</summary>
    static Grid Switch(string name, string path, FileAttributes mark)
    {
        var g = Row(name); g.Background = Brushes.Transparent; var knob = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(3, 0, 0, 0), RenderTransform = new TranslateTransform() }; var track = new Border { Width = 40, Height = 22, CornerRadius = new CornerRadius(11), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Child = knob }; g.Children.Add(track);
        void Set(bool on, bool move) { track.Background = on ? Look.Of(Look.Accent) : Look.Press; knob.Background = on ? Look.Of("#1B1B1E") : Look.Ink; var t = (TranslateTransform)knob.RenderTransform; if (move) t.Go(TranslateTransform.XProperty, on ? 18 : 0, 190); else t.X = on ? 18 : 0; }
        bool now = Has(path, mark); Set(now, false); g.MouseLeftButtonDown += (_, e) => e.Handled = true; g.MouseLeftButtonUp += (_, e) => { e.Handled = true; Mark(path, mark, !now); var was = now; now = Has(path, mark); if (now != was) Set(now, true); }; return g;
    }
    public static bool Has(string p, FileAttributes a) { try { return File.GetAttributes(p).HasFlag(a); } catch { return false; } }
    public static void Mark(string p, FileAttributes a, bool on) { try { var now = File.GetAttributes(p); File.SetAttributes(p, on ? now | a : now & ~a); } catch (Exception x) { App.Note(x); } }
}
