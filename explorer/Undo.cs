using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Onyx;

public static partial class Carry
{
    /// <summary>The last thing that was done and can be taken back.</summary>
    internal static object? Last { get { lock (steps) return steps.Count == 0 ? null : steps[^1]; } }
    /// <summary>What it was: a sign, a word, and the one file or how many. Null for what is not worth an offer: what was made or copied lies there to be seen, and one new name was written by hand.</summary>
    internal static (string glyph, string word, string what)? About(object step)
    {
        if (step is not Step s || s.Kind == What.Made || s.Kind == What.Named && s.Files.Count < 2 || s.Files.Count == 0) return null; var one = s.Files.Count == 1 ? Path.GetFileName(s.Files[0].was.TrimEnd('\\')) : ""; var what = one == "" ? Menus.Count(s.Files.Count) : Directory.Exists(s.Files[0].now) ? one : Ends.Name(one);
        return s.Kind switch { What.Binned => ("\uE74D", Say.T("Ištrinta"), what), What.Moved => ("\uE8DE", Say.T("Perkelta"), what), _ => ("\uE8AC", Say.T("Pervadinta"), what) };
    }
}

/// <summary>What was thrown away or moved can be brought back with one click, for a few seconds.</summary>
public sealed partial class Browser
{
    Border? offer; object? offered; DispatcherTimer? offerEnds;
    /// <summary>Something was just done, on whatever thread: the window under the hand offers to take it back.</summary>
    internal static void Offer_(object step) => Application.Current?.Dispatcher.BeginInvoke(() => { if (Kept.Get("undo", "1") == "1") Application.Current.Windows.OfType<Browser>().FirstOrDefault(w => w.IsActive && !w.Spare)?.OfferBack(step); });
    void OfferBack(object step)
    {
        if (Carry.Last != step || namer != null || Carry.About(step) is not { } a) return; OfferOver(); offered = step; var s = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(18, 0, 6, 0) }; var sign = Look.Icon(a.glyph, 14, Look.Quiet); sign.Margin = new Thickness(0, 0, 11, 0); s.Children.Add(sign); var word = Look.Say(a.word, 13, Look.Quiet); word.Margin = new Thickness(0, 0, 7, 1); s.Children.Add(word); var what = Look.Say(a.what, 13, null, FontWeights.SemiBold); what.MaxWidth = 260; what.TextTrimming = TextTrimming.CharacterEllipsis; what.Margin = new Thickness(0, 0, 16, 1); s.Children.Add(what);
        var go = Key("", () => { bool still = Carry.Last == offered; OfferOver(); if (still) Side.Do(Carry.Back); }, double.NaN, 34, 13, Look.Of("#2EFFFFFF"), 17); var t = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(13, 0, 16, 0) }; var back_ = Look.Icon("\uE7A7", 12, Look.Of(Look.Accent)); back_.Margin = new Thickness(0, 0, 8, 0); t.Children.Add(back_); var say = Look.Say(Say.T("Anuliuoti"), 13, null, FontWeights.SemiBold); say.Margin = new Thickness(0, 0, 0, 1); t.Children.Add(say); go.Child = t; go.Background = Look.Of("#1EFFFFFF"); go.MouseLeave += (_, _) => go.Background = Look.Of("#1EFFFFFF"); s.Children.Add(go);
        var o = offer = new Border { CornerRadius = new CornerRadius(23), Height = 46, Background = Look.Of("#F61F1F22"), BorderBrush = Look.Of("#22FFFFFF"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 20), Child = s, Opacity = 0, RenderTransform = new TranslateTransform(0, 14), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 26, ShadowDepth = 7, Direction = 270, Opacity = .5 } }; ground_.Children.Add(o); o.Go(OpacityProperty, 1, 200, 0); OfferPlace();
        offerEnds = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) }; offerEnds.Tick += (_, _) => OfferOver(); offerEnds.Start(); /* it waits while the pointer rests on it */ o.MouseEnter += (_, _) => offerEnds?.Stop(); o.MouseLeave += (_, _) => { if (offer == o && offerEnds is { } e) { e.Interval = TimeSpan.FromSeconds(3); e.Start(); } }; Carry.Did += OfferOld;
    }
    /// <summary>What can be done with the chosen files stands in the same place: then it lies above that.</summary>
    void OfferPlace() { if (offer != null) ((TranslateTransform)offer.RenderTransform).Go(TranslateTransform.YProperty, bar.IsHitTestVisible ? -56 : 0, 280); }
    /** something else was done since, or it has been taken back already */ void OfferOld() { if (Carry.Last != offered) OfferOver(); }
    void OfferOver() { offerEnds?.Stop(); offerEnds = null; offered = null; Carry.Did -= OfferOld; if (offer is not { } o) return; offer = null; o.IsHitTestVisible = false; o.Go(OpacityProperty, 0, 160); var g = ground_; _ = Task.Delay(300).ContinueWith(_ => Dispatcher.BeginInvoke(() => g.Children.Remove(o))); }
}
