using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Onyx;

/// <summary>What stands beside the names in a list: which facts, in what order, how wide. The name has all that is left.</summary>
public sealed class Columns
{
    public sealed class Col(string key, double wide) { public readonly string Key = key; public double Wide = wide; }
    public static readonly (string key, string name, double wide)[] Known = [("date", Say.T("Pakeista"), 150), ("type", Say.T("Tipas"), 128), ("size", Say.T("Dydis"), 88), ("made", Say.T("Sukurta"), 150), ("dims", Say.T("Matmenys"), 112)];
    public static string NameOf(string key) => key == "name" ? Say.T("Pavadinimas") : Known.First(k => k.key == key).name;
    public const double Least = 60, Between = 18, Room = 170; public readonly List<Col> List = new();
    /// <summary>The person's own, the same in all windows.</summary>
    public static readonly Columns Mine = Load("cols");
    static Columns Load(string kept)
    {
        var c = new Columns(); foreach (var p in Kept.Get(kept, "date:150,type:128,size:88").Split(',')) { var q = p.Split(':'); if (q.Length == 2 && Known.Any(k => k.key == q[0]) && c.List.All(l => l.Key != q[0]) && double.TryParse(q[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var w)) c.List.Add(new(q[0], Math.Clamp(w, Least, 600))); } return c;
    }
    public void Save() => Kept.Later("cols", string.Join(',', List.Select(c => c.Key + ":" + c.Wide.ToString("0", System.Globalization.CultureInfo.InvariantCulture))));
    public bool Has(string key) => List.Any(c => c.Key == key); public void Turn(string key) { if (List.RemoveAll(c => c.Key == key) == 0) List.Add(new(key, Known.First(k => k.key == key).wide)); Save(); }
    /// <summary>Where each stands in a line so wide. In a narrow window the least needed ones step aside, the names stay readable.</summary>
    public List<(Col c, double x)> For(double w, double lead)
    {
        var l = List.ToList(); double All() => l.Sum(c => c.Wide + Between); foreach (var key in new[] { "made", "dims", "type", "date" }) if (w - lead - All() - 10 < Room && l.Count > 1) l.RemoveAll(c => c.Key == key); if (l.Count == 1 && w - lead - All() - 10 < 90) l.Clear(); var at = new List<(Col, double)>(); double x = w - 10 - All() + Between; foreach (var c in l) { at.Add((c, x)); x += c.Wide + Between; } return at;
    }
    /// <summary>Where the names begin in a line so high.</summary>
    public static double Lead(double high) => 10 + 44 * Math.Clamp(high / 40, .7, 1.9);
}

/// <summary>The line over the list. A press sorts, an edge is dragged, a name is taken and set down elsewhere.</summary>
public sealed class ColumnBar : FrameworkElement
{
    public Columns C = Columns.Mine; public double Lead = 54; public Func<(string by, bool down)> Order = () => ("name", false); public Action<string>? Sort; public Action? Moved, Menu; /** a name that is being carried */ Columns.Col? held; double heldX, grip; bool carried; int edge = -1, over = -2; Point from; double left, right;
    public ColumnBar() { Height = 30; ClipToBounds = false; }
    static readonly Typeface Face = new(Look.Text, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal), Strong = new(Look.Text, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal), Signs_ = new(Look.Icons, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    protected override void OnRender(DrawingContext d)
    {
        double w = ActualWidth, h = ActualHeight, dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; if (w < 60) return; d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h)); var (by, down) = Order(); var at = C.For(w, Lead); double name = (at.Count > 0 ? at[0].x : w) - Lead - 14;
        void One(string key, double x, double wide, bool lit, bool right) { bool on = by == key; var t = new FormattedText(Columns.NameOf(key), Say.Culture, FlowDirection.LeftToRight, on ? Strong : Face, 12, on || lit ? Look.Ink : Look.Quiet, dpi) { MaxTextWidth = Math.Max(8, wide - (on ? 16 : 0)), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis }; double tx = right ? x + wide - t.WidthIncludingTrailingWhitespace : x; if (on) { var a = new FormattedText(down ^ (key is "date" or "size" or "made" or "dims") ? "\uE70D" : "\uE70E", Say.Culture, FlowDirection.LeftToRight, Signs_, 8, Look.Of(Look.Accent), dpi); d.DrawText(a, new Point(right ? tx - 14 : tx + t.WidthIncludingTrailingWhitespace + 6, h / 2 - a.Height / 2 + .5)); } d.DrawText(t, new Point(tx, h / 2 - t.Height / 2)); }
        One("name", Lead, name, over == -1, false); for (int i = 0; i < at.Count; i++) { var (c, x) = at[i]; if (c == held && carried) continue; One(c.Key, x, c.Wide, over == i, c.Key == "size"); if (i == edge) d.DrawRoundedRectangle(Look.Of(Look.Accent), null, new Rect(x - Columns.Between / 2 - 1, 5, 2, h - 10), 1, 1); else if (over != -2) d.DrawRectangle(Look.Line, null, new Rect(x - Columns.Between / 2, 8, 1, h - 16)); }
        if (held != null && carried) { d.PushOpacity(.95); d.DrawRoundedRectangle(Look.Press, null, new Rect(heldX - 10, 2, held.Wide + 20, h - 4), 9, 9); One(held.Key, heldX, held.Wide, true, held.Key == "size"); d.Pop(); }
    }
    int EdgeAt(double x) { var at = C.For(ActualWidth, Lead); for (int i = 0; i < at.Count; i++) if (Math.Abs(x - (at[i].x - Columns.Between / 2)) < 6) return i; return -1; } int At(double x) { var at = C.For(ActualWidth, Lead); if (at.Count == 0 || x < at[0].x - Columns.Between / 2) return -1; for (int i = at.Count - 1; i >= 0; i--) if (x >= at[i].x - Columns.Between / 2) return i; return -2; }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this); var at = C.For(ActualWidth, Lead); if (IsMouseCaptured && edge >= 0 && held == null)
        {
            /* the room goes from the one on one side to the one on the other; the names take part as well */ double dx = p.X - from.X; if (edge == 0) { dx = Math.Clamp(dx, Math.Min(0, -(at[0].x - Lead - Columns.Between - 1 - Columns.Room + (at[0].c.Wide - right))), Math.Max(0, right - Columns.Least)); at[0].c.Wide = right - dx; } else { dx = Math.Clamp(dx, Math.Min(0, Columns.Least - left), Math.Max(0, right - Columns.Least)); at[edge - 1].c.Wide = left + dx; at[edge].c.Wide = right - dx; } C.Save(); Moved?.Invoke(); InvalidateVisual(); return;
        }
        if (IsMouseCaptured && held != null)
        {
            if (!carried && Math.Abs(p.X - from.X) < 6) return; carried = true; heldX = Math.Clamp(p.X - grip, Lead, ActualWidth - held.Wide); double mid = heldX + held.Wide / 2; int i = at.FindIndex(a => a.c == held); if (i < 0) return; int to = i > 0 && mid < at[i - 1].x + at[i - 1].c.Wide / 2 ? i - 1 : i < at.Count - 1 && mid > at[i + 1].x + at[i + 1].c.Wide / 2 ? i + 1 : i; if (to != i) { int a = C.List.IndexOf(held), b = C.List.IndexOf(at[to].c); C.List.RemoveAt(a); C.List.Insert(b, held); C.Save(); Moved?.Invoke(); } InvalidateVisual(); return;
        }
        int n = EdgeAt(p.X), o = n >= 0 ? -3 : At(p.X); Cursor = n >= 0 ? Cursors.SizeWE : Cursors.Arrow; if (n != edge || o != over) { edge = n; over = o; InvalidateVisual(); }
    }
    protected override void OnMouseLeave(MouseEventArgs e) { if (IsMouseCaptured) return; edge = -1; over = -2; InvalidateVisual(); }
    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        e.Handled = true; from = e.GetPosition(this); var at = C.For(ActualWidth, Lead); edge = EdgeAt(from.X); held = null; carried = false; if (edge >= 0) { /* twice: as wide as it was made */ if (e.ClickCount == 2) { foreach (var i in new[] { edge - 1, edge }) if (i >= 0) at[i].c.Wide = Columns.Known.First(k => k.key == at[i].c.Key).wide; C.Save(); Moved?.Invoke(); InvalidateVisual(); return; } left = edge > 0 ? at[edge - 1].c.Wide : 0; right = at[edge].c.Wide; CaptureMouse(); return; } int n = At(from.X); if (n >= 0) { held = at[n].c; grip = from.X - at[n].x; } CaptureMouse();
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; bool was = IsMouseCaptured; ReleaseMouseCapture(); if (was && edge < 0 && !carried) Sort?.Invoke(held?.Key ?? "name"); held = null; carried = false; edge = -1; InvalidateVisual(); }
    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) { e.Handled = true; Menu?.Invoke(); }
}

