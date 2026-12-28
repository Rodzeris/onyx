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
    internal Thing Twin() => (Thing)MemberwiseClone(); public string Path = "", Name = ""; /** must not be moved, renamed or thrown away */ public bool Fixed => Onyx.Fixed.Is(Path); public bool Folder, Photo, Hidden, /** it lies only in the cloud: it is not read before somebody opens it */ Cloud; public long Size, /** of a folder: how much lies in it, once that is known */ Inside = -1; public long Weight => Folder ? Inside : Size; public DateTime When, Made; /** how large a photo is, in its own points */ public int W, H; /** beside the largest one here, 0 to 1 */ public double Part; public double Aspect = 1; public BitmapSource? Pic; public int PicSize; /** how high the name under it stands */ public double Foot = Tile.Label; public bool Asked; public List<BitmapSource> Peek = new(); public Color? Tone; public string Glyph = "", Note = ""; public double Full = -1; /** a dark drawing on nothing: it needs something light under it */ public bool Bright; /** lies among icons, not in a row of photos */ public bool Small; /** only its sign is shown, never what is in it */ public bool Closed; /** of the first page, but lies among what was found: a line like the others */ public bool Line; public bool Pair => Closed && !Line; /** no picture could be made of it */ public bool Failed; /** the program that made it gave a picture of it */ public bool Drawn; public bool Disc; public Rect Box; public string? Group; /** found by its words, not by its name */ public bool Within; /** what was looked for when it was found */ public Quest? Sought; /** its sort, the colour it is drawn in, and the first words of a text */ public Kind Sort = Kind.Other; public Color? Ink; public string[]? Words; /** lies as one line of a list */ public bool Row; /** lies on the desktop, over any picture */ public bool Free; /** a large sign on the first page, with its name and place under it */ public bool Big; /** a copy of what lies in an archive */ public string? Real; public string Where => Real ?? Path; /** the name it is about to get */ public Coming? Next; public string Label => Next?.Shown ?? Name;
}

