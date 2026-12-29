using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Windows.UI.Composition;
using DragDropEffects = System.Windows.DragDropEffects;
using F = System.Windows.Forms;
using K = System.Windows.Forms.Keys;
using V2 = System.Numerics.Vector2;
using ContainerVisual = Windows.UI.Composition.ContainerVisual;

namespace Onyx;

/// <summary>The desktop's own files in our dress: a clear pane over the wallpaper, where Windows' icons would lie. Windows' own icons are only hidden, and come back when we go.</summary>
public sealed partial class Board : F.Control
{
    /* ---- the pane in Windows' desktop ---- */
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowW(string? c, string? n);
    [DllImport("user32")] static extern bool ShowWindowAsync(IntPtr h, int how);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32")] static extern bool GetClientRect(IntPtr h, out RECT r); public static bool Client(IntPtr h, out RECT r) => GetClientRect(h, out r);
    [DllImport("user32")] static extern bool ScreenToClient(IntPtr h, ref POINT p);
    delegate bool Each(IntPtr h, IntPtr l); [DllImport("user32")] static extern bool EnumWindows(Each f, IntPtr l);
    [DllImport("user32")] static extern IntPtr SetFocus(IntPtr h); static Board? now; static IntPtr nest, icons; static DispatcherTimer? care; static bool wanted; static RECT size; static MonitorSpan span = new() { All = [], Scale = 1 }; static int ticks; static string? noted;
    struct MonitorSpan { /** every screen, the main one first */ public Display[] All; /** of the main one: all our units are its units */ public double Scale; /** where the corner of the whole desktop lies: it moves when a screen is set to the left or above, and Windows' own window follows later */ public POINT Corner; public bool Same(MonitorSpan o) => Scale == o.Scale && Corner.X == o.Corner.X && Corner.Y == o.Corner.Y && All.SequenceEqual(o.All); }
    /* whoever has told Windows to hide the icons of the desktop finds them hidden here too, and Windows' own are not brought out by us */
    static bool Hides { get { try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced"); return k?.GetValue("HideIcons") is 1; } catch { return false; } } }
    static void Return() { if (icons == IntPtr.Zero || !IsWindow(icons)) return; if (!Hides) ShowWindowAsync(icons, 8); Veil.Icons(icons, false); }
    /* the same trouble every two seconds is written down once */
    static void Note(Exception x) { if (x.Message == noted) return; noted = x.Message; App.Note(x); }
    public static bool On { get => wanted; set { wanted = value; if (value) Begin(); else End(); } }
    public static void Begin()
    {
        wanted = true; if (care == null) { care = new() { Interval = TimeSpan.FromSeconds(2) }; care.Tick += (_, _) => Care(); Application.Current.Exit += (_, _) => End(); AppDomain.CurrentDomain.ProcessExit += (_, _) => Return(); Microsoft.Win32.SystemEvents.SessionSwitch += (_, e) => { if (e.Reason is Microsoft.Win32.SessionSwitchReason.SessionUnlock or Microsoft.Win32.SessionSwitchReason.ConsoleConnect or Microsoft.Win32.SessionSwitchReason.RemoteConnect) Application.Current?.Dispatcher.BeginInvoke(() => { refused = 0; if (wanted && now == null) Begin(); }); }; Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, _) => { Displays.Forget(); Application.Current?.Dispatcher.BeginInvoke(Care, DispatcherPriority.Background); }; } care.Start(); Care();
    }
    /// <summary>From our settings: size=0..2, icons=0|1.</summary>
    public static void Told(string s) { var p = s.Split('='); /* switches of the explorer, turned in the settings: they hold also while the desktop is Windows' own */ if (p.Length == 2 && p[0] is "jobs" or "foldersize" or "groups" or "typejump" or "keeptabs" or "recent" or "manynames" or "packs" or "ready" or "undo" or "pages" or "seekindex" or "clouds" or "phones") { Kept.Set(p[0], p[1] == "1" ? "1" : "0"); if (p[0] == "clouds") Kept.Beside(); if (p[0] == "phones") _ = Discs.Look().ContinueWith(_ => System.Windows.Application.Current?.Dispatcher.BeginInvoke(Kept.Beside)); return; } if (now == null || p.Length != 2 || !int.TryParse(p[1], out var n)) return; if (p[0] == "size") now.Size_(Math.Clamp(n, 0, 2)); if (p[0] == "icons") new Mine(now).Icons = n == 1; }
    public static void End() { care?.Stop(); Return(); now?.Dispose(); now = null; icons = nest = IntPtr.Zero; }
    /// <summary>Windows' desktop can be made anew (Explorer starts again, a screen is changed): then we lie down on the new one.</summary>
    static void Care()
    {
        if (!wanted) return; try
        {
            if (now != null && (now.IsDisposed || !now.IsHandleCreated || !IsWindow(nest) || !Glow.Alive)) { try { now.Dispose(); } catch (Exception x) { App.Note(x); } now = null; if (!Glow.Alive) Glow.Lost(); }
            if (now != null) Anew(); if (now != null && ++ticks % 5 == 0) { /* the desktop itself can move, into a cloud for one */ if (!now.places.SequenceEqual(Places())) { now.Dispose(); now = null; } else if (ticks % 15 == 0) now.Follow(); }
            var (n, i) = Find(); if (n == IntPtr.Zero || i == IntPtr.Zero) return; var s = Span(n); /* for a moment there may be no screen at all: it is asleep, or its cable is out */ if (s.All[0].Free.R - s.All[0].Free.L < 200) return; GetClientRect(n, out var r); if (r.R - r.L < 300) return;
            if (now == null) { nest = n; icons = i; size = r; span = s; var from = Import(i); now = new Board(null, n, r.R - r.L, r.B - r.T) { first = from }; now.Room(); Native.SetWindowPos(now.Handle, IntPtr.Zero, 0, 0, 0, 0, 0x53); _ = now.Prove(); }
            else if (r.R != size.R || r.B != size.B || !s.Same(span)) { size = r; span = s; Native.SetWindowPos(now.Handle, IntPtr.Zero, 0, 0, r.R - r.L, r.B - r.T, 0x10); now.Moved(); }
            if (now.proven && IsWindowVisible(icons)) { /* marked, so that the guard brings them back if we fall */ Veil.Icons(icons, true); ShowWindowAsync(icons, 0); }
        }
        catch (Exception x) { Note(x); }
    }
    /// <summary>Hidden files or endings were turned on or off: the files are read again.</summary>
    public static void Anew() { if (now is { IsDisposed: false, IsHandleCreated: true } b && b.stamp != Ends.Stamp) _ = b.Read(true); } string stamp = Ends.Stamp;
    static (IntPtr, IntPtr) Find() { var p = FindWindowW("Progman", null); var v = Native.FindWindowEx(p, IntPtr.Zero, "SHELLDLL_DefView", null); if (v == IntPtr.Zero) EnumWindows((h, _) => { var q = Native.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null); if (q == IntPtr.Zero) return true; v = q; p = h; return false; }, IntPtr.Zero); return v == IntPtr.Zero ? default : (p, Native.FindWindowEx(v, IntPtr.Zero, "SysListView32", null)); }
    static MonitorSpan Span(IntPtr n) { var l = Displays.All(); var at = new POINT(); ScreenToClient(n, ref at); return new() { All = l, Scale = l[0].Scale, Corner = new() { X = -at.X, Y = -at.Y } }; }
    /// <summary>A screen came, went, or is another one now: what lay on it follows.</summary>
    void Moved() { var (was, by) = (wide, bands); bands = Px; borrowed.Clear(); Room(); Lay(); if (by != Px || was != wide) All_Anew(); } double bands;
    bool proven; static int refused; static bool first_;
    /// <summary>Windows' icons go only when ours have been seen: a dot of four points is looked for in the desktop the way the compositor shows it.</summary>
    async Task Prove()
    {
        try
        {
            await Read(true); var dot = Glow.Comp.CreateSpriteVisual(); dot.Size = new(4, 4); /* in the corner of the main screen: the corner of all of them together may lie on none */ int dx = (int)(rooms[0].Area.X * Px) + 2, dy = (int)(rooms[0].Area.Y * Px) + 2; dot.Offset = new(dx, dy, 0); dot.Brush = Glow.Comp.CreateColorBrush(Windows.UI.Color.FromArgb(255, 37, 211, 144)); root.Children.InsertAtTop(dot); bool seen = false;
            for (int i = 0; i < 5 && !seen && !IsDisposed; i++) { await Task.Delay(260 + i * 300); if (IsDisposed) return; using var b = Probe.Seen(nest); var c = b.GetPixel(dx + 2, dy + 2); seen = Math.Abs(c.R - 37) < 9 && Math.Abs(c.G - 211) < 9 && Math.Abs(c.B - 144) < 9; } if (IsDisposed) return; root.Children.Remove(dot);
            if (!seen) throw new InvalidOperationException("our desktop is not shown by Windows"); refused = 0; proven = true; if (!first_) { first_ = true; App.Line($"desktop shown {(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds:0.0} s after our start"); } Veil.Icons(icons, true); ShowWindowAsync(icons, 0); if (shown) Glow.Fade(all, 1, 420, 0);
        }
        catch (Exception x) { Note(x); /* Windows' own icons come back, and we try again: soon, later, and when the screen is unlocked */ refused++; if (now == this) End(); if (wanted) { await Task.Delay(refused < 4 ? 4000 : refused < 10 ? 30000 : 300000); if (wanted && now == null) Begin(); } }
    }
    protected override F.CreateParams CreateParams { get { var p = base.CreateParams; p.Caption = "Onyx.Board"; p.Parent = above; p.Style = above == IntPtr.Zero ? unchecked((int)0x80000000) : 0x44000000; p.ExStyle = 0x00200000 | (above == IntPtr.Zero ? 0x80 : 0); p.Width = made.Width; p.Height = made.Height; return p; } }
    /* a right click must not reach the desktop under us: it would show Windows' menu too */
    protected override void WndProc(ref F.Message m) { if (m.Msg == 0x7B) return; if (m.Msg == 0x14) { m.Result = 1; return; } if (m.Msg == 0x0F) { ValidateRect(m.HWnd, IntPtr.Zero); return; } base.WndProc(ref m); } [DllImport("user32")] static extern bool ValidateRect(IntPtr h, IntPtr r);
    /// <summary>Where Windows had everything, in its own columns and rows: only for the first time.</summary>
    static Dictionary<string, (int x, int y, int gx, int gy)>? Import(IntPtr list)
    {
        if (Kept.Book("desk.txt").Keys.Count(k => !k.StartsWith("::screen")) > 1) return null; try { var ask = Side.Ask(() => ExplorerPlace.Spots(list)); return ask.Wait(3000) ? ask.Result : null; } catch (Exception x) { App.Note(x); return null; }
    }

