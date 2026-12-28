using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Onyx;

/// <summary>One of the files, large, over the whole window. It grows out of its place among the others and goes back into it.</summary>
sealed class Peek : Grid
{
    /// <summary>What is shown of one file: how large it wants to be, and what the wheel and a press do with it.</summary>
    sealed class View { public FrameworkElement El = null!; /** its own size, or none: as large as there is room */ public Size Own; public bool Shape; public Action? End; public Func<int, bool>? Wheel; public Action? Press; public Action<Size>? Sized; }
    readonly Border ground = new(); readonly Canvas room = new() { ClipToBounds = true }; readonly StackPanel foot = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(80, 0, 80, 22) }; readonly TextBlock name = Look.Say("", 16, null, FontWeights.SemiBold), facts = Look.Say("", 12.5, Look.Quiet), more = Look.Say("", 12, Look.Faint); readonly PlayLine line = new() { Width = 420, Height = 26, Visibility = Visibility.Collapsed, Margin = new Thickness(0, 0, 0, 10) }; readonly Border before, after; readonly StackPanel keys = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 14, 16, 0) };
    Border? frame; View? view; Thing? now; int turn; Rect rest; bool leaving; public Func<Thing, Rect?> Place = _ => null; public Action<int> Step = _ => { }; public Action Leave = () => { }, Enter = () => { }; public Action<Thing, bool> Hide = (_, _) => { };
    public bool On => Visibility == Visibility.Visible && !leaving; public Thing? Now => On ? now : null;
    public Peek()
    {
        Visibility = Visibility.Collapsed; WindowChrome.SetIsHitTestVisibleInChrome(this, true); Children.Add(ground); Children.Add(room); foreach (var t in new[] { name, facts, more }) { t.HorizontalAlignment = HorizontalAlignment.Center; t.TextAlignment = TextAlignment.Center; } facts.Margin = new Thickness(0, 5, 0, 0); more.Margin = new Thickness(0, 4, 0, 0); foot.Children.Add(line); foot.Children.Add(name); foot.Children.Add(facts); foot.Children.Add(more); Children.Add(foot);
        Border Side(string g, HorizontalAlignment to, int d) { var b = new Border { Width = 84, HorizontalAlignment = to, Background = Brushes.Transparent, Margin = new Thickness(0, 60, 0, 90) }; var disc = new Border { Width = 44, Height = 44, CornerRadius = new CornerRadius(22), Background = Look.Of("#66000000"), Child = Look.Icon(g, 15), Opacity = 0, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; b.Child = disc; b.MouseEnter += (_, _) => disc.Go(OpacityProperty, 1, 120); b.MouseLeave += (_, _) => disc.Go(OpacityProperty, 0, 200); b.MouseLeftButtonDown += (_, e) => { e.Handled = true; Step(d); }; return b; }
        Children.Add(before = Side("\uE76B", HorizontalAlignment.Left, -1)); Children.Add(after = Side("\uE76C", HorizontalAlignment.Right, 1)); var open = Browser.Key("\uE8A7", () => Enter(), 38, 38, 15, null, 19); open.ToolTip = Say.T("Atidaryti"); keys.Children.Add(open); keys.Children.Add(Browser.Key("\uE8BB", () => Leave(), 38, 38, 11, null, 19)); Children.Add(keys);
        MouseLeftButtonDown += (_, e) => { e.Handled = true; if (view?.Press != null && frame?.IsMouseOver == true) view.Press(); else Leave(); }; MouseWheel += (_, e) => { e.Handled = true; if (view?.Wheel?.Invoke(e.Delta) == true) return; if (Environment.TickCount64 - wheeled < 140) return; wheeled = Environment.TickCount64; Step(e.Delta > 0 ? -1 : 1); }; SizeChanged += (_, _) => { if (On) Settle(); };
    }
    long wheeled;

    /* ---- in and out ---- */
    public void Show(Thing t, int to)
    {
        bool first = !On; int mine = ++turn; var old = frame; var was = view; if (now != null) Hide(now, false); now = t; leaving = false; ground.Background = Look.Of(Color.FromRgb(0x0E, 0x0E, 0x10)); if (first) { Visibility = Visibility.Visible; UpdateLayout(); } line.Clear(); pages = null; more.Text = ""; view = Make(t, mine); name.Text = t.Name == "" ? Path.GetFileName(t.Where) : t.Name; Tell(t, mine);
        frame = new Border { Child = view.El, SnapsToDevicePixels = true, RenderTransform = new MatrixTransform() }; RenderOptions.SetBitmapScalingMode(frame, Look.Still ? BitmapScalingMode.HighQuality : BitmapScalingMode.LowQuality); room.Children.Add(frame); Settle(); if (old != null) Off(old, was, first ? 0 : -to);
        var from = first ? Place(t) : null; if (from is { } r && r.Width > 2 && r.Height > 2 && !Look.Still) { Hide(t, true); Move(frame, r, rest, 360, mine, view.Shape ? 1 : 0); } else if (first || Look.Still) { frame.Go(OpacityProperty, 1, 200, 0); Still(mine, frame); } else { Move(frame, new Rect(rest.X + to * 70, rest.Y, rest.Width, rest.Height), rest, 260, mine, 0); }
        if (first) { ground.Go(OpacityProperty, 1, 260, 0); foot.Go(OpacityProperty, 1, 320, 0); keys.Go(OpacityProperty, 1, 320, 0); }
    }
    public void Close(Rect? to)
    {
        if (!On) return; leaving = true; int mine = ++turn; var f = frame; var v = view; var t = now; frame = null; view = null; line.Clear(); void Gone() { v?.End?.Invoke(); if (f != null) room.Children.Remove(f); if (t != null) Hide(t, false); if (mine == turn) { room.Children.Clear(); Visibility = Visibility.Collapsed; leaving = false; now = null; near.Clear(); } }
        if (f == null || Look.Still) { Gone(); return; } RenderOptions.SetBitmapScalingMode(f, BitmapScalingMode.LowQuality); ground.Go(OpacityProperty, 0, 280); foot.Go(OpacityProperty, 0, 120); keys.Go(OpacityProperty, 0, 90); var back = to is { Width: > 2, Height: > 2 } r ? r : new Rect(rest.X + rest.Width * .03, rest.Y + rest.Height * .03, rest.Width * .94, rest.Height * .94); if (to != null && v?.Shape == true) { f.BeginAnimation(OpacityProperty, null); Run(f, rest, back, 300, Gone); } else { f.Go(OpacityProperty, 0, 200); Run(f, rest, back, 240, Gone); }
    }
    /// <summary>The window goes: nothing may play on.</summary>
    public void End() { turn++; line.Clear(); view?.End?.Invoke(); view = null; }
    void Off(Border old, View? was, int to) { was?.End?.Invoke(); if (Look.Still || to == 0) { room.Children.Remove(old); return; } old.IsHitTestVisible = false; old.Go(OpacityProperty, 0, 170); var r = new Rect(Canvas.GetLeft(old), Canvas.GetTop(old), old.Width, old.Height); Run(old, r, new Rect(r.X + to * 50, r.Y, r.Width, r.Height), 200, () => room.Children.Remove(old)); }
    void Move(Border f, Rect from, Rect to, double ms, int mine, double shown) { if (shown < 1) f.Go(OpacityProperty, 1, 200, shown); Run(f, from, to, ms, () => Still(mine, f)); }
    void Still(int mine, Border f) { if (mine == turn) RenderOptions.SetBitmapScalingMode(f, BitmapScalingMode.HighQuality); }
    /// <summary>One rectangle becomes another, softly at both ends. Drawn by the graphics card: nothing is laid out anew.</summary>
    static void Run(Border f, Rect from, Rect to, double ms, Action then)
    {
        double w = f.Width, h = f.Height, x = Canvas.GetLeft(f), y = Canvas.GetTop(f); Matrix M(Rect r) { double sx = r.Width / w, sy = r.Height / h; return new Matrix(sx, 0, 0, sy, r.X - x, r.Y - y); } var t = new MatrixTransform(M(from)); f.RenderTransform = t; var a = new Bend { From = M(from), To = M(to), Duration = TimeSpan.FromMilliseconds(ms) }; a.Completed += (_, _) => then(); t.BeginAnimation(MatrixTransform.MatrixProperty, a);
    }
    sealed class Bend : MatrixAnimationBase
    {
        public Matrix From, To; static readonly KeySpline soft = new(.25, .05, .05, 1); protected override Freezable CreateInstanceCore() => new Bend(); protected override void CloneCore(Freezable s) { base.CloneCore(s); From = ((Bend)s).From; To = ((Bend)s).To; } protected override void GetAsFrozenCore(Freezable s) { base.GetAsFrozenCore(s); From = ((Bend)s).From; To = ((Bend)s).To; } protected override void GetCurrentValueAsFrozenCore(Freezable s) { base.GetCurrentValueAsFrozenCore(s); From = ((Bend)s).From; To = ((Bend)s).To; } protected override void CloneCurrentValueCore(Freezable s) { base.CloneCurrentValueCore(s); From = ((Bend)s).From; To = ((Bend)s).To; }
        protected override Matrix GetCurrentValueCore(Matrix a, Matrix b, AnimationClock c) { double k = soft.GetSplineProgress(c.CurrentProgress ?? 1); double Mix(double p, double q) => p + (q - p) * k; return new Matrix(Mix(From.M11, To.M11), 0, 0, Mix(From.M22, To.M22), Mix(From.OffsetX, To.OffsetX), Mix(From.OffsetY, To.OffsetY)); }
    }
    Size Space => new(Math.Max(120, ActualWidth - 112), Math.Max(120, ActualHeight - (line.Visibility == Visibility.Visible ? 190 : 156)));
    /// <summary>Lays the shown thing where it rests: in the middle, never larger than it is.</summary>
    void Settle()
    {
        if (frame == null || view == null) return; var s = Space; var own = view.Own; if (own.Width < 1) own = s; double k = Math.Min(1, Math.Min(s.Width / own.Width, s.Height / own.Height)); if (view.Shape && Math.Max(own.Width, own.Height) * k < 320) k = Math.Min(320 / Math.Max(own.Width, own.Height), Math.Min(s.Width / own.Width, s.Height / own.Height)); double w = Math.Round(own.Width * k), h = Math.Round(own.Height * k); if (!view.Shape) { w = Math.Min(own.Width, s.Width); h = Math.Min(own.Height, s.Height); } rest = new Rect(Math.Round((ActualWidth - w) / 2), Math.Round(44 + (s.Height - h) / 2), w, h); frame.Width = w; frame.Height = h; Canvas.SetLeft(frame, rest.X); Canvas.SetTop(frame, rest.Y); view.Sized?.Invoke(new Size(w, h));
    }

    /* ---- what each sort shows ---- */
    View Make(Thing t, int mine)
    {
        double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX; var ext = Path.GetExtension(t.Where).ToLowerInvariant(); void Then(Action a) => Dispatcher.BeginInvoke(() => { if (mine == turn) a(); }); if (t.Folder || t.Cloud) return Sign_(t); if (t.Photo) return Photo(t, mine, dpi, Then); if (Images.IsFilm(t.Where)) return Film(t, dpi, Then); if (Kind.Of(t.Where) == Kind.Music && ext != ".mid") return Song(t, Then);
        if (ext == ".pdf") return Paper(t, Then, dpi); if (ext == ".zip") return Zip(t, Then); if (Kind.Of(t.Where) == Kind.Font && ext is ".ttf" or ".otf" or ".ttc") return Letters(t, Then); if (Kind.Of(t.Where) == Kind.Code || ext is ".txt" or ".md" or ".log" or ".csv" or ".tsv" or ".srt" or ".vtt" or ".tex" or "") return Words(t, Then); return Sign_(t);
    }
    /// <summary>What has no picture: its own sign as it lies in the folder, larger.</summary>
    View Sign_(Thing t) { var v = new View { Own = new Size(300, 260), El = new Grid() }; var g = (Grid)v.El; g.Children.Add(Quiet.Picture(t.Where, 300, 250)); return v; }
    static readonly Dictionary<string, BitmapSource> near = new();
    /// <summary>A photo read just as large as it will be seen: every point of it falls on one of the screen.</summary>
    static BitmapSource? Read(Thing t, Size at, double dpi)
    {
        try { if (Path.GetExtension(t.Where).ToLowerInvariant() is ".jpg" or ".jpeg" or ".png" or ".webp" or ".bmp" or ".tif" or ".tiff" or ".jfif" or ".gif") { int turned = Browser.Turn(t.Where); var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.UriSource = new Uri(t.Where); double w = turned is 90 or 270 ? at.Height : at.Width; int real = turned is 90 or 270 ? t.H : t.W; if (real == 0 || real > w * dpi) i.DecodePixelWidth = (int)Math.Round(w * dpi); i.EndInit(); BitmapSource b = i; if (turned != 0) b = new TransformedBitmap(i, new RotateTransform(turned)); b.Freeze(); return b; } } catch { } return Images.Thumb(t.Where, 1024, 2);
    }
    Size SizeOf(Thing t, double dpi) => t.W > 0 ? new Size(t.W / dpi, t.H / dpi) : t.Pic is { } p ? new Size(1600, 1600.0 * p.PixelHeight / p.PixelWidth) : new Size(1600, 1600 / Math.Max(.3, t.Aspect));
    Size Rests(Size own) { var s = Space; double k = Math.Min(1, Math.Min(s.Width / own.Width, s.Height / own.Height)); return new(Math.Round(own.Width * k), Math.Round(own.Height * k)); }
    View Photo(Thing t, int mine, double dpi, Action<Action> then)
    {
        var img = new Image { Stretch = Stretch.Fill, Source = near.GetValueOrDefault(t.Where) ?? t.Pic }; FrameworkElement el = img; if (t.Bright) el = new Grid { Background = Look.Of("#C9C6CD"), Children = { img } }; var v = new View { Own = SizeOf(t, dpi), Shape = true, El = el }; var at = Rests(v.Own); Browser? b = Window.GetWindow(this) as Browser; if (!near.ContainsKey(t.Where)) Aside.Do(() => { if (mine != turn) return; var big = Read(t, at, dpi); if (big != null) then(() => { if (near.Count > 5) near.Clear(); near[t.Where] = big; img.Source = big; if (t.W == 0) { v.Own = new Size(big.PixelWidth / dpi * (big.PixelWidth >= 1000 ? 1.6 : 1), big.PixelHeight / dpi * (big.PixelWidth >= 1000 ? 1.6 : 1)); if (Math.Abs(v.Own.Width / v.Own.Height - at.Width / at.Height) > .01) Settle(); } }); }); return v;
    }
    /// <summary>The next one is read before it is asked for: a step shows it at once.</summary>
    public void Ahead(Thing? t) { if (t is not { Photo: true, Cloud: false } || near.ContainsKey(t.Where)) return; int mine = turn; double dpi = VisualTreeHelper.GetDpi(this).DpiScaleX; var at = Rests(SizeOf(t, dpi)); Aside.Do(() => { if (mine != turn) return; var b = Read(t, at, dpi); if (b != null) Dispatcher.BeginInvoke(() => { if (On) { if (near.Count > 5) near.Clear(); near[t.Where] = b; } }); }); }
    View Film(Thing t, double dpi, Action<Action> then)
    {
        var g = new Grid { Background = Brushes.Black }; if (t.Pic != null) g.Children.Add(new Image { Source = t.Pic, Stretch = Stretch.Uniform }); var film = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Close, Stretch = Stretch.Uniform, ScrubbingEnabled = true }; g.Children.Add(film); double a = t.Pic is { } p ? p.PixelWidth / (double)p.PixelHeight : 16 / 9.0; var v = new View { Own = new Size(1280 * Math.Sqrt(a), 1280 / Math.Sqrt(a)), Shape = true, El = g }; bool plays = true; void Turn_() { plays = !plays; if (plays) film.Play(); else film.Pause(); line.Runs = plays; }
        film.MediaOpened += (_, _) => { if (film.NaturalVideoWidth > 0 && view == v) { v.Own = new Size(film.NaturalVideoWidth / dpi * 1.4, film.NaturalVideoHeight / dpi * 1.4); Settle(); } if (film.NaturalDuration.HasTimeSpan) line.All = film.NaturalDuration.TimeSpan; }; film.MediaFailed += (_, e) => { App.Note(e.ErrorException); if (view == v) { line.Clear(); Settle(); } }; film.MediaEnded += (_, _) => { film.Position = TimeSpan.Zero; film.Play(); }; line.Take(() => film.Position, x => film.Position = x, Turn_); v.Press = Turn_; v.End = () => { film.Stop(); film.Close(); }; film.Loaded += (_, _) => { film.Source = new Uri(t.Where); film.Play(); line.Runs = true; }; return v;
    }
    View Song(Thing t, Action<Action> then)
    {
        int mine = turn;
        var g = new Grid { Width = 340, Height = 340 }; var tone = Kind.ToneOf(t.Where); var back = new LinearGradientBrush(Dim(tone, .5), Dim(tone, .22), 60); back.Freeze(); var cover = new Border { CornerRadius = new CornerRadius(24), Background = back, Child = Look.Icon("\uE8D6", 92, Look.Of(Color.FromArgb(0xB0, 255, 255, 255))) }; g.Children.Add(cover); var player = new MediaPlayer(); bool plays = true; void Turn_() { plays = !plays; if (plays) player.Play(); else player.Pause(); line.Runs = plays; }
        player.MediaOpened += (_, _) => { if (player.NaturalDuration.HasTimeSpan) line.All = player.NaturalDuration.TimeSpan; }; player.MediaFailed += (_, e) => { App.Note(e.ErrorException); if (mine == turn) line.Clear(); }; player.MediaEnded += (_, _) => { player.Position = TimeSpan.Zero; plays = false; player.Pause(); line.Runs = false; }; line.Take(() => player.Position, x => player.Position = x, Turn_); player.Open(new Uri(t.Where)); player.Play(); line.Runs = true;
        Aside.Do(() => { var b = Images.Thumb(t.Where, 512, 2); if (b != null && b.PixelWidth > 60) then(() => { cover.Child = null; var i = new ImageBrush(b) { Stretch = Stretch.UniformToFill }; i.Freeze(); cover.Background = i; }); }); return new View { Own = new Size(340, 340), Shape = true, El = new Viewbox { Child = g }, Press = Turn_, End = () => { player.Stop(); player.Close(); } };
    }
    static Color Dim(Color c, double k) => Color.FromRgb((byte)(0x18 + (c.R - 0x18) * k), (byte)(0x18 + (c.G - 0x18) * k), (byte)(0x1A + (c.B - 0x1A) * k));
    static Border Sheet(UIElement child) => new() { Child = child, Background = Look.Of("#FF1B1B1E"), BorderBrush = Look.Of("#1EFFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16) };
    View Words(Thing t, Action<Action> then)
    {
        bool code = Kind.Of(t.Where) == Kind.Code || Path.GetExtension(t.Where).ToLowerInvariant() is ".csv" or ".tsv" or ".log"; var l = new Lines { Numbers = code, Margin = new Thickness(0, 10, 0, 10) }; var v = new View { Own = new Size(code ? 1040 : 820, 4000), El = Sheet(l), Wheel = d => { l.Scroll(-d / 120.0 * 4); return true; } }; Task.Run(() => { try { return ReadWords(t.Where, code); } catch { return null; } }).ContinueWith(r => then(() => { if (r.Result is { } w) l.Put(w); else { room.Children.Remove(frame); view = Sign_(t); frame = new Border { Child = view.El }; room.Children.Add(frame); Settle(); frame.Go(OpacityProperty, 1, 160, 0); } })); return v;
    }
    static List<string>? ReadWords(string path, bool code)
    {
        using var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); var b = new byte[Math.Min(s.Length, 400_000)]; int n = s.ReadAtLeast(b, b.Length, false); if (b.AsSpan(0, Math.Min(n, 4000)).Contains((byte)0) && !(n > 1 && (b[0] == 0xFF && b[1] == 0xFE || b[0] == 0xFE && b[1] == 0xFF))) return null; string all; try { int cut = n; if (n < s.Length) while (cut > 0 && b[cut - 1] >= 0x80) cut--; using var r = new StreamReader(new MemoryStream(b, 0, cut), new UTF8Encoding(false, true), true); all = r.ReadToEnd(); } catch (DecoderFallbackException) { Encoding.RegisterProvider(CodePagesEncodingProvider.Instance); all = Encoding.GetEncoding(0) is var e && e.CodePage != 65001 ? e.GetString(b, 0, n) : Encoding.GetEncoding(Say.Culture.TextInfo.ANSICodePage is > 0 and var c ? c : 1252).GetString(b, 0, n); }
        var l = all.Replace("\t", "    ").Split('\n').Take(12000).Select(x => x.TrimEnd('\r')).ToList(); if (code) return l; /* prose is broken where a line is full */ var o = new List<string>(); foreach (var p in l) { var x = p; while (x.Length > 104) { int at = x.LastIndexOf(' ', 104); if (at < 40) at = 104; o.Add(x[..at]); x = x[at..].TrimStart(); } o.Add(x); } return o;
    }
    View Zip(Thing t, Action<Action> then)
    {
        var l = new Lines { Margin = new Thickness(0, 10, 0, 10) }; var v = new View { Own = new Size(760, 4000), El = Sheet(l), Wheel = d => { l.Scroll(-d / 120.0 * 4); return true; } }; Task.Run(() => { try { using var z = ZipFile.OpenRead(t.Where); return z.Entries.Where(e => !e.FullName.EndsWith('/')).Take(4000).Select(e => (e.FullName, Shell.Size(e.Length))).ToList(); } catch { return null; } }).ContinueWith(r => then(() => { if (r.Result is { } w) { l.Right = w.Select(x => x.Item2).ToList(); l.Put(w.Select(x => x.FullName).ToList()); } })); return v;
    }
    View Paper(Thing t, Action<Action> then, double dpi)
    {
        var img = new Image { Stretch = Stretch.Fill }; var page = new Border { Background = Brushes.White, Child = img }; var v = new View { Own = new Size(1000, 1414), Shape = true, El = page }; Windows.Data.Pdf.PdfDocument? doc = null; int at = 0, asked = 0; async void Turn(int n)
        {
            if (doc == null) return; at = Math.Clamp(n, 0, (int)doc.PageCount - 1); int me = ++asked; try { using var p = doc.GetPage((uint)at); var own = new Size(p.Size.Width * 1.5, p.Size.Height * 1.5); if (own != v.Own && view == v) { v.Own = own; Settle(); } var to = Rests(own); using var s = new Windows.Storage.Streams.InMemoryRandomAccessStream(); await p.RenderToStreamAsync(s, new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)Math.Round(to.Width * dpi), DestinationHeight = (uint)Math.Round(to.Height * dpi) }); if (me != asked || view != v) return; var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = s.AsStream(); i.EndInit(); i.Freeze(); img.Source = i; if (doc.PageCount > 1) more.Text = Say.F("{0} iš {1}", at + 1, doc.PageCount); } catch (Exception x) { App.Note(x); }
        }
        async void Open_() { try { var (d, file) = await Covers.Open(t.Where); if (view != v) { file.Dispose(); return; } v.End = () => { asked++; doc = null; file.Dispose(); }; doc = d; Turn(0); } catch (Exception) { /* locked with a word, or broken: its sign says as much */ if (view == v) { room.Children.Remove(frame); view = Sign_(t); frame = new Border { Child = view.El }; room.Children.Add(frame); Settle(); } } } Dispatcher.BeginInvoke(Open_); v.Wheel = d => { if (doc == null || doc.PageCount < 2) return false; Turn(at + (d > 0 ? -1 : 1)); return true; }; pages = d => { if (view != v || doc == null) return false; Turn(at + d); return true; }; return v;
    }
    Func<int, bool>? pages; /// <summary>PageUp and PageDown: the pages of a document, else the lines of a text.</summary>
    public bool Page(int d) => view != null && (pages?.Invoke(d) == true || view.El is Border { Child: Lines l } && l.Scroll(d * 24));
    View Letters(Thing t, Action<Action> then)
    {
        var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(44, 30, 44, 34) }; var v = new View { Own = new Size(860, 480), El = Sheet(s) }; try { var f = Fonts.GetFontFamilies(new Uri(t.Where)).FirstOrDefault(); if (f != null) foreach (var (w, size, ink) in new[] { ("Aa", 132.0, Look.Ink), ("ABCDEFGHIJKLMNOPQRSTUVWXYZ", 30.0, Look.Ink), ("abcdefghijklmnopqrstuvwxyz ąčęėįšųūž äöüß éèàçñ", 24.0, Look.Quiet), ("0123456789 & ! ? @ % € ( ) , . ; :", 24.0, Look.Quiet) }) s.Children.Add(new TextBlock { Text = w, FontFamily = f, FontSize = size, Foreground = ink, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 8) }); } catch (Exception x) { App.Note(x); } return v;
    }

    /* ---- what is said under it ---- */
    void Tell(Thing t, int mine)
    {
        var l = new List<string>(); if (t.W > 0) l.Add($"{t.W} × {t.H}"); if (t.Weight >= 0) l.Add(Shell.Size(t.Weight)); l.Add(t.When.ToString("g", Say.Culture)); facts.Text = string.Join("     ", l); if (t.Cloud) return; var k = Kind.Of(t.Where); Task.Run(() =>
        {
            if (t.Folder) { long files = 0, dirs = 0; try { foreach (var i in new DirectoryInfo(t.Where).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true })) if (i is DirectoryInfo) dirs++; else files++; } catch { } Say_(null, Menus.Count(files + dirs)); return; }
            string? Of(Dictionary<string, string> d, string n) => d.TryGetValue(n, out var x) ? x : null; if (k == Kind.Photo) { var d = Facts.Of(t.Where, "Photo.CameraModel", "Photo.LensModel", "Photo.FocalLength", "Photo.FNumber", "Photo.ExposureTime", "Photo.ISOSpeed"); Say_(string.Join("     ", new[] { "Photo.CameraModel", "Photo.LensModel", "Photo.FocalLength", "Photo.FNumber", "Photo.ExposureTime", "Photo.ISOSpeed" }.Select(n => Of(d, n)?.TrimEnd('.')).Where(x => x != null)), null); } else if (k == Kind.Film) { var d = Facts.Of(t.Where, "Video.FrameWidth", "Video.FrameHeight"); if (Of(d, "Video.FrameWidth") is { } w && Of(d, "Video.FrameHeight") is { } h) Say_(null, $"{w} × {h}"); } else if (k == Kind.Music) { var d = Facts.Of(t.Where, "Title", "Music.Artist", "Music.AlbumTitle"); var by = string.Join("     ", new[] { Of(d, "Music.Artist"), Of(d, "Music.AlbumTitle") }.Where(x => x != null)); Dispatcher.BeginInvoke(() => { if (mine != turn) return; if (Of(d, "Title") is { } n) name.Text = n; if (by != "") facts.Text = by; }); }
        }); void Say_(string? under, string? first) => Dispatcher.BeginInvoke(() => { if (mine != turn) return; if (under != null) more.Text = under; if (first != null) facts.Text = first + "     " + facts.Text; });
    }

    /// <summary>Lines of a text: only the ones in sight are drawn, however many there are.</summary>
    sealed class Lines : FrameworkElement
    {
        List<string> all = []; public List<string>? Right; public bool Numbers; double top; const double High = 21; static readonly Typeface Mono = new(new FontFamily("Cascadia Mono, Consolas"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Plain = new(Look.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal); static readonly Brush Ink = Look.Of("#D6F0F0F2");
        public Lines() { ClipToBounds = true; } public void Put(List<string> l) { all = l; InvalidateVisual(); this.Go(OpacityProperty, 1, 160, 0); } double goal; bool moving; TimeSpan? last;
        public bool Scroll(double lines) { double most = Math.Max(0, all.Count * High + 30 - ActualHeight); goal = Math.Clamp((moving ? goal : top) + lines * High, 0, most); if (Look.Still) { top = goal; InvalidateVisual(); return true; } if (!moving) { moving = true; last = null; CompositionTarget.Rendering += Run; } return true; }
        void Run(object? o, EventArgs e) { var t = ((RenderingEventArgs)e).RenderingTime; if (t == last) return; double dt = last is { } l ? Math.Min(.05, (t - l).TotalSeconds) : .016; last = t; top += (goal - top) * (1 - Math.Exp(-dt * 16)); if (Math.Abs(goal - top) < .5 || !IsLoaded) { top = goal; moving = false; CompositionTarget.Rendering -= Run; } InvalidateVisual(); }
        protected override void OnRender(DrawingContext d)
        {
            double w = ActualWidth, h = ActualHeight, dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip, left = Numbers ? 30 + all.Count.ToString().Length * 8 : 28; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); FormattedText Of(string s, Typeface f, double size, Brush b, double wide) => new(s, Say.Culture, FlowDirection.LeftToRight, f, size, b, dpi) { MaxLineCount = 1, MaxTextWidth = Math.Max(20, wide), Trimming = TextTrimming.CharacterEllipsis };
            for (int i = Math.Max(0, (int)(top / High)); i < all.Count && i * High - top < h; i++) { double y = Math.Round(8 + i * High - top); double right = 24; if (Right != null) { var r = Of(Right[i], Plain, 12.5, Look.Quiet, 120); d.DrawText(r, new Point(w - 26 - r.WidthIncludingTrailingWhitespace, y + 1)); right = 130; } if (Numbers) { var n = Of((i + 1).ToString(), Mono, 11, Look.Faint, 80); d.DrawText(n, new Point(left - 12 - n.WidthIncludingTrailingWhitespace, y + 2)); } if (all[i] != "") d.DrawText(Of(all[i].Length > 400 ? all[i][..400] : all[i], Numbers ? Mono : Plain, Numbers ? 12.5 : 14, Ink, w - left - right), new Point(left, y)); }
        }
    }
}

