using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Onyx;

/// <summary>When the last window is closed, what it needed is given back to the computer.</summary>
public static class Idle
{
    [System.Runtime.InteropServices.DllImport("kernel32")] static extern bool HeapSetInformation(IntPtr heap, int what, ref long v, nint size); [System.Runtime.InteropServices.DllImport("kernel32")] static extern uint GetProcessHeaps(uint n, IntPtr[] h); [System.Runtime.InteropServices.DllImport("kernel32")] static extern nint HeapCompact(IntPtr h, uint f); static int round;
    /// <summary>What Windows, the card and the heaps keep in case it is needed again.</summary>
    public static void Give() { Glow.Trim(); long v = 1; HeapSetInformation(IntPtr.Zero, 3, ref v, 8); var h = new IntPtr[128]; uint n = Math.Min(128, GetProcessHeaps(128, h)); for (int i = 0; i < n; i++) HeapCompact(h[i], 0); }
    public static async void Soon() { int mine = ++round; await System.Threading.Tasks.Task.Delay(4000); if (mine != round || Application.Current is not { } app || MenuWindow.Open || app.Windows.OfType<Window>().Any(w => w is Browser { Spare: false } or InfoWindow) || Picker.Taken) return; Thumbs.Clear(); Theme.Clear(); GC.Collect(2, GCCollectionMode.Aggressive, true, true); GC.WaitForPendingFinalizers(); Warmth.Shake(); var ready = new System.Threading.Tasks.TaskCompletionSource(); Browser.Prepare(ready.SetResult); await ready.Task; if (mine != round) return; Give(); Browser.Rest(); }
}

public static class App
{
    static readonly string Home = Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"); static readonly object pen = new();
    /// <summary>One line in the same log.</summary>
    public static void Line(string s) { lock (pen) try { File.AppendAllText(Path.Combine(Home, "onyx.log"), $"{DateTime.Now:s} {s}\n"); } catch { } }
    public static void Note(Exception x) { lock (pen) try { Directory.CreateDirectory(Home); var f = Path.Combine(Home, "onyx.log"); if (new FileInfo(f) is { Exists: true, Length: > 1 << 20 }) File.Move(f, f + ".old", true); File.AppendAllText(f, $"{DateTime.Now:s} {x}\n"); } catch { } }
    /// <summary>A window at this folder; `chosen` is looked for in it and chosen.</summary>
    public static void Browse(string path, string? chosen = null) => Browser.Bring(path, chosen);
    /* what another program hands over: a folder, a file in it, or nothing. "C:\" with quotes arrives as C:" */
    static string Clean(string s) { s = s.Trim().Trim('"').Replace('/', '\\'); return s.Length == 2 && s[1] == ':' ? s + "\\" : s; }
    static void Open(string l, System.Windows.Threading.Dispatcher d) { Haste.On(); l = Clean(l); bool dir = l != "" && Directory.Exists(l), file = !dir && l != "" && File.Exists(l); d.BeginInvoke(() => Browse(file ? Path.GetDirectoryName(l)! : dir || Path.IsPathFullyQualified(l) ? l : "", file ? l : null)); }

