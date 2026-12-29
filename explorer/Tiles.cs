using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Onyx;

public sealed class Thing
{
    internal Thing Twin() => (Thing)MemberwiseClone(); public string Path = ""; string name = ""; public string Name { get => name; set { name = value; Book = null; } } /** its place among the names of its folder, and which counting that is of: null when it was never counted, or has another name now */ internal int Nth; internal object? Book; bool? film; public bool Film => film ??= Images.IsFilm(Path); /** must not be moved, renamed or thrown away */ public bool Fixed => Onyx.Fixed.Is(Path); public bool Folder, Photo, Hidden, /** it lies only in the cloud: it is not read before somebody opens it */ Cloud; public long Size, /** of a folder: how much lies in it, once that is known */ Inside = -1; public long Weight => Folder ? Inside : Size; public DateTime When, Made; /** how large a photo is, in its own points */ public int W, H; /** beside the largest one here, 0 to 1 */ public double Part; public double Aspect = 1; public BitmapSource? Pic; public int PicSize; /** how high the name under it stands */ public double Foot = Tile.Label; public bool Asked; /** how large a picture of it was wished for last */ public int Wanted; /** it lies where one sees it, or close by */ public volatile bool Near; static readonly List<BitmapSource> nothing = new(); public List<BitmapSource> Peek = nothing; public Color? Tone; public string Glyph = "", Note = ""; public double Full = -1; /** a dark drawing on nothing: it needs something light under it */ public bool Bright; /** lies among icons, not in a row of photos */ public bool Small; /** only its sign is shown, never what is in it */ public bool Closed; /** of the first page, but lies among what was found: a line like the others */ public bool Line; public bool Pair => Slab || Closed && !Line; /** in a folder: a card with its name on it, and a folder there as a low card, its sign beside its name */ public bool Card, Slab; /** the card has no room for more than the name */ public bool Brief; /** no picture could be made of it */ public bool Failed; /** the program that made it gave a picture of it */ public bool Drawn; public bool Disc; public Rect Box; public string? Group; /** found by its words, not by its name */ public bool Within; /** what was looked for when it was found */ public Quest? Sought; /** its sort, the colour it is drawn in, and the first words of a text */ public Kind Sort = Kind.Other; public Color? Ink; public string[]? Words; /** lies as one line of a list */ public bool Row; /** lies on the desktop, over any picture */ public bool Free; /** a card on the first page, with its name under its picture */ public bool Big; /** the largest of these */ public bool Lead; /** it brings its own ground with it */ public bool Plate; /** nothing of a picture but its light */ public BitmapSource? Veil; /** of a disc: what is free, and all of it */ public long Room, Whole; /** a copy of what lies in an archive */ public string? Real; public string Where => Real ?? Path; /** the name it is about to get */ public Coming? Next; public string Label => Next?.Shown ?? Name;
}