/// <summary>One file or folder as it lies in the window. Drawn by hand: a photo in its own shape, a folder as our sign with its photos looking out, a disc as a card.</summary>
public sealed partial class Tile : FrameworkElement
{
    public readonly Thing T; public bool On, Over, Target; /** its name is being written: how high the field is that stands there instead */ public double Writing; public Columns? Columns; double shown; public const double Label = 30, Round = 11, Under = 42;
    public Tile(Thing t) { T = t; RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality); shown = t.Pic != null || t.Folder || t.Hidden ? 1 : 0; Opacity = t.Hidden ? .5 : 1; }
    public void Came() { InvalidateVisual(); if (shown == 0 && !T.Free) { shown = 1; this.Go(OpacityProperty, 1, 260, .25); } }
    static readonly Typeface Plain = new(Look.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Strong = new(Look.Text, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    static FormattedText Words(string s, double size, Brush b, double w, double dpi, bool strong = false, TextAlignment to = TextAlignment.Left) => new(s, Say.Culture, FlowDirection.LeftToRight, strong ? Strong : Plain, size, b, dpi) { MaxTextWidth = Math.Max(10, w), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis, TextAlignment = to };
    /// <summary>How high two lines of a name stand.</summary>
    public const double Two = 47;
    /// <summary>Does this name need a second line in a place so wide? Only reckoned, letter by letter: it is asked for every file of a folder.</summary>
    public static bool Long(string s, double w) { double n = 0; foreach (var c in s) n += c >= 0x2E80 ? 12.5 : char.IsUpper(c) ? 8.2 : 6.4; return n > w - 2; }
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
        if (T.Big) { Sign_(d, w, h, dpi); return; } FormattedText? name = null; if (!T.Free && !T.Row) { var full = T.Label; var (text, size) = T.Foot > Label ? Broken(full, 12.5, w - 2, dpi) : (full, 12.5); name = Words(text, size, On || Over || Target ? Look.Ink : NameInk, w - 2, dpi, false, TextAlignment.Center); if (T.Foot > Label) name.MaxLineCount = 2; if (T.Next is { } to) Marked(name, to, text); }
        if (!T.Row && (On || Over || Target)) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, Writing == 0 && (On || Target) ? Chosen : null, new Rect(-6, -6, w + 12, Writing > 0 ? Math.Min(h + (T.Free ? 1 : 3) + Writing + 9, T.Free ? ActualHeight + 18 : 9999) : (T.Free ? h + 7 + FreeText(Brushes.White, w, dpi).Height : h + Math.Max(Label, 13 + name!.Height)) + 8), Round + 5, Round + 5);
        if (T.Row) { Row(d, w, ActualHeight, dpi); return; } if (T.Folder) Folder(d, w, h); else if (T.Pic == null || !Picture) Sheet_(d, w, h, dpi); else if (T.Drawn && T.Sort != Kind.Font) Paper_(d, w, h); else if (T.Small) Small(d, w, h); else if (T.Pic != null && (T.Photo || Images.IsFilm(T.Path))) Photo(d, T.Pic, new Rect(0, 0, w, h), Round);
        else { d.DrawRoundedRectangle(Look.Card, Edge, new Rect(.5, .5, w - 1, h - 1), Round, Round); if (T.Pic != null) d.DrawImage(T.Pic, Fit(T.Pic, new Rect(0, 0, w, h), Math.Min(Math.Min(w, h) * .46, 96))); }
        if (Writing > 0) return; if (T.Free) { FreeName(d, w, h, dpi); return; } d.DrawText(name!, new Point(1, h + 7));
    }
    /// <summary>Where the letters of its name stand in it, and how much room a line of a list has for them.</summary>
    public (Rect at, double room) Called
    {
        get
        {
            double w = T.Box.Width, high = T.Box.Height, dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; if (T.Row) { double lead = T.Pair ? 54 : Onyx.Columns.Lead(high); var cols = T.Pair ? [] : (Columns ?? Plain_(w)).For(w, lead); double room = T.Pair ? w - 70 : (cols.Count > 0 ? cols[0].x : w) - lead - 16; var n = Words(T.Label, 13, Look.Ink, room, dpi); return (new Rect(lead, T.Pair ? high / 2 - n.Height + 1 : high / 2 - n.Height / 2, n.Width, n.Height), room); }
            double h = high - (T.Free ? Under : T.Foot); FormattedText f; if (T.Free) f = FreeText(Look.Ink, w, dpi); else { var (text, size) = T.Foot > Label ? Broken(T.Label, 12.5, w - 2, dpi) : (T.Label, 12.5); f = Words(text, size, Look.Ink, w - 2, dpi, false, TextAlignment.Center); if (T.Foot > Label) f.MaxLineCount = 2; } return (new Rect(1 + (w - 2 - f.Width) / 2, h + (T.Free ? 5 : 7), f.Width, f.Height), w);
        }
    }
    public bool OnName(Point p) => !T.Big && !T.Disc && Rect.Inflate(Called.at, 6, 4).Contains(p);
    /// <summary>On the first page: the sheet of the file stands large on the left edge of its place, and says only what sort it is.</summary>
    void Sign_(DrawingContext d, double w, double h, double dpi)
    {
        if (On || Over || Target) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, On || Target ? Chosen : null, new Rect(-11, -11, w + 22, ActualHeight + 14), Round + 7, Round + 7); double ph = h - 2, pw = ph * .77; if (T.Sort == Kind.App && T.Pic is { } icon) { double side = Math.Min(w, h) * .86; Bare(d, icon, new Rect(0, h - 4 - side, side, side), dpi); } else if (T.Sort != Kind.App || T.Failed) Page(d, new Rect(0, 0, pw, ph), dpi);
        var n = Words(T.Name, 13, Look.Ink, w, dpi); d.DrawText(n, new Point(0, h + 9)); var note = Words(T.Note, 11.5, Look.Faint, w, dpi); d.DrawText(note, new Point(0, h + 27)); d.DrawText(Words(Date(T.When), 11.5, Look.Faint, w, dpi), new Point(0, h + 42));
    }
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
            if (T.Row) { double k = T.Pair ? 1 : Math.Clamp(h / 40, .7, 1.9); return In(T.Pair ? 25 : 3 + 22 * k, h / 2, 32 * k, 32 * k); } h -= T.Foot; if (T.Folder || T.Small || !Picture || T.Pic == null) { double high = Sign(w, h) * (SignEnd - SignTop); return In(w / 2, h - 2 - high / 2, w - 12, high); } return new Rect(0, 0, w, Math.Max(1, h));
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
    bool Picture => !T.Line && (T.Photo || Images.IsFilm(T.Path) || T.Drawn); Color Tone => T.Folder ? Theme.ByKind ? T.Ink ?? Theme.FolderTone : Kept.Tone(T.Path) ?? Theme.FolderTone : T.Ink ?? Kind.ToneOf(T.Path);
    void Glyph(DrawingContext d, string g, double x, double y, double size, Brush b) { var t = new FormattedText(g, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), size, b, VisualTreeHelper.GetDpi(this).PixelsPerDip); d.DrawText(t, new Point(x - t.Width / 2, y - t.Height / 2)); }
    static readonly Color Night = Color.FromRgb(0x1A, 0x1A, 0x1D); static readonly Typeface Mono = new(new FontFamily("Cascadia Mono, Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    /// <summary>A file without a picture: a sheet in the colour of its sort, with its first words on it, or its sign.</summary>
    void Sheet_(DrawingContext d, double w, double h, double dpi)
    {
        if (T.Sort == Kind.App && T.Pic is { } icon) { double side = Math.Min(h - 6, w * .8); Bare(d, icon, new Rect((w - side) / 2, h - 2 - side, side, side), dpi); return; } if (!T.Failed && (T.Sort == Kind.App || T.Photo || Images.IsFilm(T.Path))) { if (T.Free && T.Sort != Kind.App) { /* its place is there before its picture is */ double side = Math.Min(h - 6, w * .8), q = side * .23; d.DrawRoundedRectangle(Waiting, Edge, new Rect((w - side) / 2 + .5, h - 2 - side + .5, side - 1, side - 1), q, q); } else if (T.Sort != Kind.App && !T.Small) d.DrawRoundedRectangle(Look.Card, null, new Rect(0, 0, w, h), Round, Round); else if (T.Sort != Kind.App) { double high = Sign(w, h) * (SignEnd - SignTop), a = T.Aspect > 0 ? T.Aspect : 1.5, iw = Math.Min(w - 12, high * a), ih = iw / a; d.DrawRoundedRectangle(Look.Card, null, new Rect((w - iw) / 2, h - 2 - high + (high - ih) / 2, iw, ih), 10, 10); } return; }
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
        var fill = new LinearGradientBrush(Mix(Night, c, mini ? .55 : .36), Mix(Night, c, mini ? .38 : .2), 90); fill.Freeze(); var rim = new Pen(Look.Of(Mix(c, Colors.White, .15, 0x70)), 1); rim.Freeze(); d.DrawGeometry(fill, rim, g);
        var corner = new StreamGeometry(); using (var o = corner.Open()) { o.BeginFigure(new Point(r.Right - fold, r.Y), true, true); o.LineTo(new Point(r.Right - fold, r.Y + fold - q * .5), true, true); o.ArcTo(new Point(r.Right - fold + q * .5, r.Y + fold), new Size(q * .5, q * .5), 0, false, SweepDirection.Counterclockwise, true, true); o.LineTo(new Point(r.Right, r.Y + fold), true, true); } corner.Freeze(); d.DrawGeometry(Look.Of(Mix(c, Colors.White, .12, 0xD0)), null, corner);
        if (mini) { Glyph(d, T.Sort.Glyph, r.X + w / 2, r.Y + h * .62, w * .5, Look.Of("#EFFFFFFF")); return; }
        var end = System.IO.Path.GetExtension(T.Path).TrimStart('.').ToUpperInvariant(); if (end.Length is 0 or > 6) end = ""; double foot = r.Bottom - (end == "" ? 8 : h * .24), size = Math.Max(5, w * .062);
        if (T.Words is { Length: > 0 } l) { d.PushClip(new RectangleGeometry(new Rect(r.X + w * .1, r.Y, w * .82, Math.Max(1, foot - r.Y)))); double y = r.Y + fold + h * .03; foreach (var s in l) { if (y + size > foot) break; if (s != "") { var t = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Mono, size, Look.Of(Mix(c, Colors.White, .62, 0xC4)), dpi) { MaxLineCount = 1, Trimming = TextTrimming.None }; d.DrawText(t, new Point(r.X + w * .11, y)); } y += size * 1.42; } d.Pop(); }
        else Glyph(d, T.Sort.Glyph, r.X + w * .5, r.Y + h * .47, w * .34, Look.Of(Mix(c, Colors.White, .35)));
        if (end != "") { var t = Words(end, Math.Max(8, w * .125), Brushes.White, w * .7, dpi, true); double bw = t.WidthIncludingTrailingWhitespace + w * .13, bh = t.Height + 3; var b = new Rect(r.X + w * .1, r.Bottom - h * .07 - bh, bw, bh); d.DrawRoundedRectangle(Look.Of(Mix(c, Colors.Black, .12)), null, b, 5, 5); d.DrawText(t, new Point(b.X + (bw - t.WidthIncludingTrailingWhitespace) / 2, b.Y + (bh - t.Height) / 2)); }
    }
    /// <summary>The columns of a list, from the right: size, sort, date.</summary>
    public static (double date, double sort, double size) Cols(double w) => (w > 620 ? w - 420 : w > 460 ? w - 250 : 0, w > 620 ? w - 250 : 0, w - 100);
    void Row(DrawingContext d, double w, double h, double dpi)
    {
        if (On || Over || Target) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, Target ? Chosen : null, new Rect(0, 1, w, h - 2), 10, 10); if (On) d.DrawRoundedRectangle(Tint, null, new Rect(0, h / 2 - Math.Min(8, h * .22), 3, Math.Min(16, h * .44)), 1.5, 1.5);
        /* the picture grows with the line, the words stay as they are */ double k = Math.Clamp(h / 40, .7, 1.9), lead = T.Pair ? 54 : Onyx.Columns.Lead(h), mid = T.Pair ? 25 : 3 + 22 * k, side = T.Pair ? 32 : 32 * k; var r = new Rect(mid - side * .47, h / 2 - side * .47, side * .94, side * .94);
        if (T.Folder) { if (Signs.Tinted(Signs.For(T.Path), Tone) is { } s) d.DrawImage(s, new Rect(mid - side * .5625, h / 2 - side * .594, side * 1.125, side * 1.125)); } else if (Picture && T.Pic is { } p) { double a = Math.Clamp(p.PixelWidth / (double)p.PixelHeight, .7, 1.3), iw = a >= 1 ? side : side * a, ih = a >= 1 ? side / a : side; Photo(d, p, new Rect(mid - iw / 2, h / 2 - ih / 2, iw, ih), 5); } else if (T.Sort == Kind.App && T.Pic is { } icon) d.DrawImage(icon, Fit(icon, r, side * .875)); else Page(d, new Rect(mid - side * .36, h / 2 - side * .47, side * .72, side * .94), dpi);
        void Cell(string s, double x, double wide, Brush b, TextAlignment to = TextAlignment.Left) { if (x <= 0 || s == "" || wide < 12) return; var t = Words(s, 12.5, b, wide, dpi, false, to); d.DrawText(t, new Point(x, h / 2 - t.Height / 2)); }
        if (T.Pair) { var a = Words(T.Name, 13, NameInk, w - 70, dpi); if (Writing == 0) d.DrawText(a, new Point(54, h / 2 - a.Height + 1)); d.DrawText(Words(T.Folder && T.Note != "" ? T.Note : T.Note + (T.Note == "" ? "" : "   ") + Date(T.When), 11.5, Look.Faint, w - 70, dpi), new Point(54, h / 2 + 1)); return; }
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
    static Rect Cover(BitmapSource b, Rect r) { double k = Math.Max(r.Width / b.PixelWidth, r.Height / b.PixelHeight), w = b.PixelWidth * k, h = b.PixelHeight * k; return new Rect(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h); }
    static Rect Fit(BitmapSource b, Rect r, double most) { double k = most / Math.Max(b.PixelWidth, b.PixelHeight), w = b.PixelWidth * k, h = b.PixelHeight * k; return new Rect(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h); }
    /* where our signs have what in their 256 points */
    const double SignTop = 42 / 256.0, SignEnd = 219 / 256.0, SignFront = 101.5 / 256; static double Sign(double w, double h) => Math.Min(w * .84, (h - 14) / (SignEnd - SignTop));
    /// <summary>A file among icons stands on the same middle as the folders do.</summary>
    void Small(DrawingContext d, double w, double h)
    {
        if (T.Pic is not { } p) return; double high = Sign(w, h) * (SignEnd - SignTop), y = h - 2 - high; var r = new Rect(0, y, w, high);
        if (T.Photo || Images.IsFilm(T.Path)) { double k = Math.Min((w - 12) / p.PixelWidth, high / p.PixelHeight), iw = Math.Max(8, p.PixelWidth * k), ih = Math.Max(8, p.PixelHeight * k); Photo(d, p, new Rect((w - iw) / 2, y + (high - ih) / 2, iw, ih), 10); } else d.DrawImage(p, Fit(p, r, high * .88));
    }
    /// <summary>The first page of a document stands where its sheet stood, as high as the sheets beside it.</summary>
    void Paper_(DrawingContext d, double w, double h) { if (T.Pic is not { } p) return; double k = Math.Min((w - 10) / p.PixelWidth, Math.Min(h - 6, w * 1.02) / p.PixelHeight), iw = Math.Max(8, p.PixelWidth * k), ih = Math.Max(8, p.PixelHeight * k); Photo(d, p, new Rect((w - iw) / 2, h - 2 - ih, iw, ih), Math.Min(8, w * .05)); }
    void Folder(DrawingContext d, double w, double h)
    {
        if (T.Path is "::net" or "::control") { /* Windows' own picture of it */ if (T.Pic is { } own) { double side = Math.Min(h - 6, w * .86); Bare(d, own, new Rect((w - side) / 2, h - 2 - side, side, side), VisualTreeHelper.GetDpi(this).PixelsPerDip); } return; }
        int n = Math.Min(3, T.Peek.Count); var name = T.Path == Bin.Path ? T.Full > 0 ? "binfull" : "bin" : T.Path == "::pc" ? "pc" : Signs.For(T.Path); if (Signs.Tinted(Target && name == "folder" ? "open" : name, Tone, Sign(w, h) * VisualTreeHelper.GetDpi(this).DpiScaleX > 270) is not { } sign) { Sleeve(d, w, h); return; }
        double s = Sign(w, h), x = (w - s) / 2, y = h - 2 - s * SignEnd; d.DrawImage(sign, new Rect(x, y, s, s)); if (name == "folder" && !Target && T.Sort != Kind.Other && T.Sort != Kind.Folder) Glyph(d, T.Sort.Glyph, w / 2, y + s * 162 / 256, s * .17, Look.Of("#8CFFFFFF")); if (n == 0 || Target) return;
        /* its photos stand in it: whatever is under the edge of the front is behind the front */
        double front = y + s * SignFront, rise = s * (Over ? .36 : .33), wide = s * .5; d.PushClip(new RectangleGeometry(new Rect(0, -6, w, front + 6)));
        double[] turn = n == 1 ? [0] : n == 2 ? [-5, 4] : [-8, 7, 0], shift = n == 1 ? [0] : n == 2 ? [-.09, .09] : [-.13, .13, 0]; for (int i = 0; i < n; i++)
        {
            var p = T.Peek[i]; double a = Math.Clamp(p.PixelWidth / (double)p.PixelHeight, .8, 1.5), pw = wide, ph = pw / a, up = rise - (i < n - 1 ? s * .035 : 0); var q = new Rect(w / 2 + shift[i] * s - pw / 2, front - up, pw, Math.Max(ph, up + 4)); if (turn[i] != 0) d.PushTransform(new RotateTransform(turn[i], w / 2 + shift[i] * s, front)); d.DrawRoundedRectangle(Shade, null, new Rect(q.X - 1, q.Y - 1, q.Width + 2, q.Height + 2), 6, 6); d.DrawRoundedRectangle(Sheet, null, q, 5, 5); d.PushClip(new RectangleGeometry(q, 5, 5)); d.DrawImage(p, Cover(p, q)); d.Pop(); d.DrawRoundedRectangle(null, Rim, new Rect(q.X + .5, q.Y + .5, q.Width - 1, q.Height - 1), 5, 5); if (turn[i] != 0) d.Pop();
        }
        d.Pop();
    }
    void Disc(DrawingContext d, double w, double h, double dpi)
    {
        if (On || Over || Target) d.DrawRoundedRectangle(Target ? Aimed : On ? Look.Chosen : Look.Hover, On || Target ? Chosen : null, new Rect(-12, -4, w + 24, h + 8), 16, 16); double x = 62, y = h / 2 - 11;
        if (Signs.Tinted("drive", Kind.Hex(0x7E9BC4)) is { } s) d.DrawImage(s, new Rect(0, h / 2 - 48 * 139.5 / 256, 48, 48)); else { var i = new FormattedText(T.Glyph, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 20, Look.Ink, dpi); d.DrawText(i, new Point(12, h / 2 - 10)); }
        var note = Words(T.Note, 12.5, T.Full > .9 ? Look.Danger : Look.Quiet, w * .5, dpi); double nw = note.WidthIncludingTrailingWhitespace; d.DrawText(note, new Point(w - nw, y - note.Height / 2)); var t = Words(T.Name, 14, Look.Ink, w - x - nw - 14, dpi, true); d.DrawText(t, new Point(x, y - t.Height / 2));
        if (T.Full >= 0) { double l = w - x, at = h / 2 + 10; d.DrawRoundedRectangle(Track, null, new Rect(x, at, l, 5), 2.5, 2.5); d.DrawRoundedRectangle(T.Full > .9 ? Look.Danger : Look.Of(T.Full > .75 ? Kind.Hex(0xE9A23B) : Kind.Hex(0x4FB6C9)), null, new Rect(x, at, Math.Clamp(l * T.Full, 5, l), 5), 2.5, 2.5); }
    }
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
    public static void Keep(Thing t, BitmapSource b, int size, bool bright) { if (size > 512) return; lock (kept) { var k = Key(t); if (kept.Remove(k, out var old)) { bytes -= Of(old.pic); order.Remove(k); } kept[k] = (b, size, bright); order.AddLast(k); bytes += Of(b); while (bytes > 48 << 20 && order.First is { } f) { bytes -= Of(kept[f.Value].pic); kept.Remove(f.Value); order.RemoveFirst(); } } }
}

