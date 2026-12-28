using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace Onyx;

/// <summary>One window stands ready, built and laid out but never shown, so that a folder is there as soon as it is asked for.</summary>
public sealed partial class Browser
{
    static Browser? spare; static DispatcherTimer? spareLater; static bool warm; /** it waits, nobody has seen it yet */ public bool Spare { get; private set; } int nth;
    /** the first page as it was last seen, only names and signs */ static List<Thing>? homeKept; static DateTime homeAt; static List<Thing> HomeNow() { var l = HomeThings(); homeKept = l.Select(t => t.Twin()).ToList(); homeAt = DateTime.UtcNow; return l; }
    static bool Ready_ => Kept.Get("ready", "1") == "1";
    [StructLayout(LayoutKind.Sequential)] struct Memory { public uint Size, Load; public ulong All, Free, AllPage, FreePage, AllSpace, FreeSpace, Extra; } [DllImport("kernel32")] static extern bool GlobalMemoryStatusEx(ref Memory m);
    /** a computer that is short of memory keeps nothing ready */ static bool Rich() { var m = new Memory { Size = (uint)Marshal.SizeOf<Memory>() }; return !GlobalMemoryStatusEx(ref m) || m.All > 3UL << 30 && m.Load < 93; }

    /// <summary>A window for this place: the one that stands ready, or a new one.</summary>
    public static Browser For(string path, string? chosen = null)
    {
        Clock?.Invoke("asked"); var b = spare; spare = null; Soon_(2000); double k = 1; try { k = Scale(); } catch { } if (b is { over_: false } && !b.Suits(k)) b.Close(); if (b == null || b.over_) { b = new Browser(null) { madeFor = k }; new WindowInteropHelper(b).EnsureHandle(); }
        b.Spare = false; b.want = chosen; b.by = Kept.Get("by", "name"); b.down = Kept.Get("down") == "1"; b.wantPane = Kept.Get("pane", "1") == "1"; b.nth = open++ % 6; b.Fit(); b.Middle(); b.files.High = double.TryParse(Kept.Get("high"), out var h) ? Math.Clamp(h, 90, 460) : 90; b.sizer.At(b.files.High); b.Line = LineKept; b.Tint(null); b.Sides(); var z = new Size(b.Width, b.Height); if (z != b.laid) b.Lay_(z); b.opening = true; b.Begin(path); return b;
    }
    /** its first folder is still being read */ bool opening; readonly TaskCompletionSource stands = new(); Size laid; void Lay_(Size z) { laid = z; root_.Measure(z); root_.Arrange(new Rect(z)); root_.UpdateLayout(); }
    /// <summary>Opens a window at this place. It comes with what lies there already in it; a slow folder is not waited for.</summary>
    public static async void Bring(string path, string? chosen = null)
    {
        Haste.On(); var b = For(path, chosen); b.ContentRendered += (_, _) => Haste.On(500); if (b.opening) await Task.WhenAny(b.stands.Task, Task.Delay(120)); if (b.over_) return; Clock?.Invoke("comes"); b.Show(); b.Stood(); Clock?.Invoke("shown"); b.Activate(); Native.Front(new WindowInteropHelper(b).Handle); Clock?.Invoke("in front");
    }
    /// <summary>The waiting window was made on a display of another scale: it is told so, as Windows would tell it, and need not be made anew.</summary>
    bool Suits(double k)
    {
        if (Math.Abs(k - madeFor) < .01) return true; try { nth = 0; Fit(); Middle(); var h = new WindowInteropHelper(this).Handle; double Now() => HwndSource.FromHwnd(h)?.CompositionTarget?.TransformToDevice.M11 ?? 0; if (Math.Abs(Now() - k) > .01) { int d = (int)Math.Round(96 * k); var r = new RECT { L = lies.x, T = lies.y, R = lies.x + lies.w, B = lies.y + lies.h }; SendMessageW(h, 0x2E0, d << 16 | d, ref r); } if (Math.Abs(Now() - k) > .01) return false; turned = true; madeFor = k; laid = default; return true; } catch (Exception x) { App.Note(x); return false; }
    }
    /** it is seen: laid down once more, should it have grown on the way; what was measured for another screen is measured again on the points of this one */ bool turned; void Stood() { if (WindowState == WindowState.Normal) Lie(); if (!turned) return; turned = false; void All(DependencyObject o) { if (o is UIElement e) e.InvalidateMeasure(); for (int i = System.Windows.Media.VisualTreeHelper.GetChildrenCount(o) - 1; i >= 0; i--) All(System.Windows.Media.VisualTreeHelper.GetChild(o, i)); } All(root_); }
    [DllImport("user32")] static extern IntPtr SendMessageW(IntPtr h, int m, IntPtr w, ref RECT r); double madeFor = 1; /** how large things are on the screen the pointer is on */ static double Scale() => Displays.Hand().Scale;
    /** in the middle of the screen the pointer is on, each next one a little lower */ void Middle() { var on = Displays.Hand(); var a = on.Free; double k = on.Scale; int w = (int)Math.Round(Width * k), h = (int)Math.Round(Height * k), by = (int)Math.Round(nth * 26 * k); lies = (a.L + Math.Max(0, Math.Min((a.R - a.L - w) / 2 + by, a.R - a.L - w)), a.T + Math.Max(0, Math.Min((a.B - a.T - h) / 2 + by, a.B - a.T - h)), w, h); Lie(); } (int x, int y, int w, int h) lies; /** said in points: on a display of another scale our units would mean another place */ void Lie() => Displays.Lay(new WindowInteropHelper(this).Handle, lies.x, lies.y, lies.w, lies.h);

