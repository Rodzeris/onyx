using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Onyx;

public static class Look
{
    public static readonly FontFamily Text = new("Segoe UI Variable Text, Segoe UI"), Title = new("Segoe UI Variable Display, Segoe UI"), Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets");
    public static Brush Of(string c) { var b = (SolidColorBrush)new BrushConverter().ConvertFromString(c)!; b.Freeze(); return b; }
    public static Brush Of(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }
    public static readonly Brush Ink = Of("#F4F4F5"), Quiet = Of("#A3A3AA"), Faint = Of("#6B6B72"), Hover = Of("#12FFFFFF"), Chosen = Of("#18FFFFFF"), Press = Of("#24FFFFFF"), Card = Of("#0BFFFFFF"), Edge = Of("#1CFFFFFF"), Line = Of("#12FFFFFF"), Danger = Of("#FF6B7A"), Clear = Brushes.Transparent;
    /// <summary>What is chosen. Taken from Windows itself, so it goes with the rest of the desktop.</summary>
    public static Color Accent = SystemAccent();
    public static Color SystemAccent()
    {
        /* the same shade our bar takes, made lighter when it would be lost on dark glass */
        try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Accent"); if (k?.GetValue("AccentPalette") is byte[] { Length: >= 8 } b) { double l = (b[4] * .3 + b[5] * .59 + b[6] * .11) / 255, m = l < .55 ? (.55 - l) / (1 - l) : 0; byte Up(byte v) => (byte)Math.Round(v + (255 - v) * m); return Color.FromRgb(Up(b[4]), Up(b[5]), Up(b[6])); } } catch { }
        try { var c = new Windows.UI.ViewManagement.UISettings().GetColorValue(Windows.UI.ViewManagement.UIColorType.AccentLight2); return Color.FromRgb(c.R, c.G, c.B); } catch { return Color.FromRgb(0xD8, 0x9B, 0xE0); }
    }
    static Color Mix(Color a, Color b, double k) => Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k));
    /// <summary>The cut stone of our bar: six facets round a flat top, lit from above on the left.</summary>
    public static ImageSource Stone()
    {
        Point At(double r, double i) { double a = .5236 + i * 1.0472; return new(12 + r * Math.Cos(a), 12 + r * Math.Sin(a)); } var g = new DrawingGroup(); void Face(Color c, params Point[] p) { var s = new StreamGeometry(); using (var o = s.Open()) { o.BeginFigure(p[0], true, true); o.PolyLineTo(p[1..], true, false); } s.Freeze(); g.Children.Add(new GeometryDrawing(Of(c), null, s)); }
        var ink = Color.FromRgb(0x2A, 0x26, 0x2E); for (int i = 0; i < 6; i++) { double a = .5236 + (i + .5) * 1.0472, k = Math.Max(0, -.45 * Math.Cos(a) - .9 * Math.Sin(a)); Face(Mix(ink, Mix(Accent, Colors.White, .25 + .45 * Math.Min(1, k)), Math.Min(1, .10 + .86 * k * k)), At(11, i), At(11, i + 1), At(5.7, i + 1), At(5.7, i)); }
        Face(Mix(Color.FromRgb(0x18, 0x15, 0x1B), Accent, .10), At(5.7, 0), At(5.7, 1), At(5.7, 2), At(5.7, 3), At(5.7, 4), At(5.7, 5)); var d = new DrawingImage(g); d.Freeze(); return d;
    }
    /// <summary>A small coloured tile with a sign on it: every place has its own colour.</summary>
    public static Border Badge(string glyph, Color c, double size) { var fill = new LinearGradientBrush(Mix(c, Colors.White, .14), Mix(c, Colors.Black, .24), 90); fill.Freeze(); var i = Icon(glyph, size * .54, Brushes.White); return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * .3), Background = fill, BorderBrush = Of("#26FFFFFF"), BorderThickness = new Thickness(1), Child = i, VerticalAlignment = VerticalAlignment.Center }; }
    public static TextBlock Icon(string glyph, double size = 16, Brush? ink = null) => new() { Text = glyph, FontFamily = Icons, FontSize = size, Foreground = ink ?? Ink, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
    public static TextBlock Say(string text, double size = 13, Brush? ink = null, FontWeight? w = null) => new() { Text = text, FontFamily = size > 18 ? Title : Text, FontSize = size, Foreground = ink ?? Ink, FontWeight = w ?? FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    /// <summary>How wide a text would be.</summary>
    public static double Wide(string s, double size, FontWeight? w = null) => new FormattedText(s, Say_, FlowDirection.LeftToRight, new Typeface(Text, FontStyles.Normal, w ?? FontWeights.Normal, FontStretches.Normal), size, Brushes.White, 1).WidthIncludingTrailingWhitespace; static readonly System.Globalization.CultureInfo Say_ = Onyx.Say.Culture;
    public static bool Still => Theme.Motion == "none" || !SystemParameters.ClientAreaAnimation;
    public static readonly IEasingFunction Ease = new QuinticEase { EasingMode = EasingMode.EaseOut };
    /// <summary>Away evenly: Go hurries at the beginning, and a pane would stand empty before the next one comes.</summary>
    public static void Leave(this UIElement e, double ms) { if (Still) { e.BeginAnimation(UIElement.OpacityProperty, null); e.Opacity = 0; } else e.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(ms))); }
    public static void Go(this UIElement e, DependencyProperty p, double to, double ms, double? from = null) { if (Still) { e.BeginAnimation(p, null); e.SetValue(p, to); return; } var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ease }; if (from != null) a.From = from; e.BeginAnimation(p, a); }
    public static void Go(this Animatable e, DependencyProperty p, double to, double ms, double? from = null) { if (Still) { e.BeginAnimation(p, null); ((DependencyObject)e).SetValue(p, to); return; } var a = new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = Ease }; if (from != null) a.From = from; e.BeginAnimation(p, a); }
}