/// <summary>All files of a folder, laid in even rows; only what can be seen exists.</summary>
public sealed partial class Surface : Canvas
{
    public List<Thing> All = new(); readonly Dictionary<Thing, Tile> alive = new(); readonly List<(string text, double y)> heads = new(); public double High = 200; /** one under another, with their dates and sizes */ public bool List; /** how high such a line is, and what stands in it */ public double Line = 40; /** every name has room for two lines, whatever it is now */ public bool Tall; /** empty room under the last of them */ public double Below = 84; public Columns? Columns; public event Action<Color?>? Toned; /** all of them have found their places */ public event Action? Laid; public Func<Rect> Seen = () => new Rect(); const double Gap = 16, Side = 28;
    public HashSet<Thing> Chosen = new(); public Tile? Of(Thing t) => alive.GetValueOrDefault(t); public IEnumerable<Tile> Alive => alive.Values;
    /** where each lies, when that is not ours to decide: the desktop */ public Func<Thing, Rect>? Place; public Action<Tile>? Born, Gone; /** the head of a part says how many are in it */ public bool Counted;
    /// <summary>Other things in place of these; what is in both stays alive where it is.</summary>
    public void Swap(List<Thing> l) { var stay = l.ToHashSet(); Chosen.RemoveWhere(c => !stay.Contains(c)); foreach (var (t, v) in alive.ToArray()) if (!stay.Contains(t)) { Children.Remove(v); alive.Remove(t); Gone?.Invoke(v); } All = l; every = null; Lay(); Mark(); }
    public void Put(List<Thing> l) { Aside.Clear(this); foreach (var a in alive.Values) Children.Remove(a); alive.Clear(); All = l; every = null; var stay = l.ToHashSet(); Chosen.RemoveWhere(c => !stay.Contains(c)); Lay(); }
    public void Lay()
    {
        if (Place != null) { foreach (var t in All) { t.Small = true; t.Row = false; t.Box = Place(t); if (alive.TryGetValue(t, out var v)) Set(t, v); } Look_(); Laid?.Invoke(); return; }
        double w = Seen().Width; if (w < 100) return; if (Home) { Front(w); return; } double inner = w - Side * 2, y = 8, z = Math.Clamp(High / 200, .55, 2); heads.Clear(); foreach (var b in Children.OfType<TextBlock>().ToArray()) Children.Remove(b);
        foreach (var part in All.GroupBy(t => t.Group ?? (t.Folder ? "0" : "1")))
        {
            if (part.First().Group is { } name) { var t = Look.Say(name, 13, Look.Quiet, FontWeights.SemiBold); if (Counted) t.Inlines.Add(new System.Windows.Documents.Run("   " + part.Count().ToString("N0", Say.Culture)) { Foreground = Look.Faint, FontWeight = FontWeights.Normal, FontSize = 12 }); SetLeft(t, Side); SetTop(t, y); Children.Add(t); y += 32; }
            bool closed = part.First().Pair; foreach (var t in part) { t.Row = (List || closed) && !t.Disc; t.Foot = Tile.Label; } var files = part.Where(t => !t.Folder).ToList(); /* where photos are few, all lie among icons, in the same columns as the folders */ bool small = part.First().Line || files.Count < part.Count() && files.Count > 0 || files.Count(t => t.Photo || Images.IsFilm(t.Path)) * 4 < files.Count; foreach (var t in files) t.Small = small;
            if (part.First().Disc) { int n = Math.Clamp((int)((inner + Gap) / (330 + Gap)), 1, 3), i = 0; double cw = (inner - Gap * (n - 1)) / n; foreach (var t in part) { t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * (96 + Gap), cw, 96); i++; } y += (i + n - 1) / n * (96 + Gap) + 12; }
            else if (closed) { int n = inner > 620 ? 2 : 1, i = 0; double cw = (inner - Gap * (n - 1)) / n; foreach (var t in part) { t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * 48, cw, 48); i++; } y += (i + n - 1) / n * 48 + 14; }
            else if (List) { foreach (var t in part) { t.Box = new Rect(Side, y, inner, Line); y += Line; } y += 14; }
            else if (part.First().Folder || small) { int n = Math.Max(2, (int)((inner + Gap) / (132 * z + Gap))); double cw = (inner - Gap * (n - 1)) / n; /* where the names are longer than the place for them, all of these get a second line */ double foot = Tall || part.Any(t => Tile.Long(t.Name, cw)) ? Tile.Two : Tile.Label, ch = Math.Min(cw, 180 * z) * .7 + foot; int i = 0; foreach (var t in part) { t.Foot = foot; t.Box = new Rect(Side + i % n * (cw + Gap), y + i / n * (ch + Gap), cw, ch); i++; } y += (i + n - 1) / n * (ch + Gap) + 12; }
            else
            {
                var row = new List<Thing>(); double sum = 0; void Close(bool last) { if (row.Count == 0) return; double room = inner - Gap * (row.Count - 1), h = Math.Min(room / sum, last ? High : High * 1.35), x = Side, /* a row with a longer name in it keeps room for two lines under all of its files, so they stand on one line */ foot = Tall || row.Any(t => Tile.Long(t.Name, h * t.Aspect)) ? Tile.Two : Tile.Label; foreach (var t in row) { double tw = h * t.Aspect; t.Foot = foot; t.Box = new Rect(x, y, tw, h + foot); x += tw + Gap; } y += h + foot + Gap; row.Clear(); sum = 0; }
                foreach (var t in part) { row.Add(t); sum += t.Aspect; if (sum * High + Gap * (row.Count - 1) >= inner) Close(false); } Close(true);
            }
        }
        Height = y + Below; foreach (var (t, v) in alive) Set(t, v); Look_(); Laid?.Invoke();
    }
    /** how much larger or smaller it lies there than it is drawn: another screen of the desktop */ public Func<Thing, double>? Scale; void Set(Thing t, Tile v) { SetLeft(v, t.Box.X); SetTop(v, t.Box.Y); double k = Scale?.Invoke(t) ?? 1; v.Width = k == 1 ? t.Box.Width : Math.Round(t.Box.Width / k, 2); v.Height = k == 1 ? t.Box.Height : Math.Round(t.Box.Height / k, 2); }
    /// <summary>Brings to life what has come into view, and lets go of what has left it.</summary>
    public void Look_()
    {
        List<Thing>? bare = null, want = null; var s = Seen(); var near = new Rect(0, s.Y - 500, Math.Max(1, s.Width), s.Height + 1000); foreach (var (t, v) in alive.ToArray()) if (!near.IntersectsWith(t.Box)) { Children.Remove(v); alive.Remove(t); if (!t.Folder && t.PicSize > 500) { t.Pic = null; t.PicSize = 0; t.Asked = false; } }
        /* they lie from top to bottom in their order: the first one near is found by halving, and after the last one nobody is asked */ int i0 = 0; if (Place == null && !Home) { int hi = All.Count; double top = near.Y - 900; while (i0 < hi) { int m = (i0 + hi) / 2; if (All[m].Box.Y < top) i0 = m + 1; else hi = m; } } for (int i = i0; i < All.Count; i++) { var t = All[i]; if (Place == null && !Home && t.Box.Y > near.Bottom) break; if (t.Box.Width <= 0 || !near.IntersectsWith(t.Box)) continue; if (!alive.TryGetValue(t, out var v)) { if (t.Pic == null && !t.Closed && Thumbs.Had(t) is { } had) { t.Pic = had.pic; t.PicSize = had.size; t.Bright = had.bright; t.Asked = had.size >= Need(t); } v = new Tile(t) { On = Chosen.Contains(t), Columns = Columns }; alive[t] = v; Set(t, v); if (Born != null) Born(v); else Children.Add(v); } if (!t.Asked) { t.Asked = true; if (t.Folder && Coloured(t)) (bare ??= new()).Add(t); (want ??= new()).Add(t); } } if (bare != null) Colour(bare);
        /* the newest wish is met first: what one sees comes last here, the first of it at the very end. Folders wait in their own order under all of them */ if (want != null) { foreach (var t in want.Where(t => t.Folder)) Ask(t); foreach (var t in want.Where(t => !t.Folder).Reverse().OrderBy(t => s.IntersectsWith(t.Box))) Ask(t); }
    }
    /// <summary>The window came to a screen of another scale: pictures that are too small for it are asked for again.</summary>
    public void Finer() { foreach (var t in All) if (!t.Folder && t.Pic != null && t.PicSize < Need(t)) t.Asked = false; foreach (var v in alive.Values) v.InvalidateVisual(); Look_(); }
    int Need(Thing t) { int size = (int)(Math.Max(t.Row ? 36 : t.Box.Width, t.Row ? Math.Max(36, t.Box.Height) : t.Box.Height) * VisualTreeHelper.GetDpi(this).DpiScaleX); return size <= 256 ? 256 : size <= 512 ? 512 : 1024; }
    void Ask(Thing t)
    {
        int size = Need(t);
        Aside.Do(() =>
        {
            if (t.Path is "::net" or "::control") { var b = Images.Thumb(Names.Clsid(t.Path), 256, 1); if (b != null) Dispatcher.BeginInvoke(() => { t.Pic = b; t.PicSize = 256; Of(t)?.Came(); }); return; }
            if (Box.In(t.Path) is { } box) { Ask(t, box, size); return; } if (t.Folder) { if (t.Path == "" || t.Disc || t.Path.StartsWith("::")) return; var l = new List<BitmapSource>(); int seen = 0; if (t.Row) return; foreach (var place in new[] { t.Path }.Concat(Subs(t.Path))) { if (l.Count == 3) break; try { foreach (var f in Directory.EnumerateFiles(place)) { if (++seen > 400 || l.Count == 3) break; if (Images.IsPhoto(f) && Images.Seen(f, 256) is { } b && !Images.DarkOnNothing(b)) l.Add(b); } } catch { } } if (l.Count == 0) return; var c = Images.Tone(l[^1]); Dispatcher.BeginInvoke(() => { t.Peek = l; t.Tone = c; Of(t)?.InvalidateVisual(); if (c != null) Toned?.Invoke(c); }); return; }
            if (t.Closed && t.Sort != Kind.App) return; if (!t.Photo && !t.Cloud && Kind.HasWords(t.Path)) { var words = First(t.Path); Dispatcher.BeginInvoke(() => { t.Words = words; Of(t)?.Came(); }); return; } if (t.Sort is var k && (k == Kind.Paper || k == Kind.Table || k == Kind.Music || k == Kind.Font)) { var own = Images.Thumb(t.Path, size, 2) ?? (!t.Cloud && Covers.Page(t.Path) ? Covers.First(t.Path, size) : null); if (own != null) Dispatcher.BeginInvoke(() => { t.Pic = own; t.PicSize = size; t.Drawn = true; Of(t)?.Came(); }); return; } if (k != Kind.Photo && k != Kind.Film && k != Kind.App) return; var film = Images.IsFilm(t.Path); var p = t.Photo || film ? Thumbs.Get(t, size) : Images.Thumb(t.Path, 256, 1); if (p == null) { Dispatcher.BeginInvoke(() => { t.Failed = true; Of(t)?.InvalidateVisual(); }); return; } var tone = t.Photo ? Images.Tone(p) : null; bool bright = t.Photo && Images.DarkOnNothing(p); if (t.Photo || film) Thumbs.Keep(t, p, size, bright); Dispatcher.BeginInvoke(() => { t.Pic = p; t.PicSize = size; t.Tone = tone; t.Bright = bright; Of(t)?.Came(); if (tone != null) Toned?.Invoke(tone); });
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