    /* ---- what lies on it ---- */
    readonly Surface files = new(); readonly string[] places; readonly List<FileSystemWatcher> eyes = new(); bool following; /** one screen: its free part, how many cells it has, its number, and how much larger things are on it than on the main one */ readonly record struct Room_(Rect Area, int Cols, int Rows, int No, double F); /** the main one first */ Room_[] rooms = [new(new Rect(0, 0, 800, 600), 1, 1, 0, 1)]; /** columns of the screen with number 1 are counted from 1000, of the next from 2000. A screen keeps its number for good, by its name */ const int Far = 1000; /** where those lie for now whose screen is not here */ readonly Dictionary<string, (int, int)> borrowed = new(StringComparer.OrdinalIgnoreCase); /** those that lie elsewhere only for now: the grid or the screen they were laid on is not there */ readonly HashSet<string> lost = new(StringComparer.OrdinalIgnoreCase); int count, over; double air = 10; readonly DispatcherTimer changed = new() { Interval = TimeSpan.FromMilliseconds(220) }; Dictionary<string, (int x, int y, int gx, int gy)>? first; readonly Dictionary<Thing, (int c, int r)> cell = new(); double wide, tall; const double Rim = 14; Thing? focus; string? fresh; readonly Dictionary<string, (int, int)> coming = new(StringComparer.OrdinalIgnoreCase); double z = Zoom(); static double Zoom() => Kept.Get("desksize", "1") switch { "0" => .68, "2" => 1.14, _ => .82 };
    static string[] Places() => new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) }.Where(p => p != "").Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); string Home => places[0]; readonly bool test; const string Pc = "::pc"; readonly IntPtr above; readonly System.Drawing.Size made; readonly Dispatcher ui = Dispatcher.CurrentDispatcher; readonly double k; double Px => On_.Scale; bool shown = Kept.Get("deskicons", Hides ? "0" : "1") != "0";
    public Board(string? pretend, IntPtr above, int w, int h, double k = 1.75)
    {
        this.above = above; this.k = k; made = new(w, h); test = pretend != null; places = test ? [pretend!] : Places(); SetStyle(F.ControlStyles.UserMouse | F.ControlStyles.Selectable | F.ControlStyles.Opaque | F.ControlStyles.UserPaint | F.ControlStyles.AllPaintingInWmPaint | F.ControlStyles.StandardClick | F.ControlStyles.StandardDoubleClick, true); AllowDrop = true; Theme.Changed += Again;
        files.Seen = () => new Rect(0, 0, 20000, 20000); files.Place = Box; /* on every screen a tile is drawn in the units of that screen */ files.Scale = t => Of(cell.GetValueOrDefault(t).c).F; files.Born = Born; files.Gone = Gone; CreateHandle(); Light(); if (test) Room(); changed.Tick += (_, _) => { changed.Stop(); _ = Read(false); };
        Follow();
    }
    /// <summary>Hears what happens in the folders of the desktop. One that is not there just now (a server that is away) is asked for again later.</summary>
    async void Follow()
    {
        if (following || IsDisposed) return; following = true; int hits = 0; /* a file that is being written all the time must not put the others off: one look after a pause, not a pause after the last word */
        void Hit() { if (System.Threading.Interlocked.Exchange(ref hits, 1) == 0) ui.BeginInvoke(() => { hits = 0; if (!IsDisposed && !changed.IsEnabled) changed.Start(); }); } bool new_ = false;
        foreach (var p in places.Where(p => !eyes.Any(e => e.Path == p)).ToArray())
        {
            var eye = await Task.Run(() => { FileSystemWatcher? w = null; try { w = new FileSystemWatcher(p) { InternalBufferSize = 32768, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.LastWrite | NotifyFilters.Size }; w.Created += (_, _) => Hit(); w.Deleted += (_, _) => Hit(); w.Changed += (_, _) => Hit(); w.Renamed += (_, e) => { ui.BeginInvoke(() => Renamed(e.OldFullPath, e.FullPath)); Hit(); }; w.Error += (_, _) => ui.BeginInvoke(() => { if (IsDisposed) return; eyes.Remove(w); w.Dispose(); Follow(); }); w.EnableRaisingEvents = true; return w; } catch (Exception x) { Note(x); w?.Dispose(); return null; } });
            if (IsDisposed) { eye?.Dispose(); return; } if (eye != null) { eyes.Add(eye); new_ = true; }
        }
        following = false; if (new_ && begun) _ = Read(false);
    }

    /* ---- shown by the compositor: each tile is painted once, and only again when it looks different ---- */
    new sealed class Show { public SpriteVisual V = null!; public Glow.Sheet S = null!; public V2 At; } readonly Dictionary<Tile, Show> shows = new(); readonly HashSet<Tile> stale = new(); bool painting; ContainerVisual root = null!, all = null!, hand = null!; SpriteVisual lasso = null!; Glow.Sheet band = null!; Windows.UI.Composition.Desktop.DesktopWindowTarget? target_; const double Skirt = 15;
    void Light()
    {
        Glow.Ready(); var c = Glow.Comp; root = c.CreateContainerVisual(); all = c.CreateContainerVisual(); hand = c.CreateContainerVisual(); root.Children.InsertAtTop(all); root.Children.InsertAtTop(hand); all.RelativeSizeAdjustment = V2.One; all.Opacity = shown && test ? 1 : 0; band = new(); lasso = c.CreateSpriteVisual(); lasso.IsVisible = false; root.Children.InsertAtTop(lasso); Band(); target_ = Glow.Target(Handle, root);
    }
    void Band()
    {
        double s = Px; var v = new DrawingVisual(); using (var d = v.RenderOpen()) d.DrawRoundedRectangle(Look.Of(Color.FromArgb(0x26, Look.Accent.R, Look.Accent.G, Look.Accent.B)), new Pen(Look.Of(Look.Accent), 1), new Rect(.5, .5, 31, 31), 8, 8); int n = (int)Math.Ceiling(32 * s); var b = new RenderTargetBitmap(n, n, 96 * s, 96 * s, PixelFormats.Pbgra32); b.Render(v); band.Put(b); var nine = Glow.Comp.CreateNineGridBrush(); nine.Source = band.Brush; nine.SetInsets((float)(10 * s)); lasso.Brush = nine;
    }
    new BitmapSource Paint(Tile v) { double s = Sc(v.T); var r = new Rect(Skirt, Skirt, v.Width, v.Height); v.Measure(r.Size); v.Arrange(r); var b = new RenderTargetBitmap((int)Math.Ceiling((v.Width + Skirt * 2) * s), (int)Math.Ceiling((v.Height + Skirt * 2) * s), 96 * s, 96 * s, PixelFormats.Pbgra32); b.Render(v); return b; }
    void Stale(Tile v) { if (!shows.ContainsKey(v)) return; stale.Add(v); if (painting) return; painting = true; ui.BeginInvoke(() => { painting = false; if (IsDisposed) return; var l = stale.ToArray(); stale.Clear(); foreach (var t in l) if (shows.TryGetValue(t, out var s)) Draw(t, s); }, DispatcherPriority.Render); }
    void Draw(Tile t, Show s) { try { var b = Paint(t); s.S.Put(b); s.V.Size = new(b.PixelWidth, b.PixelHeight); s.V.CenterPoint = new(b.PixelWidth / 2f, b.PixelHeight * .4f, 0); } catch (Exception x) when (x is COMException or InvalidOperationException) { App.Note(x); } }
    V2 Spot(Thing t) { double s = Px, k = Skirt * Sc(t); return new((float)Math.Round(t.Box.X * s - k), (float)Math.Round(t.Box.Y * s - k)); } static bool Dress(Tile v, double s) { if (VisualTreeHelper.GetDpi(v).DpiScaleX == s) return false; VisualTreeHelper.SetRootDpi(v, new DpiScale(s, s)); return true; }
    void Born(Tile v) { Dress(v, Sc(v.T)); v.Stale = Stale; var s = new Show { S = new(), V = Glow.Comp.CreateSpriteVisual() }; s.V.Brush = s.S.Brush; shows[v] = s; Draw(v, s); s.At = Spot(v.T); s.V.Offset = new(s.At, 0); all.Children.InsertAtTop(s.V); if (begun) { Glow.Fade(s.V, 1, 260, 0); s.V.Scale = new(.86f, .86f, 1); Glow.Grow(s.V, 1, 320); } }
    async void Gone(Tile v) { v.Stale = null; stale.Remove(v); if (hover == v) hover = null; if (target == v) target = null; if (!shows.Remove(v, out var s)) return; Glow.Fade(s.V, 0, 180); Glow.Grow(s.V, .86f, 180); await Task.Delay(220); if (IsDisposed) return; all.Children.Remove(s.V); s.V.Dispose(); s.S.Dispose(); }
    void Glide(Dictionary<Thing, V2>? from = null, bool anew = false) { foreach (var (t, s) in shows) { var to = Spot(t.T); /* on a screen of another scale it is drawn anew */ if (Dress(t, Sc(t.T)) || anew) Draw(t, s); if (to == s.At && from?.ContainsKey(t.T) != true) continue; Glow.Slide(s.V, to, from != null && from.TryGetValue(t.T, out var f) ? f : null); s.At = to; } }
    void All_Anew() { Band(); Glide(null, true); }
    /// <summary>Under the hand a tile comes a little nearer.</summary>
    void Rise(Tile? v, bool up) { if (v != null && shows.TryGetValue(v, out var s)) Glow.Grow(s.V, up ? 1.055f : 1); }
    void See(Thing t, float o) { if (files.Of(t) is { } v && shows.TryGetValue(v, out var s)) Glow.Fade(s.V, o, 160); }
    protected override void Dispose(bool on) { if (on && !IsDisposed) { Rest(); try { target_?.Dispose(); foreach (var s in shows.Values) s.S.Dispose(); shows.Clear(); band?.Dispose(); } catch { } } base.Dispose(on); }

    void Rest() { Theme.Changed -= Again; foreach (var e in eyes) e.Dispose(); eyes.Clear(); changed.Stop(); }
    void Again() { Band(); foreach (var t in files.Alive) t.InvalidateVisual(); }
    void Room()
    {
        var on = On_; double s = on.Scale; var nos = Numbers(on.All); var areas = on.All.Select(d => new Rect((d.Free.L - on.Corner.X) / s, (d.Free.T - on.Corner.Y) / s, (d.Free.R - d.Free.L) / s, (d.Free.B - d.Free.T) / s)).ToArray();
        /* when there are more files than cells they move closer together, until everything has a place of its own */
        double by = z; air = 10; for (int i = 0; ; i++) { wide = Math.Round(28 + 68 * by); tall = Math.Round(62 * by) + Tile.Under; rooms = areas.Select((a, n) => { double f = on.All[n].Scale / s; return new Room_(a, Math.Max(1, (int)((a.Width / f - Rim * 2 + air) / (wide + air))), Math.Max(1, (int)((a.Height / f - Rim * 2 + air) / (tall + air))), nos[n], f); }).ToArray(); if (i == 6 || rooms.Sum(q => q.Cols * q.Rows) >= count) break; by = Math.Max(.46, by * .9); air = Math.Max(2, air - 1.6); }
    }
    MonitorSpan On_ => !test ? span : tried ?? new() { All = [new(default, new RECT { R = made.Width, B = made.Height }, k, "")], Scale = k }; /** made-up screens, for a test */ MonitorSpan? tried;
    internal void Try(Display[] l) { bool first = tried == null; tried = new() { All = l, Scale = l[0].Scale, Corner = new() { X = l.Min(d => d.Whole.L), Y = l.Min(d => d.Whole.T) } }; if (first) { bands = Px; Room(); } else Moved(); }
    /// <summary>The number of every screen. One that was here before has its old one; one that is new has the next. When none of the known ones is here, the main one stands for the first that is missing: a new screen in place of the old.</summary>
    static int[] Numbers(Display[] l)
    {
        const string Key = "::screen"; var b = Kept.Book("desk.txt"); var had = new Dictionary<int, string>(); foreach (var (key, v) in b) if (key.StartsWith(Key) && int.TryParse(key[Key.Length..], out var n)) had[n] = v; var o = l.Select(_ => -1).ToArray(); bool Free(int n) => !o.Contains(n);
        void Give(Func<Display, string, bool> same) { for (int i = 0; i < l.Length; i++) if (o[i] < 0) foreach (var (n, v) in had.OrderBy(p => p.Key)) if (Free(n) && same(l[i], v)) { o[i] = n; break; } }
        /* a number belongs to the screen that is named first; the others after it have stood for it once */ Give((d, v) => v.Split(';')[0] == d.Id); Give((d, v) => v.Split(';').Contains(d.Id)); /* the same sort at another socket, when its own is not here */ Give((d, v) => v.Split('#')[0] == d.Sort && !l.Any(x => v.Split(';')[0] == x.Id)); if (o.All(n => n < 0)) o[0] = had.Count == 0 ? 0 : had.Keys.Min(); bool other = false;
        for (int i = 0; i < l.Length; i++) { if (o[i] < 0) { int n = 0; while (!Free(n) || had.ContainsKey(n)) n++; o[i] = n; } var v = had.GetValueOrDefault(o[i]); if (l[i].Id != "" && (v == null || !v.Split(';').Contains(l[i].Id))) { b[Key + o[i]] = v == null ? l[i].Id : string.Join(";", v.Split(';').Take(7).Append(l[i].Id)); other = true; } } /* a book with nothing else in it would mean that all has its place already */ if (other && b.Keys.Any(k => !k.StartsWith(Key))) Kept.Write("desk.txt"); return o;
    }
    int Index(int no) { for (int i = 0; i < rooms.Length; i++) if (rooms[i].No == no) return i; return -1; } Room_ Of(int c) => rooms[Math.Max(0, Index(c / Far))]; /// <summary>How large things are on the screen a file lies on.</summary>
    double Sc(Thing t) => Px * Of(cell.GetValueOrDefault(t).c).F;
    Rect At(int c, int r) { var q = Of(c); var a = q.Area; double f = q.F; int on = r / 100; return new(a.X + (Rim + c % Far * (wide + air) + on * 11) * f, a.Y + (Rim + r % 100 * (tall + air) + on * 9) * f, wide * f, tall * f); }
    Rect Box(Thing t) { var (c, r) = cell.GetValueOrDefault(t); return At(c, r); }
    int ScreenAt(Point p) { int m = 0; double near = double.MaxValue; for (int i = 0; i < rooms.Length; i++) { var a = rooms[i].Area; double x = Math.Max(0, Math.Max(a.X - p.X, p.X - a.Right)), y = Math.Max(0, Math.Max(a.Y - p.Y, p.Y - a.Bottom)), d = x * x + y * y; if (d < near) { near = d; m = i; } } return m; }
    (int c, int r) CellAt(Point p) { var q = rooms[ScreenAt(p)]; return (q.No * Far + Math.Clamp((int)Math.Floor(((p.X - q.Area.X) / q.F - Rim + air / 2) / (wide + air)), 0, q.Cols - 1), Math.Clamp((int)Math.Floor(((p.Y - q.Area.Y) / q.F - Rim + air / 2) / (tall + air)), 0, q.Rows - 1)); }
    static (int, int)? Known(string path) => Kept.Book("desk.txt").TryGetValue(path, out var v) && v.Split(',') is { Length: 2 } a && int.TryParse(a[0], out var c) && int.TryParse(a[1], out var r) ? (c, r) : null; static string Grid(int m) => m == 0 ? "::grid" : "::grid" + m;
    /// <summary>In a finer or coarser grid what lay by the right or the lower edge stays by it.</summary>
    (int c, int r)? Wish(string path) { if (Known(path) is not { } k) return null; int m = k.Item1 / Far, c = k.Item1 % Far, r = k.Item2; if (Index(m) is < 0 and var i_) return k; else i_ = Index(m); var q = rooms[i_]; var (gc, gr) = Known(Grid(m)) ?? (Math.Max(1, (int)((q.Area.Width / q.F - 18) / 102)), Math.Max(1, (int)((q.Area.Height / q.F - 18) / 114))); return (m * Far + Math.Max(0, c * 2 >= gc ? q.Cols - (gc - c) : c), Math.Max(0, r * 2 >= gr && c * 2 >= gc ? q.Rows - (gr - r) : r)); }
    /* all of them at once: the grid they are counted in is written with them */
    void Learn()
    {
        var b = Kept.Book("desk.txt"); bool same = !rooms.Where(q => Known(Grid(q.No)) != (q.Cols, q.Rows)).Any(); if (!same) foreach (var (path, w) in b.Keys.Where(k => !k.StartsWith("::grid") && !k.StartsWith("::screen")).Select(k => (k, Wish(k))).ToArray()) if (w is { } to) b[path] = $"{to.c},{to.r}";
        foreach (var (t, (c, r)) in cell) if (!lost.Contains(t.Path)) b[t.Path] = $"{c},{r}"; foreach (var q in rooms) b[Grid(q.No)] = $"{q.Cols},{q.Rows}"; Kept.Write("desk.txt");
    }
    void Renamed(string from, string to) { var b = Kept.Book("desk.txt"); if (b.Remove(from, out var v)) { b[to] = v; Kept.Write("desk.txt"); } }
    /// <summary>The free cell nearest to the wished one; without a wish the first free one, down the columns.</summary>
    (int, int) Free(HashSet<(int, int)> taken, (int c, int r)? wish)
    {
        if (wish is { } w) { var q = Of(w.c); int m = q.No; w = (m * Far + Math.Clamp(w.c % Far, 0, q.Cols - 1), Math.Clamp(w.r, 0, q.Rows - 1)); if (!taken.Contains(w)) return w; (int, int)? best = null; double near = 1e9; for (int c = m * Far; c < m * Far + q.Cols; c++) for (int r = 0; r < q.Rows; r++) { if (taken.Contains((c, r))) continue; double d = (c - w.c) * (c - w.c) * 1.1 + (r - w.r) * (r - w.r); if (d < near) { near = d; best = (c, r); } } if (best != null) return best.Value; }
        foreach (var q in rooms) if (Next(taken, q) is { } c) return c;
        /* hundreds more than fit at all: they lie a little beside others, spread over the main screen, so that each can still be reached */ var z0 = rooms[0]; int n = over++; return (z0.No * Far + z0.Cols - 1 - n / z0.Rows % z0.Cols, n % z0.Rows + 100 * (1 + n / (z0.Rows * z0.Cols)));
    }
    static (int, int)? Next(HashSet<(int, int)> taken, Room_ q) { for (int c = q.No * Far; c < q.No * Far + q.Cols; c++) for (int r = 0; r < q.Rows; r++) if (!taken.Contains((c, r))) return (c, r); return null; }
    /// <summary>Every file in its place. What was laid by hand keeps its cell even while a smaller screen has no room for it.</summary>
    void Settle(List<Thing> l)
    {
        over = 0; var taken = new HashSet<(int, int)>(); var made = new List<Thing>(); cell.Clear(); lost.Clear(); void Set(Thing t, (int, int)? wish) { var c = Free(taken, wish); taken.Add(c); cell[t] = c; } bool Fits((int c, int r) w) => Index(w.c / Far) is >= 0 and var i && w.c % Far < rooms[i].Cols && w.r < rooms[i].Rows;
        foreach (var (t, w) in l.Select(t => (t, w: Wish(t.Path))).Where(x => x.w != null).OrderBy(x => Fits(x.w!.Value) ? 0 : 1).ToArray()) { bool here = Fits(w!.Value); Set(t, !here && borrowed.TryGetValue(t.Path, out var lay) ? lay : w); if (cell[t] == w) continue; lost.Add(t.Path); if (!here) borrowed[t.Path] = cell[t]; }
        if (first != null) foreach (var t in l.Where(t => !cell.ContainsKey(t)).ToArray()) if (first.TryGetValue(t.Path, out var f)) { /* on the screen it lay on; what lay at the right edge stays at the right edge */ var q = rooms[ScreenAt(new Point((f.x + f.gx / 2) / Px, (f.y + f.gy / 2) / Px))]; int m = q.No; int c = Math.Max(0, (int)((f.x - q.Area.X * Px) / f.gx)), n = Math.Max(1, (int)(q.Area.Width * Px / f.gx)), r = Math.Max(0, (int)((f.y - q.Area.Y * Px) / f.gy)); Set(t, (m * Far + Math.Clamp(c * 2 > n ? q.Cols - (n - c) : c, 0, q.Cols - 1), r)); made.Add(t); } first = null;
        foreach (var t in l.Where(t => !cell.ContainsKey(t))) { (int, int)? wish = coming.Remove(Path.GetFileName(t.Path), out var w) ? w : begun && Environment.TickCount64 < nearTo ? near : null; Set(t, wish); made.Add(t); } if (made.Count > 0) Learn();
    }
    void Lay() { if (files.All.Count == 0) return; Settle(files.All); files.Lay(); Glide(); }
    static bool Shown(string id, bool other) { try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel"); return k?.GetValue(id) is int v ? v == 0 : other; } catch { return other; } }
    static string Same(Thing t) => t.Path + "|" + t.Name + "|" + t.When.Ticks + "|" + t.Size + "|" + t.Full + "|" + t.Hidden;
    int version; bool begun; async Task Read(bool begin)
    {
        int v = ++version; var had = files.All; var all = await Task.Run(() =>
        {
            var l = new List<Thing>(); if (Shown("{20D04FE0-3AEA-1069-A2D8-08002B30309D}", false) && !test) l.Add(new Thing { Path = Pc, Name = Names.Pc, Folder = true }); if (Shown("{59031a47-3f72-44a7-89c5-5595fe6b30ee}", false) && !test) l.Add(new Thing { Path = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Name = Environment.UserName, Folder = true }); if (Shown("{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}", false) || test && Environment.GetEnvironmentVariable("ONYX_PLACES") != null) l.Add(new Thing { Path = "::net", Name = Names.Of(Names.Clsid("::net"), Say.T("Tinklas")), Folder = true }); if (Shown("{5399E694-6CE5-4D6C-8FCE-1D8870FDCBA0}", false) || test && Environment.GetEnvironmentVariable("ONYX_PLACES") != null) l.Add(new Thing { Path = "::control", Name = Names.Of(Names.Clsid("::control"), Say.T("Valdymo skydas")), Folder = true }); if (test || Shown("{645FF040-5081-101B-9F08-00AA002F954E}", true)) l.Add(new Thing { Path = Bin.Path, Name = Names.Bin, Folder = true, Full = test ? 1 : Bin.Count });
            Ends.Look(); stamp = Ends.Stamp; var unseen = Ends.Unseen; foreach (var p in places) try { l.AddRange(new DirectoryInfo(p).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = unseen }).OrderBy(i => i.Name, StringComparer.CurrentCultureIgnoreCase).Select(Browser.Make)); } catch (Exception x) { /* a folder that does not answer just now: its files stay where they are */ Note(x); l.AddRange(had.Where(t => string.Equals(Path.GetDirectoryName(t.Path), p, StringComparison.OrdinalIgnoreCase))); } return l;
        }); if (v != version || IsDisposed) return;
        var old = files.All.ToDictionary(Same); var list = all.Select(t => old.GetValueOrDefault(Same(t)) ?? t).ToList(); foreach (var t in list) t.Free = true; var keep = files.Chosen.Select(c => c.Path).ToHashSet(); if (!begin && list.Count == files.All.Count && list.All(files.All.ToHashSet().Contains)) return;
        /* a file that was only written anew keeps its tile until the new one has its picture */
        var by = files.All.ToDictionary(t => t.Path); foreach (var t in list) if (t.Pic == null && by.TryGetValue(t.Path, out var was) && was != t) { t.Pic = was.Pic; t.PicSize = was.PicSize; t.Peek = was.Peek; t.Ink = was.Ink; t.Sort = t.Folder ? was.Sort : t.Sort; t.Drawn = was.Drawn; t.Words = was.Words; }
        count = list.Count; double size = wide; Room(); Settle(list); files.Chosen = list.Where(t => keep.Contains(t.Path)).ToHashSet(); files.Swap(list); Glide(null, size != wide && begun); begun = true;
        if (fresh != null && list.FirstOrDefault(t => string.Equals(t.Path, fresh, StringComparison.OrdinalIgnoreCase)) is { } made) { fresh = null; files.Chosen = [made]; focus = made; files.Mark(); _ = ui.BeginInvoke(Rename, DispatcherPriority.Input); }
    }

    /* ---- the hand ---- */
    Tile? hover, target; Point? press; bool pulling; HashSet<Thing> before = new(); static bool Ctrl => ModifierKeys.HasFlag(K.Control); static bool Shift => ModifierKeys.HasFlag(K.Shift); Point Here(System.Drawing.Point p) => new(p.X / Px, p.Y / Px);
    Thing? Hit(Point p) => !shown ? null : files.All.FirstOrDefault(t => Rect.Inflate(t.Box, 4, 4).Contains(p)); void Over(Thing? t) { Tips.Over(t, () => !IsDisposed && press == null && held == null); var n = t == null ? null : files.Of(t); if (n == hover) return; if (hover != null) { hover.Over = false; Rise(hover, false); hover.InvalidateVisual(); } hover = n; if (n != null) { n.Over = true; Rise(n, true); n.InvalidateVisual(); } }
    void Aim(Thing? t) { var n = t == null ? null : files.Of(t); if (n == target) return; if (target != null) { target.Target = false; Rise(target, false); target.InvalidateVisual(); } target = n; if (n != null) { n.Target = true; Rise(n, true); n.InvalidateVisual(); } }
    protected override void OnMouseDown(F.MouseEventArgs e)
    {
        Tips.Stop(); bool here = Focused && Environment.TickCount64 - came > 350 && Renamer.Open == null; SetFocus(Handle); if (e.Button != F.MouseButtons.Left) { slow.Stop(); return; } var p = Here(e.Location); var t = Hit(p); slow.Down(t, here && e.Clicks == 1 && ModifierKeys == K.None && t is { Fixed: false } && files.Chosen.Count == 1 && files.Chosen.Contains(t) && files.Of(t) is { } on && on.OnName(new(p.X - t.Box.X, p.Y - t.Box.Y))); if (e.Clicks == 2) { press = null; if (t != null) Open([t]); return; } press = p; pulling = false; before = Ctrl || Shift ? files.Chosen.ToHashSet() : new();
        if (t == null) { if (!Ctrl && !Shift) files.Chosen.Clear(); } else if (Ctrl || Shift) { if (!files.Chosen.Remove(t)) files.Chosen.Add(t); focus = t; } else { if (!files.Chosen.Contains(t)) { files.Chosen.Clear(); files.Chosen.Add(t); } focus = t; } files.Mark();
    }
    protected override void OnMouseLeave(EventArgs e) => Over(null);
    protected override void OnMouseMove(F.MouseEventArgs e)
    {
        var p = Here(e.Location); if (press is not { } s || e.Button != F.MouseButtons.Left) { Over(Hit(p)); return; } if (!pulling && (p - s).Length < 5) return; var from = Hit(s); if (!pulling && from != null && files.Chosen.Contains(from)) { press = null; Capture = false; Pull(s); return; }
        pulling = true; if (shown) Band(new Rect(s, p));
    }
    void Band(Rect r) { var now = before.ToHashSet(); foreach (var t in files.All) if (r.IntersectsWith(t.Box)) now.Add(t); float x = (float)Px; lasso.Offset = new((float)r.X * x, (float)r.Y * x, 0); lasso.Size = new(Math.Max(20 * x, (float)r.Width * x), Math.Max(20 * x, (float)r.Height * x)); lasso.IsVisible = true; if (now.SetEquals(files.Chosen)) return; files.Chosen = now; files.Mark(); }
    protected override void OnMouseUp(F.MouseEventArgs e)
    {
        if (e.Button == F.MouseButtons.Right) { Native.GetCursorPos(out var q); Right_(Hit(Here(e.Location)), q); return; } if (e.Button != F.MouseButtons.Left) return; lasso.IsVisible = false; if (press is { } s && !pulling && ModifierKeys == K.None && files.Chosen.Count > 1) { files.Chosen.Clear(); if (Hit(s) is { } t) files.Chosen.Add(t); files.Mark(); } slow.Up(press != null && !pulling, () => { if (Focused) Rename(); }); press = null; pulling = false;
    }
    readonly Unhurried slow = new(); long came; protected override void OnGotFocus(EventArgs e) { came = Environment.TickCount64; base.OnGotFocus(e); }
    protected override void OnMouseWheel(F.MouseEventArgs e) { if (Ctrl) Size_(Math.Clamp(int.Parse(Kept.Get("desksize", "1")) + (e.Delta > 0 ? 1 : -1), 0, 2)); }
    void Right_(Thing? t, POINT p) { if (t != null && !files.Chosen.Contains(t)) { files.Chosen.Clear(); files.Chosen.Add(t); focus = t; } if (t == null) files.Chosen.Clear(); files.Mark(); if (Model(t) is not { } m) return; var w = MenuWindow.Show(m, p); if (t != null) return; /* what is pasted or made from this menu lies down where it was opened, on whichever screen */ near = CellAt(Here(PointToClient(new System.Drawing.Point(p.X, p.Y)))); nearTo = long.MaxValue; w.Gone += () => nearTo = Environment.TickCount64 + 6000; } (int, int) near; long nearTo;
    MenuModel? Model(Thing? t)
    {
        var real = files.Chosen.Where(c => !c.Fixed).Select(c => c.Path).ToList(); if (t is { Fixed: true } && !t.Path.StartsWith("::")) return Menus.ForFiles(new Mine(this) { Files = [t.Path], Folders = [t.Path], Folder = Home, Still = true }, x => App.Browse(x)); if (t?.Path == Bin.Path) return Menus.ForBin([], () => _ = Read(false), Handle, null, (long)t.Full); var place = new Mine(this) { Files = t == null ? [] : real, Folder = Home, Folders = files.Chosen.Where(c => c.Folder).Select(c => c.Path).ToHashSet(StringComparer.OrdinalIgnoreCase), Desktop = t == null }; if (t != null && t.Path.StartsWith("::")) { place.Files = [Names.Clsid(t.Path)]; place.Folders = null; place.Title = t.Name; return Menus.ForFiles(place); }
        return t == null ? Menus.ForPlace(place, () => { NewFolder(place); }) : Menus.ForFiles(place, x => App.Browse(x));
    }
    void NewFolder(Place place) { Native.GetCursorPos(out var at); if (Menus.MakeFolder(place, () => _ = Read(false)) is { } f) { fresh = f; coming[Path.GetFileName(f)] = CellAt(Here(PointToClient(new System.Drawing.Point(at.X, at.Y)))); changed.Stop(); changed.Start(); } }
    sealed class Mine(Board b) : Place
    {
        public override Color? InkOf(string f) => b.files.All.FirstOrDefault(t => t.Path == f)?.Ink; /* "This PC" is a page of ours */ public override void Verb(string v) { if (v == "open" && Files.Count == 1 && Files[0] == Names.Clsid(Pc)) App.Browse(""); else base.Verb(v); } public override void Rename() => b.Rename(); public override void Refresh() { foreach (var t in b.files.Chosen) if (t.Folder) { t.Ink = null; t.Sort = Kind.Other; t.Asked = false; } b.files.Look_(); _ = b.Read(false); foreach (var t in b.files.Alive) t.InvalidateVisual(); }
        public override void Size(uint mode, int px) => b.Size_(px >= 96 ? 2 : px >= 48 ? 1 : 0); public override void Sort(string by) => b.Sort(by); public override (uint mode, int px, string by) State => (1, b.z > 1 ? 96 : b.z < .75 ? 32 : 48, "");
        public override bool? Icons { get => b.shown; set { b.shown = value == true; Kept.Set("deskicons", b.shown ? "1" : "0"); b.Over(null); Glow.Fade(b.all, b.shown ? 1 : 0, 260); } }
    }
    void Size_(int n) { Kept.Set("desksize", n.ToString()); z = Zoom(); Room(); foreach (var t in files.All) if (t.Pic != null && t.PicSize < 512 && n == 2) t.Asked = false; Lay(); Glide(null, true); }
    /// <summary>Everything in order again, down the columns from the left: the bin first, then folders, then files.</summary>
    void Sort(string by)
    {
        var l = files.All.OrderBy(t => t.Path == Pc ? 0 : t.Path == Bin.Path ? 1 : t.Folder ? 2 : 3); l = by switch { "date" => l.ThenByDescending(t => t.When), "size" => l.ThenByDescending(t => t.Size), "type" => l.ThenBy(t => Array.IndexOf(Kind.All, t.Sort)).ThenBy(t => Path.GetExtension(t.Path)), _ => l }; var list = l.ThenBy(t => t.Name, Comparer<string>.Create(Shell.Compare)).ToList();
        /* every screen by itself: what lies on one stays on it. What only waits here for its own screen goes back to it all the same */ over = 0; var taken = new HashSet<(int, int)>(); bool Away(Thing t) => Known(t.Path) is { } k && Index(k.Item1 / Far) < 0 && lost.Contains(t.Path); lost.RemoveWhere(p => Known(p) is not { } k || Index(k.Item1 / Far) >= 0); foreach (var t in list) { taken.Add(cell[t] = Next(taken, Of(cell.GetValueOrDefault(t).c)) ?? Free(taken, null)); if (Away(t)) borrowed[t.Path] = cell[t]; } Learn(); files.Lay(); Glide();
    }

    /* ---- carried about ---- */
    List<Thing>? held; Point grip; readonly List<(Thing t, SpriteVisual v)> ghosts = new();
    void Pull(Point at)
    {
        held = files.Chosen.ToList(); grip = at; Over(null); var data = new F.DataObject(); var l = new StringCollection(); l.AddRange(held.Where(t => !t.Fixed).Select(t => t.Path).ToArray()); if (l.Count > 0) data.SetFileDropList(l); else data.SetData("Onyx.Board", "1"); foreach (var t in held) See(t, .3f);
        try { DoDragDrop(data, F.DragDropEffects.Copy | F.DragDropEffects.Move | F.DragDropEffects.Link); } catch (Exception x) { App.Note(x); } foreach (var t in held) See(t, 1); held = null; Aim(null); Ghost(null);
    }
    /// <summary>What is carried goes along with the hand: the same pictures once more, nothing is painted for it.</summary>
    void Ghost(Point? p)
    {
        if (p is not { } at || held == null) { hand.Children.RemoveAll(); foreach (var (_, v) in ghosts) v.Dispose(); ghosts.Clear(); return; }
        if (ghosts.Count == 0) foreach (var t in held) if (files.Of(t) is { } v && shows.TryGetValue(v, out var s)) { var g = Glow.Comp.CreateSpriteVisual(); g.Brush = s.S.Brush; g.Size = s.V.Size; g.Offset = new(s.At, 0); g.Opacity = .88f; hand.Children.InsertAtTop(g); ghosts.Add((t, g)); } hand.Offset = new((float)((at.X - grip.X) * Px), (float)((at.Y - grip.Y) * Px), 0);
    }
    static string[] Carried(F.DragEventArgs e) => e.Data?.GetDataPresent(F.DataFormats.FileDrop) == true && e.Data.GetData(F.DataFormats.FileDrop) is string[] f ? f : [];
    static bool Program(Thing t) => Path.GetExtension(t.Path).ToLowerInvariant() is ".exe" or ".lnk" or ".bat"; Point Here(F.DragEventArgs e) => Here(PointToClient(new System.Drawing.Point(e.X, e.Y)));
    DragDropEffects Wish(F.DragEventArgs e, out Thing? on)
    {
        var t = Hit(Here(e)); if (t != null && held?.Contains(t) == true) t = null; on = null; var f = Carried(e); bool ctrl = (e.KeyState & 8) != 0, shift = (e.KeyState & 4) != 0, copy = e.AllowedEffect.HasFlag(F.DragDropEffects.Copy);
        if (f.Length == 0) { if (held != null) return DragDropEffects.Move; if (e.Data == null || !e.Data.GetDataPresent("FileGroupDescriptorW") && !e.Data.GetDataPresent("UniformResourceLocatorW") && !e.Data.GetDataPresent("UniformResourceLocator")) return DragDropEffects.None; return copy ? DragDropEffects.Copy : (DragDropEffects)(int)(e.AllowedEffect & F.DragDropEffects.Link); }
        if (t != null && (t.Path == Bin.Path || t.Folder && !t.Path.StartsWith("::") || Program(t))) { on = t; if (t.Path == Bin.Path) return e.AllowedEffect.HasFlag(F.DragDropEffects.Move) ? DragDropEffects.Move : DragDropEffects.None; if (!t.Folder) return copy ? DragDropEffects.Copy : DragDropEffects.Link; var w = Browser.Fit(Browser.Wants(f, t.Path, ctrl, shift), (DragDropEffects)(int)e.AllowedEffect); if (w != DragDropEffects.None) return w; on = null; }
        return held != null ? ctrl && copy ? DragDropEffects.Copy : DragDropEffects.Move : Browser.Fit(Browser.Wants(f, Home, ctrl, shift), (DragDropEffects)(int)e.AllowedEffect);
    }
    protected override void OnDragEnter(F.DragEventArgs e) => OnDragOver(e);
    protected override void OnDragOver(F.DragEventArgs e) { e.Effect = (F.DragDropEffects)(int)Wish(e, out var on); Aim(on); Ghost(Here(e)); }
    protected override void OnDragLeave(EventArgs e) { Aim(null); Ghost(null); }
    protected override void OnDragDrop(F.DragEventArgs e)
    {
        var w = Wish(e, out var on); var p = Here(e); var by = new V2(hand.Offset.X, hand.Offset.Y); var from = ghosts.ToDictionary(g => g.t, g => new V2(g.v.Offset.X, g.v.Offset.Y) + by); Aim(null); Ghost(null); var f = Carried(e); e.Effect = (F.DragDropEffects)(int)w;
        if (on != null) { if (w == DragDropEffects.None) return; var to = on.Path; e.Effect = e.AllowedEffect & F.DragDropEffects.Copy; if (to == Bin.Path) Side.Do(() => Carry.Away(f, false, IntPtr.Zero)); else if (on.Folder) Ops.Take(f, to, w == DragDropEffects.Move); else Side.Do(() => Process.Start(new ProcessStartInfo(to, string.Join(" ", f.Select(x => $"\"{x}\""))) { UseShellExecute = true })); return; }
        if (held != null && w != DragDropEffects.Copy) { e.Effect = F.DragDropEffects.None; Put(held, p - grip, from); return; } if (w == DragDropEffects.None) return; var c = CellAt(p);
        if (f.Length > 0) { foreach (var x in f) coming[Path.GetFileName(x)] = c; e.Effect = e.AllowedEffect & F.DragDropEffects.Copy; Ops.Take(f, Home, w == DragDropEffects.Move); return; }
        /* a picture or a link out of a browser: Windows itself knows what to make of it */
        try { if (e.Data is System.Runtime.InteropServices.ComTypes.IDataObject d) e.Effect = (F.DragDropEffects)(int)Shell.Give(Home, d, Handle, w); } catch (Exception x) { App.Note(x); }
    }
    /// <summary>What was carried lies down in the cells under it; whoever lies there already stays, and the newcomer goes beside.</summary>
    void Put(List<Thing> l, Vector by, Dictionary<Thing, V2>? from)
    {
        var taken = cell.Where(c => !l.Contains(c.Key)).Select(c => c.Value).ToHashSet(); foreach (var t in l) { var q = CellAt(new Point(t.Box.X + t.Box.Width / 2 + by.X, t.Box.Y + t.Box.Height / 2 + by.Y)); var c = Free(taken, q); taken.Add(c); cell[t] = c; lost.Remove(t.Path); borrowed.Remove(t.Path); } Learn(); files.Lay(); Glide(from);
    }

    /* ---- what is done with them ---- */
    void Open(List<Thing> l) { var place = new Mine(this) { Files = l.Where(t => !t.Path.StartsWith("::")).Select(t => t.Path).ToList(), Folder = Home }; if (l.Any(t => t.Path == Bin.Path)) App.Browse(Bin.Path); if (l.Any(t => t.Path == Pc)) App.Browse(""); foreach (var t in l) if (t.Path is "::net" or "::control") { Native.AllowSetForegroundWindow(-1); Process.Start(new ProcessStartInfo("explorer.exe", Names.Clsid(t.Path)) { UseShellExecute = true }); } if (place.Files.Count > 0) Menus.OpenAll(place, x => App.Browse(x)); }
    void Rename()
    {
        if (files.Chosen.Count != 1 || files.Chosen.First() is not { } t || t.Fixed || naming != null || files.Of(t) is not { } v) return; void Told(double h) { if (files.Of(t) is { } n) v = n; if (v.Writing == h) return; v.Writing = h; v.InvalidateVisual(); }
        T Own<T>(Func<T> f) { var b = t.Box; double q = Sc(t) / Px; t.Box = new Rect(b.X / q, b.Y / q, b.Width / q, b.Height / q); try { return f(); } finally { t.Box = b; } } System.Drawing.Point Lies(NameField f) { var o = Own(() => f.At(t, v)); double s = Sc(t); var p = PointToScreen(new System.Drawing.Point((int)Math.Round(o.X * s), (int)Math.Round(o.Y * s))); p.X = Math.Max(On_.All.Min(d => d.Whole.L) + 4, p.X); return p; }
        var hold = Own(() => Renamer.Make(t, v, () => { var w = naming; naming = null; Told(0); w?.Close(); if (!IsDisposed) SetFocus(Handle); }, Renamed)); var at = Lies(hold); hold.SizeChanged += (_, _) => { if (naming is not { } w) return; Told(Math.Max(1, hold.ActualHeight)); var p = Lies(hold); if (p != at) Native.SetWindowPos(new System.Windows.Interop.WindowInteropHelper(w).Handle, IntPtr.Zero, (at = p).X, p.Y, 0, 0, 0x15); };
        naming = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight, ResizeMode = ResizeMode.NoResize, Content = hold, WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000, Topmost = true }; naming.Show(); var h = new System.Windows.Interop.WindowInteropHelper(naming).Handle; Native.SetWindowPos(h, IntPtr.Zero, at.X, at.Y, 0, 0, 0x15); if (!test) Native.Front(h); naming.Activate(); Renamer.Ready(t, hold.Box); Told(Math.Max(1, hold.ActualHeight));
    }
    Window? naming;
    /// <summary>What such a wish is about: the known places on the desktop are never part of it.</summary>
    List<string> Meant(string v) => files.Chosen.Where(t => v == "properties" ? !t.Path.StartsWith("::") : !t.Fixed).Select(c => c.Path).ToList();
    void Verb(string v) { var l = Meant(v); if (l.Count == 0) return; if (v == "properties") { InfoWindow.Open(l); return; } bool good = Shift; Side.Do(() => { if (v is "copy" or "cut") Ops.Copy(l, v == "cut"); else if (v == "delete") Carry.Away(l, good, IntPtr.Zero); else Shell.Verb(l, v, IntPtr.Zero); }); }
    string typed = ""; DateTime typedAt;
    protected override void OnKeyDown(F.KeyEventArgs e)
    {
        slow.Stop(); Tips.Stop(); var k = e.KeyCode; bool ctrl = e.Modifiers == K.Control, alt = e.Modifiers == K.Alt; e.Handled = true;
        if (alt && k == K.Enter) Verb("properties"); else if (k == K.Enter) Open(files.Chosen.ToList()); else if (k == K.F2) Rename(); else if (k == K.Delete) Verb("delete"); else if (k == K.F5) _ = Read(true); else if (ctrl && k == K.Z) Side.Do(Carry.Back); else if (k == K.Apps || e.Modifiers == K.Shift && k == K.F10) { var t = focus != null && files.Chosen.Contains(focus) ? focus : files.Chosen.FirstOrDefault(); var b = t?.Box ?? new Rect(rooms[0].Area.X + 30, rooms[0].Area.Y + 30, 0, 0); var q = PointToScreen(new System.Drawing.Point((int)((b.X + b.Width / 2) * Px), (int)((b.Y + b.Height / 3) * Px))); Right_(t, new POINT { X = q.X, Y = q.Y }); } else if (ctrl && k == K.C) Verb("copy"); else if (ctrl && k == K.X) Verb("cut"); else if (ctrl && k == K.V) Side.Do(() => Ops.Paste(Home)); else if (ctrl && k == K.A) { files.Chosen = files.All.ToHashSet(); files.Mark(); } else if (k == K.Escape) { files.Chosen.Clear(); files.Mark(); }
        else if (k is K.Left or K.Right or K.Up or K.Down) Step(k is K.Left ? -1 : k is K.Right ? 1 : 0, k is K.Up ? -1 : k is K.Down ? 1 : 0); else e.Handled = false;
    }
    /// <summary>The first letters of a name lead to it, in every alphabet.</summary>
    protected override void OnKeyPress(F.KeyPressEventArgs e)
    {
        if (char.IsControl(e.KeyChar)) return; if (DateTime.UtcNow - typedAt > TimeSpan.FromSeconds(1)) typed = ""; if (typed == "" && e.KeyChar == ' ') return; typedAt = DateTime.UtcNow; typed += e.KeyChar; e.Handled = true; if (files.All.FirstOrDefault(t => t.Name.StartsWith(typed, StringComparison.CurrentCultureIgnoreCase)) is { } t) Pick(t);
    }
    void Pick(Thing t) { files.Chosen = [t]; focus = t; files.Mark(); }
    void Step(int x, int y) { if (files.All.Count == 0) return; if (focus == null || !cell.ContainsKey(focus)) { Pick(files.All.OrderBy(t => cell[t].c).ThenBy(t => cell[t].r).First()); return; } var a = focus.Box; var next = files.All.Where(t => x != 0 ? (t.Box.X - a.X) * x > 4 : (t.Box.Y - a.Y) * y > 4 && Math.Abs(t.Box.X - a.X) < 4).OrderBy(t => x != 0 ? Math.Abs(t.Box.X - a.X) + Math.Abs(t.Box.Y - a.Y) * 3 : Math.Abs(t.Box.Y - a.Y)).FirstOrDefault(); if (next != null) Pick(next); }

    /* ---- looked at and tried aside, never on the user's desktop ---- */
    /// <summary>The desktop as it is now, painted over a wallpaper.</summary>
    public async Task<BitmapSource> Picture(string wall, int nth)
    {
        await Read(true); await Task.Delay(2600); foreach (var t in files.All.Where(t => t.Folder && !t.Path.StartsWith("::")).Take(1)) files.Chosen.Add(t); files.Mark(); Over(files.All.Skip(nth).FirstOrDefault()); if (nth < 0) { files.Chosen = [files.All.Skip(-nth).First()]; files.Mark(); Rename(); } await Task.Delay(300); var v = new DrawingVisual(); using (var d = v.RenderOpen()) { d.DrawImage(new BitmapImage(new Uri(wall)), new Rect(0, 0, 3840, 2160)); foreach (var (t, s) in shows) { var b = Paint(t); d.DrawImage(b, new Rect(s.At.X, s.At.Y, b.PixelWidth, b.PixelHeight)); } if (naming?.Content is NameField f && files.Of(files.Chosen.First()) is { } on) { var q = f.At(on.T, on); d.DrawRectangle(new VisualBrush(f), null, new Rect(q.X * Px, q.Y * Px, f.ActualWidth * Px, f.ActualHeight * Px)); } } var o = new RenderTargetBitmap(made.Width, made.Height, 96, 96, PixelFormats.Pbgra32); o.Render(v); return o;
    }
    /// <summary>What a second of each movement costs, on a pane as large as a 4K screen.</summary>
    public async Task<string> Bench()
    {
        await Read(true); await Task.Delay(3500); var o = new List<string>(); var me = Process.GetCurrentProcess();
        async Task Try(string name, Action<double>? f, double sec = 2.5) { int n = 0; double worst = 0, sum = 0; me.Refresh(); var c = me.TotalProcessorTime; var w = Stopwatch.StartNew(); while (w.Elapsed.TotalSeconds < sec) { if (f != null) { var q = Stopwatch.StartNew(); f(w.Elapsed.TotalSeconds / sec); await ui.InvokeAsync(() => { }, DispatcherPriority.Background); worst = Math.Max(worst, q.Elapsed.TotalMilliseconds); sum += q.Elapsed.TotalMilliseconds; n++; } await Task.Delay(8); } me.Refresh(); o.Add($"{name}: {(me.TotalProcessorTime - c).TotalMilliseconds / w.Elapsed.TotalSeconds:0} ms of processor per second, a step {sum / Math.Max(1, n):0.0} ms, slowest {worst:0.0} ms"); await Task.Delay(400); }
        await Try("rest", null); await Try("hover", q => Over(files.All[(int)(q * 14) % files.All.Count])); before = new(); await Try("lasso", q => Band(new Rect(40, 40, 200 + 1500 * q, 100 + 900 * q))); lasso.IsVisible = false; held = files.All.Take(3).ToList(); grip = new Point(); await Try("carry three", q => Ghost(new Point(1500 * q, 700 * q))); held = null; Ghost(null);
        int turn = 0; await Try("resettle all", q => { if ((int)(q * 5) > turn) { turn++; Sort(turn % 2 == 0 ? "name" : "type"); Put(files.All.Take(8).ToList(), new Vector(900, 100), null); } }); await Try("rest again", null, 5); me.Refresh(); return string.Join("\n", o) + $"\nMB {me.WorkingSet64 >> 20}, private {me.PrivateMemorySize64 >> 20}";
    }
    public async Task<string> Trial()
    {
        var o = new List<string>(); async Task Try(string name, Func<Task<string>> f) { try { o.Add(name + ": " + await f()); } catch (Exception x) { o.Add(name + " FAILED: " + x); } } Task Wait(int ms) => Task.Delay(ms); string At_(string name) => files.All.FirstOrDefault(t => t.Name.StartsWith(name)) is { } t ? $"{cell[t].c},{cell[t].r}" : "gone"; bool Clash() => cell.Values.Distinct().Count() != cell.Count;
        await Read(true); await Wait(1200); string Grids() => string.Join("+", rooms.Select(q => $"{q.Cols}x{q.Rows}")); o.Add($"items {files.All.Count}, grid {Grids()}, clash {Clash()}, failed {files.All.Count(t => t.Failed)}, pictures {files.All.Count(t => t.Pic != null)}");
        await Try("move two", async () => { var l = files.All.Where(t => !t.Path.StartsWith("::")).Take(2).ToList(); var was = $"{cell[l[0]]} {cell[l[1]]}"; Put(l, new Vector(4 * (wide + air), 2 * (tall + air)), null); await Wait(500); return $"{was} -> {cell[l[0]]} {cell[l[1]]}, clash {Clash()}"; });
        await Try("onto another", async () => { var l = files.All.Take(2).ToList(); Put([l[0]], new Vector(l[1].Box.X - l[0].Box.X, l[1].Box.Y - l[0].Box.Y), null); await Wait(400); return $"{cell[l[0]]} beside {cell[l[1]]}, clash {Clash()}"; });
        await Try("new folder", async () => { NewFolder(new Mine(this) { Folder = Home }); await Wait(1200); var t = files.Chosen.FirstOrDefault(); var box = (naming?.Content as NameField)?.Box; if (box == null) return $"no box, chosen {t?.Name}"; var spot = cell[t!]; box.Text = "Pervadintas"; box.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, PresentationSource.FromVisual(box)!, 0, System.Windows.Input.Key.Enter) { RoutedEvent = UIElement.KeyDownEvent }); await Wait(900); return $"{t!.Name} at {spot} -> {At_("Pervadintas")}, on disc {Directory.Exists(Path.Combine(Home, "Pervadintas"))}, clash {Clash()}"; });
        await Try("made by another program", async () => { File.WriteAllText(Path.Combine(Home, "naujas.txt"), "x"); await Wait(900); var a = At_("naujas"); File.Move(Path.Combine(Home, "naujas.txt"), Path.Combine(Home, "kitas.txt")); await Wait(900); var b = At_("kitas"); File.Delete(Path.Combine(Home, "kitas.txt")); await Wait(900); return $"{a} -> {b} -> {At_("kitas")}"; });
        await Try("sizes", async () => { var s = ""; foreach (var n in new[] { 0, 2, 1 }) { Size_(n); await Wait(450); s += $"{Grids()} clash {Clash()}  "; } return s; }); await Try("sort", async () => { Sort("type"); await Wait(500); return string.Join(" ", files.All.OrderBy(t => cell[t].c * 100 + cell[t].r).Take(8).Select(t => t.Name)); });
        await Try("keys", async () => { Pick(files.All[0]); Step(1, 0); var a = focus!.Name; Step(0, 1); await Wait(50); return $"{a} -> {focus!.Name}"; }); await Try("menus", async () => { var a = Model(null)!; files.Chosen = [files.All.First(t => !t.Path.StartsWith("::"))]; var b = Model(files.Chosen.First())!; var c = Model(files.All.First(t => t.Path == Bin.Path))!; int n = 0; foreach (var l in a.Lines.Where(l => l.More != null)) n += (await l.More!()).Count; return $"{a.Main.Count}+{a.Lines.Count} ({n}), {b.Main.Count}+{b.Lines.Count}, bin {c.Lines.Count}"; });
        await Try("what is told", async () => { var o = new List<string>(); foreach (var t in files.All.Where(t => !t.Path.StartsWith("::") || t.Path == Bin.Path).GroupBy(t => t.Folder + System.IO.Path.GetExtension(t.Path)).Select(g => g.First())) { Over(null); Over(t); await Wait(1300); o.Add($"{t.Name}: {Tips.Said}"); } Over(null); await Wait(200); return string.Join(" | ", o) + $" | after it {Tips.Said}"; });
        await Try("hidden", async () => { var m = new Mine(this); m.Icons = false; await Wait(350); var a = shown; m.Icons = true; await Wait(350); return $"{a} -> {shown}, shows {shows.Count} of {files.All.Count}"; });
        await Try("places of Windows", async () => { await Wait(300); return string.Join(", ", files.All.Where(t => t.Path.StartsWith("::")).Select(t => $"{t.Name} {(t.Path == Bin.Path ? "" : t.Pic != null ? "with its picture" : "bare")} \"{(t.Path == Bin.Path ? "" : Model(t)?.Title)}\"")); });
        /* with ONYX_FIXED = a folder of this made-up desktop; only asked what would be meant, nothing is done */ await Try("known folders", async () => { var l = files.All.Where(t => t.Fixed && !t.Path.StartsWith("::")).ToList(); if (l.Count == 0) return "none"; files.Chosen = [l[0]]; var m = Model(l[0])!; Rename(); bool box = naming != null; files.Chosen = files.All.ToHashSet(); await Wait(50); return $"main {m.Main.Count}, lines {m.Lines.Count(x => !x.Separator)}, a name asked {box}, of {files.All.Count} chosen are meant: {string.Join(", ", Meant("delete").Select(Path.GetFileName))}"; }); return string.Join("\n", o);
    }
}

/// <summary>A name written over where it stands.</summary>
