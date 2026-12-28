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
    /// <summary>What was opened last, files and folders, with when. Only names and places: what is in them is never shown on the first page.</summary>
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
        foreach (var (d, name, full, free, _, _) in Discs.All) l.Add(new Thing { Path = d, Name = name, Glyph = "\uEDA2", Folder = true, Disc = true, Group = Say.T("Diskai"), Full = full, Note = full >= 0 ? Say.F("laisva {0}", Shell.Size(free)) : "" }); return l;
    }
    /// <summary>Off the first page, and not back on it. The file itself and Windows' own list are not touched.</summary>
    void Forget(IEnumerable<string> l) { var b = Kept.Book(NotHome); lock (b) { foreach (var p in l) b[p.TrimEnd('\\')] = "1"; Kept.Write(NotHome); } foreach (var p in l) Went.Drop(p); if (now.Path == "") Read(true); }
}

public sealed partial class Surface
{
    /** the first page: its parts have their own places */ public bool Home; List<Thing>? every;
    /// <summary>One row of large signs, under it two quiet columns, and the discs at the end. Where there is no room, one under another.</summary>
    void Front(double w)
    {
        every ??= All; double inner = w - Side * 2, y = 6; heads.Clear(); foreach (var b in Children.OfType<TextBlock>().ToArray()) Children.Remove(b); var here = new List<Thing>(); double Head(string s, double x, double at) { var t = Look.Say(s, 18, null, FontWeights.SemiBold); t.FontFamily = Look.Title; SetLeft(t, x); SetTop(t, at); Children.Add(t); return at + 42; } var parts = every.GroupBy(t => t.Group ?? "").Select(g => g.ToList()).ToList();
        foreach (var t in every) { t.Foot = Tile.Label; t.Row = t.Closed && !t.Big; t.Small = false; } foreach (var p in parts.Where(p => p[0].Big))
        {
            const double gap = 22; int n = Math.Max(3, (int)((inner + gap) / (112 + gap))); double cw = Math.Min(150, (inner - gap * (n - 1)) / n), high = Math.Round(cw * 1.12) + 58; y = Head(p[0].Group!, Side, y); int i = 0; foreach (var t in p.Take(n)) { t.Foot = 58; t.Box = new Rect(Side + i++ * (cw + gap), y, cw, high); here.Add(t); } y += high + 26;
        }
        var two = parts.Where(p => p[0].Closed && !p[0].Big).ToList(); bool beside = inner > 620 && two.Count == 2; double wide = beside ? (inner - 48) / 2 : inner, low = y; for (int k = 0; k < two.Count; k++) { double x = Side + (beside ? k * (wide + 48) : 0), at = beside ? y : low; at = Head(two[k][0].Group!, x, at) - 4; int across = !beside && two.Count == 1 && inner > 620 ? 2 : 1, i = 0; double cw = across == 2 ? (inner - 48) / 2 : wide; foreach (var t in two[k]) { t.Box = new Rect(x - 10 + i % across * (cw + 48), at + i / across * 52, cw + 20, 52); here.Add(t); i++; } low = Math.Max(low, at + (i + across - 1) / across * 52 + 28); } y = low;
        foreach (var p in parts.Where(p => !p[0].Closed && !p[0].Disc)) { y = Head(p[0].Group!, Side, y); int n = Math.Max(2, (int)((inner + Gap) / (132 + Gap))), i = 0; double cw = (inner - Gap * (n - 1)) / n, ch = cw * .7 + Tile.Label; foreach (var t in p) { t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * (ch + Gap), cw, ch); here.Add(t); i++; } y += (i + n - 1) / n * (ch + Gap) + 14; }
        foreach (var p in parts.Where(p => p[0].Disc)) { y = Head(p[0].Group!, Side, y); int n = Math.Clamp((int)((inner + 48) / 380), 1, 3), i = 0; double cw = (inner - 48 * (n - 1)) / n; if (p.Count < n) cw = Math.Min(cw * n / p.Count, 460); foreach (var t in p) { t.Box = new Rect(Side + i % n * (cw + 48), y + i / n * 72, cw, 60); here.Add(t); i++; } y += (i + n - 1) / n * 72; }
        All = here; foreach (var (t, v) in alive.ToArray()) if (!here.Contains(t)) { Children.Remove(v); alive.Remove(t); } Height = y + 40; foreach (var (t, v) in alive) Set(t, v); Look_();
    }
}