/// <summary>How much lies in a folder. Counted by one thread that gives way to everything else, and remembered while Onyx runs.</summary>
public static class Weight
{
    sealed record Known(long Bytes, long When, long At); static readonly ConcurrentDictionary<string, Known> known = new(StringComparer.OrdinalIgnoreCase); static readonly List<(object who, Thing t, Action<Thing, long> tell)> wishes = new(); static Thread? hand; static volatile object? now; static volatile bool drop;
    public static bool On => Kept.Get("foldersize", "1") == "1";
    /// <summary>What is known of it, or -1. An old number is better than none while it is counted anew.</summary>
    public static long Of(Thing t) => known.TryGetValue(t.Path, out var k) ? k.Bytes : -1;
    static bool Fresh(Thing t) => known.TryGetValue(t.Path, out var k) && k.When == t.When.Ticks && Environment.TickCount64 - k.At < 120_000;
    public static void Ask(IEnumerable<Thing> l, object who, Action<Thing, long> tell)
    {
        lock (wishes) { wishes.RemoveAll(w => w.who == who); if (now == who) drop = true; foreach (var t in l) if (!Fresh(t)) wishes.Add((who, t, tell)); if (wishes.Count == 0) return; if (hand == null) { hand = new Thread(Count) { IsBackground = true, Name = "weight", Priority = ThreadPriority.Lowest }; hand.Start(); } }
    }
    public static void Forget(object who) { lock (wishes) { wishes.RemoveAll(w => w.who == who); if (now == who) drop = true; } }
    [DllImport("kernel32")] static extern IntPtr GetCurrentThread(); [DllImport("kernel32")] static extern bool SetThreadPriority(IntPtr t, int p);
    static void Count()
    {
        /* Windows' own way to say: read the disc only when nobody else wants to */ SetThreadPriority(GetCurrentThread(), 0x10000); while (true)
        {
            (object who, Thing t, Action<Thing, long> tell) w; lock (wishes) { if (wishes.Count == 0) { hand = null; now = null; return; } w = wishes[0]; wishes.RemoveAt(0); now = w.who; drop = false; }
            long n = 0; int seen = 0; bool cut = false; try
            {
                var all = new FileSystemEnumerable<long>(w.t.Path, (ref FileSystemEntry e) => e.Length, new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0, BufferSize = 65536 }) { ShouldIncludePredicate = (ref FileSystemEntry e) => !e.IsDirectory, ShouldRecursePredicate = (ref FileSystemEntry e) => (e.Attributes & FileAttributes.ReparsePoint) == 0 && !drop };
                foreach (var b in all) { n += b; if ((++seen & 255) == 0 && drop) { cut = true; break; } }
            }
            catch (Exception) { cut = true; } if (cut || drop) continue; known[w.t.Path] = new(n, w.t.When.Ticks, Environment.TickCount64); w.tell(w.t, n);
        }
    }
}