    static void Soon_(int ms) { if (spareLater == null) { spareLater = new(DispatcherPriority.ApplicationIdle); spareLater.Tick += (_, _) => { spareLater!.Stop(); /* not under a hand that is at work */ if (Idle_() < 700 && ++waited < 12) { spareLater.Interval = TimeSpan.FromMilliseconds(600); spareLater.Start(); return; } waited = 0; Prepare(); }; } spareLater.Stop(); if (!Ready_) return; spareLater.Interval = TimeSpan.FromMilliseconds(ms); spareLater.Start(); }
    /// <summary>Makes the next one, when there is time and room for it. The first time everything it is made with is first made ready aside, so that nobody waits for it.</summary>
    public static async void Prepare(Action? then = null)
    {
        try
        {
            if (spare != null || !Ready_ || !Rich()) return; if (!warm) { warm = true; await Task.Factory.StartNew(Compile, TaskCreationOptions.LongRunning); if (spare != null) return; await Rehearse(); if (spare != null) return; } if (Mouse_()) { Soon_(2000); return; }
            Clock?.Invoke("spare"); var b = new Browser(null) { Spare = true, madeFor = Scale() }; b.root_.Focusable = true; new WindowInteropHelper(b).EnsureHandle(); spare = b; Clock?.Invoke("spare made"); await Dispatcher.CurrentDispatcher.InvokeAsync(() => { if (spare != b || !b.Spare) return; /* laid out once with a few made-up things: letters, signs and shapes are known afterwards */ b.files.Put([new Thing { Path = "::a", Name = "a", Folder = true, Asked = true }, new Thing { Path = "::b.jpg", Name = "b", Photo = true, Asked = true, Sort = Kind.Photo }, new Thing { Path = "::c.txt", Name = "c", Asked = true, Sort = Kind.Paper }]); b.Lay_(new Size(b.Width, b.Height)); b.files.Put([]); }, DispatcherPriority.ApplicationIdle); Clock?.Invoke("spare laid out");
        }
        catch (Exception x) { App.Note(x); } finally { then?.Invoke(); }
    }
    static int waited; [StructLayout(LayoutKind.Sequential)] struct LastInput { public int Size; public uint Time; } [DllImport("user32")] static extern bool GetLastInputInfo(ref LastInput l); /** how long nobody has touched keys or mouse, in milliseconds */ static uint Idle_() { var l = new LastInput { Size = 8 }; return GetLastInputInfo(ref l) ? unchecked((uint)Environment.TickCount - l.Time) : 9999; }
    /// <summary>No window is open: what the next one needs is kept at hand.</summary>
    public static void Rest() { Covers.Clear(); Aside.Forget(); Warmth.Hold(Ready_ && Rich()); }
    /// <summary>Once a window that nobody sees goes to our own folder and is closed again: whatever is slow only the first time is behind us then.</summary>
    static async Task Rehearse()
    {
        Browser? b = null; try { b = new Browser(null) { Spare = true, madeFor = Scale() }; new WindowInteropHelper(b).EnsureHandle(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle); b.Lay_(new Size(b.Width, b.Height)); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle); b.opening = true; b.NewTab(AppContext.BaseDirectory.TrimEnd('\\')); await Task.WhenAny(b.stands.Task, Task.Delay(3000)); b.root_.UpdateLayout(); await Task.Delay(400); b.root_.UpdateLayout(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle); } catch (Exception x) { App.Note(x); } finally { b?.Close(); }
    }
    /** a hand is just moving something */ static bool Mouse_() => System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed;
    /// <summary>The code of the window is made ready on a thread of its own, out of the way.</summary>
    static void Compile()
    {
        var types = new[] { typeof(Browser), typeof(Tile), typeof(Surface), typeof(Look), typeof(Theme), typeof(Signs), typeof(Kind), typeof(Kept), typeof(Images), typeof(Thumbs), typeof(Aside), typeof(Discs), typeof(Info), typeof(Peek), typeof(Drop), typeof(Columns), typeof(Sizer), typeof(JobList), typeof(Recent), typeof(Ends), typeof(Names), typeof(Went), typeof(ColumnBar), typeof(Thing), typeof(Shell), typeof(Box), typeof(Native), typeof(Weight), typeof(Fixed), typeof(Coming), typeof(Namer), typeof(MenuModel), typeof(Side) }; void All(Type t) { if (t.IsGenericTypeDefinition) return; foreach (var m in t.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Cast<MethodBase>().Concat(t.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))) if (!m.IsAbstract && !m.IsGenericMethodDefinition && (m.Attributes & MethodAttributes.PinvokeImpl) == 0 && !m.Name.StartsWith("Night") && m.Name != "Trial") try { RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch { } foreach (var n in t.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic)) All(n); } foreach (var t in types) All(t); /* and once done for real: the first page, and a folder of our own */ try { HomeNow(); Ordered(Scan(AppContext.BaseDirectory), "name", false); Kind.HasWords("a.txt"); Images.Tone(new System.Windows.Media.Imaging.WriteableBitmap(24, 24, 96, 96, System.Windows.Media.PixelFormats.Bgra32, null)); } catch (Exception x) { App.Note(x); }
    }
}