/// <summary>How far a song or a film is; pressed or dragged it goes there.</summary>
sealed class PlayLine : FrameworkElement
{
    Func<TimeSpan>? at; Action<TimeSpan>? go; Action? turn; TimeSpan all; bool runs; readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(100) }; double? held;
    public PlayLine() { clock.Tick += (_, _) => InvalidateVisual(); Unloaded += (_, _) => clock.Stop(); }
    public TimeSpan All { set { all = value; InvalidateVisual(); } } public bool Runs { set { runs = value; clock.IsEnabled = runs; InvalidateVisual(); } }
    public void Take(Func<TimeSpan> at, Action<TimeSpan> go, Action turn) { this.at = at; this.go = go; this.turn = turn; all = default; Visibility = Visibility.Visible; } public void Clear() { clock.Stop(); at = null; go = null; turn = null; held = null; Visibility = Visibility.Collapsed; }
    static string Time(TimeSpan t) => t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss"); const double Side = 58, Lead = 34;
    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); if (at == null) return; var now = held is { } q ? all * q : at(); double k = all.TotalSeconds > 0 ? Math.Clamp(now / all, 0, 1) : 0, x0 = Lead + Side, x1 = w - Side; FormattedText Of(string s, Typeface f, double size, Brush b) => new(s, Say.Culture, FlowDirection.LeftToRight, f, size, b, dpi); var face = new Typeface(Look.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var sign = Of(runs ? "\uE769" : "\uE768", new Typeface(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), 14, Look.Ink); d.DrawText(sign, new Point(6, h / 2 - sign.Height / 2)); var a = Of(Time(now), face, 12, Look.Quiet); d.DrawText(a, new Point(x0 - 12 - a.Width, h / 2 - a.Height / 2)); var b = Of(Time(all), face, 12, Look.Quiet); d.DrawText(b, new Point(x1 + 12, h / 2 - b.Height / 2)); d.DrawRoundedRectangle(Look.Press, null, new Rect(x0, h / 2 - 1.5, x1 - x0, 3), 1.5, 1.5); d.DrawRoundedRectangle(Look.Of(Look.Accent), null, new Rect(x0, h / 2 - 1.5, Math.Max(3, (x1 - x0) * k), 3), 1.5, 1.5); d.DrawEllipse(Brushes.White, null, new Point(x0 + (x1 - x0) * k, h / 2), 5.5, 5.5);
    }
    double Part(MouseEventArgs e) => Math.Clamp((e.GetPosition(this).X - Lead - Side) / Math.Max(1, ActualWidth - Lead - Side * 2), 0, 1);
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; if (e.GetPosition(this).X < Lead) { turn?.Invoke(); return; } CaptureMouse(); held = Part(e); InvalidateVisual(); } protected override void OnMouseMove(MouseEventArgs e) { if (!IsMouseCaptured) return; held = Part(e); InvalidateVisual(); } protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; if (!IsMouseCaptured) return; ReleaseMouseCapture(); if (held is { } k && all > TimeSpan.Zero) go?.Invoke(all * k); held = null; InvalidateVisual(); }
}