public sealed partial class Browser
{
    readonly ColumnBar head_ = new(); /** as high as a line of the list is */ double Line { get => files.Line; set => files.Line = value; } static double LineKept => double.TryParse(Kept.Get("rowhigh"), out var h) ? Math.Clamp(h, Low, Tall) : 40; const double Low = 30, Tall = 76, From = 90, Till = 460;
    static double LineOf(double slider) => Math.Round(Low * Math.Pow(Tall / Low, Math.Log(Math.Clamp(slider, From, Till) / From) / Math.Log(Till / From))); static double SliderOf(double line) => From * Math.Pow(Till / From, Math.Log(Math.Clamp(line, Low, Tall) / Low) / Math.Log(Tall / Low));
    void Listed()
    {
        files.Columns = Columns.Mine; Line = LineKept; head_.Order = () => (by, down); head_.Sort = Sort; head_.Menu = () => { var m = new MenuModel(); m.Lines.AddRange(ColumnLines()); Under(cols, m); }; head_.Moved = () => { foreach (Window w in Application.Current.Windows) if (w is Browser b) { b.head_.InvalidateVisual(); foreach (var t in b.files.Alive) if (t.T.Row) t.InvalidateVisual(); } }; cols.Children.Add(head_);
    }
    List<Entry> ColumnLines() { var l = Columns.Known.Select(k => new Entry { Text = k.name, Checked = Columns.Mine.Has(k.key), Do = () => { Columns.Mine.Turn(k.key); head_.Moved!(); Weigh(); } }).ToList(); l.Add(Entry.Gap); l.Add(new() { Text = Say.T("Aplankų dydžiai"), Checked = Weight.On, Do = () => { Kept.Set("foldersize", Weight.On ? "0" : "1"); foreach (var t in whole) if (t.Folder) t.Inside = -1; Weigh(); Show_(true); } }); return l; }
    void Heads() { head_.Lead = Columns.Lead(Line); head_.InvalidateVisual(); }
    int weighed;
    /// <summary>The folders of a list are weighed one after another; sorted by size they take their places once all are known.</summary>
    void Weigh()
    {
        int mine = ++weighed; Weight.Forget(this); if (!files.List || !Weight.On || !Columns.Mine.Has("size") || !Real || find.Text != "") return; var l = files.All.Where(t => t.Folder).ToList(); if (l.Count == 0) return; var path = now.Path; System.Threading.Tasks.Task.Run(() => path.StartsWith(@"\\") || Discs.Loose(path)).ContinueWith(q => Dispatcher.BeginInvoke(() =>
        {
            if (mine != weighed || q.Result) return; int left = 0; foreach (var t in l) { long k = Weight.Of(t); if (k >= 0 && t.Inside != k) { t.Inside = k; files.Of(t)?.InvalidateVisual(); } } bool moves = by == "size"; if (moves) Shares(); Weight.Ask(l, this, (t, n) => Dispatcher.BeginInvoke(() => { if (mine != weighed) return; t.Inside = n; files.Of(t)?.InvalidateVisual(); left++; if (moves) { settle.Stop(); settle.Start(); } }));
        }));
    }
    readonly System.Windows.Threading.DispatcherTimer settle = new() { Interval = TimeSpan.FromMilliseconds(700) };
    /// <summary>How large each is beside the largest one here: shown as a line under the size while they are sorted by it.</summary>
    void Shares() { bool on = files.List && by == "size"; double most = 1; if (on) foreach (var t in files.All) most = Math.Max(most, t.Weight); foreach (var t in files.All) { double p = on && t.Weight > 0 ? t.Weight / most : 0; if (Math.Abs(p - t.Part) > .001) { t.Part = p; files.Of(t)?.InvalidateVisual(); } } }

    /* ---- parts of a list ---- */
    static bool Parts => Kept.Get("groups", "1") == "1";
    static readonly long[] steps = [1L << 30, 100L << 20, 10L << 20, 1L << 20]; static readonly string[] stepNames = [$"> {Shell.Size(steps[0])}", $"{Shell.Size(steps[1])} – {Shell.Size(steps[0])}", $"{Shell.Size(steps[2])} – {Shell.Size(steps[1])}", $"{Shell.Size(steps[3])} – {Shell.Size(steps[2])}", $"< {Shell.Size(steps[3])}"];
    static string StepOf(long b) { int i = Array.FindIndex(steps, s => b >= s); return stepNames[i < 0 ? 4 : i]; }
    string? PartOf(Thing t) => t.Folder ? Say.T("Aplankai") : by switch { "date" => Age(t.When), "made" => Age(t.Made), "type" => t.Sort.Name, "size" => StepOf(t.Size), _ => null };
}
