using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Onyx;

/// <summary>What Windows says about a file while the pointer rests on it: its whole name, sort, size, dates and what belongs to its kind. In the explorer, on the desktop and where files are chosen.</summary>
public static class Tips
{
    const int Rest = 550, Soon = 260; static readonly DispatcherTimer wait = new(DispatcherPriority.Background); static Thing? on; static Func<bool>? still; static int turn; static TipWindow? open; static long left; static CancellationTokenSource? counting;
    static Tips() => wait.Tick += (_, _) => { wait.Stop(); _ = Show(); };
    /// <summary>The pointer is over this one now, or over none. Told at every move: it speaks only when the pointer rests.</summary>
    public static void Over(Thing? t, Func<bool>? may = null)
    {
        if (t == on) { if (t != null && wait.IsEnabled) { wait.Stop(); wait.Start(); } return; }
        Stop(); on = t; still = may; if (t == null || Kept.Get("tips", "1") != "1") return; /* going from one to the next it need not wait so long */ wait.Interval = TimeSpan.FromMilliseconds(Environment.TickCount64 - left < 500 ? Soon : Rest); wait.Start();
    }
    /// <summary>Something was pressed, typed or rolled: silent until the pointer comes to another one.</summary>
    public static void Stop() { wait.Stop(); turn++; counting?.Cancel(); counting = null; if (open is { } w) { open = null; left = Environment.TickCount64; w.Leave(); } }
    /** for tests: what is shown now */ internal static string Said => open?.Words() ?? "nothing"; static bool May(Thing t, int v) => v == turn && t == on && still?.Invoke() != false && !MenuWindow.Open && Renamer.Open == null && System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Released;
    static async Task Show()
    {
        if (on is not { } t) return; int v = turn; if (!May(t, v)) return; var stop = counting = new CancellationTokenSource(); (string, List<(string, string)>) x; try { x = await Side.Ask(() => Of(t), 3000); } catch (TimeoutException) { return; } catch (Exception e) { App.Note(e); return; }
        if (x.Item2.Count == 0 || !May(t, v)) return; var w = new TipWindow(x.Item1, x.Item2); open = w; w.Come(); if (t.Folder && !t.Cloud && t.Path.Length > 2 && t.Path[0] != ':' && Box.In(t.Path) == null && !Phone.Is(t.Path) && Path.GetPathRoot(t.Path)?.TrimEnd('\\') != t.Path.TrimEnd('\\')) await Inside(t.Path, w, stop.Token);
    }
    static string When(DateTime d) => Questions.Date(d);
    static (string, List<(string, string)>) Of(Thing t)
    {
        var l = new List<(string, string)>(); var p = t.Path; void Add(string a, string? b) { if (!string.IsNullOrWhiteSpace(b)) l.Add((a, b.Replace("\u202a", "").Replace("\u202c", "").Trim())); }
        if (p == Bin.Path) { var (n, b) = Bin.Full; Add(Say.T("Viduje"), n == 0 ? Say.T("Tuščia") : Menus.Count(n)); if (n > 0) Add(Say.T("Dydis"), Shell.Size(b)); return (t.Name, l); }
        if (p.StartsWith("::")) return (t.Name, l); bool far = Box.In(p) != null || Phone.Is(p);
        if (!far && Path.GetPathRoot(p) is { Length: > 0 } r && r.TrimEnd('\\') == p.TrimEnd('\\')) { try { var d = new DriveInfo(r); if (d.IsReady) { Add(Say.T("Laisva"), Shell.Size(d.AvailableFreeSpace)); Add(Say.T("Dydis"), Shell.Size(d.TotalSize)); Add(Say.T("Tipas"), d.DriveFormat); } } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } return (t.Name, l); }
        var name = far ? t.Name : Path.GetFileName(p.TrimEnd('\\')); if (name == "") name = t.Name; if (t.Folder) { if (t.Made.Year > 1601) Add(Say.T("Sukurta"), When(t.Made)); if (t.When.Year > 1601) Add(Say.T("Pakeista"), When(t.When)); return (name, l); }
        var k = Kind.Of(p); var end = Path.GetExtension(p).TrimStart('.').ToUpperInvariant(); var f = new Dictionary<string, string>(); if (!far && !t.Cloud) f = k == Kind.Photo ? Facts.Of(p, "Photo.DateTaken", "Photo.CameraModel") : k == Kind.Film ? Facts.Of(p, "Media.Duration", "Video.FrameWidth", "Video.FrameHeight") : k == Kind.Music ? Facts.Of(p, "Music.Artist", "Music.AlbumTitle", "Media.Duration") : Facts.Of(p, "FileDescription", "Author", "Document.PageCount", "FileVersion", "Company", "Link.TargetParsingPath");
        string? Has(string n) => f.TryGetValue(n, out var s) ? s : null; var sort = Has("FileDescription") ?? Facts.Sort(p); /* our own programs call every file by their name: that says nothing */ if (sort == null || sort.StartsWith("Onyx ")) sort = k == Kind.Other || end.Length is 0 or > 7 ? Info.One(k) : $"{Info.One(k)} ({end})"; Add(Say.T("Tipas"), sort);
        if (k == Kind.Photo) { var d = t.W > 0 ? (t.W, t.H) : far || t.Cloud ? null : Images.Dimensions(p) is { } q ? (q.w, q.h) : ((int, int)?)null; if (d is { } m) Add(Say.T("Matmenys"), $"{m.Item1} × {m.Item2}"); Add(Say.T("Fotografuota"), Has("Photo.DateTaken")); Add(Say.T("Fotoaparatas"), Has("Photo.CameraModel")); }
        else if (k == Kind.Film) { Add(Say.T("Trukmė"), Has("Media.Duration") is { } s ? Info.Neat(s) : null); if (Has("Video.FrameWidth") is { } w && Has("Video.FrameHeight") is { } h) Add(Say.T("Matmenys"), $"{w} × {h}"); }
        else if (k == Kind.Music) { Add(Say.T("Atlikėjas"), Has("Music.Artist")); Add(Say.T("Albumas"), Has("Music.AlbumTitle")); Add(Say.T("Trukmė"), Has("Media.Duration") is { } s ? Info.Neat(s) : null); }
        else { Add(Say.T("Autorius"), Has("Author")); Add(Say.T("Puslapiai"), Has("Document.PageCount")); Add(Say.T("Gamintojas"), Has("Company")); Add(Say.T("Versija"), Has("FileVersion")); Add(Say.T("Rodo į"), Has("Link.TargetParsingPath")); }
        long size = t.Size; if (size <= 0 && !far) try { size = new FileInfo(p).Length; } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } Add(Say.T("Dydis"), Shell.Size(size)); if (t.When.Year > 1601) Add(Say.T("Pakeista"), When(t.When)); return (name, l);
    }
    /// <summary>What lies in a folder is counted while it is looked at, no longer than two seconds.</summary>
    static async Task Inside(string p, TipWindow w, CancellationToken stop)
    {
        var (bytes, files, folders, whole) = await Task.Run(() =>
        {
            long b = 0, f = 0, d = 0; var till = Environment.TickCount64 + 2000; var todo = new Stack<string>(); todo.Push(p); var rule = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
            while (todo.Count > 0) try { foreach (var i in new DirectoryInfo(todo.Pop()).EnumerateFileSystemInfos("*", rule)) { if (stop.IsCancellationRequested || Environment.TickCount64 > till) return (b, f, d, false); if (i is FileInfo x) { b += x.Length; f++; } else { d++; todo.Push(i.FullName); } } } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
            return (b, f, d, true);
        });
        if (stop.IsCancellationRequested || open != w) return; var more = whole ? "" : " +"; var l = new List<(string, string)>(); if (files > 0) l.Add((Say.T("Dydis"), Shell.Size(bytes) + more)); l.Add((Say.T("Viduje"), files + folders == 0 ? Say.T("Tuščia") : string.Join(", ", new[] { files > 0 ? Menus.Apart(Say.N(files, "{0} failas|{0} failai|{0} failų"), files) : null, folders > 0 ? Menus.Apart(Say.N(folders, "{0} aplankas|{0} aplankai|{0} aplankų"), folders) : null }.Where(x => x != null)) + more)); w.More(l);
    }
}