public sealed partial class Browser
{
    /* ---- one of them, large ---- */
    void Peeks()
    {
        stage.Place = PlaceOf; stage.Hide = (t, on) => { if (files.Of(t) is { } v) v.Visibility = on ? Visibility.Hidden : Visibility.Visible; }; stage.Leave = () => Look_(false); stage.Enter = () => { var t = stage.Now; Look_(false); if (t != null) Open(t); }; stage.Step = d => { var a = files.All; int i = focus == null ? -1 : a.IndexOf(focus); int n = Math.Clamp(i + d, 0, a.Count - 1); if (i < 0 || n == i) return; Choose(a[n]); Look_(true); };
    }
    /// <summary>Where the picture of it stands now, as the window sees it; nothing when it is out of sight.</summary>
    Rect? PlaceOf(Thing t) { if (files.Of(t) is not { } v || v.ActualWidth < 2) return null; var r = v.Shown; var p = v.TranslatePoint(r.TopLeft, stage); var view = new Rect(roll.TranslatePoint(new Point(0, 0), stage), new Size(roll.ActualWidth, roll.ActualHeight)); var q = new Rect(p, r.Size); return view.IntersectsWith(q) ? q : null; }
    /// <summary>What lies in an archive is first copied aside; a folder in it has nothing to show but its sign.</summary>
    async void Look_(Thing t, Box box)
    {
        if (t.Folder) { if (stage.On) stage.Close(null); return; } if (box.Shut) { Ask_(); return; } int v = version; Busy(true); try { t.Real = await Task.Run(() => box.Copy(t.Path, false)); } catch (OperationCanceledException) { Busy(false); return; } catch (Exception x) { Busy(false); if (x is not IOException) App.Note(x); Packs.Do(() => throw x, Say.T("Nepavyko atidaryti")); return; } if (v != version) return; Busy(false); if (files.Chosen.Contains(t)) Look_(true);
    }
    void Look_(bool on)
    {
        if (!on) { if (!stage.On) return; if (stage.Now is { } was) { if (PlaceOf(was) == null) { Reach(was); roll.ScrollToVerticalOffset(goal); roll.UpdateLayout(); } stage.Close(PlaceOf(was)); } else stage.Close(null); Focus_(); return; }
        var t = files.Chosen.Contains(focus!) ? focus : files.Chosen.FirstOrDefault(); if (t == null || t.Disc || t.Path.StartsWith("::") && !Phone.Is(t.Path) || t.Path == "") return; if (t.Real == null && Box.In(t.Path) is { } box) { Look_(t, box); return; } int i = files.All.IndexOf(t), j = stage.Now is { } o ? files.All.IndexOf(o) : i; if (stage.Now == t) return; focus = t; stage.Show(t, i >= j ? 1 : -1); int next = i + (i >= j ? 1 : -1); stage.Ahead(next >= 0 && next < files.All.Count ? files.All[next] : null);
    }
}