    /* ---- what is switched on, and the sign by the clock ---- */
    static readonly string Kept = Path.Combine(Home, "settings.txt"); const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run"; static System.Windows.Forms.NotifyIcon? sign;
    static bool desk = true; static void Load() { try { foreach (var l in File.ReadAllLines(Kept)) { if (l == "menu=0") Watch.On = false; if (l == "wine=0") Watch.WinE = false; if (l == "desk=0") desk = false; } } catch { } }
    static void Keep() { try { Directory.CreateDirectory(Home); /* others keep their words in the same file */ var rest = File.Exists(Kept) ? File.ReadAllLines(Kept).Where(l => !l.StartsWith("menu=") && !l.StartsWith("wine=") && !l.StartsWith("desk=")) : []; /* never half a file, whatever happens in between */ File.WriteAllLines(Kept + ".new", [$"menu={(Watch.On ? 1 : 0)}", $"wine={(Watch.WinE ? 1 : 0)}", $"desk={(desk ? 1 : 0)}", .. rest.ToArray()]); File.Move(Kept + ".new", Kept, true); } catch (Exception x) { Note(x); } }
    [System.Runtime.InteropServices.DllImport("kernel32", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int GetCurrentPackageFullName(ref uint n, System.Text.StringBuilder? s);
    /// <summary>Out of the Store Windows starts our bar, and the bar starts us: there is nothing here to switch.</summary>
    static readonly bool packed = Packed(); static bool Packed() { try { uint n = 0; return GetCurrentPackageFullName(ref n, null) != 15700; } catch { return false; } }
    static bool AtStart { get { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey); return k?.GetValue("Onyx") != null; } set { using var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey); if (value) k.SetValue("Onyx", $"\"{Environment.ProcessPath}\" --quiet"); else k.DeleteValue("Onyx", false); } }
    static void Sign(Application app)
    {
        [System.Runtime.InteropServices.DllImport("user32")] static extern bool DestroyIcon(IntPtr h);
        static System.Drawing.Icon Ring()
        {
        using var b = new System.Drawing.Bitmap(32, 32); using (var g = System.Drawing.Graphics.FromImage(b)) { g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; var c = Look.Accent; using var p = new System.Drawing.Pen(System.Drawing.Color.FromArgb(c.R, c.G, c.B), 6.5f); g.DrawEllipse(p, 5, 5, 21, 21); }
        return System.Drawing.Icon.FromHandle(b.GetHicon());
        }
        sign = new() { Icon = Ring(), Text = "Onyx", Visible = true }; Theme.Changed += () => { if (sign == null) return; var old = sign.Icon; sign.Icon = Ring(); if (old != null) DestroyIcon(old.Handle); }; sign.MouseUp += (_, e) =>
        {
            if (e.Button == System.Windows.Forms.MouseButtons.Left) { Browse(""); return; } if (e.Button != System.Windows.Forms.MouseButtons.Right) return; Native.GetCursorPos(out var p); var m = new MenuModel();
            m.Lines.AddRange([new() { Glyph = "\uE8B7", Text = Say.T("Atidaryti Onyx"), Do = () => Browse("") }, Entry.Gap, new() { Text = Say.T("Dešinio klavišo meniu"), Checked = Watch.On, Do = () => { Watch.On = !Watch.On; Keep(); } }, new() { Text = Say.T("Onyx darbalaukis"), Checked = desk, Do = () => { desk = !desk; Board.On = desk; Keep(); } }, new() { Text = Say.T("Win + E atidaro Onyx"), Checked = Watch.WinE, Do = () => { Watch.WinE = !Watch.WinE; Keep(); } }, new() { Text = Say.T("Failų parinkimo langas"), Checked = Asks.On, Do = () => Asks.Keep(!Asks.On) }, .. packed ? new Entry[0] : [new() { Text = Say.T("Paleisti su Windows"), Checked = AtStart, Do = () => AtStart = !AtStart }], Entry.Gap, new() { Glyph = "\uE7E8", Text = Say.T("Išjungti"), Do = () => Leave.Ask(End) }]); MenuWindow.Show(m, p);
        };
    }
    /* a second start only tells the first one what to open */
    static void Listen(System.Windows.Threading.Dispatcher d)
    {
        foreach (var name in Doors) { var t = new Thread(() => { while (true) try { using var s = new NamedPipeServerStream(name, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); s.WaitForConnection(); using var r = new StreamReader(s); /* who comes in and says nothing must not keep the door shut */ using var stop = new CancellationTokenSource(2000); string l; try { l = r.ReadLineAsync(stop.Token).AsTask().GetAwaiter().GetResult() ?? ""; } catch (OperationCanceledException) { continue; } if (l.StartsWith("app:quit")) d.BeginInvoke(() => Leave.Told(l[8..].TrimStart(':'), End)); else if (l.StartsWith("desk:")) d.BeginInvoke(() => Board.Told(l[5..])); else Open(l, d); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { /* somebody else who is signed in to this computer holds the old name */ Thread.Sleep(name == Doors[0] ? 500 : 20000); } catch (Exception x) { Note(x); Thread.Sleep(2000); } }) { IsBackground = true, Name = name, /* whoever knocks is heard at once, however busy the computer is */ Priority = ThreadPriority.Highest }; t.Start(); }
    }
    /* pipes are seen by everybody signed in, so each has one of their own; the short name is the one older programs of ours know */
    static readonly string Own = "Onyx.One" + (Environment.GetEnvironmentVariable("ONYX_HOME") is null ? "" : ".test"); static readonly string[] Doors = [Own + "." + System.Diagnostics.Process.GetCurrentProcess().SessionId, Own];
    static bool Tell(string what) { foreach (var n in Doors) try { using var c = new NamedPipeClientStream(".", n, PipeDirection.Out); c.Connect(n == Doors[0] ? 900 : 1500); Native.AllowSetForegroundWindow(-1); using var w = new StreamWriter(c); w.WriteLine(what); return true; } catch { } return false; }
    static bool Runs() { if (!Mutex.TryOpenExisting(Own, out var m)) return false; m.Dispose(); return true; }
    static void End() { if (sign != null) sign.Visible = false; Application.Current.Shutdown(); }
    /* everything of WPF that would come in Windows' white dress or in English */
    static void Dress(Application app)
    {
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage(Say.Culture.IetfLanguageTag)));
        var b = new FrameworkElementFactory(typeof(System.Windows.Controls.Border)); b.SetValue(System.Windows.Controls.Border.CornerRadiusProperty, new CornerRadius(8)); b.SetValue(System.Windows.Controls.Border.BackgroundProperty, Look.Of("#FA242427")); b.SetValue(System.Windows.Controls.Border.BorderBrushProperty, Look.Of("#24FFFFFF")); b.SetValue(System.Windows.Controls.Border.BorderThicknessProperty, new Thickness(1)); b.SetValue(System.Windows.Controls.Border.PaddingProperty, new Thickness(10, 5, 10, 6)); b.AppendChild(new FrameworkElementFactory(typeof(System.Windows.Controls.ContentPresenter)));
        var s = new Style(typeof(System.Windows.Controls.ToolTip)); s.Setters.Add(new Setter(System.Windows.Controls.Control.TemplateProperty, new System.Windows.Controls.ControlTemplate(typeof(System.Windows.Controls.ToolTip)) { VisualTree = b })); s.Setters.Add(new Setter(System.Windows.Controls.Control.ForegroundProperty, Look.Ink)); s.Setters.Add(new Setter(System.Windows.Controls.Control.FontFamilyProperty, Look.Text)); s.Setters.Add(new Setter(System.Windows.Controls.Control.FontSizeProperty, 12.0)); app.Resources[typeof(System.Windows.Controls.ToolTip)] = s;
    }

    /// <summary>The right button went up over files at p.</summary>
    public static async void MenuAt(POINT p, IntPtr root, bool desktop)
    {
        try { var place = await Side.Ask(() => { if (!desktop) Native.Front(root); return ExplorerPlace.At(p, root, desktop, true); }, 1500); if (place == null) { Native.RightClick(); return; } MenuWindow.Show(place.Files.Count > 0 ? Menus.ForFiles(place) : Menus.ForPlace(place), p); }
        catch (Exception x) { Note(x); Native.RightClick(); }
    }
    internal static void Save(BitmapSource b, string f) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using var s = File.Create(f); e.Save(s); }

    sealed class Test : Place { public override void Rename() { } public override void Refresh() { } public override void Size(uint m, int p) { } public override void Sort(string b) { } public override (uint mode, int px, string by) State => (1, 48, "name"); }
    [STAThread]
    public static void Main(string[] a)
    {
        /* chosen letters keep their own colour, with the mark under them */ AppContext.SetSwitch("Switch.System.Windows.Controls.Text.UseAdornerForTextboxSelectionRendering", false);
        if (a.Contains("--quit")) { Environment.ExitCode = Leave.Quit(a, Runs, w => Tell(w)); return; }
        /* a test never touches what the person has laid and chosen: without a home of its own it does not begin */ if (a.Length > 0 && Environment.GetEnvironmentVariable("ONYX_HOME") == null && (a[0].StartsWith("--shot-") || a[0].StartsWith("--test-") || a[0].StartsWith("--bench-") || a[0].StartsWith("--time-"))) { Environment.ExitCode = 2; return; }
        Info.Sign = p => Signs.Tinted(Signs.For(p), Onyx.Kept.Tone(p) ?? Signs.ToneFor(p) ?? Theme.FolderTone); Theme.Read(); System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext()); var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; app.DispatcherUnhandledException += (_, e) => { Note(e.Exception); e.Handled = true; }; app.Exit += (_, _) => Onyx.Kept.Flush(); /* signing out or shutting down: what is being carried is stopped cleanly first */ app.SessionEnding += (_, _) => Leave.Session(); Dress(app);
        if (a.Length > 3 && a[0] == "--shot-menu")
        {
            /* --shot-menu <picture behind> <out.png> <file or folder…>; a folder with * at its end = its empty place */
            var back = new FormatConvertedBitmap(new BitmapImage(new Uri(a[1])), System.Windows.Media.PixelFormats.Bgra32, null, 0); int bw = back.PixelWidth, bh = back.PixelHeight; MenuWindow.Backdrop = (x, y, w, h) => { var o = new byte[w * h * 4]; var all = new byte[bw * bh * 4]; back.CopyPixels(all, bw * 4, 0); for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Array.Copy(all, (Math.Clamp(j + 200, 0, bh - 1) * bw + Math.Clamp(i + 300, 0, bw - 1)) * 4, o, (j * w + i) * 4, 4); return o; };
            bool empty = a[3].EndsWith('*'); var t = new Test { Files = empty ? [] : a.Skip(3).ToList(), Folder = empty ? a[3].TrimEnd('*') : Path.GetDirectoryName(a[3]), Desktop = empty }; /* a file with ? at its end = the question asked when its ending is changed */ if (a[3].EndsWith('?')) t.Files = [a[3].TrimEnd('?')]; var m = MenuWindow.Show(a[3].EndsWith('?') ? Renamer.Ask(new Thing { Path = t.Files[0] }, "atostogos.webp", () => { }) : empty ? Menus.ForPlace(t) : Menus.ForFiles(t), new POINT { X = 900, Y = 300 }, false);
            var wait = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2.5) }; wait.Tick += async (_, _) => { wait.Stop(); if (int.TryParse(Environment.GetEnvironmentVariable("ONYX_UNFOLD"), out var line)) { if (await m.Shot(line) is { } b) Save(b, a[2]); app.Shutdown(); return; } Save(m.Shot(), a[2]); foreach (var e in (empty ? Menus.ForPlace(t) : Menus.ForFiles(t)).Lines) if (e.More != null) { var w = System.Diagnostics.Stopwatch.StartNew(); try { var l = await e.More(); File.AppendAllText(a[2] + ".txt", $"{e.Text} {w.ElapsedMilliseconds} ms: {string.Join(" | ", l.Select(k => k.Separator ? "-" : k.Text + (k.More != null ? " >" : "")))}\n"); } catch (Exception x) { File.AppendAllText(a[2] + ".txt", x + "\n"); } } app.Shutdown(); }; wait.Start(); app.Run(); return;
        }
        if (a.Length > 3 && a[0] == "--shot-files")
        {
            /* --shot-files <out.png> <WxH> <folder, or -> [chosen] [large, rename, two or tree]: the window drawn aside, never on the screen */
            var z = a[2].Split('x'); var b = new Browser(a[3] == "-" ? "" : a[3]) { Width = double.Parse(z[0]), Height = double.Parse(z[1]), WindowStartupLocation = WindowStartupLocation.Manual, Left = -9000, Top = 0, ShowActivated = false, ShowInTaskbar = false }; /* it holds real files: no key and no click of the person at the computer may ever reach it */ var deaf = new System.Windows.Interop.WindowInteropHelper(b).EnsureHandle(); Native.SetWindowLong(deaf, -20, (IntPtr)(Native.GetWindowLong(deaf, -20).ToInt64() | 0x08000000 | 0x80)); Native.EnableWindow(deaf, false); b.PreviewKeyDown += (_, e) => e.Handled = true; b.PreviewTextInput += (_, e) => e.Handled = true; b.Show(); var w = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3.5) }; bool set = false;
            w.Tick += (_, _) => { if (!set && a.Length > 4) { set = true; b.Pretend(int.Parse(a[4]), a.Length > 5, a.Length > 5 && a[5] == "rename", a.ElementAtOrDefault(5)); w.Interval = TimeSpan.FromSeconds(1.5); return; } w.Stop(); var g = (FrameworkElement)b.Content; double k = 1.75; var bmp = new RenderTargetBitmap((int)(g.ActualWidth * k), (int)(g.ActualHeight * k), 96 * k, 96 * k, System.Windows.Media.PixelFormats.Pbgra32); /* Windows' own dark glass stands behind the window */ var under = new System.Windows.Media.DrawingVisual(); using (var d = under.RenderOpen()) d.DrawRectangle(Look.Of("#2C2C2C"), null, new Rect(0, 0, g.ActualWidth, g.ActualHeight)); bmp.Render(under); bmp.Render(g); Save(bmp, a[1]); app.Shutdown(); }; w.Start(); app.Run(); return;
        }
        if (a.Length > 2 && a[0] == "--time-open")
        {
            /* --time-open <out.txt> <folder> [--stay]: from the start of the program to the first picture of the window, and once more while it runs; on a hidden desktop */
            var b = new Browser(a[2]) { ShowActivated = false }; var since = System.Diagnostics.Process.GetCurrentProcess().StartTime; string s = ""; b.ContentRendered += async (_, _) => { s += $"first window {(DateTime.Now - since).TotalMilliseconds:0} ms\n"; await System.Threading.Tasks.Task.Delay(2500); var w = System.Diagnostics.Stopwatch.StartNew(); var c = new Browser(a[2]) { ShowActivated = false }; c.ContentRendered += async (_, _) => { s += $"next window {w.ElapsedMilliseconds} ms\n"; await System.Threading.Tasks.Task.Delay(3000); var me = System.Diagnostics.Process.GetCurrentProcess(); void Mb(string n) { me.Refresh(); s += $"{n}: MB {me.WorkingSet64 >> 20}, private {me.PrivateMemorySize64 >> 20}, .NET {GC.GetTotalMemory(false) >> 20}\n"; } Mb("two windows"); b.Close(); c.Close(); await System.Threading.Tasks.Task.Delay(9000); var t = me.TotalProcessorTime; await System.Threading.Tasks.Task.Delay(4000); Mb("closed"); s += $"processor in 4 s at rest {(me.TotalProcessorTime - t).TotalMilliseconds:0} ms\n" + string.Join("\n", me.Modules.Cast<System.Diagnostics.ProcessModule>().Select(m => m.FileName).Where(f => f.Contains("coreclr") || f.Contains("wpfgfx") || f.Contains("hostfxr"))); File.WriteAllText(a[1], s); app.Shutdown(); }; c.Show(); }; b.Show(); app.Run(); return;
        }
        if (a.Length == 5 && a[0] == "--time-drag") { var z = a[3].Split('x'); var b = new Browser(a[1]) { ShowActivated = false, Width = double.Parse(z[0]), Height = double.Parse(z[1]) }; b.Show(); b.Dispatcher.BeginInvoke(async () => { string s; try { s = await b.Swung(a[4]); } catch (Exception x) { s = x.ToString(); } File.WriteAllText(a[2], s); app.Shutdown(); }); app.Run(); return; }
        if (a.Length == 4 && a[0] == "--time-roll") { var z = a[3].Split('x'); var b = new Browser(a[1]) { ShowActivated = false, Width = double.Parse(z[0]), Height = double.Parse(z[1]) }; b.Show(); b.Dispatcher.BeginInvoke(async () => { string s; try { s = await b.Rolled(); } catch (Exception x) { s = x.ToString(); } File.WriteAllText(a[2], s); app.Shutdown(); }); app.Run(); return; }
        if (a.Length == 3 && a[0] == "--test-files") { var b = new Browser(a[1]) { ShowActivated = false }; b.Show(); Theme.Watch(app.Dispatcher); b.Dispatcher.BeginInvoke(async () => { string s; try { s = await b.Trial(); } catch (Exception x) { s = x.ToString(); } File.WriteAllText(a[2], s); app.Shutdown(); }); app.Run(); return; }
        /* --test-work <out folder>: made-up work with files, on a desktop nobody sees */
        if (a.Length == 2 && a[0] == "--test-work") { app.Dispatcher.BeginInvoke(async () => { string s; try { s = await JobWindow.Trial(a[1]); } catch (Exception x) { s = x.ToString(); } File.WriteAllText(Path.Combine(a[1], "result.txt"), s); app.Shutdown(); }); app.Run(); return; }
        /* --test-pick <out folder> <script>: a program asks for files and our window answers; on a desktop nobody sees */
        if (a.Length == 3 && a[0] == "--test-pick") { Theme.Watch(app.Dispatcher); _ = Discs.Look(); Asks.Begin(app.Dispatcher); app.Dispatcher.BeginInvoke(async () => { try { await Picker.Trial(a[1], a[2]); } catch (Exception x) { File.WriteAllText(Path.Combine(a[1], "error.txt"), x.ToString()); } app.Shutdown(); }); app.Run(); Asks.Quit(); return; }
        if (a.Length == 2 && a[0] == "--probe-desk") { app.Dispatcher.BeginInvoke(async () => { string s; try { s = await Probe.Go(); } catch (Exception x) { s = x.ToString(); } File.WriteAllText(a[1], s); app.Shutdown(); }); app.Run(); return; }
        if (a.Length > 2 && a[0] is "--shot-desk" or "--test-desk" or "--bench-desk")
        {
            /* --shot-desk <out.png> <folder> <wallpaper>, --test-desk <out.txt> <folder>, --bench-desk <out.txt> <folder>: our desktop in a pane of its own that is never shown */
            app.Dispatcher.BeginInvoke(async () => { try { var b = new Board(a[2], IntPtr.Zero, a[0] == "--bench-desk" ? 3840 : 1920, a[0] == "--bench-desk" ? 2160 : 1120); if (a[0] == "--shot-desk") Save(await b.Picture(a[3], a.Length > 4 ? -int.Parse(a[4]) : 5), a[1]); else File.WriteAllText(a[1], a[0] == "--test-desk" ? await b.Trial() : await b.Bench()); } catch (Exception x) { File.WriteAllText(a[1] + ".txt", x.ToString()); } app.Shutdown(); }); app.Run(); return;
        }
        if (a.Length == 2 && a[0] == "--test-ops")
        {
            /* in a folder made for it: a.txt, b.txt, dest; nothing touches the clipboard */
            string d = a[1], one = Path.Combine(d, "a.txt"), two = Path.Combine(d, "b.txt"), dest = Path.Combine(d, "dest"); var o = new List<string>(); void Say(string t) => o.Add(t + ": " + string.Join(", ", Directory.GetFiles(d, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(d, f)).Where(f => f != "result.txt")));
            try
            {
                Say("start"); Carry.Bring([one], d, false, true); Say("beside"); Carry.Back(); Say("back"); Carry.Bring([one], dest, false); Say("elsewhere"); Carry.Bring([two], dest, true); Say("moved"); Carry.Back(); Say("back"); Carry.Away([two], false, IntPtr.Zero); Say("thrown away"); Carry.Back(); Thread.Sleep(400); Say("back"); var c = Path.Combine(d, "c.txt"); File.Move(one, c); Carry.Named(one, c); Say("named"); Carry.Back(); Say("back");
                var far = d; while (far.Length < 300) { far = Path.Combine(far, "labai ilgas aplanko pavadinimas"); Directory.CreateDirectory(far); } Carry.Bring([one], far, false); o.Add($"{far.Length} letters deep: {File.Exists(Path.Combine(far, "a.txt"))}"); Carry.Back(); o.Add($"back: {File.Exists(Path.Combine(far, "a.txt"))}");
            }
            catch (Exception x) { o.Add(x.ToString()); } File.WriteAllLines(Path.Combine(d, "result.txt"), o); return;
        }
        if (a.Length == 2 && a[0] == "--test-safe")
        {
            /* in a folder made for it, with ONYX_FIXED=<folder>\\fixed and names.zip, pass.zip in it: nothing here reaches the bin or the clipboard */
            string d = a[1]; var o = new List<string>(); string At(params string[] p) => Path.Combine([d, .. p]); string Tree(string w) => string.Join(", ", Directory.GetFileSystemEntries(At(w), "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(At(w), f) + (File.Exists(f) ? "=" + File.ReadAllText(f).Trim() : ""))); void Put(string f, string t) { Directory.CreateDirectory(Path.GetDirectoryName(At(f))!); File.WriteAllText(At(f), t); }
            void Lay() { foreach (var w in new[] { "from", "to" }) if (Directory.Exists(At(w))) Directory.Delete(At(w), true); Put("from/A/new.txt", "n"); Put("from/A/both.txt", "mine"); Put("from/A/sub/x.txt", "x"); Put("from/A/deep/y.txt", "y"); Put("to/A/old.txt", "o"); Put("to/A/both.txt", "was"); Put("to/A/deep/z.txt", "z"); }
            void Try(string n, Func<string> f) { try { o.Add(n + ": " + f()); } catch (Exception x) { o.Add(n + " FAILED " + x); } }
            Try("input", () => Native.Sizes);
            Try("fixed", () => string.Join(" ", new[] { Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))!, Native.Downloads + "\\", @"C:\", "D:", @"\\?\C:\Windows", @"c:\program files", @"C:\ProgramData", @"\\server\share", "::pc" }.Select(p => Fixed.Is(p) ? "1" : "0")) + " / " + string.Join(" ", new[] { d, At("from"), @"\\server\share\x", Path.Combine(Native.Downloads, "x.txt"), @"C:\Projektai" }.Select(p => Fixed.Is(p) ? "1" : "0")));
            Try("fixed stays", () => { Lay(); Put("fixed/a.txt", "a"); Carry.Away([At("fixed")], true, IntPtr.Zero); Carry.Bring([At("fixed")], At("to"), true); Shell.Verb([At("fixed")], "delete", IntPtr.Zero); return Tree("fixed") + " / to: " + Tree("to"); });
            Try("copy into the same", () => { Lay(); Carry.Bring([At("from", "A")], At("to"), false); var s = Tree("to"); Carry.Back(); return s + "\n   back: " + Tree("to") + "\n   from: " + Tree("from"); });
            Try("move into the same", () => { Lay(); Carry.Bring([At("from", "A")], At("to"), true); var s = Tree("to") + " / from: " + Tree("from"); Carry.Back(); return s + "\n   back: " + Tree("to") + "\n   from: " + Tree("from"); });
            Try("copy beside", () => { Lay(); Carry.Bring([At("from", "A")], At("from"), false, true); var s = Tree("from"); Carry.Back(); return s + "\n   back: " + Tree("from"); });
            Try("names", () => Path.GetFileName(Packs.Unpack(At("names.zip"))) + ": " + string.Join(", ", Directory.GetFiles(At("names")).Select(Path.GetFileName))); Try("locked", () => { try { Packs.Unpack(At("pass.zip")); return "came out"; } catch (InvalidDataException x) { return x.Message + ", left " + Directory.GetFileSystemEntries(d, "p*").Length; } });
            Try("allowed", () => string.Join(" ", new[] { (DragDropEffects.Move, DragDropEffects.Copy), (DragDropEffects.Move, DragDropEffects.Copy | DragDropEffects.Move), (DragDropEffects.Move, DragDropEffects.Link), (DragDropEffects.Copy, DragDropEffects.Move) }.Select(x => Browser.Fit(x.Item1, x.Item2))) + " / fixed " + Browser.Wants([At("fixed")], At("to"), false, false) + " " + Browser.Wants([At("fixed")], At("to"), true, false));
            Try("into its own folder", () => { Put("own/a.txt", "a"); Ops.Bring([At("own", "a.txt")], At("own"), false); return Tree("own"); });
            Try("made by Windows", () => { Directory.CreateDirectory(At("made")); bool x = Carry.New(At("made"), "folder", true), y = Carry.New(At("made"), "text.txt", false), z = Carry.Name(At("made", "text.txt"), "Text.md"); return $"{x} {y} {z}: {Tree("made")}"; });
            Try("undone where only Windows may", () => { Carry.Back(); return Tree("made"); });
            Try("passing", () => $"{Ops.Passing(Path.Combine(Path.GetTempPath(), "x", "a.txt"))} {Ops.Passing(@"C:\Projektai\a.txt")}");
            Try("endings", () => string.Join(" ", new[] { "a.txt", "b.jpg", "c.lnk", ".gitignore", "d.nezinoma", "e", "f.tar.gz", "g.PSD" }.Select(Ends.Name)) + " / unseen " + Ends.Unseen);
            Try("discs", () => string.Join(", ", DriveInfo.GetDrives().Select(q => { var w = System.Diagnostics.Stopwatch.StartNew(); return $"{q.Name} bus {Discs.Bus(q.Name)} loose {Discs.Loose(q.Name)} {w.ElapsedMilliseconds} ms"; })));
            Try("bin knows", () => $"undelete {Bin.Knows("undelete")}, delete {Bin.Knows("delete")}, nonsense {Bin.Knows("nonsense")}");
            Try("carried by the right button", () => { POINT q(int x, int y) => new() { X = x, Y = y }; return $"{Watch.Carries(q(100, 100), q(103, 104))} {Watch.Carries(q(100, 100), q(100, 130))}"; });
            Try("two folders", () => { var t = new Test { Files = [At("own", "a.txt"), At("made", "Text.md")] }; var m = Menus.ForFiles(t); return $"apart {t.Apart}, lines {m.Lines.Count(l => !l.Separator)}"; });
            Try("patience", () => { var w = System.Diagnostics.Stopwatch.StartNew(); try { System.Threading.Tasks.Task.Run(() => Side.Ask(() => { Thread.Sleep(1500); return 1; }, 300)).GetAwaiter().GetResult(); return "answered"; } catch (TimeoutException) { return $"given up after {w.ElapsedMilliseconds / 100 * 100} ms"; } });
            Try("book", () => { var l = Enumerable.Range(0, 8).Select(k => System.Threading.Tasks.Task.Run(() => { for (int i = 0; i < 40; i++) { Onyx.Kept.Tone(At("t" + k + i), Kind.Hex(0x123456)); _ = Onyx.Kept.Tone(At("t0" + i)); _ = Onyx.Kept.Pins; } })).ToArray(); System.Threading.Tasks.Task.WaitAll(l); int n = Enumerable.Range(0, 320).Count(i => Onyx.Kept.Tone(At("t" + i / 40 + i % 40)) != null); return n + " of 320"; });
            Try("menus", () => { string Of(Place p) { var m = Menus.ForFiles(p); return m.Main.Count + "+" + m.Lines.Count(l => !l.Separator); } return $"file {Of(new Test { Files = [At("names.zip")] })}, side row {Of(new Test { Files = [At("to")], Still = true })}, fixed {Of(new Test { Files = [At("fixed")] })}, disc {Of(new Test { Files = [@"C:\"] })}"; });
            File.WriteAllLines(At("result.txt"), o); return;
        }
        if (a.Length == 1 && a[0] == "--test-menu")
        {
            /* the menu stands open and another thread asks about places, as the mouse does; written to onyx.log */
            app.Dispatcher.BeginInvoke(async () => { var m = new MenuModel { Title = "x" }; m.Lines.AddRange([new() { Text = "a", Do = () => { } }, new() { Text = "b", Do = () => { } }]); MenuWindow.Show(m, new POINT { X = 300, Y = 300 }); await System.Threading.Tasks.Task.Delay(400); string s = ""; try { s = await System.Threading.Tasks.Task.Run(() => $"open {MenuWindow.Open} in {MenuWindow.Holds(new POINT { X = 330, Y = 330 })} out {MenuWindow.Holds(new POINT { X = 30, Y = 30 })}"); } catch (Exception x) { s = x.Message; } MenuWindow.CloseAll();
                try { string dir = Path.GetDirectoryName(Environment.ProcessPath)!; foreach (var model in new[] { Menus.ForPlace(new Test { Folder = dir }), Menus.ForFiles(new Test { Folder = dir, Files = [Environment.ProcessPath!] }), Menus.ForFiles(new Test { Folder = dir, Files = [dir] }) }) foreach (var line in model.Lines.Where(x => x.More != null)) { var l = await line.More!(); s += $"\n{line.Text}: {l.Count}"; foreach (var under in l.Where(x => x.More != null)) s += $" / {(await under.More!()).Count}"; } } catch (Exception x) { s += "\n" + x; } s += $" closed {!MenuWindow.Holds(new POINT { X = 330, Y = 330 })}"; File.WriteAllText(Path.Combine(Home, "test-menu.txt"), s); app.Shutdown(); }); app.Run(); return;
        }
        var began = DateTime.Now; AppDomain.CurrentDomain.UnhandledException += (_, e) => { if (e.ExceptionObject is Exception x) Note(x); if (DateTime.Now - began > TimeSpan.FromSeconds(20)) try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!, "--quiet --again") { UseShellExecute = false }); } catch { } };
        if (a.Contains("--again")) Thread.Sleep(2500); using var single = new Mutex(true, Own, out var first); if (!first) { if (!a.Contains("--quiet")) Tell(Clean(a.FirstOrDefault(x => !x.StartsWith("--")) ?? "")); return; }
        /* should we ever fall so hard that nothing of ours can run any more, Windows starts us again: its own icons are hidden */ if (Environment.GetEnvironmentVariable("ONYX_HOME") == null) Native.RegisterApplicationRestart("--quiet --again", 4 | 8); System.Threading.Tasks.Task.Run(Menus.Warm);
        Load(); Leave.Begin(); System.Threading.Tasks.Task.Run(Carry.Mend); Theme.Watch(app.Dispatcher); Sign(app); Listen(app.Dispatcher); Watch.Begin(app.Dispatcher); if (desk) app.Dispatcher.BeginInvoke(Board.Begin, System.Windows.Threading.DispatcherPriority.Background); _ = Discs.Look(); Asks.Begin(app.Dispatcher); if (a.Contains("--quiet")) _ = System.Threading.Tasks.Task.Delay(3000).ContinueWith(_ => app.Dispatcher.BeginInvoke(Idle.Soon)); if (!a.Contains("--quiet")) { var what = a.FirstOrDefault(x => !x.StartsWith("--")) ?? ""; System.Threading.Tasks.Task.Run(() => Open(what, app.Dispatcher)); } app.Run(); Asks.Quit(); if (sign != null) sign.Visible = false;
    }
}