/// <summary>The label itself. It never takes the keyboard, and no click lands on it.</summary>
sealed class TipWindow : Window
{
    readonly IntPtr h; readonly Border pane; readonly Grid facts = new(); POINT at;
    public TipWindow(string name, List<(string, string)> l)
    {
        var all = new StackPanel(); var head = Look.Say(name, 12.5, null, FontWeights.SemiBold); head.TextWrapping = TextWrapping.Wrap; head.TextTrimming = TextTrimming.None; head.MaxWidth = 340; head.HorizontalAlignment = HorizontalAlignment.Left; head.Margin = new Thickness(0, 0, 0, 3); all.Children.Add(head);
        facts.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); facts.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); facts.HorizontalAlignment = HorizontalAlignment.Left; all.Children.Add(facts); More(l);
        pane = new Border { Child = all, Background = Look.Of("#FA242427"), BorderBrush = Look.Of("#2CFFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(13, 8, 14, 10), Opacity = 0, SnapsToDevicePixels = true };
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; IsHitTestVisible = false; UseLayoutRounding = true; SizeToContent = SizeToContent.WidthAndHeight; Left = -9000; Top = 0; Content = pane; h = new WindowInteropHelper(this).EnsureHandle(); Native.SetWindowLong(h, -20, (IntPtr)(Native.GetWindowLong(h, -20).ToInt64() | 0x20 | 0x80 | 0x08000000));
    }
    public void More(List<(string, string)> l)
    {
        /* room for the tails of the letters */ var y0 = new Thickness(0, 0, 0, 1.5); foreach (var (a, b) in l) { int r = facts.RowDefinitions.Count; facts.RowDefinitions.Add(new() { Height = GridLength.Auto }); var x = Look.Say(a, 12, Look.Quiet); x.Margin = new Thickness(0, 2, 14, 0); x.VerticalAlignment = VerticalAlignment.Top; x.TextTrimming = TextTrimming.None; x.Padding = y0; var y = Look.Say(b, 12); y.Margin = new Thickness(0, 2, 0, 0); y.MaxWidth = 260; y.TextWrapping = TextWrapping.Wrap; y.MaxHeight = 50; y.Padding = y0; Grid.SetRow(x, r); Grid.SetRow(y, r); Grid.SetColumn(y, 1); facts.Children.Add(x); facts.Children.Add(y); }
        if (IsVisible) { UpdateLayout(); Place(); }
    }
    internal string Words() => string.Join(" / ", facts.Children.OfType<TextBlock>().Select(t => t.Text));
    public void Come() { Native.GetCursorPos(out at); Show(); Native.SetWindowPos(h, new IntPtr(-1), at.X, at.Y + 30, 0, 0, 0x11); UpdateLayout(); Place(); pane.Go(OpacityProperty, 1, 110, 0); }
    /** under the pointer; where the display ends, above it */ void Place()
    {
        var m = Native.MonitorFromPoint(at, 2); var i = new Native.MonitorInfo { Size = 40 }; Native.GetMonitorInfo(m, ref i); double s = Displays.At(at).Scale; int w = (int)Math.Ceiling(ActualWidth * s), high = (int)Math.Ceiling(ActualHeight * s), gap = (int)(4 * s), x = Math.Max(i.Work.L + gap, Math.Min(at.X + gap, i.Work.R - w - gap)), y = at.Y + (int)(21 * s); if (y + high > i.Work.B - gap) y = Math.Max(i.Work.T + gap, at.Y - high - (int)(8 * s)); Native.SetWindowPos(h, new IntPtr(-1), x, y, 0, 0, 0x11);
    }
    public void Leave() { IsEnabled = false; if (Look.Still || !IsVisible) { Close(); return; } pane.Go(OpacityProperty, 0, 90); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(110) }; t.Tick += (_, _) => { t.Stop(); Close(); }; t.Start(); }
}