/// <summary>One file or folder as it lies in the window. Drawn by hand: a photo in its own shape, a folder as our sign with its photos looking out, a disc as a card.</summary>
public sealed partial class Tile : FrameworkElement
{
    public readonly Thing T; public bool On, Over, Target; /** its name is being written: how high the field is that stands there instead */ public double Writing; public Columns? Columns; double shown; public const double Label = 30, Round = 11, Under = 42;
    public Tile(Thing t) { T = t; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); shown = t.Pic != null || t.Folder || t.Hidden ? 1 : 0; Opacity = t.Hidden ? .5 : 1; }
    /** drawn once and then only moved: while a folder is scrolled nothing in it is drawn anew */ public void Hold(double scale) { if (!T.Free) CacheMode = new BitmapCache(scale) { SnapsToDevicePixels = true }; }
    public void Came() { InvalidateVisual(); if (shown == 0 && !T.Free) { shown = 1; this.Go(OpacityProperty, 1, 260, .25); } }
    static readonly Typeface Plain = new(Look.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Strong = new(Look.Text, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    static FormattedText Words(string s, double size, Brush b, double w, double dpi, bool strong = false, TextAlignment to = TextAlignment.Left) => new(s, Say.Culture, FlowDirection.LeftToRight, strong ? Strong : Plain, size, b, dpi) { MaxTextWidth = Math.Max(10, w), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = to };
    /// <summary>How high two lines of a name stand.</summary>
    public const double Two = 47;
    /// <summary>Does this name need a second line in a place so wide? Only reckoned, letter by letter: it is asked for every file of a folder.</summary>
    public static bool Long(string s, double w) { double n = 0; foreach (var c in s) n += c >= 0x2E80 ? 12.5 : char.IsUpper(c) ? 8.2 : 6.4; return n > w - 2 && (Reckon(s, 12.5) ?? n) > w - 2; }
    static GlyphTypeface? face; static bool faced; static readonly Dictionary<char, double> wides = new();
    /// <summary>How wide a text will be, from the widths of its letters: a hundred times quicker than laying it out. Null where the letters are not in our own type.</summary>
    static double? Reckon(ReadOnlySpan<char> s, double size)
    {
        if (!faced) { faced = true; try { Plain.TryGetGlyphTypeface(out face); } catch { } } if (face == null) return null; double w = 0; foreach (var c in s) { if (!wides.TryGetValue(c, out var one)) { if (char.IsSurrogate(c) || !face.CharacterToGlyphMap.TryGetValue(c, out var g)) return null; wides[c] = one = face.AdvanceWidths[g]; } w += one; } return w * size;
    }
    /// <summary>A name on two lines: at a space, a dash, a dot, or where a small letter meets a large one or a number. Nowhere is one letter or two left alone; what cannot be parted well is written up to a point smaller, or cut on the second line.</summary>
    static (string text, double size) Broken(string s, double size, double w, double dpi)
    {
        double Wide(int a, int b) => Reckon(s.AsSpan(a, b - a), size) ?? new FormattedText(s[a..b], Say.Culture, FlowDirection.LeftToRight, Plain, size, Brushes.White, dpi).WidthIncludingTrailingWhitespace; int n = s.Length; double all; if (n < 4 || (all = Wide(0, n)) <= w) return (s, size); int lo = 1, hi = n - 1; while (lo < hi) { int m = (lo + hi + 1) / 2; if (Wide(0, m) <= w) lo = m; else hi = m - 1; }
        int best = -1; double most = double.MinValue; for (int i = 1; i <= lo && i < n; i++)
        {
            char a = s[i - 1], b = s[i]; double worth = b == ' ' ? 5 : a is '-' or '_' or ')' or ',' or '+' ? 4 : b is '.' or '(' ? 3.4 : char.IsLower(a) && char.IsUpper(b) ? 3 : char.IsLetter(a) != char.IsLetter(b) && char.IsDigit(a) != char.IsDigit(b) ? 2 : 0; if (worth == 0) continue; int from = b == ' ' ? i + 1 : i, rest = n - from; if (i < 3 || rest < 3) worth -= 9; /* the rest should have its place too; and the first line is better full than short */ if (Wide(from, n) > w) worth -= 2.5 * (1 - i / (double)lo) + 1; else worth += .8 * i / lo; if (worth > most) { most = worth; best = i; }
        }
        if (best < 0 || most < 0) { double less = size * w / all * .995; if (less >= size - 1) return (s, less); if (best < 0 || most < -3) { best = Math.Min(lo, n - 4); if (best < 1) best = lo; if (char.IsLowSurrogate(s[best]) && best > 1) best--; } } return (s[..best] + "\n" + s[best..].TrimStart(), size);
    }
    static readonly Pen Edge = Freeze(new Pen(Look.Edge, 1)), Rim = Freeze(new Pen(Look.Of("#30FFFFFF"), 1)); static Pen Chosen = null!; static Brush Aimed = null!, Tint = null!; static Tile() { Colours(); Theme.Changed += Colours; } static void Colours() { Chosen = Freeze(new Pen(Look.Of(Look.Accent), 1.5)); Aimed = Look.Of(Color.FromArgb(0x2E, Look.Accent.R, Look.Accent.G, Look.Accent.B)); Tint = Look.Of(Look.Accent); } static readonly Brush NameInk = Look.Of("#DEF4F4F5"), Paper = Look.Of("#C9C6CD"), Shade = Look.Of("#50000000"), Sheet = Look.Of("#29292D"), Track = Look.Of("#17FFFFFF"); static Pen Freeze(Pen p) { p.Freeze(); return p; }
    static Color Mix(Color a, Color b, double k, byte alpha = 255) => Color.FromArgb(alpha, (byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
    /* one file that cannot be drawn must not take the others with it */ static bool told; protected override void OnRender(DrawingContext d) { try { Draw(d); } catch (Exception x) { if (!told) { told = true; App.Note(x); } } }
    void Draw(DrawingContext d)
    {
        double w = ActualWidth, /* a line of a list and a disc have no name under them, whatever the tile before them had */ h = ActualHeight - (T.Row || T.Disc ? 0 : T.Free ? Under : T.Foot), dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; if (w < 4 || h < 4) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, ActualHeight)); if (T.Disc) { Disc(d, w, ActualHeight, dpi); return; }
        if (T.Big) { Sign_(d, w, h, dpi); return; } if (T.Card) { Card_(d, w, h, dpi); return; } FormattedText? name = null; if (!T.Free && !T.Row) { var full = T.Label; var (text, size) = T.Foot > Label ? Broken(full, 12.5, w - 2, dpi) : (full, 12.5); name = Words(text, size, On || Over || Target ? Look.Ink : NameInk, w - 2, dpi, false, TextAlignment.Center); if (T.Foot > Label) name.MaxLineCount = 2; if (T.Next is { } to) Marked(name, to, text); }
        if (!T.Row && (On || Over || Target)) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, Writing == 0 && (On || Target) ? Chosen : null, new Rect(-6, -6, w + 12, Writing > 0 ? Math.Min(h + (T.Free ? 1 : 3) + Writing + 9, T.Free ? ActualHeight + 18 : 9999) : (T.Free ? h + 7 + FreeText(Brushes.White, w, dpi).Height : h + Math.Max(Label, 13 + name!.Height)) + 8), Round + 5, Round + 5);
        if (T.Row) { Row(d, w, ActualHeight, dpi); return; } if (T.Folder) Folder(d, w, h); else if (T.Pic == null || !Picture) Sheet_(d, w, h, dpi); else if (T.Drawn && T.Sort != Kind.Font) Paper_(d, w, h); else if (T.Small) Small(d, w, h); else if (T.Pic != null && (T.Photo || Images.IsFilm(T.Path))) Photo(d, T.Pic, new Rect(0, 0, w, h), Math.Min(8, Bow(new Rect(0, 0, w, h))));
        else { d.DrawRoundedRectangle(Look.Card, Edge, new Rect(.5, .5, w - 1, h - 1), Round, Round); if (T.Pic != null) d.DrawImage(T.Pic, Fit(T.Pic, new Rect(0, 0, w, h), Math.Min(Math.Min(w, h) * .46, 96))); }
        if (Writing > 0) return; if (T.Free) { FreeName(d, w, h, dpi); return; } d.DrawText(name!, new Point(1, h + 7));
    }
    /// <summary>Where the letters of its name stand in it, and how much room a line of a list has for them.</summary>
    public (Rect at, double room) Called
    {
        get
        {
            double w = T.Box.Width, high = T.Box.Height, dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; if (T.Row && T.Pair) { var (f0, y0, _) = LowName(Look.Ink, w, high, dpi); return (new Rect(Inset, y0, f0.Width, f0.Height), w - Inset - 14); } if (T.Row) { double lead = Onyx.Columns.Lead(high); var cols = (Columns ?? Plain_(w)).For(w, lead); double room = (cols.Count > 0 ? cols[0].x : w) - lead - 16; var n = Words(T.Label, 13, Look.Ink, room, dpi); return (new Rect(lead, high / 2 - n.Height / 2, n.Width, n.Height), room); }
            double h = high - (T.Free ? Under : T.Foot); if (T.Card) { var g = CardName(Look.Ink, w, dpi).name; return (new Rect(Pad, h + 6, g.Width, g.Height), w - Pad * 2); } FormattedText f; if (T.Free) f = FreeText(Look.Ink, w, dpi); else { var (text, size) = T.Foot > Label ? Broken(T.Label, 12.5, w - 2, dpi) : (T.Label, 12.5); f = Words(text, size, Look.Ink, w - 2, dpi, false, TextAlignment.Center); if (T.Foot > Label) f.MaxLineCount = 2; } return (new Rect(1 + (w - 2 - f.Width) / 2, h + (T.Free ? 5 : 7), f.Width, f.Height), w);
        }
    }
    public bool OnName(Point p) => !T.Big && !T.Disc && Rect.Inflate(Called.at, 6, 4).Contains(p);
    /// <summary>The small mark on a film, so that it is not taken for a photo.</summary>
    static void Runs(DrawingContext d, Point c) { d.DrawEllipse(Shroud, Rim, c, 12, 12); d.DrawGeometry(Brushes.White, null, Runner(c)); } static readonly Brush Shroud = Look.Of("#8C101014"); static Geometry Runner(Point c) { var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new Point(c.X - 3.2, c.Y - 5), true, true); o.LineTo(new Point(c.X + 5.2, c.Y), true, true); o.LineTo(new Point(c.X - 3.2, c.Y + 5), true, true); } g.Freeze(); return g; }
    static LinearGradientBrush Falls(Color a, Color b, double x = 0) { var g = new LinearGradientBrush(a, b, new Point(0, 0), new Point(x, 1)); g.Freeze(); return g; }
    static readonly Brush Plate = Falls(Color.FromArgb(0x13, 255, 255, 255), Color.FromArgb(0x0A, 255, 255, 255)), Dusk = Falls(Color.FromArgb(0x30, 0, 0, 0), Color.FromArgb(0x68, 0, 0, 0)); static readonly Pen Brim = Freeze(new Pen(Falls(Color.FromArgb(0x24, 255, 255, 255), Color.FromArgb(0x10, 255, 255, 255)), 1));
    /// <summary>What lies together on the first page lies on such a ground, the same as in our settings.</summary>
    public static void Ground(DrawingContext d, Rect r, double q) => d.DrawRoundedRectangle(Plate, Brim, new Rect(r.X + .5, r.Y + .5, Math.Max(1, r.Width - 1), Math.Max(1, r.Height - 1)), q, q);
    /** over such a ground, while the hand is there or it is chosen */ void Touch(DrawingContext d, Rect r, double q) { if (On || Over || Target) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, On || Target ? Chosen : null, new Rect(r.X + 1, r.Y + 1, Math.Max(1, r.Width - 2), Math.Max(1, r.Height - 2)), q, q); }
    /// <summary>On the first page: a card. Above a photo or a film itself, or the sheet of the file in the light of its sort; under it the name, when it was open and where it lies.</summary>
    void Sign_(DrawingContext d, double w, double h, double dpi)
    {
        const double q = 14; var all = new Rect(0, 0, w, ActualHeight); Ground(d, all, q); var r = new Rect(0, 0, w, h); var c = Tone; bool film = Images.IsFilm(T.Path), sees = (T.Photo || film) && !T.Failed; d.PushClip(new RectangleGeometry(new Rect(1, 1, w - 2, ActualHeight - 2), q - 1, q - 1));
        if (sees && Surface.HomePictures) { if (T.Pic is { } p) { if (T.Bright) d.DrawRectangle(Paper, null, r); d.PushClip(new RectangleGeometry(r)); d.DrawImage(p, Cover(p, r)); d.Pop(); } else d.DrawRectangle(Look.Card, null, r); if (film && T.Pic != null) Runs(d, new Point(23, h - 23)); }
        else if (T.Sort == Kind.App && T.Pic is { } icon) { d.DrawRectangle(Look.Card, null, r); double side = Math.Min(w, h) * .62; Bare(d, icon, new Rect((w - side) / 2, (h - side) / 2, side, side), dpi); }
        else if (sees) { /* hidden: only its light is there, and a sign of what it is */ if (T.Veil is { } v) { d.DrawImage(v, r); d.DrawRectangle(Dusk, null, r); } else d.DrawRectangle(Falls(Mix(Night, c, .30), Mix(Night, c, .12), .7), null, r); double m = Math.Min(h * .34, 56); d.PushOpacity(.82); d.DrawImage(Emblem.Of(T.Sort.Glyph, c, true), new Rect(w / 2 - m / 2, h / 2 - m / 2, m, m)); d.Pop(); }
        else if (T.Sort != Kind.App || T.Failed) { d.DrawRectangle(Falls(Mix(Night, c, .36), Mix(Night, c, .14), .7), null, r); double ph = Math.Min(h * .72, 190), pw = ph * .77; Page(d, new Rect((w - pw) / 2, (h - ph) / 2, pw, ph), dpi); }
        d.DrawRectangle(Look.Line, null, new Rect(0, h - 1, w, 1)); /* a chosen one is told by its rim and by the ground of its name: its picture keeps its own colours */ if (On || Target) d.DrawRectangle(Target ? Aimed : Look.Press, null, new Rect(0, h, w, ActualHeight - h)); else if (Over) d.DrawRectangle(Look.Hover, null, all); d.Pop(); if (On || Target) d.DrawRoundedRectangle(null, Chosen, new Rect(1, 1, w - 2, ActualHeight - 2), q - 1, q - 1); double x = T.Lead ? 16 : 12, y = T.Lead ? h + 9 : h + 7;
        var n = Words(T.Name, T.Lead ? 14.5 : 13, Look.Ink, w - x * 2, dpi, T.Lead); d.DrawText(n, new Point(x, y)); d.DrawText(Words(Near(T.When) + (T.Note == "" ? "" : "  ·  " + T.Note), T.Lead ? 12 : 11.5, Look.Faint2, w - x * 2, dpi), new Point(x, y + n.Height + 1));
    }
    /** how high the foot of a card is: one line of a name, or two, with a line under it or none */ public static double FootOf(bool two, bool brief) => (two ? 47 : 30) + (brief ? 0 : 17);
    double Pad => T.Box.Width < 112 ? 8 : 12; bool Lines2 => T.Foot == FootOf(true, T.Brief); static readonly Dictionary<(Color, bool), Brush> lights = new(); static Brush LightOf(Color c, bool faint) { if (lights.Count > 200) lights.Clear(); if (!lights.TryGetValue((c, faint), out var b)) lights[(c, faint)] = b = Falls(Mix(Night, c, faint ? .20 : .34), Mix(Night, c, faint ? .07 : .13), .7); return b; }
    /** the upper part of a card, round where the card is */ static Geometry Top(double w, double h, double q) { var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new Point(1, h), true, true); o.LineTo(new Point(1, 1 + q), false, false); o.ArcTo(new Point(1 + q, 1), new Size(q, q), 0, false, SweepDirection.Clockwise, false, false); o.LineTo(new Point(w - 1 - q, 1), false, false); o.ArcTo(new Point(w - 1, 1 + q), new Size(q, q), 0, false, SweepDirection.Clockwise, false, false); o.LineTo(new Point(w - 1, h), false, false); } g.Freeze(); return g; }
    (FormattedText name, string text) CardName(Brush b, double w, double dpi) { double wide = w - Pad * 2; var (text, size) = Lines2 ? Broken(T.Label, 12.5, wide, dpi) : (T.Label, 12.5); var f = Words(text, size, b, wide, dpi); if (Lines2) f.MaxLineCount = 2; return (f, text); }
    /// <summary>In a folder: the same card as on the first page. Above what is in it, under it the name, when it was changed and how large it is.</summary>
    void Card_(DrawingContext d, double w, double h, double dpi)
    {
        const double q = 12; double all = ActualHeight; Ground(d, new Rect(0, 0, w, all), q); var top = Top(w, h, q - 1); var r = new Rect(1, 1, w - 2, h - 1); var c = Tone; bool film = Images.IsFilm(T.Path), shows = Picture && T.Pic != null && T.Sort != Kind.Font;
        if (T.Folder) { d.DrawGeometry(LightOf(c, true), null, top); double m = Math.Max(4, h * .07); d.PushTransform(new TranslateTransform(m, m)); Folder(d, w - m * 2, h - m * 2 + 2); d.Pop(); }
        else if (shows && (T.Photo || film || T.Sort == Kind.Music)) { d.PushClip(top); if (T.Bright) d.DrawRectangle(Paper, null, r); d.DrawImage(T.Pic!, Cover(T.Pic!, r)); d.Pop(); if (film && h > 58) Runs(d, new Point(21, h - 21)); }
        else if (Picture && T.Pic is { } p) { /* the first page of it stands in the light of its sort; a tall one goes on under the edge */ d.DrawGeometry(LightOf(c, false), null, top); double a = p.PixelWidth / (double)p.PixelHeight, iw = a >= 1 ? Math.Min(w * .78, h * .76 * a) : w * .60, ih = iw / a, y = a >= 1 ? (h - ih) / 2 : Math.Max(h * .13, (h - ih) / 2); d.PushClip(new RectangleGeometry(r)); Photo(d, p, new Rect((w - iw) / 2, y, iw, ih), 4); d.Pop(); }
        else if (T.Sort == Kind.App && T.Pic is { } icon) { d.DrawGeometry(Look.Card, null, top); double side = Math.Min(w, h) * .64; Bare(d, icon, new Rect((w - side) / 2, (h - side) / 2, side, side), dpi); }
        else if (!T.Failed && !T.Line && (T.Sort == Kind.App || T.Photo || film)) d.DrawGeometry(Look.Card, null, top);
        else { d.DrawGeometry(LightOf(c, false), null, top); Page(d, Leaf(w, h), dpi); }
        d.DrawRectangle(Look.Line, null, new Rect(1, h - 1, w - 2, 1)); if (Target) d.DrawRoundedRectangle(Aimed, null, new Rect(1, 1, w - 2, all - 2), q - 1, q - 1); else if (On) { d.PushClip(new RectangleGeometry(new Rect(0, h, w, all - h))); d.DrawRoundedRectangle(Look.Press, null, new Rect(1, h - q, w - 2, all - h - 1 + q), q - 1, q - 1); d.Pop(); } else if (Over) d.DrawRoundedRectangle(Look.Hover, null, new Rect(1, 1, w - 2, all - 2), q - 1, q - 1); if ((On || Target) && Writing == 0) d.DrawRoundedRectangle(null, Chosen, new Rect(1, 1, w - 2, all - 2), q - 1, q - 1);
        if (Writing > 0) return; double x = Pad, wide = w - x * 2; var (name, text) = CardName(On || Over || Target ? Look.Ink : NameInk, w, dpi); if (T.Next is { } to) Marked(name, to, text); d.DrawText(name, new Point(x, h + 6)); if (T.Brief && (!Lines2 || text.Contains('\n'))) return;
        string under = T.Note != "" ? T.Note : T.When.Year > 1601 ? Near(T.When) : "", size = T.Weight >= 0 && !(T.Folder && T.Weight == 0) ? Shell.Size(T.Weight) : ""; if (under != "" && size != "" && /* on all cards of a width or on none */ (Reckon(under + "  ·  000,0 MB", 11.5) ?? 9999) <= wide) under += "  ·  " + size; else if (under == "") under = size; if (under != "") d.DrawText(Words(under, 11.5, Look.Faint2, wide, dpi), new Point(x, h + 6 + name.Height + 1));
    }
    /** the sheet of a file on its card */ static Rect Leaf(double w, double h) { double ph = Math.Min(h * .74, 210), pw = ph * .77; if (pw > w * .7) { pw = w * .7; ph = pw / .77; } return new Rect((w - pw) / 2, (h - ph) / 2, pw, ph); }
    /// <summary>When it was, as one would say it: the day while it is near, then the date alone.</summary>
    static string Near(DateTime t) { int d = (DateTime.Today - t.Date).Days; if (d is < 2 and >= 0) return Date(t); var s = d is >= 2 and < 7 ? t.ToString("dddd", Say.Culture) + " " + t.ToString("t", Say.Culture) : t.ToString(t.Year == DateTime.Today.Year ? "M" : "d", Say.Culture); return s == "" ? s : char.ToUpper(s[0], Say.Culture) + s[1..]; }
    /// <summary>A name that is about to change: what is new in it stands out, what falls out is struck through, and one that cannot be is red.</summary>
    static void Marked(FormattedText t, Coming c, string text)
    {
        if (c.Bad) { t.SetForegroundBrush(Look.Danger); return; } t.SetForegroundBrush(c.Same ? Look.Faint : Look.Ink); if (c.Marks == null) return; int cut = text.IndexOf('\n'), shift = cut >= 0 && text.Length > c.Shown.Length ? 1 : 0; foreach (var (at, n, gone) in c.Marks) { int a = at + (cut >= 0 && at >= cut ? shift : 0), z = at + n + (cut >= 0 && at + n > cut ? shift : 0); if (a >= text.Length) continue; z = Math.Min(z, text.Length); if (z <= a) continue; t.SetForegroundBrush(gone ? Look.Quiet : Tint, a, z - a); if (gone) t.SetTextDecorations(TextDecorations.Strikethrough, a, z - a); }
    }
    /// <summary>Where in the tile the picture itself is.</summary>
    public Rect Shown
    {
        get
        {
            double w = ActualWidth, h = ActualHeight; Rect In(double cx, double cy, double wide, double high) { double iw = wide, ih = high; if (Picture && T.Pic is { } p) { double k = Math.Min(wide / p.PixelWidth, high / p.PixelHeight); iw = p.PixelWidth * k; ih = p.PixelHeight * k; } return new Rect(cx - iw / 2, cy - ih / 2, iw, ih); }
            if (T.Row) { double k = T.Pair ? 1 : Math.Clamp(h / 40, .7, 1.9); return In(T.Pair ? Inset - 29 : 3 + 22 * k, h / 2, 32 * k, 32 * k); } h -= T.Foot; if (T.Card) return T.Folder || T.Pic == null || !Picture ? Leaf(w, h) : T.Photo || Images.IsFilm(T.Path) || T.Sort == Kind.Music ? new Rect(1, 1, Math.Max(1, w - 2), Math.Max(1, h - 1)) : In(w / 2, h / 2, w * .78, h * .76); if (T.Small && Picture && !T.Drawn && T.Pic is { } own) return Frame(w, h, own.PixelWidth / (double)own.PixelHeight); if (T.Folder || T.Small || !Picture || T.Pic == null) { double high = Sign(w, h) * (SignEnd - SignTop); return In(w / 2, h - 2 - high / 2, w - 12, high); } return new Rect(0, 0, w, Math.Max(1, h));
        }
    }
    static readonly Brush Waiting = Look.Of("#8C242427");
    static readonly Brush Dark = Look.Of("#66000000"), Haze = Look.Of("#2E000000"); static readonly Point[] around = [new(-1, 0), new(1, 0), new(0, -1), new(0, 2), new(-1.4, 1.4), new(1.4, 1.4)];
    FormattedText FreeText(Brush b, double w, double dpi) => Broken(T.Name, 12, w - 2, dpi) is var (text, size) ? new(text, Say.Culture, FlowDirection.LeftToRight, Plain, size, b, dpi) { MaxTextWidth = Math.Max(10, w - 2), MaxLineCount = 2, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center } : null!;
    /// <summary>On the desktop a name has two lines, and a soft shade that keeps it readable on any picture.</summary>
    void FreeName(DrawingContext d, double w, double h, double dpi)
    {
        FormattedText Name(Brush b) => FreeText(b, w, dpi); var haze = Name(Haze); foreach (var p in around) d.DrawText(haze, new Point(1 + p.X, h + 5 + p.Y)); d.DrawText(Name(Dark), new Point(1, h + 6)); d.DrawText(Name(Brushes.White), new Point(1, h + 5));
    }
    /// <summary>On the desktop the compositor shows the tile: it is told when the tile looks different, and moves it itself.</summary>
    public Action<Tile>? Stale; public new void InvalidateVisual() { base.InvalidateVisual(); Stale?.Invoke(this); }
    void Photo(DrawingContext d, BitmapSource p, Rect r, double round) { if (T.Bright) d.DrawRoundedRectangle(Paper, null, r, round, round); d.PushClip(new RectangleGeometry(r, round, round)); d.DrawImage(p, Cover(p, r)); d.Pop(); d.DrawRoundedRectangle(null, Edge, new Rect(r.X + .5, r.Y + .5, Math.Max(0, r.Width - 1), Math.Max(0, r.Height - 1)), round, round); }
    bool Picture => !T.Line && (!T.Closed || Surface.HomePictures) && (T.Photo || Images.IsFilm(T.Path) || T.Drawn); Color Tone => T.Folder ? Theme.ByKind ? T.Ink ?? Theme.FolderTone : Kept.Tone(T.Path) ?? Theme.FolderTone : T.Ink ?? Kind.ToneOf(T.Path);
    void Glyph(DrawingContext d, string g, double x, double y, double size, Brush b) { var t = new FormattedText(g, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip); d.DrawText(t, new Point(x - t.Width / 2, y - t.Height / 2)); }
    static readonly Color Night = Color.FromRgb(0x1A, 0x1A, 0x1D); static readonly Typeface Mono = new(new FontFamily("Cascadia Mono, Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    /// <summary>A file without a picture: a sheet in the colour of its sort, with its first words on it, or its sign.</summary>
    void Sheet_(DrawingContext d, double w, double h, double dpi)
    {
        if (T.Sort == Kind.App && T.Pic is { } icon) { double side = Math.Min(h - 6, w * .8); Bare(d, icon, new Rect((w - side) / 2, h - 2 - side, side, side), dpi); return; } if (!T.Failed && (T.Sort == Kind.App || T.Photo || Images.IsFilm(T.Path))) { if (T.Free && T.Sort != Kind.App) { /* its place is there before its picture is */ double side = Math.Min(h - 6, w * .8), q = side * .09; d.DrawRoundedRectangle(Waiting, Edge, new Rect((w - side) / 2 + .5, h - 2 - side + .5, side - 1, side - 1), q, q); } else if (T.Sort != Kind.App && !T.Small) d.DrawRoundedRectangle(Look.Card, null, new Rect(0, 0, w, h), Round, Round); else if (T.Sort != Kind.App) { var f = Frame(w, h, T.Aspect > 0 ? T.Aspect : 1.5); d.DrawRoundedRectangle(Look.Card, null, f, Bow(f), Bow(f)); } return; }
        double ph = Math.Min(h - 6, w * 1.02), pw = ph * .77; Page(d, new Rect((w - pw) / 2, h - 2 - ph, pw, ph), dpi);
    }
    /// <summary>A program: its own icon and nothing round it. A small icon is never blown up into a blur.</summary>
    static void Bare(DrawingContext d, BitmapSource icon, Rect r, double dpi) => d.DrawImage(icon, Fit(icon, r, Math.Min(r.Width * .92, Math.Max(icon.PixelWidth, icon.PixelHeight) / dpi * 1.6)));
    static readonly Dictionary<(string, Color, int, int, string), DrawingGroup> pages = new();
    /// <summary>Sheets without words look the same for all files of a sort: made once, then only laid down.</summary>
    void Page(DrawingContext d, Rect r, double dpi)
    {
        if (T.Words is { Length: > 0 } && r.Width >= 40) { Page_(d, r, dpi); return; } var end = r.Width < 40 ? "" : System.IO.Path.GetExtension(T.Path).ToUpperInvariant(); var key = (T.Sort.Glyph, Tone, (int)Math.Round(r.Width * 8), (int)Math.Round(r.Height * 8), end); if (!pages.TryGetValue(key, out var g)) { if (pages.Count > 240) pages.Clear(); g = new DrawingGroup(); using (var c = g.Open()) Page_(c, new Rect(0, 0, r.Width, r.Height), dpi); g.Freeze(); pages[key] = g; } d.PushTransform(new TranslateTransform(r.X, r.Y)); d.DrawDrawing(g); d.Pop();
    }
    void Page_(DrawingContext d, Rect r, double dpi)
    {
        var c = Tone; double w = r.Width, h = r.Height, fold = w * .26, q = Math.Min(10, w * .1); bool mini = w < 40; var g = new StreamGeometry(); using (var o = g.Open()) { o.BeginFigure(new Point(r.X + q, r.Y), true, true); o.LineTo(new Point(r.Right - fold, r.Y), true, true); o.LineTo(new Point(r.Right, r.Y + fold), true, true); o.LineTo(new Point(r.Right, r.Bottom - q), true, true); o.ArcTo(new Point(r.Right - q, r.Bottom), new Size(q, q), 0, false, SweepDirection.Clockwise, true, true); o.LineTo(new Point(r.X + q, r.Bottom), true, true); o.ArcTo(new Point(r.X, r.Bottom - q), new Size(q, q), 0, false, SweepDirection.Clockwise, true, true); o.LineTo(new Point(r.X, r.Y + q), true, true); o.ArcTo(new Point(r.X + q, r.Y), new Size(q, q), 0, false, SweepDirection.Clockwise, true, true); } g.Freeze();
        /* satin: lit from above on the left, deeper towards its foot, with a fine light along its edge */
        var fill = new LinearGradientBrush { StartPoint = new Point(.1, 0), EndPoint = new Point(.7, 1) }; fill.GradientStops.Add(new(Mix(Mix(Night, c, .86), Colors.White, .07), 0)); fill.GradientStops.Add(new(Mix(Night, c, .66), .5)); fill.GradientStops.Add(new(Mix(Night, c, .44), 1)); fill.Freeze(); d.DrawGeometry(fill, null, g);
        if (!mini) { var light = new RadialGradientBrush(Color.FromArgb(0x38, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)) { Center = new Point(.18, 0), GradientOrigin = new Point(.18, 0), RadiusX = .95, RadiusY = .7 }; light.Freeze(); d.DrawGeometry(light, null, g); }
        var edge = new LinearGradientBrush(Color.FromArgb(0x5C, 255, 255, 255), Color.FromArgb(0x12, 255, 255, 255), 90); edge.Freeze(); var rim = new Pen(edge, mini ? .8 : 1); rim.Freeze(); d.DrawGeometry(null, rim, g);
        var corner = new StreamGeometry(); using (var o = corner.Open()) { o.BeginFigure(new Point(r.Right - fold, r.Y), true, true); o.LineTo(new Point(r.Right - fold, r.Y + fold - q * .7), true, true); o.ArcTo(new Point(r.Right - fold + q * .7, r.Y + fold), new Size(q * .7, q * .7), 0, false, SweepDirection.Counterclockwise, true, true); o.LineTo(new Point(r.Right, r.Y + fold), true, true); } corner.Freeze(); var turned = new LinearGradientBrush(Mix(c, Colors.White, .62), Mix(c, Colors.White, .24), new Point(0, 1), new Point(.6, .3)); turned.Freeze(); if (!mini) { /* it throws a soft shade on the sheet */ var dim = Look.Of("#12000000"); d.PushClip(g); for (int k = 1; k <= 6; k++) { d.PushTransform(new TranslateTransform(-w * .008 * k, w * .011 * k)); d.DrawGeometry(dim, null, corner); d.Pop(); } d.Pop(); } d.DrawGeometry(turned, null, corner);
        void Mark(double x, double y, double size) => d.DrawImage(Emblem.Of(T.Sort.Glyph, c, true), new Rect(x - size / 2, y - size / 2, size, size));
        if (mini) { Mark(r.X + w / 2, r.Y + h * .6, w * .6); return; }
        var end = System.IO.Path.GetExtension(T.Path).TrimStart('.').ToUpperInvariant(); if (end.Length is 0 or > 6) end = ""; double foot = r.Bottom - (end == "" ? 8 : h * .24), size = Math.Max(5, w * .062);
        if (T.Words is { Length: > 0 } l) { d.PushClip(new RectangleGeometry(new Rect(r.X + w * .1, r.Y, w * .82, Math.Max(1, foot - r.Y)))); double y = r.Y + fold + h * .03; foreach (var s in l) { if (y + size > foot) break; if (s != "") { var t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Mono, size, Look.Of(Mix(c, Colors.White, .82, 0xDC)), dpi) { MaxLineCount = 1, Trimming = TextTrimming.None }; d.DrawText(t, new Point(r.X + w * .11, y)); } y += size * 1.42; } d.Pop(); }
        else Mark(r.X + w * .5, r.Y + h * .48, w * .46);
        if (end != "") { var t = Words(end, Math.Max(8, w * .13), Look.Of("#EAFFFFFF"), w * .8, dpi, true); d.DrawText(t, new Point(r.X + w * .11, r.Bottom - h * .07 - t.Height)); }
    }
    /// <summary>The columns of a list, from the right: size, sort, date.</summary>
    public static (double date, double sort, double size) Cols(double w) => (w > 620 ? w - 420 : w > 460 ? w - 250 : 0, w > 620 ? w - 250 : 0, w - 100);
    /** where the words of a line of the first page begin */ double Inset => T.Plate ? 62 : 56;
    /** the name on a low card: with something under it, or on two lines where one is too short for it */ (FormattedText name, double y, string text) LowName(Brush b, double w, double h, double dpi) { double room = w - Inset - 14; if (T.Slab && (Reckon(T.Label, 13) ?? 0) > room) { var (text, size) = Broken(T.Label, 12.5, room, dpi); if (text.Contains('\n')) { var f = Words(text, size, b, room, dpi); f.MaxLineCount = 2; return (f, (h - f.Height) / 2, text); } } var one = Words(T.Label, 13, b, room, dpi); return (one, h / 2 - one.Height + 1, T.Label); }
    void Row(DrawingContext d, double w, double h, double dpi)
    {
        if (T.Plate) { Ground(d, new Rect(0, 0, w, h), 14); Touch(d, new Rect(0, 0, w, h), 13); } else if (On || Over || Target) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, Target ? Chosen : null, new Rect(0, 1, w, h - 2), 10, 10); if (On && !T.Plate) d.DrawRoundedRectangle(Tint, null, new Rect(0, h / 2 - Math.Min(8, h * .22), 3, Math.Min(16, h * .44)), 1.5, 1.5);
        /* the picture grows with the line, the words stay as they are */ double k = Math.Clamp(h / 40, .7, 1.9), lead = T.Pair ? Inset : Onyx.Columns.Lead(h), mid = T.Pair ? Inset - 29 : 3 + 22 * k, side = T.Pair ? 32 : 32 * k; var r = new Rect(mid - side * .47, h / 2 - side * .47, side * .94, side * .94);
        if (T.Folder) { if (Signs.Tinted(Signs.For(T.Path), Tone) is { } s) d.DrawImage(s, new Rect(mid - side * .5625, h / 2 - side * .594, side * 1.125, side * 1.125)); } else if (Picture && T.Pic is { } p) { double a = Math.Clamp(p.PixelWidth / (double)p.PixelHeight, .7, 1.3), iw = a >= 1 ? side : side * a, ih = a >= 1 ? side / a : side; Photo(d, p, new Rect(mid - iw / 2, h / 2 - ih / 2, iw, ih), 5); } else if (T.Sort == Kind.App && T.Pic is { } icon) d.DrawImage(icon, Fit(icon, r, side * .875)); else Page(d, new Rect(mid - side * .36, h / 2 - side * .47, side * .72, side * .94), dpi);
        void Cell(string s, double x, double wide, Brush b, TextAlignment to = TextAlignment.Left) { if (x <= 0 || s == "" || wide < 12) return; var t = Words(s, 12.5, b, wide, dpi, false, to); d.DrawText(t, new Point(x, h / 2 - t.Height / 2)); }
        if (T.Pair) { var (a, y, said) = LowName(NameInk, w, h, dpi); if (T.Next != null) Marked(a, T.Next, said); if (Writing == 0) d.DrawText(a, new Point(Inset, y)); if (said.Contains('\n')) return; d.DrawText(Words(T.Folder && T.Note != "" ? T.Note : T.When.Year < 1602 ? Say.T("Aplankas") : Near(T.When) + (T.Note == "" ? "" : "  ·  " + T.Note), 11.5, Look.Faint2, w - Inset - 14, dpi), new Point(Inset, h / 2 + 2)); return; }
        var at = (Columns ?? Plain_(w)).For(w, lead); double room = (at.Count > 0 ? at[0].x : w) - lead - 16; var n = Words(T.Label, 13, On || Over ? Look.Ink : NameInk, room, dpi); if (T.Next != null) Marked(n, T.Next, T.Label); else if (T.Sought is { } sought && !T.Within) foreach (var (a, c) in sought.Marks(T.Label)) { n.SetForegroundBrush(Look.Of(Look.Accent), a, c); n.SetFontWeight(FontWeights.SemiBold, a, c); } if (Writing > 0) { } else { d.DrawText(n, new Point(lead, h / 2 - n.Height / 2)); if (T.Next is { Same: false }) Cell(T.Name, lead + n.WidthIncludingTrailingWhitespace + 18, room - n.WidthIncludingTrailingWhitespace - 18, Look.Faint); else if (T.Note != "") Cell(T.Note, lead + n.WidthIncludingTrailingWhitespace + 14, room - n.WidthIncludingTrailingWhitespace - 14, Look.Faint); }
        foreach (var (c, x) in at) switch (c.Key)
        {
            case "date": if (T.When.Year > 1601) Cell(Date(T.When), x, c.Wide, Look.Quiet); break; case "made": if (T.Made.Year > 1601) Cell(Date(T.Made), x, c.Wide, Look.Quiet); break; case "dims": if (T.W > 0) Cell($"{T.W} × {T.H}", x, c.Wide, Look.Quiet); break;
            case "type": { d.DrawEllipse(Look.Of(T.Folder ? Tone : Kind.ToneOf(T.Path)), null, new Point(x + 4, h / 2), 3.5, 3.5); var end = System.IO.Path.GetExtension(T.Path).TrimStart('.').ToUpperInvariant(); Cell(T.Folder ? Say.T("Aplankas") : end == "" ? Say.T("Failas") : end, x + 15, c.Wide - 15, Look.Quiet); break; }
            case "size": { if (T.Weight < 0) break; Cell(Shell.Size(T.Weight), x, c.Wide, Look.Quiet, TextAlignment.Right); if (c.Wide * T.Part is >= 3 and var bar && h >= 34) { double y = Math.Round(h / 2 + 9.5); d.DrawRoundedRectangle(Look.Of(Color.FromArgb(0xC0, Tone.R, Tone.G, Tone.B)), null, new Rect(x + c.Wide - bar, y, bar, 2), 1, 1); } break; }
        }
    }
    /** as a list looks where nobody chose the columns */ static Columns Plain_(double w) { var c = new Columns(); if (w > 460) c.List.Add(new("date", 152)); if (w > 620) c.List.Add(new("type", 132)); c.List.Add(new("size", 88)); return c; }
    static string Date(DateTime t) { var n = DateTime.Today; return t.Date == n ? Say.F("Šiandien {0}", t.ToString("t", Say.Culture)) : t.Date == n.AddDays(-1) ? Say.F("Vakar {0}", t.ToString("t", Say.Culture)) : t.ToString("g", Say.Culture); }
    static Rect Cover(BitmapSource b, Rect r) { double k = Math.Max(r.Width / b.PixelWidth, r.Height / b.PixelHeight), w = b.PixelWidth * k, h = b.PixelHeight * k; /* what matters in a tall photo is mostly above its middle */ return new Rect(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) * (b.PixelHeight > b.PixelWidth ? .32 : .5), w, h); }
    static Rect Fit(BitmapSource b, Rect r, double most) { double k = most / Math.Max(b.PixelWidth, b.PixelHeight), w = b.PixelWidth * k, h = b.PixelHeight * k; return new Rect(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h); }
    /* where our signs have what in their 256 points */
    const double SignTop = 42 / 256.0, SignEnd = 219 / 256.0, SignFront = 101.5 / 256; static double Sign(double w, double h) => Math.Min(w * .84, (h - 14) / (SignEnd - SignTop));
    /// <summary>The frame of a photo among icons: as high as the sheets beside it, and never a sliver; of a very tall or very wide one the middle is shown.</summary>
    static Rect Frame(double w, double h, double aspect) { double a = Math.Clamp(aspect, .78, 1.6), most = Math.Min(h - 6, w * 1.02), iw = Math.Min(w - 6, most * a), ih = iw / a, mid = h - 2 - Sign(w, h) * (SignEnd - SignTop) / 2; return new Rect((w - iw) / 2, Math.Min(mid - ih / 2, h - 2 - ih), iw, ih); }
    /** its corners belong to its size: a small one is not a pill */ static double Bow(Rect r) => Math.Clamp(Math.Min(r.Width, r.Height) * .09, 3, 10);
    /// <summary>A file among icons stands on the same middle as the folders do.</summary>
    void Small(DrawingContext d, double w, double h)
    {
        if (T.Pic is not { } p) return; double high = Sign(w, h) * (SignEnd - SignTop), y = h - 2 - high; var r = new Rect(0, y, w, high);
        if (T.Photo || Images.IsFilm(T.Path)) { var f = Frame(w, h, p.PixelWidth / (double)p.PixelHeight); Photo(d, p, f, Bow(f)); } else d.DrawImage(p, Fit(p, r, high * .88));
    }
    /// <summary>The first page of a document stands where its sheet stood, as high as the sheets beside it.</summary>
    void Paper_(DrawingContext d, double w, double h) { if (T.Pic is not { } p) return; double k = Math.Min((w - 10) / p.PixelWidth, Math.Min(h - 6, w * 1.02) / p.PixelHeight), iw = Math.Max(8, p.PixelWidth * k), ih = Math.Max(8, p.PixelHeight * k); Photo(d, p, new Rect((w - iw) / 2, h - 2 - ih, iw, ih), Math.Min(8, w * .05)); }
    void Folder(DrawingContext d, double w, double h)
    {
        if (T.Path is "::net" or "::control") { /* Windows' own picture of it */ if (T.Pic is { } own) { double side = Math.Min(h - 6, w * .86); Bare(d, own, new Rect((w - side) / 2, h - 2 - side, side, side), VisualTreeHelper.GetDpi(this).PixelsPerDip); } return; }
        int n = Math.Min(3, T.Peek.Count); var name = T.Path == Bin.Path ? T.Full > 0 ? "binfull" : "bin" : T.Path == "::pc" ? "pc" : Signs.For(T.Path); if (Signs.Tinted(Target && name == "folder" ? "open" : name, Tone, Sign(w, h) * VisualTreeHelper.GetDpi(this).DpiScaleX > 270) is not { } sign) { Sleeve(d, w, h); return; }
        double s = Sign(w, h), x = (w - s) / 2, y = h - 2 - s * SignEnd; d.DrawImage(sign, new Rect(x, y, s, s)); if (name == "folder" && !Target && T.Sort != Kind.Other && T.Sort != Kind.Folder) { double m = s * .2; d.PushOpacity(.78); d.DrawImage(Emblem.Of(T.Sort.Glyph, Tone, true), new Rect(w / 2 - m / 2, y + s * 162 / 256 - m / 2, m, m)); d.Pop(); } if (n == 0 || Target) return;
        /* its photos stand in it: whatever is under the edge of the front is behind the front */
        double front = y + s * SignFront, rise = s * (Over ? .36 : .33), wide = s * .5; d.PushClip(new RectangleGeometry(new Rect(0, -6, w, front + 6)));
        double[] turn = n == 1 ? [0] : n == 2 ? [-5, 4] : [-8, 7, 0], shift = n == 1 ? [0] : n == 2 ? [-.09, .09] : [-.13, .13, 0]; for (int i = 0; i < n; i++)
        {
            var p = T.Peek[i]; double a = Math.Clamp(p.PixelWidth / (double)p.PixelHeight, .8, 1.5), pw = wide, ph = pw / a, up = rise - (i < n - 1 ? s * .035 : 0); var q = new Rect(w / 2 + shift[i] * s - pw / 2, front - up, pw, Math.Max(ph, up + 4)); if (turn[i] != 0) d.PushTransform(new RotateTransform(turn[i], w / 2 + shift[i] * s, front)); d.DrawRoundedRectangle(Shade, null, new Rect(q.X - 1, q.Y - 1, q.Width + 2, q.Height + 2), 6, 6); d.DrawRoundedRectangle(Sheet, null, q, 5, 5); d.PushClip(new RectangleGeometry(q, 5, 5)); d.DrawImage(p, Cover(p, q)); d.Pop(); d.DrawRoundedRectangle(null, Rim, new Rect(q.X + .5, q.Y + .5, q.Width - 1, q.Height - 1), 5, 5); if (turn[i] != 0) d.Pop();
        }
        d.Pop();
    }
    /// <summary>A disc on its own ground. Where there is room for it, what is free stands large, as in our settings.</summary>
    void Disc(DrawingContext d, double w, double h, double dpi)
    {
        var all = new Rect(0, 0, w, h); Ground(d, all, 16); Touch(d, all, 15); bool tall = h >= 124 && T.Full >= 0 && T.Whole > 0; double pad = 18, x = pad + 52, mid = tall ? 34 : T.Full >= 0 ? h / 2 - 9 : h / 2, sign = tall ? 34 : h / 2; var hot = T.Full > .9 ? Look.Danger : Look.Of(T.Full > .75 ? Kind.Hex(0xE9A23B) : Kind.Hex(0x4FB6C9));
        if (Signs.Tinted("drive", Kind.Hex(0x7E9BC4)) is { } s) d.DrawImage(s, new Rect(pad - 4, sign - 44 * 139.5 / 256, 44, 44)); else { var i = new FormattedText(T.Glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 20, Look.Ink, dpi); d.DrawText(i, new Point(pad, sign - 10)); }
        double nw = 0; if (!tall) { var note = Words(T.Note, 12.5, T.Full > .9 ? Look.Danger : Look.Quiet, w * .5, dpi); nw = note.WidthIncludingTrailingWhitespace; d.DrawText(note, new Point(w - pad - nw, mid - note.Height / 2)); } var t = Words(T.Name, 13.5, Look.Ink, w - x - pad - nw - (nw > 0 ? 14 : 0), dpi, true); d.DrawText(t, new Point(x, mid - t.Height / 2));
        if (tall) { double foot = h - pad - 5, room = foot - 56; var big = new FormattedText(Shell.Size(T.Room), Say.Culture, FlowDirection.LeftToRight, Light, 30, T.Full > .9 ? Look.Danger : Look.Ink, dpi); var under = Words(Say.F("Laisva iš {0}", Shell.Size(T.Whole)), 12, Look.Faint2, w - pad * 2 - big.Width - 12, dpi); double y = 56 + (room - big.Height) / 2; d.DrawText(big, new Point(pad, y)); d.DrawText(under, new Point(pad + big.Width + 10, y + big.Baseline - under.Baseline)); }
        if (T.Full >= 0) { double from = tall ? pad : x, l = w - from - pad, at = tall ? h - pad - 5 : h / 2 + 9; d.DrawRoundedRectangle(Track, null, new Rect(from, at, l, 5), 2.5, 2.5); d.DrawRoundedRectangle(hot, null, new Rect(from, at, Math.Clamp(l * T.Full, 5, l), 5), 2.5, 2.5); }
    }
    static readonly Typeface Light = new(Look.Title, FontStyles.Normal, FontWeights.Light, FontStretches.Normal);
    /// <summary>What a folder looks like while our signs are not there.</summary>
    void Sleeve(DrawingContext d, double w, double h)
    {
        var tone = T.Tone ?? Color.FromRgb(0x6A, 0x64, 0x72); var dark = Color.FromRgb(0x1D, 0x1A, 0x20); double top = h * .16, front = h * (T.Peek.Count > 0 ? .5 : .3), r = 11; double tab = Math.Min(w * .36, 76);
        /* the back of the sleeve, with its tab */
        var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(0, top + r), true, true); c.ArcTo(new Point(r, top), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true); c.LineTo(new Point(tab, top), true, true); c.BezierTo(new Point(tab + 7, top), new Point(tab + 7, top + 9), new Point(tab + 15, top + 9), true, true); c.LineTo(new Point(w - r, top + 9), true, true); c.ArcTo(new Point(w, top + 9 + r), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true); c.LineTo(new Point(w, h - r), true, true); c.ArcTo(new Point(w - r, h), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true); c.LineTo(new Point(r, h), true, true); c.ArcTo(new Point(0, h - r), new Size(r, r), 0, false, SweepDirection.Clockwise, true, true); } g.Freeze();
        d.DrawGeometry(Look.Of(Mix(dark, tone, .26)), Edge, g);
        double[] turn = [-7, 6, -1], shift = [-.22, .22, 0]; int n = T.Peek.Count; double lift = Over ? 5 : 0;
        for (int i = 0; i < n; i++)
        {
            int s = n == 1 ? 2 : n == 2 ? i : i; var p = T.Peek[i]; double a = p.PixelWidth / (double)p.PixelHeight, ph = h * .74, pw = ph * a; if (pw > w * .56) { pw = w * .56; ph = pw / a; } double x = w / 2 + shift[s] * w - pw / 2, y = h * .06 + (i == n - 1 ? h * .03 : h * .07) - lift; d.PushTransform(new RotateTransform(turn[s], x + pw / 2, y + ph)); var q = new Rect(x, y, pw, ph); d.DrawRoundedRectangle(Look.Of("#50000000"), null, new Rect(x - 1.5, y - 1, pw + 3, ph + 4), 6, 6); d.PushClip(new RectangleGeometry(q, 5, 5)); d.DrawImage(p, q); d.Pop(); d.DrawRoundedRectangle(null, Edge, q, 5, 5); d.Pop();
        }
        /* its front is a pane the photos show through a little */
        var f = new Rect(0, front, w, h - front); byte see = (byte)(n > 0 ? 0xD6 : 0xFF); d.DrawRoundedRectangle(Look.Of(Mix(dark, tone, .17, see)), null, f, r, r); d.PushClip(new RectangleGeometry(new Rect(0, front - 1, w, (h - front) * .6))); d.DrawRoundedRectangle(null, Rim, new Rect(.5, front + .5, w - 1, h - front - 1), r, r); d.Pop();
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; if (T.Glyph != "") { var i = new FormattedText(T.Glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 18, Look.Of("#D8FFFFFF"), dpi); d.DrawText(i, new Point(13, h - 32)); }

    }
}

