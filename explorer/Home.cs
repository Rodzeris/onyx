using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Onyx;

public static partial class Recent
{
    /// <summary>What was opened last, files and folders, with when. Only names and places: the words in them are never shown on the first page, and photos only while the person wants them there.</summary>
    public static (List<(string path, DateTime when)> files, List<string> folders) Last(int files, int folders, Func<string, bool> but)
    {
        var f = new List<(string, DateTime)>(); var d = new List<string>(); var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); try
        {
            foreach (var l in new DirectoryInfo(Environment.GetEnvironmentVariable("ONYX_RECENT") ?? Environment.GetFolderPath(Environment.SpecialFolder.Recent)).EnumerateFiles("*.lnk").OrderByDescending(x => x.LastWriteTimeUtc).Take((files + folders) * 5))
            {
                if (f.Count >= files && d.Count >= folders) break; var o = new LinkClass(); try { ((IFile)o).Load(l.FullName, 0); var s = new System.Text.StringBuilder(1024); if (((ILink)o).GetPath(s, 1024, IntPtr.Zero, 0) != 0 || s.Length < 4 || s[1] != ':') continue; var p = s.ToString(); if (!seen.Add(p) || but(p)) continue; if (f.Count < files && File.Exists(p)) f.Add((p, l.LastWriteTime)); else if (d.Count < folders && Directory.Exists(p)) d.Add(p); } catch { } finally { Marshal.FinalReleaseComObject(o); }
            }
        }
        catch { } return (f, d);
    }
}

public sealed partial class Browser
{
    /* what a person does not want to see on the first page */ const string NotHome = "home.txt"; static bool Unwanted(string p) { var b = Kept.Book(NotHome); lock (b) return b.ContainsKey(p.TrimEnd('\\')); }
    static readonly string[] halves = [".crdownload", ".part", ".partial", ".tmp", ".download", ".opdownload"];
    /// <summary>The first page: what one was at, the folders one comes back to, and what has come from the net.</summary>
    static List<Thing> HomeThings()
    {
        _ = Application.Current.Dispatcher.BeginInvoke(() => Discs.Look()); var l = new List<Thing>(); if (Kept.Get("recent", "1") == "1")
        {
            var pins = Kept.Pins.ToHashSet(StringComparer.OrdinalIgnoreCase); bool Aside_(string p) => Unwanted(p) || Path.GetPathRoot(p) is { } r && r.TrimEnd('\\').Length == p.TrimEnd('\\').Length || pins.Contains(p.TrimEnd('\\')) || Known.Any(k => string.Equals(k.path.TrimEnd('\\'), p.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)); string In(string p) => Path.GetDirectoryName(p.TrimEnd('\\')) is { Length: > 0 } up ? NameOf(up) : "";
            var (files, folders) = Recent.Last(14, 6, Aside_); foreach (var (p, when) in files) try { var t = Make(new FileInfo(p)); t.Group = Say.T("Tęsti"); t.Closed = t.Big = true; t.Note = In(p); t.When = when; l.Add(t); } catch { }
            var often = Went.Most(6, Aside_); foreach (var p in folders) if (often.Count < 6 && !often.Contains(p, StringComparer.OrdinalIgnoreCase)) often.Add(p); if (often.Count > 1) foreach (var p in often) l.Add(new Thing { Path = p, Name = NameOf(p), Folder = true, Closed = true, Note = In(p), Group = Say.T("Dažni aplankai") });
            if (Known.FirstOrDefault(k => k.glyph == "\uE896").path is { } down) try { var had = files.Select(f => f.path).ToHashSet(StringComparer.OrdinalIgnoreCase); foreach (var i in new DirectoryInfo(down).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.Hidden | FileAttributes.System }).Where(i => !halves.Contains(Path.GetExtension(i.Name).ToLowerInvariant()) && !Coming(i) && !Unwanted(i.FullName)).OrderByDescending(i => i.CreationTimeUtc).Take(6)) { var t = Make(i); t.Group = Say.T("Atsisiųsta"); t.Closed = true; t.Note = t.Folder ? "" : Shell.Size(t.Size); t.When = i.CreationTime; l.Add(t); } } catch { }
        }
        /* nothing yet to go on with: the places of the person */ if (l.Count < 4) l.InsertRange(0, Known.Select(k => new Thing { Path = k.path, Name = k.name, Glyph = k.glyph, Folder = true, Group = Say.T("Vietos") }));
        foreach (var (d, name, full, free, all, _) in Discs.All) l.Add(new Thing { Path = d, Name = name, Room = free, Whole = all, Glyph = "\uEDA2", Folder = true, Disc = true, Group = Say.T("Diskai"), Full = full, Note = full >= 0 ? Say.F("laisva {0}", Shell.Size(free)) : "" }); return l;
    }
    /// <summary>Off the first page, and not back on it. The file itself and Windows' own list are not touched.</summary>
    void Forget(IEnumerable<string> l) { var b = Kept.Book(NotHome); lock (b) { foreach (var p in l) b[p.TrimEnd('\\')] = "1"; Kept.Write(NotHome); } foreach (var p in l) Went.Drop(p); if (now.Path == "") Read(true); }
}

