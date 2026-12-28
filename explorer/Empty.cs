using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Onyx;

/// <summary>A place with nothing to show: what it is, and the one step that helps from here.</summary>
public sealed partial class Browser
{
    readonly StackPanel vacant = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Visibility = Visibility.Collapsed, Margin = new Thickness(24, 0, 24, 40) }; string vacantOf = ""; /** why the place could not be shown */ enum Why { None, Locked, Gone, Unplugged, Broken, Sealed } Why why;
    void Vacant()
    {
        bool searched = find.Text.Trim() != ""; var text = none.Text; var key = text == "" || Box_ is { Shut: true } && !wrong ? "" : $"{text}|{now.Path}|{searched}|{why}"; if (key == vacantOf) return; vacantOf = key; vacant.Children.Clear(); if (key == "") { vacant.Visibility = Visibility.Collapsed; return; } vacant.Visibility = Visibility.Visible;
        double side = 104; var sign = new Grid { Width = side, Height = side, IsHitTestVisible = false, Margin = new Thickness(0, 0, 0, 10) }; void Glyph(string g, double size, Brush ink, double down = 0) { var t = Look.Icon(g, size, ink); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, down, 0, 0); sign.Children.Add(t); }
        void Folder(double faint, Color? tone = null) { if (Signs.Tinted("folder", tone ?? Kept.Tone(now.Path) ?? Theme.FolderTone) is { } s) { var i = new Image { Source = s, Opacity = faint }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); sign.Children.Add(i); } }
        if (searched) { sign.Height = 62; Glyph("\uE721", 38, Look.Faint); } else if (Bin_) { if (Signs.Get("bin") is { } bin) sign.Children.Add(new Image { Source = bin, Opacity = .8 }); else { sign.Height = 62; Glyph("\uE74D", 38, Look.Faint); } } else if (now.Path == "") { sign.Height = 62; Glyph("\uE80F", 38, Look.Faint); } else if (Phone.Is(now.Path) && (why == Why.Unplugged || Box_ is Phone far && far.Closed(now.Path))) { sign.Height = 62; Glyph("\uE8EA", 40, Look.Faint); } else if (why == Why.Locked) { Folder(.75); Glyph("\uE72E", 21, Look.Of("#D9FFFFFF"), 32); } else if (why == Why.Sealed) { sign.Height = 62; Glyph("\uE72E", 38, Look.Faint); } else if (why == Why.Unplugged) { if (Signs.Get("drive") is { } disc) sign.Children.Add(new Image { Source = disc, Opacity = .45 }); else Folder(.35); } else if (why == Why.Broken) Folder(.45, Kind.Pack.Tone); else Folder(why == Why.Gone ? .35 : .8, Box_ is { } held and not Phone ? Kind.Pack.Tone : null); vacant.Children.Add(sign);
        var say = Look.Say(searched ? Say.T("Nieko nerasta") : why == Why.Unplugged ? Say.F("{0} neprijungtas", Phone.Is(now.Path) ? Phone.NameOf(now.Path.Split('\\')[0])! : Drive(Path.GetPathRoot(now.Path) ?? now.Path)) : text, 17, Look.Of("#D8F4F4F5"), FontWeights.SemiBold); say.FontFamily = Look.Title; say.TextWrapping = TextWrapping.Wrap; say.TextAlignment = TextAlignment.Center; say.HorizontalAlignment = HorizontalAlignment.Center; say.MaxWidth = 420; vacant.Children.Add(say); if (searched) { var q = Look.Say(find.Text.Trim(), 13, Look.Faint); q.HorizontalAlignment = HorizontalAlignment.Center; q.MaxWidth = 300; q.Margin = new Thickness(0, 5, 0, 0); vacant.Children.Add(q); }
        Border? go = null; if (searched) { if (now.Path != "" && !Bin_) go = Pill("\uE721", Say.T("Ieškoti visur"), () => { var q = find.Text; Go(""); find.Text = q; find.Focus(); find.CaretIndex = q.Length; }); }
        else if (why == Why.Sealed) { var root = Path.GetPathRoot(now.Path)!; go = Pill("\uE785", Say.T("Atrakinti"), () => Unlock(root)); Opens(root, key); } else if (wrong && now.Path != "") { /* the nearest folder above that is there */ var path = now.Path; System.Threading.Tasks.Task.Run(() => { var up = Path.GetDirectoryName(path.TrimEnd('\\')); while (!string.IsNullOrEmpty(up) && !Directory.Exists(up)) up = Path.GetDirectoryName(up.TrimEnd('\\')); return up ?? ""; }).ContinueWith(r => Dispatcher.BeginInvoke(() => { if (vacantOf != key) return; var up = r.IsFaulted ? "" : r.Result; var b = Pill(up == "" ? "\uE80F" : "\uE74A", NameOf(up), () => Go(up)); vacant.Children.Add(b); b.Go(OpacityProperty, 1, 180, 0); })); }
        else if (Real) go = Pill("\uE8F4", Say.T("Naujas aplankas"), NewFolder); if (go != null) vacant.Children.Add(go);
        vacant.RenderTransform = new TranslateTransform(); vacant.Go(OpacityProperty, 1, 220, 0); ((TranslateTransform)vacant.RenderTransform).Go(TranslateTransform.YProperty, 0, 320, 8);
    }
    /// <summary>One quiet key with a sign and a word on it.</summary>
    static Border Pill(string glyph, string text, Action a) { var rest = Look.Of("#1EFFFFFF"); var b = Key("", a, double.NaN, 34, 13, Look.Of("#2EFFFFFF"), 17); var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(14, 0, 17, 0) }; var i = Look.Icon(glyph, 12, Look.Of(Look.Accent)); i.Margin = new Thickness(0, 0, 9, 0); s.Children.Add(i); var t = Look.Say(text, 13, null, FontWeights.SemiBold); t.Margin = new Thickness(0, 0, 0, 1); t.MaxWidth = 260; s.Children.Add(t); b.Child = s; b.Background = rest; b.MouseLeave += (_, _) => b.Background = rest; b.HorizontalAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 20, 0, 0); return b; }
}