/// <summary>The pictures seen last, up to 48 MB of them, so that a folder one comes back to is there at once.</summary>
static class Thumbs
{
    static readonly Dictionary<string, (BitmapSource pic, int size, bool bright)> kept = new(); static readonly LinkedList<string> order = new(); static long bytes; static string Key(Thing t) => t.Path + "|" + t.When.Ticks + "|" + t.Size; static long Of(BitmapSource b) => 4L * b.PixelWidth * b.PixelHeight;
    public static (BitmapSource pic, int size, bool bright)? Had(Thing t) { if (t.Folder) return null; lock (kept) return kept.TryGetValue(Key(t), out var v) ? v : null; }
    public static BitmapSource? Get(Thing t, int size) => Had(t) is { } h && h.size >= size ? h.pic : Images.Seen(t.Path, size);
    public static void Clear() { lock (kept) { kept.Clear(); order.Clear(); bytes = 0; } }
    public static void Keep(Thing t, BitmapSource b, int size, bool bright) { if (size > 640) return; lock (kept) { var k = Key(t); if (kept.Remove(k, out var old)) { bytes -= Of(old.pic); order.Remove(k); } kept[k] = (b, size, bright); order.AddLast(k); bytes += Of(b); while (bytes > (Weak.Light == 2 ? 16 : 48) << 20 && order.First is { } f) { bytes -= Of(kept[f.Value].pic); kept.Remove(f.Value); order.RemoveFirst(); } } }
}