public sealed partial class Surface
{
    /** the first page: its parts have their own places */ public bool Home; List<Thing>? every; /** photos and films show themselves on the first page */ public static bool HomePictures => Kept.Get("homepics", "1") == "1"; /* no Border: that would be a name just being written */ Grid? eye;
    /// <summary>The eye beside the first head: hides the pictures at once, before somebody else looks at the screen, and brings them back. While they are hidden it also says so.</summary>
    Grid Eye()
    {
        bool on = HomePictures; var k = Browser.Key("", () => { Kept.Set("homepics", HomePictures ? "0" : "1"); foreach (var t in every ?? All) if (t.Closed && (t.Pic == null || t.Veil == null)) t.Asked = false; Lay(); foreach (var v in alive.Values) v.InvalidateVisual(); }, on ? 34 : double.NaN, 28, 13, null, 9); var c = on ? (Color?)null : Color.FromArgb(0xB0, 0xF4, 0xF4, 0xF5); var sign = Emblem.Line(on ? "look" : "unseen", 18, c, c);
        if (on) k.Child = sign; else { var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(9, 0, 11, 0) }; s.Children.Add(sign); var t = Look.Say(Say.T("Rodyti vaizdus"), 12, Look.Quiet); t.Margin = new Thickness(7, 0, 0, 1); s.Children.Add(t); k.Child = s; } k.ToolTip = on ? Say.T("Slėpti vaizdus") : Say.T("Rodyti vaizdus"); var g = new Grid(); g.Children.Add(k); return g;
    }
    /** the grounds that several things lie on together */ readonly List<Rect> plates = new(); const double Between = 12;
    protected override void OnRender(DrawingContext d) { base.OnRender(d); foreach (var r in plates) Tile.Ground(d, r, 16); }
    /// <summary>All of it stands on one net of columns: what was open last is large and the rest beside it, under them the folders as cards, then what has come from the net and the discs, each on its own ground. Where there is no room, one under another.</summary>
    void Front(double w)
    {
        every ??= All; double inner = w - Side * 2, y = 2; heads.Clear(); plates.Clear(); foreach (var b in Children.OfType<TextBlock>().ToArray()) Children.Remove(b); var here = new List<Thing>(); double Head(string s, double x, double at) { var t = Look.Say(s, 14.5, null, FontWeights.SemiBold); SetLeft(t, x + 2); SetTop(t, at + 4); Children.Add(t); return at + 36; }
        var parts = every.GroupBy(t => t.Group ?? "").Select(g => g.ToList()).ToList(); int net = Math.Clamp((int)((inner + Between) / (170 + Between)), 2, 8); double col = (inner - Between * (net - 1)) / net; double Wide(int n) => col * n + Between * (n - 1); double At(int i) => Side + i * (col + Between);
        foreach (var t in every) { t.Foot = Tile.Label; t.Row = t.Closed && !t.Big; t.Small = false; t.Plate = t.Big || t.Disc; t.Lead = t.Card = t.Slab = false; }
        foreach (var p in parts.Where(p => p[0].Big))
        {
            const double foot = 48; if (eye == null && p.Any(t => t.Photo || Images.IsFilm(t.Path))) { eye = Eye(); eye.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); SetLeft(eye, w - Side - eye.DesiredSize.Width); SetTop(eye, y); Children.Add(eye); }
            y = Head(p[0].Group!, Side, y); double high = Math.Round(Math.Min(col * .6, 150)) + foot; int small = Math.Min(net - 2, (p.Count - 1) / 2); void Lay(Thing t, double x, double at, double wide, double tall) { t.Foot = foot; t.Box = new Rect(x, at, wide, tall); here.Add(t); }
            if (net > 2 && small > 0 && net - small <= 3) { int big = net - small; p[0].Lead = true; Lay(p[0], Side, y, Wide(big), high * 2 + Between); p[0].Foot = 58; for (int i = 0; i < small * 2; i++) Lay(p[i + 1], At(big + i % small), y + i / small * (high + Between), col, high); y += high * 2 + Between; }
            else { int n = p.Count >= net * 2 && net < 4 ? net * 2 : Math.Min(p.Count, net); for (int i = 0; i < n; i++) Lay(p[i], At(i % net), y + i / net * (high + Between), col, high); y += (n + net - 1) / net * (high + Between) - Between; } y += 22;
        }
        foreach (var p in parts.Where(p => p[0].Closed && !p[0].Big && p[0].Group != Say.T("Atsisiųsta")))
        {
            /* no row of them is left half empty where that can be helped */ y = Head(p[0].Group!, Side, y); int n = Enumerable.Range(2, Math.Max(1, Math.Min(net, p.Count) - 1)).Reverse().FirstOrDefault(k => p.Count % k == 0, Math.Min(net, p.Count)), i = 0; double cw = p.Count % n == 0 ? Math.Min((inner - Between * (n - 1)) / n, 340) : col; foreach (var t in p) { t.Plate = true; t.Box = new Rect(Side + i % n * (cw + Between), y + i / n * (60 + Between), cw, 60); here.Add(t); i++; } y += (i + n - 1) / n * (60 + Between) - Between + 22;
        }
        foreach (var p in parts.Where(p => !p[0].Closed && !p[0].Disc)) { y = Head(p[0].Group!, Side, y); int n = Math.Max(2, (int)((inner + Gap) / (132 + Gap))), i = 0; double cw = (inner - Gap * (n - 1)) / n, ch = cw * .7 + Tile.Label; foreach (var t in p) { t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * (ch + Gap), cw, ch); here.Add(t); i++; } y += (i + n - 1) / n * (ch + Gap) + 10; }
        var got = parts.FirstOrDefault(p => p[0].Closed && !p[0].Big && p[0].Group == Say.T("Atsisiųsta")); var discs = parts.FirstOrDefault(p => p[0].Disc); bool beside = net > 3 && got != null && discs is { Count: <= 3 }; double low = y;
        if (got != null)
        {
            double wide = beside ? Wide(net - 2) : inner, at = Head(got[0].Group!, Side, y); int n = wide > 540 ? 2 : 1, count = beside && n == 1 ? Math.Min(4, got.Count) : got.Count; double cw = (wide - 16 - 8 * (n - 1)) / n, tall = (count + n - 1) / n * 52 + 16; if (beside) tall = Math.Max(tall, 132); for (int i = 0; i < count; i++) { got[i].Box = new Rect(Side + 8 + i % n * (cw + 8), at + 8 + i / n * 52, cw, 52); here.Add(got[i]); } plates.Add(new Rect(Side, at, wide, tall)); low = at + tall + 22;
        }
        if (discs != null)
        {
            if (beside) { double x = At(net - 2), wide = Wide(2), at = Head(discs[0].Group!, x, y), tall = low - 22 - at, each = (tall - Between * (discs.Count - 1)) / discs.Count; if (each < 62) { each = 62; low = at + each * discs.Count + Between * (discs.Count - 1) + 22; } int i = 0; foreach (var t in discs) { t.Box = new Rect(x, at + i++ * (each + Between), wide, each); here.Add(t); } }
            else { y = Head(discs[0].Group!, Side, low); int n = Math.Clamp((int)((inner + Between) / (290 + Between)), 1, 4), i = 0; double cw = (inner - Between * (n - 1)) / n; foreach (var t in discs) { t.Box = new Rect(Side + i % n * (cw + Between), y + i / n * (72 + Between), cw, 72); here.Add(t); i++; } low = y + (i + n - 1) / n * (72 + Between); }
        }
        y = low; All = here; foreach (var (t, v) in alive.ToArray()) if (!here.Contains(t)) { Children.Remove(v); alive.Remove(t); } Height = y + 6; InvalidateVisual(); foreach (var (t, v) in alive) { Set(t, v); v.InvalidateVisual(); } Look_();
    }
}
