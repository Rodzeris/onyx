using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Onyx;

/// <summary>Our own signs, drawn on a field of 24 points: places in two tones of their colour, the same in white for the sheets of files, and fine lines for the buttons.</summary>
public static class Emblem
{
    static readonly Dictionary<(string, Color, bool), ImageSource> made = new(); static readonly Dictionary<(string, Color, Color), ImageSource> drawn = new();
    static Color Mix(Color a, Color b, double k) => Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
    static Color White(double a) => Color.FromArgb((byte)(a * 255), 255, 255, 255);
    static Brush Down(Color a, Color b) { var g = new LinearGradientBrush(a, b, 90); g.Freeze(); return g; }

    /// <summary>One sign while it is drawn: what lies behind, what lies in front, and what is written on either.</summary>
    sealed class Hand
    {
        readonly DrawingGroup g = new(); public readonly Brush Back, Front, OnFront, OnBack; readonly bool white;
        public Hand(Color c, bool white)
        {
            this.white = white; g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24))));
            if (white) { Back = Look.Of(White(.42)); Front = Down(White(1), White(.82)); OnFront = Look.Of(Mix(c, Colors.Black, .38)); OnBack = Look.Of(White(.95)); }
            else { Back = Down(Mix(c, Colors.Black, .16), Mix(c, Colors.Black, .44)); Front = Down(Mix(c, Colors.White, .46), Mix(c, Colors.White, .02)); OnFront = Look.Of(White(.94)); OnBack = Look.Of(White(.9)); }
        }
        public Hand Fill(Brush b, string path) { g.Children.Add(new GeometryDrawing(b, null, Geometry.Parse(path))); return this; }
        public Hand Box(Brush b, double x, double y, double w, double h, double r) { g.Children.Add(new GeometryDrawing(b, null, new RectangleGeometry(new Rect(x, y, w, h), r, r))); return this; }
        public Hand Dot(Brush b, double x, double y, double r) { g.Children.Add(new GeometryDrawing(b, null, new EllipseGeometry(new Point(x, y), r, r))); return this; }
        public Hand Line(Brush b, double thick, string path) { g.Children.Add(new GeometryDrawing(null, new Pen(b, thick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Geometry.Parse(path))); return this; }
        /** a thin light on the upper edge */ public Hand Shine(string path) => white ? this : Line(Look.Of(White(.34)), .7, path);
        public ImageSource Done() { var d = new DrawingImage(g); d.Freeze(); return d; }
    }

    /// <summary>The sign of a place or a sort, by the letter it has in the type of Windows. `white` = as it lies on a coloured sheet.</summary>
    public static ImageSource Of(string glyph, Color c, bool white = false)
    {
        lock (made)
        {
            if (made.TryGetValue((glyph, c, white), out var old)) return old; if (made.Count > 200) made.Clear(); var h = new Hand(c, white); switch (glyph)
            {
                case "\uE80F": /* home */ h.Fill(h.Front, "M4.6,10.4 L12,4.2 L19.4,10.4 V18.2 A2.4,2.4 0 0 1 17,20.6 H7 A2.4,2.4 0 0 1 4.6,18.2 Z").Fill(h.Back, "M9.4,20.6 V15.4 A1.5,1.5 0 0 1 10.9,13.9 H13.1 A1.5,1.5 0 0 1 14.6,15.4 V20.6 Z").Line(h.Back, 2.5, "M3.2,11.3 L10.9,4.5 A1.7,1.7 0 0 1 13.1,4.5 L20.8,11.3"); break;
                case "\uE8FC": /* desktop */ h.Fill(h.Back, "M9.6,16 H14.4 L15.2,20 H8.8 Z").Box(h.Back, 7.2, 19.2, 9.6, 1.7, .85).Box(h.Front, 2.4, 3.8, 19.2, 13.4, 2.7).Box(h.Back, 4.1, 5.5, 15.8, 10, 1.3).Fill(h.Front, "M4.1,13.4 L8.4,10.2 A1.9,1.9 0 0 1 10.7,10.2 L14.3,13 L15.7,12 A1.9,1.9 0 0 1 17.9,12 L19.9,13.5 V14.2 A1.3,1.3 0 0 1 18.6,15.5 H5.4 A1.3,1.3 0 0 1 4.1,14.2 Z").Dot(h.OnBack, 16.4, 8.4, 1.15); break;
                case "\uE896": /* downloads */ h.Line(h.Back, 3, "M4,14.6 V16.7 A3,3 0 0 0 7,19.7 H17 A3,3 0 0 0 20,16.7 V14.6").Line(h.Front, 3, "M12,4.4 V13.8 M7.6,10 L12,14.4 L16.4,10"); break;
                case "\uE8A5" when !white: /* documents */ h.Box(h.Back, 7.6, 2.6, 12.4, 16, 2.4).Fill(h.Front, "M4,7.4 A2.4,2.4 0 0 1 6.4,5 H12 L16.8,9.8 V19 A2.4,2.4 0 0 1 14.4,21.4 H6.4 A2.4,2.4 0 0 1 4,19 Z").Fill(h.OnFront, "M12,5 L16.8,9.8 H13.6 A1.6,1.6 0 0 1 12,8.2 Z").Line(h.OnFront, 1.3, "M7,13 H13.8 M7,15.6 H13.8 M7,18.2 H11"); break;
                case "\uE8A5": /* a text on a sheet */ h.Line(h.Front, 2, "M4.5,6 H15").Line(h.Back, 2, "M4.5,10.7 H19.5 M4.5,15.2 H19.5 M4.5,19.7 H12.5"); break;
                case "\uE8B9": /* pictures */ h.Box(h.Back, 5.4, 2.8, 16, 14.4, 3).Box(h.Front, 2.6, 5.6, 16.4, 15.2, 3.1).Fill(white ? h.OnFront : h.Back, "M2.6,17.2 L7,13.3 A1.9,1.9 0 0 1 9.5,13.3 L12,15.5 L13.1,14.6 A1.9,1.9 0 0 1 15.5,14.6 L19,17.6 V17.7 A3.1,3.1 0 0 1 15.9,20.8 H5.7 A3.1,3.1 0 0 1 2.6,17.7 Z").Dot(h.OnFront, 14.1, 10.2, 1.6); break;
                case "\uE8D6": /* music */ h.Line(h.Back, 2.1, "M9,17.6 V6.4 M19.2,15.4 V4.6").Fill(h.Front, "M7.95,6.3 A1.6,1.6 0 0 1 9.2,4.75 L18.3,2.75 A1.6,1.6 0 0 1 20.25,4.3 V7.9 L7.95,10.6 Z").Dot(h.Front, 6.5, 17.8, 3.55).Dot(h.Front, 16.7, 15.6, 3.55); break;
                case "\uE714": /* films */ h.Fill(h.Back, "M16.4,11 L20.4,8.1 A1.1,1.1 0 0 1 22.2,9 V15.6 A1.1,1.1 0 0 1 20.4,16.5 L16.4,13.6 Z").Box(h.Front, 2, 5.2, 15.4, 14.2, 3.4).Fill(h.OnFront, "M8,9.9 A.8,.8 0 0 1 9.2,9.2 L13.1,11.6 A.8,.8 0 0 1 13.1,13 L9.2,15.4 A.8,.8 0 0 1 8,14.7 Z"); break;
                case "\uEDA2": /* a disc */ h.Fill(h.Back, "M6.1,5.4 A2.2,2.2 0 0 1 8,4.3 H16 A2.2,2.2 0 0 1 17.9,5.4 L21.4,12.4 V14 H2.6 V12.4 Z").Box(h.Front, 2.4, 11.2, 19.2, 8.6, 2.6).Line(h.OnFront, 1.4, "M6,15.5 H11").Dot(white ? h.OnFront : Look.Of(Kind.Hex(0xB6F5D0)), 17.6, 15.5, 1.25); break;
                case "\uE72E": /* a locked disc */ h.Line(h.Back, 2.3, "M7.8,11 V8 A4.2,4.2 0 0 1 16.2,8 V11").Box(h.Front, 4.4, 10, 15.2, 11, 2.9).Dot(h.OnFront, 12, 14.6, 1.6).Line(h.OnFront, 1.5, "M12,15 V17.4"); break;
                case "\uE74D": /* the bin */ h.Fill(h.Back, "M5.2,8 H18.8 L17.9,18.9 A2.6,2.6 0 0 1 15.3,21.3 H8.7 A2.6,2.6 0 0 1 6.1,18.9 Z").Line(h.OnBack, 1.35, "M10,11.6 L10.3,17.6 M14,11.6 L13.7,17.6").Line(h.Front, 1.7, "M9.2,5.2 A2.8,2.4 0 0 1 14.8,5.2").Box(h.Front, 3.4, 5, 17.2, 3.1, 1.55); break;
                case "\uE771": /* the look of things */ h.Fill(h.Front, "M12,2.8 A9.2,9.2 0 0 0 12,21.2 C13.8,21.2 14.6,19.9 14,18.5 C13.2,16.8 14.2,15.2 16,15.2 H17.6 A3.6,3.6 0 0 0 21.2,11.6 C21.2,6.7 17.1,2.8 12,2.8 Z").Dot(Look.Of(Kind.Hex(0xE5484D)), 7.2, 12.6, 1.55).Dot(Look.Of(Kind.Hex(0xF2A93B)), 8.9, 8, 1.55).Dot(Look.Of(Kind.Hex(0x37B584)), 13.4, 6.7, 1.55).Dot(Look.Of(Kind.Hex(0x4F7DF0)), 17.2, 9.8, 1.55); break;
                case "\uE753": /* a cloud */ h.Fill(h.Back, "M9.4,14.8 A5.6,5.6 0 1 1 20,11.6 A3.9,3.9 0 0 1 18.8,19.2 H12 Z").Fill(h.Front, "M6.4,19.4 A4.4,4.4 0 0 1 6,10.7 A5.5,5.5 0 0 1 16.2,13 A3.3,3.3 0 0 1 15.8,19.4 Z"); break;
                case "\uE8EA": /* a phone */ h.Box(h.Back, 5.8, 2, 12.4, 20, 3).Box(h.Front, 7.4, 3.7, 9.2, 14.6, 1.4).Line(h.OnBack, 1.3, "M10.8,20.2 H13.2"); break;
                case "\uE8B7": /* a folder */ h.Fill(h.Back, "M2.6,7 A2.7,2.7 0 0 1 5.3,4.3 H8.7 A2.7,2.7 0 0 1 10.6,5.1 L11.9,6.4 H18.7 A2.7,2.7 0 0 1 21.4,9.1 V14 H2.6 Z").Box(h.Front, 2.6, 8.9, 18.8, 11, 2.7).Shine("M5,9.3 H19"); break;
                case "\uE80A": /* a table */ h.Fill(h.Front, "M3.4,8.6 V6.2 A2.4,2.4 0 0 1 5.8,3.8 H18.2 A2.4,2.4 0 0 1 20.6,6.2 V8.6 Z").Box(h.Back, 3.4, 9.9, 7.9, 4.5, .5).Box(h.Back, 12.6, 9.9, 8, 4.5, .5).Fill(h.Back, "M3.4,15.7 H11.3 V20.2 H5.8 A2.4,2.4 0 0 1 3.4,17.8 Z M12.6,15.7 H20.6 V17.8 A2.4,2.4 0 0 1 18.2,20.2 H12.6 Z"); break;
                case "\uE943": /* code */ h.Line(h.Back, 2.2, "M13.9,4.8 L10.1,19.2").Line(h.Front, 2.5, "M6.9,7.6 L2.6,12 L6.9,16.4 M17.1,7.6 L21.4,12 L17.1,16.4"); break;
                case "\uF012": /* an archive */ h.Box(h.Back, 3.4, 9, 17.2, 11.8, 2.6).Box(h.Front, 2.4, 4, 19.2, 5.8, 1.9).Box(h.OnBack, 9.4, 12.2, 5.2, 2.2, 1.1); break;
                case "\uECAA": /* a program */ h.Box(h.Back, 3, 4, 18, 16, 3).Fill(h.Front, "M3,8.6 V7 A3,3 0 0 1 6,4 H18 A3,3 0 0 1 21,7 V8.6 Z").Line(h.OnBack, 1.6, "M7.2,12.4 L9.8,14.6 L7.2,16.8 M12.2,16.8 H16"); break;
                case "\uE8D2": /* a typeface */ h.Line(h.Front, 2.6, "M4,19.4 L9.6,5 L15.2,19.4").Line(h.Back, 2.3, "M6.3,14.6 H12.9 M20.4,12.4 V19.4 M20.4,15.9 A2.6,3.3 0 1 1 20.4,15.8"); break;
                default: /* some file */ h.Dot(h.Front, 6, 12, 2.1).Dot(h.Front, 12, 12, 2.1).Dot(h.Back, 18, 12, 2.1); break;
            }
            return made[(glyph, c, white)] = h.Done();
        }
    }

    /// <summary>The large signs of the desktop that are no folders: the bin and the computer, of the same satin as the sheets of files. Drawn in one hue, which Signs.Tinted then turns.</summary>
    public static System.Windows.Media.Imaging.BitmapSource Solid(string name, int size)
    {
        Color c = Kind.Hex(0x9A86E8), night = Color.FromRgb(0x1A, 0x1A, 0x1D), white = Colors.White; Brush Slant(params (Color c, double at)[] s) { var g = new LinearGradientBrush { StartPoint = new Point(.1, 0), EndPoint = new Point(.7, 1) }; foreach (var (k, at) in s) g.GradientStops.Add(new(k, at)); g.Freeze(); return g; }
        var satin = Slant((Mix(Mix(night, c, .9), white, .16), 0), (Mix(night, c, .72), .5), (Mix(night, c, .44), 1)); var glow = new RadialGradientBrush(White(.26), White(0)) { Center = new Point(.18, 0), GradientOrigin = new Point(.18, 0), RadiusX = .95, RadiusY = .75 }; glow.Freeze(); var lip = Down(Mix(c, white, .62), Mix(c, white, .1)); var paper = Down(Colors.White, Color.FromRgb(0xD9, 0xD8, 0xDE)); Pen Pen_(Brush b, double t) { var p = new Pen(b, t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; p.Freeze(); return p; } var edge = Pen_(Down(White(.42), White(.08)), 2.4); Brush Dim(double a) => Look.Of(Color.FromArgb((byte)(a * 255), 0, 0, 0));
        var v = new DrawingVisual(); using (var d = v.RenderOpen())
        {
            d.PushTransform(new ScaleTransform(size / 256.0, size / 256.0)); if (name == "pc")
            {
                d.DrawGeometry(Slant((Mix(night, c, .7), 0), (Mix(night, c, .4), 1)), null, Geometry.Parse("M104,176 H152 L158,208 H98 Z")); d.DrawRoundedRectangle(lip, null, new Rect(74, 204, 108, 15), 7.5, 7.5); d.DrawRoundedRectangle(Down(Mix(night, white, .2), Mix(night, white, .06)), edge, new Rect(17, 40, 222, 148), 19, 19); var glass = new Rect(28, 51, 200, 126); d.PushClip(new RectangleGeometry(glass, 10, 10)); d.DrawRectangle(satin, null, glass);
                d.DrawGeometry(Look.Of(White(.13)), null, Geometry.Parse("M28,146 C66,112 96,118 126,138 C156,158 190,128 228,122 V178 H28 Z")); d.DrawGeometry(Look.Of(White(.16)), null, Geometry.Parse("M28,168 C74,142 112,150 146,160 C178,169 206,158 228,150 V178 H28 Z")); d.DrawEllipse(Look.Of(White(.85)), null, new Point(186, 84), 10, 10); d.DrawRectangle(glow, null, glass); d.Pop();
            }
            else
            {
                if (name == "binfull") { d.PushClip(new RectangleGeometry(new Rect(0, 0, 256, 80))); foreach (var (x, y, wide, turn) in new[] { (62.0, 45.0, 60.0, -13.0), (132.0, 42.0, 62.0, 14.0), (94.0, 30.0, 64.0, -2.0) }) { d.PushTransform(new RotateTransform(turn, x + wide / 2, y + 30)); d.DrawRoundedRectangle(Dim(.22), null, new Rect(x - 2, y - 1, wide + 4, 80), 9, 9); d.DrawRoundedRectangle(paper, null, new Rect(x, y, wide, 80), 8, 8); d.DrawLine(Pen_(Look.Of(Mix(c, white, .35)), 4), new Point(x + 13, y + 15), new Point(x + wide - 20, y + 15)); d.DrawLine(Pen_(Look.Of(Mix(c, white, .6)), 4), new Point(x + 13, y + 26), new Point(x + wide - 13, y + 26)); d.Pop(); } d.Pop(); }
                else d.DrawGeometry(null, Pen_(lip, 10), Geometry.Parse("M100,68 V57 A11,11 0 0 1 111,46 H145 A11,11 0 0 1 156,57 V68"));
                var body = Geometry.Parse("M54,80 H202 L191,200 A23,23 0 0 1 168,221 H88 A23,23 0 0 1 65,200 Z"); d.DrawGeometry(satin, null, body); d.DrawGeometry(glow, null, body); d.PushClip(body); for (int i = 1; i <= 7; i++) d.DrawRectangle(Dim(.05), null, new Rect(40, 80, 176, 10 + i * 3)); d.Pop(); d.DrawGeometry(null, edge, body);
                foreach (var (a, b) in new[] { (95.0, 100.0), (128.0, 128.0), (161.0, 156.0) }) { d.DrawLine(Pen_(Dim(.34), 8), new Point(a, 120), new Point(b, 194)); d.DrawLine(Pen_(Look.Of(White(.2)), 2), new Point(a + 4.6, 121), new Point(b + 4.6, 194)); }
                d.DrawRoundedRectangle(lip, null, new Rect(40, 66, 176, 26), 13, 13); d.DrawLine(Pen_(Look.Of(White(.6)), 2.2), new Point(54, 68.5), new Point(202, 68.5));
            }
            d.Pop();
        }
        var o = new System.Windows.Media.Imaging.RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32); o.Render(v); o.Freeze(); return o;
    }

    /* the buttons: what is drawn quietly, and the part of it that carries the colour */
    static readonly Dictionary<string, (string ink, string tone)> lines = new()
    {
        ["new"] = ("M8,3.8 H16 A4.2,4.2 0 0 1 20.2,8 V16 A4.2,4.2 0 0 1 16,20.2 H8 A4.2,4.2 0 0 1 3.8,16 V8 A4.2,4.2 0 0 1 8,3.8 Z", "M12,8.2 V15.8 M8.2,12 H15.8"),
        ["cut"] = ("M6.2,3.8 L15.4,15.6 M17.8,3.8 L8.6,15.6", "M9.4,17.8 A2.6,2.6 0 1 1 9.4,17.7 M19.8,17.8 A2.6,2.6 0 1 1 19.8,17.7"),
        ["copy"] = ("M15.8,8 V6.4 A2.6,2.6 0 0 0 13.2,3.8 H6.4 A2.6,2.6 0 0 0 3.8,6.4 V13.2 A2.6,2.6 0 0 0 6.4,15.8 H8", "M10.8,8.2 H17.6 A2.6,2.6 0 0 1 20.2,10.8 V17.6 A2.6,2.6 0 0 1 17.6,20.2 H10.8 A2.6,2.6 0 0 1 8.2,17.6 V10.8 A2.6,2.6 0 0 1 10.8,8.2 Z"),
        ["paste"] = ("M8.6,5 H7 A2.4,2.4 0 0 0 4.6,7.4 V17.8 A2.4,2.4 0 0 0 7,20.2 H8.6 M14.4,5 H16 A2.4,2.4 0 0 1 18.4,7.4 V8 M9.8,3.4 H13.2 A1.2,1.2 0 0 1 14.4,4.6 V5.4 A1.2,1.2 0 0 1 13.2,6.6 H9.8 A1.2,1.2 0 0 1 8.6,5.4 V4.6 A1.2,1.2 0 0 1 9.8,3.4 Z", "M13.4,10.6 H18.2 A2,2 0 0 1 20.2,12.6 V18.4 A2,2 0 0 1 18.2,20.4 H13.4 A2,2 0 0 1 11.4,18.4 V12.6 A2,2 0 0 1 13.4,10.6 Z"),
        ["rename"] = ("M10.6,6.6 H5.8 A2.6,2.6 0 0 0 3.2,9.2 V14.8 A2.6,2.6 0 0 0 5.8,17.4 H10.6 M18,6.6 H18.2 A2.6,2.6 0 0 1 20.8,9.2 V14.8 A2.6,2.6 0 0 1 18.2,17.4 H18 M6.8,12 H10.2", "M12.2,3.6 H16.4 M14.3,3.6 V20.4 M12.2,20.4 H16.4"),
        ["share"] = ("M10.6,5 H7 A3,3 0 0 0 4,8 V17 A3,3 0 0 0 7,20 H16 A3,3 0 0 0 19,17 V15.8", "M15.4,3.8 L20.4,8.4 L15.4,13 M20,8.4 H16.4 A6.8,6.8 0 0 0 9.6,15.2"),
        ["delete"] = ("M4.2,6.6 H19.8 M6,6.6 L6.9,18 A2.4,2.4 0 0 0 9.3,20.2 H14.7 A2.4,2.4 0 0 0 17.1,18 L18,6.6 M9,6.4 A3,2.8 0 0 1 15,6.4", "M10.2,10.6 V16.2 M13.8,10.6 V16.2"),
        ["more"] = ("M5.4,12 H5.41 M12,12 H12.01 M18.6,12 H18.61", ""),
        ["sort"] = ("M7.6,4.8 V19.2 M3.9,15.5 L7.6,19.2 L11.3,15.5", "M16.4,19.2 V4.8 M12.7,8.5 L16.4,4.8 L20.1,8.5"),
        ["grid"] = ("M15.4,4 H18.4 A1.6,1.6 0 0 1 20,5.6 V8.6 A1.6,1.6 0 0 1 18.4,10.2 H15.4 A1.6,1.6 0 0 1 13.8,8.6 V5.6 A1.6,1.6 0 0 1 15.4,4 Z M5.6,13.8 H8.6 A1.6,1.6 0 0 1 10.2,15.4 V18.4 A1.6,1.6 0 0 1 8.6,20 H5.6 A1.6,1.6 0 0 1 4,18.4 V15.4 A1.6,1.6 0 0 1 5.6,13.8 Z M15.4,13.8 H18.4 A1.6,1.6 0 0 1 20,15.4 V18.4 A1.6,1.6 0 0 1 18.4,20 H15.4 A1.6,1.6 0 0 1 13.8,18.4 V15.4 A1.6,1.6 0 0 1 15.4,13.8 Z", "M5.6,4 H8.6 A1.6,1.6 0 0 1 10.2,5.6 V8.6 A1.6,1.6 0 0 1 8.6,10.2 H5.6 A1.6,1.6 0 0 1 4,8.6 V5.6 A1.6,1.6 0 0 1 5.6,4 Z"),
        ["list"] = ("M9.2,6 H20 M9.2,12 H20 M9.2,18 H20", "M4.6,6 H5 M4.6,12 H5 M4.6,18 H5"),
        ["pane"] = ("M14,4.6 H6.4 A2.8,2.8 0 0 0 3.6,7.4 V16.6 A2.8,2.8 0 0 0 6.4,19.4 H14", "M14.2,4.6 H17.6 A2.8,2.8 0 0 1 20.4,7.4 V16.6 A2.8,2.8 0 0 1 17.6,19.4 H14.2 Z"),
        ["side"] = ("M10,4.6 H17.6 A2.8,2.8 0 0 1 20.4,7.4 V16.6 A2.8,2.8 0 0 1 17.6,19.4 H10", "M9.8,4.6 H6.4 A2.8,2.8 0 0 0 3.6,7.4 V16.6 A2.8,2.8 0 0 0 6.4,19.4 H9.8 Z"),
        ["two"] = ("M9.6,4.6 H6 A2.4,2.4 0 0 0 3.6,7 V17 A2.4,2.4 0 0 0 6,19.4 H9.6 Z", "M14.4,4.6 H18 A2.4,2.4 0 0 1 20.4,7 V17 A2.4,2.4 0 0 1 18,19.4 H14.4 Z"),
        ["look"] = ("M2.8,12 C5,7.6 8.3,5.6 12,5.6 C15.7,5.6 19,7.6 21.2,12 C19,16.4 15.7,18.4 12,18.4 C8.3,18.4 5,16.4 2.8,12 Z", "M14.8,12 A2.8,2.8 0 1 1 14.8,11.9"),
        ["unseen"] = ("M9.6,5.9 C14.6,4.6 18.8,7.2 21.2,12 C20.5,13.5 19.6,14.7 18.6,15.7 M15.6,17.6 C10,19.8 5.4,17.2 2.8,12 C3.8,10 5,8.5 6.4,7.4", "M4.4,3.8 L19.6,20.2"),
        ["unpack"] = ("M4.6,10.4 V17.6 A2.4,2.4 0 0 0 7,20 H17 A2.4,2.4 0 0 0 19.4,17.6 V10.4 M3.6,10.4 H8 M16,10.4 H20.4", "M12,15.4 V4 M8,7.8 L12,3.8 L16,7.8"),
        ["back"] = ("M4.4,9 H14.6 A5.2,5.2 0 0 1 14.6,19.4 H9", "M8.6,4.6 L4.2,9 L8.6,13.4"),
        ["over"] = ("M12.4,4.6 H6.2 A2.4,2.4 0 0 0 3.8,7 V17 A2.4,2.4 0 0 0 6.2,19.4 H12.4", "M9.4,12 H20.2 M16.2,8 L20.2,12 L16.2,16"),
        ["fresh"] = ("M19.4,12 A7.4,7.4 0 1 1 16.9,6.5 L19.4,8.8 M19.4,4.2 V8.8 H14.8", ""),
        ["newfolder"] = ("M12.4,19.4 H6 A2.6,2.6 0 0 1 3.4,16.8 V7.2 A2.6,2.6 0 0 1 6,4.6 H8.7 A2.4,2.4 0 0 1 10.4,5.3 L11.8,6.7 H18 A2.6,2.6 0 0 1 20.6,9.3 V11.2", "M17.4,14.2 V20.8 M14.1,17.5 H20.7"),
        ["folder"] = ("M18,19.4 H6 A2.6,2.6 0 0 1 3.4,16.8 V7.2 A2.6,2.6 0 0 1 6,4.6 H8.7 A2.4,2.4 0 0 1 10.4,5.3 L11.8,6.7 H18 A2.6,2.6 0 0 1 20.6,9.3 V16.8 A2.6,2.6 0 0 1 18,19.4 Z", "M3.8,10.6 H20.2"),
        ["unfold"] = ("M3.6,16.8 V7.2 A2.6,2.6 0 0 1 6.2,4.6 H8.6 A2.4,2.4 0 0 1 10.3,5.3 L11.7,6.7 H16.2 A2.6,2.6 0 0 1 18.8,9.3 V9.9", "M3.9,17.4 L5.9,11.7 A2.4,2.4 0 0 1 8.2,10.1 H19.2 A1.7,1.7 0 0 1 20.8,12.4 L19,17.8 A2.4,2.4 0 0 1 16.7,19.4 H5.3 A1.5,1.5 0 0 1 3.9,17.4 Z"),
        ["term"] = ("M6.4,4.6 H17.6 A2.8,2.8 0 0 1 20.4,7.4 V16.6 A2.8,2.8 0 0 1 17.6,19.4 H6.4 A2.8,2.8 0 0 1 3.6,16.6 V7.4 A2.8,2.8 0 0 1 6.4,4.6 Z", "M7.6,9.2 L10.4,12 L7.6,14.8 M12.8,15 H16.4"),
        ["photo"] = ("M7,3.8 H17 A3.2,3.2 0 0 1 20.2,7 V17 A3.2,3.2 0 0 1 17,20.2 H7 A3.2,3.2 0 0 1 3.8,17 V7 A3.2,3.2 0 0 1 7,3.8 Z", "M4.4,17 L8.8,12.7 A1.7,1.7 0 0 1 11.2,12.7 L18.2,19.5 M16.7,8.7 A1.4,1.4 0 1 1 16.7,8.6"),
        ["screen"] = ("M6.2,4.2 H17.8 A2.6,2.6 0 0 1 20.4,6.8 V13.4 A2.6,2.6 0 0 1 17.8,16 H6.2 A2.6,2.6 0 0 1 3.6,13.4 V6.8 A2.6,2.6 0 0 1 6.2,4.2 Z", "M12,16.2 V19.8 M8.2,19.8 H15.8"),
        ["paint"] = ("M12,3.4 A8.6,8.6 0 0 0 12,20.6 C13.7,20.6 14.4,19.4 13.9,18.1 C13.2,16.4 14.2,14.9 15.9,14.9 H17.4 A3.2,3.2 0 0 0 20.6,11.7 C20.6,7 16.8,3.4 12,3.4 Z", "M8.8,12.6 A0.9,0.9 0 1 1 8.8,12.5 M10.4,8.3 A0.9,0.9 0 1 1 10.4,8.2 M15.1,7.5 A0.9,0.9 0 1 1 15.1,7.4"),
        ["info"] = ("M20.4,12 A8.4,8.4 0 1 1 20.4,11.9", "M12,11.2 V16 M12,7.9 H12.01"),
        ["clock"] = ("M20.4,12 A8.4,8.4 0 1 1 20.4,11.9", "M12,7.4 V12.2 L15,14.2"),
        ["play"] = ("M20.4,12 A8.4,8.4 0 1 1 20.4,11.9", "M10.3,8.7 L15.3,12 L10.3,15.3 Z"),
        ["disc"] = ("M20.4,12 A8.4,8.4 0 1 1 20.4,11.9", "M14.2,12 A2.2,2.2 0 1 1 14.2,11.9"),
        ["open"] = ("M9.6,20.4 H7.4 A2.4,2.4 0 0 1 5,18 V6 A2.4,2.4 0 0 1 7.4,3.6 H12.8 L19,9.8 V10.6 M12.8,3.8 V8 A1.7,1.7 0 0 0 14.5,9.7 H18.8", "M13.2,20 L19.4,13.8 M14.4,13.6 H19.6 V18.8"),
        ["text"] = ("M12.8,3.6 H7.4 A2.4,2.4 0 0 0 5,6 V18 A2.4,2.4 0 0 0 7.4,20.4 H16.6 A2.4,2.4 0 0 0 19,18 V9.8 Z", "M8.6,12.8 H15.4 M8.6,16.2 H13"),
        ["with"] = ("M5.4,3.8 H8.4 A1.6,1.6 0 0 1 10,5.4 V8.4 A1.6,1.6 0 0 1 8.4,10 H5.4 A1.6,1.6 0 0 1 3.8,8.4 V5.4 A1.6,1.6 0 0 1 5.4,3.8 Z M5.4,14 H8.4 A1.6,1.6 0 0 1 10,15.6 V18.6 A1.6,1.6 0 0 1 8.4,20.2 H5.4 A1.6,1.6 0 0 1 3.8,18.6 V15.6 A1.6,1.6 0 0 1 5.4,14 Z M15.6,3.8 H18.6 A1.6,1.6 0 0 1 20.2,5.4 V8.4 A1.6,1.6 0 0 1 18.6,10 H15.6 A1.6,1.6 0 0 1 14,8.4 V5.4 A1.6,1.6 0 0 1 15.6,3.8 Z", "M14.4,19.8 L19.8,14.4 M15,14.2 H20 V19.2"),
        ["pencil"] = ("M4.2,19.8 L5.2,15.6 L15.8,5 A2.26,2.26 0 0 1 19,8.2 L8.4,18.8 Z", "M13.6,7.2 L16.8,10.4"),
        ["turn"] = ("M19.4,12 A7.4,7.4 0 1 1 16.9,6.5 L19.4,8.8 M19.4,4.2 V8.8 H14.8", "M13.6,12 A1.6,1.6 0 1 1 13.6,11.9"),
        ["forth"] = ("M19.6,9 H9.4 A5.2,5.2 0 0 0 9.4,19.4 H15", "M15.4,4.6 L19.8,9 L15.4,13.4"),
        ["drop"] = ("M12,3.6 C15.4,7.4 18.2,10.6 18.2,14.2 A6.2,6.2 0 0 1 5.8,14.2 C5.8,10.6 8.6,7.4 12,3.6 Z", "M9,14.4 A3,3 0 0 0 12,17.4"),
        ["pin"] = ("M8.8,3.8 H15.2 M9.8,4 V9.4 L6.8,13.4 H17.2 L14.2,9.4 V4", "M12,13.6 V20.4"),
        ["unpin"] = ("M8.8,3.8 H15.2 M9.8,4 V9.4 L6.8,13.4 H17.2 L14.2,9.4 V4 M12,13.6 V20.4", "M4.4,4.8 L19.6,19.2"),
        ["pack"] = ("M5.4,9.4 V17.4 A2.6,2.6 0 0 0 8,20 H16 A2.6,2.6 0 0 0 18.6,17.4 V9.4 M5.2,4.4 H18.8 A1.4,1.4 0 0 1 20.2,5.8 V8 A1.4,1.4 0 0 1 18.8,9.4 H5.2 A1.4,1.4 0 0 1 3.8,8 V5.8 A1.4,1.4 0 0 1 5.2,4.4 Z", "M10,13.2 H14"),
        ["link"] = ("M10.4,7.6 H8 A4.4,4.4 0 0 0 8,16.4 H10.4 M13.6,7.6 H16 A4.4,4.4 0 0 1 16,16.4 H13.6", "M8.8,12 H15.2"),
        ["print"] = ("M7,8.2 V4.2 H17 V8.2 M7,17 H5.8 A2.2,2.2 0 0 1 3.6,14.8 V10.6 A2.4,2.4 0 0 1 6,8.2 H18 A2.4,2.4 0 0 1 20.4,10.6 V14.8 A2.2,2.2 0 0 1 18.2,17 H17", "M7,13.8 H17 V20 H7 Z"),
        ["shield"] = ("M12,3.4 L19,6 V11.4 C19,15.8 16.2,19 12,20.6 C7.8,19 5,15.8 5,11.4 V6 Z", "M9,11.9 L11.2,14.1 L15.2,9.9"),
        ["person"] = ("M5,20 A7,6.4 0 0 1 19,20", "M15.6,7.8 A3.6,3.6 0 1 1 15.6,7.7"),
        ["eject"] = ("M5.4,18.8 H18.6", "M12,5.4 L18.2,14 H5.8 Z"),
        ["send"] = ("M20.2,3.8 L3.8,10.2 L10.4,13.6 L13.8,20.2 Z", "M10.6,13.4 L14.4,9.6"),
        ["load"] = ("M4.4,14.8 V17 A3,3 0 0 0 7.4,20 H16.6 A3,3 0 0 0 19.6,17 V14.8", "M12,4 V14.6 M7.8,10.6 L12,14.8 L16.2,10.6"),
        ["close"] = ("M6.4,6.4 L17.6,17.6 M17.6,6.4 L6.4,17.6", ""),
    };
    /* the letters a menu knows its lines by, and which of our signs stands for each */
    static readonly Dictionary<string, string> letters = new() { ["\uE8F4"] = "newfolder", ["\uE77F"] = "paste", ["\uE72C"] = "fresh", ["\uE756"] = "term", ["\uE8A9"] = "grid", ["\uE8CB"] = "sort", ["\uE710"] = "new", ["\uE737"] = "new", ["\uE91B"] = "photo", ["\uE8B9"] = "photo", ["\uE7F4"] = "screen", ["\uE771"] = "paint", ["\uE712"] = "more", ["\uE946"] = "info", ["\uE8A7"] = "over", ["\uE89A"] = "two", ["\uE838"] = "unfold", ["\uE8E5"] = "open", ["\uE7AC"] = "with", ["\uE70F"] = "pencil", ["\uE7AD"] = "turn", ["\uE7A7"] = "back", ["\uE7A6"] = "forth", ["\uE790"] = "drop", ["\uE718"] = "pin", ["\uE77A"] = "unpin", ["\uED1A"] = "unseen", ["\uF012"] = "pack", ["\uE8C8"] = "copy", ["\uE71B"] = "link", ["\uE8AD"] = "link", ["\uE8C6"] = "cut", ["\uE8AC"] = "rename", ["\uE74D"] = "delete", ["\uE75C"] = "delete", ["\uE8A5"] = "text", ["\uE711"] = "close", ["\uE8BB"] = "close", ["\uE7B3"] = "look", ["\uE8FF"] = "look", ["\uE8B7"] = "folder", ["\uEDA2"] = "disc", ["\uE958"] = "disc", ["\uE749"] = "print", ["\uE72D"] = "share", ["\uE81C"] = "clock", ["\uEA18"] = "shield", ["\uE7EE"] = "person", ["\uE896"] = "load", ["\uE768"] = "play", ["\uF847"] = "eject", ["\uE724"] = "send" };
    /// <summary>The sign of a line in a menu: ours where there is one, else the letter of Windows in the same quiet ink.</summary>
    public static FrameworkElement Sign(string glyph, double size, Color? tone = null) => letters.TryGetValue(glyph, out var n) ? Line(n, size, tone) : Look.Icon(glyph, size - 3, Look.Of(Color.FromArgb(0xE2, 0xF4, 0xF4, 0xF5)));
    /// <summary>A sign of fine lines for a button.</summary>
    public static Image Line(string name, double size = 19, Color? tone = null, Color? ink = null)
    {
        var i = ink ?? Color.FromArgb(0xE2, 0xF4, 0xF4, 0xF5); var t = tone ?? Mix(Look.Accent, Colors.White, .12); if (!drawn.TryGetValue((name, i, t), out var s))
        {
            if (drawn.Count > 200) drawn.Clear(); var g = new DrawingGroup(); g.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new Rect(0, 0, 24, 24)))); var (a, b) = lines[name]; double thick = name is "more" ? 2.9 : 1.55;
            void Add(string p, Color c, bool filled) { if (p != "") g.Children.Add(new GeometryDrawing(filled ? Look.Of(Color.FromArgb(0x3A, c.R, c.G, c.B)) : null, new Pen(Look.Of(c), thick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, Geometry.Parse(p))); }
            Add(a, i, false); Add(b, t, name is "copy" or "paste" or "grid" or "pane" or "side" or "two" or "look" or "unfold" or "print" or "play" or "eject" or "person" or "disc"); var d = new DrawingImage(g); d.Freeze(); drawn[(name, i, t)] = s = d;
        }
        return new Image { Source = s, Width = size, Height = size, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    }
}