/// <summary>All files of a folder, laid in even rows; only what can be seen exists.</summary>
public sealed partial class Surface : Canvas
{
    public List<Thing> All = new(); readonly Dictionary<Thing, Tile> alive = new(); readonly List<(string text, double y)> heads = new(); public double High = 200; /** one under another, with their dates and sizes */ public bool List; /** how high such a line is, and what stands in it */ public double Line = 40; /** every name has room for two lines, whatever it is now */ public bool Tall; /** empty room under the last of them */ public double Below = 84; public Columns? Columns; public event Action<Color?>? Toned; /** all of them have found their places */ public event Action? Laid; public Func<Rect> Seen = () => new Rect(); const double Gap = 16, Side = 28; /** how far the ground of a list goes out at its left */ public double Hem = 8;
    public HashSet<Thing> Chosen = new(); public Tile? Of(Thing t) => alive.GetValueOrDefault(t); public IEnumerable<Tile> Alive => alive.Values;
    /** where each lies, when that is not ours to decide: the desktop */ public Func<Thing, Rect>? Place; public Action<Tile>? Born, Gone; /** the head of a part says how many are in it */ public bool Counted;
    /// <summary>Other things in place of these; what is in both stays alive where it is.</summary>
    public void Swap(List<Thing> l) { var stay = l.ToHashSet(); Chosen.RemoveWhere(c => !stay.Contains(c)); foreach (var (t, v) in alive.ToArray()) if (!stay.Contains(t)) { Children.Remove(v); alive.Remove(t); Gone?.Invoke(v); } All = l; every = null; Lay(); Mark(); }
    public void Put(List<Thing> l) { Aside.Clear(this); foreach (var a in alive.Values) Children.Remove(a); alive.Clear(); All = l; every = null; var stay = l.ToHashSet(); Chosen.RemoveWhere(c => !stay.Contains(c)); Lay(); }
    public void Lay()
    {
        if (Place != null) { foreach (var t in All) { t.Small = true; t.Row = t.Card = t.Slab = false; t.Box = Place(t); if (alive.TryGetValue(t, out var v)) Set(t, v); } Look_(); Laid?.Invoke(); return; }
        double w = Seen().Width; if (w < 100) return; if (eye != null) { Children.Remove(eye); eye = null; } if (Home) { Front(w); return; } var was = plates.ToArray(); plates.Clear(); double inner = w - Side * 2, y = 8; heads.Clear(); foreach (var b in Children.OfType<TextBlock>().ToArray()) Children.Remove(b);
        foreach (var group in All.GroupBy(t => t.Group ?? (t.Folder ? "0" : "1")))
        {
            var part = group.ToList(); var first = part[0]; if (first.Group is { } name) { var t = Look.Say(name, 14, null, FontWeights.SemiBold); if (Counted) t.Inlines.Add(new System.Windows.Documents.Run("   " + part.Count.ToString("N0", Say.Culture)) { Foreground = Look.Faint, FontWeight = FontWeights.Normal, FontSize = 12 }); SetLeft(t, Side + 2); SetTop(t, y + 2); Children.Add(t); y += 34; }
            bool closed = first.Closed && !first.Line; int files = 0, shots = 0; foreach (var t in part) { t.Card = t.Slab = t.Brief = false; t.Row = (List || closed) && !t.Disc; t.Plate = t.Disc; t.Lead = false; t.Foot = Tile.Label; if (t.Folder) continue; files++; if (t.Photo || t.Film) shots++; } /* photos keep their own shapes where nearly all are photos; else all of them stand on one net */ bool small = first.Line || files < part.Count && files > 0 || shots * 5 < files * 4; foreach (var t in part) if (!t.Folder) t.Small = small;
            if (first.Disc) { int n = Math.Clamp((int)((inner + Gap) / (330 + Gap)), 1, 3), i = 0; double cw = (inner - Gap * (n - 1)) / n; foreach (var t in part) { t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * (96 + Gap), cw, 96); i++; } y += (i + n - 1) / n * (96 + Gap) + 12; }
            else if (closed) { int n = inner > 620 ? 2 : 1, i = 0; double cw = (inner - Gap * (n - 1)) / n; foreach (var t in part) { t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * 48, cw, 48); i++; } y += (i + n - 1) / n * 48 + 14; }
            else if (List) { /* what lies together lies on one ground */ double at = y; y += 6; foreach (var t in part) { t.Box = new Rect(Side, y, inner, Line); y += Line; } y += 6; plates.Add(new Rect(Side - Hem, at, inner + Hem + 8, y - at)); y += Between; }
            else if (first.Folder && files == 0 && High < 170) { int n = Math.Max(1, (int)((inner + Between) / (172 + Between))), i = 0; double cw = (inner - Between * (n - 1)) / n; foreach (var t in part) { t.Slab = t.Row = t.Plate = true; t.Box = new Rect(Side + i % n * (cw + Between), y + i / n * (54 + Between), cw, 54); i++; } y += (i + n - 1) / n * (54 + Between) + 10; }
            else if (first.Folder || small) { int n = Math.Max(2, (int)((inner + Between) / (118 + (High - 90) * .62 + Between))); double cw = (inner - Between * (n - 1)) / n; double pic = Math.Round(cw * .62); for (int a = 0; a < part.Count; a += n) { int b = Math.Min(a + n, part.Count); /* a row with a name longer than its place gets a second line for all of them */ bool two = Tall; for (int i = a; i < b && !two; i++) two = Tile.Long(part[i].Name, cw - (cw < 112 ? 16 : 24)); double foot = Tile.FootOf(two, false); for (int i = a; i < b; i++) { var t = part[i]; t.Card = true; t.Foot = foot; t.Box = new Rect(Side + (i - a) * (cw + Between), y, cw, pic + foot); } y += pic + foot + Between; } y += 10; }
            else
            {
                var row = new List<Thing>(); double sum = 0; bool brief = High < 150; void Close(bool last) { if (row.Count == 0) return; double room = inner - Between * (row.Count - 1), h = Math.Min(room / sum, last ? High : High * 1.35), x = Side, /* a row with a longer name in it keeps room for two lines under all of its files, so they stand on one line */ foot = Tile.FootOf(Tall || row.Any(t => Tile.Long(t.Name, h * t.Aspect - (h * t.Aspect < 112 ? 16 : 24))), brief); foreach (var t in row) { double tw = h * t.Aspect; t.Card = true; t.Brief = brief; t.Foot = foot; t.Box = new Rect(x, y, tw, h + foot); x += tw + Between; } y += h + foot + Between; row.Clear(); sum = 0; }
                foreach (var t in part) { row.Add(t); sum += t.Aspect; if (sum * High + Between * (row.Count - 1) >= inner) Close(false); } Close(true); y += 4;
            }
        }
        Height = y + Below; if (!was.SequenceEqual(plates)) InvalidateVisual(); foreach (var (t, v) in alive) Set(t, v); Look_(); Laid?.Invoke();
    }
    /** how much larger or smaller it lies there than it is drawn: another screen of the desktop */ public Func<Thing, double>? Scale; void Set(Thing t, Tile v) { SetLeft(v, t.Box.X); SetTop(v, t.Box.Y); double k = Scale?.Invoke(t) ?? 1; v.Width = k == 1 ? t.Box.Width : Math.Round(t.Box.Width / k, 2); v.Height = k == 1 ? t.Box.Height : Math.Round(t.Box.Height / k, 2); }
    /** the hand flies through the folder: no picture is asked for before it rests */ public bool Hurry;
    System.Windows.Threading.DispatcherTimer? calm;
    /// <summary>One step of the wheel: what is seen is kept as it is drawn, a few at a time, so that nothing halts; when it has rested for a while that memory is given back.</summary>
    public void Rolls()
    {
        if (Place != null) return; if (calm == null) { calm = new() { Interval = TimeSpan.FromSeconds(4) }; calm.Tick += (_, _) => { calm.Stop(); foreach (var v in alive.Values) v.CacheMode = null; }; } calm.Stop(); calm.Start(); if (Hurry) return; int n = 0; double scale = VisualTreeHelper.GetDpi(this).DpiScaleX; foreach (var v in alive.Values) if (v.CacheMode == null) { v.Hold(scale); if (++n == 10) break; }
    }
    /// <summary>Brings to life what has come into view, and lets go of what has left it.</summary>
    public void Look_()
    {
        List<Thing>? bare = null, want = null; var s = Seen(); double far = Hurry ? 0 : 500; var near = new Rect(0, s.Y - far, Math.Max(1, s.Width), s.Height + far * 2); foreach (var (t, v) in alive.ToArray()) if (!near.IntersectsWith(t.Box)) { Children.Remove(v); alive.Remove(t); t.Near = false; /* what was wished for and has not come is not made any more */ if (!t.Folder && t.Pic == null && !t.Failed && t.Words == null) { t.Asked = false; t.Wanted = 0; } if (!t.Folder && t.PicSize > 500) { t.Pic = null; t.PicSize = t.Wanted = 0; t.Asked = false; } }
        /* they lie from top to bottom in their order: the first one near is found by halving, and after the last one nobody is asked */ int i0 = 0; if (Place == null && !Home) { int hi = All.Count; double top = near.Y - 900; while (i0 < hi) { int m = (i0 + hi) / 2; if (All[m].Box.Y < top) i0 = m + 1; else hi = m; } } for (int i = i0; i < All.Count; i++) { var t = All[i]; if (Place == null && !Home && t.Box.Y > near.Bottom) break; if (t.Box.Width <= 0 || !near.IntersectsWith(t.Box)) continue; if (!alive.TryGetValue(t, out var v)) { if (t.Pic == null && !t.Closed && Thumbs.Had(t) is { } had) { t.Pic = had.pic; t.PicSize = had.size; t.Bright = had.bright; t.Asked = had.size >= Need(t); } v = new Tile(t) { On = Chosen.Contains(t), Columns = Columns }; t.Near = true; alive[t] = v; Set(t, v); if (Born != null) Born(v); else Children.Add(v); } if (Hurry && t.Pic == null && !t.Folder) continue; /* it has grown since it was made */ if (t.Asked && t.Pic != null && !t.Folder && !t.Row && Place == null && Math.Max(t.PicSize, t.Wanted) is < 1024 and var had_ && had_ * 1.15 < Need(t)) t.Asked = false; if (!t.Asked) { t.Asked = true; if (t.Folder && Coloured(t)) (bare ??= new()).Add(t); (want ??= new()).Add(t); } } if (bare != null) Colour(bare);
        /* the newest wish is met first: what one sees comes last here, the first of it at the very end. Folders wait in their own order under all of them */ if (want != null) { foreach (var t in want.Where(t => t.Folder)) Ask(t); foreach (var t in want.Where(t => !t.Folder).Reverse().OrderBy(t => s.IntersectsWith(t.Box))) Ask(t); }
    }
    /// <summary>The window came to a screen of another scale: pictures that are too small for it are asked for again.</summary>
    public void Finer() { foreach (var t in All) if (!t.Folder && t.Pic != null && t.PicSize < Need(t)) t.Asked = false; foreach (var v in alive.Values) { v.CacheMode = null; v.InvalidateVisual(); } Look_(); }
    int Need(Thing t) { int size = (int)(Math.Max(t.Row ? 36 : t.Box.Width, t.Row ? Math.Max(36, t.Box.Height) : t.Box.Height) * VisualTreeHelper.GetDpi(this).DpiScaleX); /* no larger than it is drawn: every point more is made, kept and carried for nothing */ return Math.Clamp((size + 63) / 64 * 64, 256, 1024); }
    void Ask(Thing t)
    {
        int size = Need(t); t.Wanted = size; bool still = Place != null || t.Folder;
        Aside.Do(() =>
        {
            if (!still && !t.Near) return;
            if (t.Path is "::net" or "::control") { var b = Images.Thumb(Names.Clsid(t.Path), 256, 1); if (b != null) Dispatcher.BeginInvoke(() => { t.Pic = b; t.PicSize = 256; Of(t)?.Came(); }); return; }
            if (Box.In(t.Path) is { } box) { Ask(t, box, size); return; } if (t.Folder) { if (t.Path == "" || t.Disc || t.Path.StartsWith("::")) return; var l = new List<BitmapSource>(); int seen = 0; if (t.Row) return; foreach (var place in new[] { t.Path }.Concat(Subs(t.Path))) { if (l.Count == 3) break; try { foreach (var f in Directory.EnumerateFiles(place)) { if (++seen > 400 || l.Count == 3) break; if (Images.IsPhoto(f) && Images.Seen(f, 256) is { } b && !Images.DarkOnNothing(b)) l.Add(b); } } catch { } } if (l.Count == 0) return; var c = Images.Tone(l[^1]); Dispatcher.BeginInvoke(() => { t.Peek = l; t.Tone = c; Of(t)?.InvalidateVisual(); if (c != null) Toned?.Invoke(c); }); return; }
            /* on the first page only photos and films show themselves, and only while that is wanted: never the words of a file */ if (t.Big && !t.Line && !HomePictures && (t.Photo || Images.IsFilm(t.Path))) { if (t.Veil == null && Thumbs.Get(t, 256) is { } seen && Images.Veil(seen) is { } veil) Dispatcher.BeginInvoke(() => { t.Veil = veil; Of(t)?.InvalidateVisual(); }); return; } if (t.Closed && t.Sort != Kind.App && (t.Line || !HomePictures || !t.Photo && !Images.IsFilm(t.Path))) return; if (!t.Photo && !t.Cloud && Kind.HasWords(t.Path)) { var words = First(t.Path); Dispatcher.BeginInvoke(() => { t.Words = words; Of(t)?.Came(); }); return; } if (t.Sort is var k && (k == Kind.Paper || k == Kind.Table || k == Kind.Music || k == Kind.Font)) { var own = Images.Thumb(t.Path, size, 2) ?? (!t.Cloud && Covers.Page(t.Path) ? Covers.First(t.Path, size) : null); if (own != null) Dispatcher.BeginInvoke(() => { t.Pic = own; t.PicSize = size; t.Drawn = true; Of(t)?.Came(); }); return; } if (k != Kind.Photo && k != Kind.Film && k != Kind.App) return; var film = Images.IsFilm(t.Path); var p = t.Photo || film ? Thumbs.Get(t, size) : Images.Thumb(t.Path, 256, 1); if (p != null && (t.Photo || film) && Math.Max(p.PixelWidth, p.PixelHeight) > size * 1.12) { double q = size / (double)Math.Max(p.PixelWidth, p.PixelHeight); var less = new CachedBitmap(new TransformedBitmap(p, new ScaleTransform(q, q)), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); less.Freeze(); p = less; } if (p == null) { Dispatcher.BeginInvoke(() => { t.Failed = true; Of(t)?.InvalidateVisual(); }); return; } var tone = t.Photo ? Images.Tone(p) : null; bool bright = t.Photo && Images.DarkOnNothing(p); if (t.Photo || film) Thumbs.Keep(t, p, size, bright); Dispatcher.BeginInvoke(() => { t.Pic = p; t.PicSize = size; t.Tone = tone; t.Bright = bright; Of(t)?.Came(); if (tone != null && !t.Closed) Toned?.Invoke(tone); });
        }, this, t.Folder);
    }
    /* ---- the colours of folders: all at once and before any picture, from what was seen of them last time ---- */
    static bool Coloured(Thing t) => t.Path != "" && !t.Disc && !t.Path.StartsWith("::"); static readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte> most_ = new(StringComparer.OrdinalIgnoreCase);
    static void Wear(Thing t, Kind? most) { t.Sort = most ?? Kind.Other; t.Ink = Kept.Tone(t.Path) ?? Signs.ToneFor(t.Path) ?? most?.Tone; }
    void Colour(List<Thing> l)
    {
        foreach (var t in l) if (t.Ink == null && t.Sort == Kind.Other) { Wear(t, most_.TryGetValue(t.Path, out var k) && k > 0 ? Kind.All[k - 1] : null); if (t.Ink != null) Of(t)?.InvalidateVisual(); }
        System.Threading.Tasks.Task.Run(() => System.Threading.Tasks.Parallel.ForEach(l, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 4 }, t => { var most = Box.In(t.Path) is { } b ? b.Mostly(t.Path) : Mostly(t.Path); if (most_.Count > 6000) most_.Clear(); most_[t.Path] = (byte)(most == null ? 0 : Array.IndexOf(Kind.All, most) + 1); var (was, ink) = (t.Sort, t.Ink); Dispatcher.BeginInvoke(() => { Wear(t, most); if (t.Sort != was || t.Ink != ink) Of(t)?.InvalidateVisual(); }); }));
    }
    /// <summary>What lies in an archive is copied aside for a moment, only to be drawn.</summary>
    void Ask(Thing t, Box box, int size)
    {
        if (box.Shut && !t.Folder) { Dispatcher.BeginInvoke(() => { t.Failed = true; Of(t)?.Came(); }); return; } if (t.Folder)
        {
            if (t.Row) return; var l = box.Photos(t.Path).Select(p => box.Lent(p, f => Images.Seen(f, 256, true))).OfType<BitmapSource>().Where(b => !Images.DarkOnNothing(b)).ToList(); if (l.Count == 0) return; var c = Images.Tone(l[^1]); Dispatcher.BeginInvoke(() => { t.Peek = l; t.Tone = c; Of(t)?.InvalidateVisual(); }); return;
        }
        if (Kind.HasWords(t.Path)) { var words = box.Lent(t.Path, First); Dispatcher.BeginInvoke(() => { t.Words = words ?? []; Of(t)?.Came(); }); return; } var k = t.Sort; if (k == Kind.Paper || k == Kind.Table || k == Kind.Music || k == Kind.Font) { var own = box.Lent(t.Path, f => Images.Thumb(f, size, 2) ?? (Covers.Page(f) ? Covers.First(f, size) : null)); if (own != null) Dispatcher.BeginInvoke(() => { t.Pic = own; t.PicSize = size; t.Drawn = true; Of(t)?.Came(); }); return; }
        if (k != Kind.Photo && k != Kind.Film && k != Kind.App) return; (int w, int h)? shape = null; var kept = Thumbs.Had(t) is { } had && had.size >= size ? had.pic : null; var pic = kept ?? box.Picture(t.Path, size); if (pic == null || kept == null && k == Kind.Photo && Math.Max(pic.PixelWidth, pic.PixelHeight) < Math.Min(size, 512) * .6) pic = box.Lent(t.Path, f => { if (t.Photo && t.W == 0) shape = Images.Dimensions(f); return k == Kind.App ? Images.Thumb(f, 256, 1) : Images.Seen(f, size, true); }) ?? pic; double form = shape == null && pic != null && t.Photo && t.W == 0 && box is Phone ? pic.PixelWidth / (double)pic.PixelHeight : 0; if (pic == null) { Dispatcher.BeginInvoke(() => { t.Failed = true; Of(t)?.InvalidateVisual(); }); return; }
        var tone = t.Photo ? Images.Tone(pic) : null; bool bright = t.Photo && Images.DarkOnNothing(pic); if (k != Kind.App) Thumbs.Keep(t, pic, size, bright); Dispatcher.BeginInvoke(() => { t.Pic = pic; t.PicSize = size; t.Tone = tone; t.Bright = bright; if (shape is { w: > 0, h: > 0 } s || form > 0 && Math.Abs(form - t.Aspect) > .02) { if (shape is { } sure) { (t.W, t.H) = sure; form = sure.w / (double)sure.h; } t.Aspect = Math.Clamp(form, .4, 3.2); /* several come at once: the rows settle one time for all of them */ if (!List && !shaping) { shaping = true; _ = System.Threading.Tasks.Task.Delay(140).ContinueWith(_ => Dispatcher.BeginInvoke(() => { shaping = false; Lay(); })); } } Of(t)?.Came(); });
    }
    bool shaping;
    /// <summary>What a folder is mostly full of, when it is full of something.</summary>
    internal static Kind? Mostly(string path)
    {
        var n = new Dictionary<Kind, int>(); int all = 0; try { foreach (var f in Directory.EnumerateFiles(path)) { if (++all > 300) break; var k = Kind.Of(f); n[k] = n.GetValueOrDefault(k) + 1; } if (all == 0) foreach (var s in Subs(path)) try { foreach (var f in Directory.EnumerateFiles(s).Take(60)) { all++; var k = Kind.Of(f); n[k] = n.GetValueOrDefault(k) + 1; } } catch { } } catch { } if (all == 0) return null; var best = n.MaxBy(x => x.Value); return best.Key != Kind.Other && best.Value * 2 > all ? best.Key : null;
    }
    static string[] First(string path) { try { using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); var b = new char[1800]; using var r = new StreamReader(s); int n = r.Read(b, 0, b.Length); var t = new string(b, 0, n); if (t.Contains('\0')) return []; return t.Replace("\t", "  ").Split('\n').Take(18).Select(l => l.TrimEnd().Length > 60 ? l[..60] : l.TrimEnd()).ToArray(); } catch { return []; } }
    static IEnumerable<string> Subs(string p) { try { return Directory.EnumerateDirectories(p).Take(6).ToArray(); } catch { return []; } }
    public Thing? At(Point p) => All.FirstOrDefault(t => t.Box.Contains(p));
    public void Mark() { foreach (var (t, v) in alive) { bool on = Chosen.Contains(t); if (v.On != on) { v.On = on; v.InvalidateVisual(); } } }
}
