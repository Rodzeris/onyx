using System;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.UI.Composition;
using Windows.UI.Composition.Desktop;
using WinRT;
using Visual = Windows.UI.Composition.Visual;
using ContainerVisual = Windows.UI.Composition.ContainerVisual;

namespace Onyx;

/// <summary>Pictures laid on a window by Windows' own compositor. A picture is painted once; moving, growing and fading it costs us nothing at all.</summary>
public static class Glow
{
    [StructLayout(LayoutKind.Sequential)] struct QueueOptions { public int Size, Thread, Apartment; }
    [DllImport("CoreMessaging", PreserveSig = false)] static extern void CreateDispatcherQueueController(QueueOptions o, out IntPtr c);
    [DllImport("d3d11")] static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr soft, uint flags, IntPtr levels, uint n, uint sdk, out IntPtr device, out int level, out IntPtr context);
    [ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDesk { void CreateDesktopWindowTarget(IntPtr h, bool top, out IntPtr target); }
    [ComImport, Guid("25297D5C-3AD4-4C9C-B5CF-E36A38512330"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMaker { void ForHandle(); void ForSwapChain(); void CreateGraphicsDevice(IntPtr device, out IntPtr made); }
    [ComImport, Guid("FD04E6E3-FE0C-4C3C-AB19-A07601A576EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISheet { void BeginDraw(IntPtr rect, ref Guid iid, out IntPtr made, out POINT at); void EndDraw(); void Resize(SIZE s); }
    delegate void Update(IntPtr me, IntPtr dst, uint sub, ref Box box, byte[] src, uint row, uint depth); [StructLayout(LayoutKind.Sequential)] struct Box { public uint L, T, F, R, B, K; }
    static IntPtr queue, device, context; static Update update = null!; static CompositionGraphicsDevice maker = null!; public static Compositor Comp = null!; static CubicBezierEasingFunction ease = null!; static Guid texture = new("6f15aaf2-d208-4e89-9ab4-489535d34f9c");
    public static void Ready()
    {
        if (Comp != null) return; if (Windows.System.DispatcherQueue.GetForCurrentThread() == null) CreateDispatcherQueueController(new() { Size = 12, Thread = 2, Apartment = 2 }, out queue); Comp = new Compositor(); ease = Comp.CreateCubicBezierEasingFunction(new Vector2(.16f, 1), new Vector2(.3f, 1)); Card();
    }
    static void Card()
    {
        int hr = D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out device, out _, out context); if (hr < 0) Marshal.ThrowExceptionForHR(D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, IntPtr.Zero, 0, 7, out device, out _, out context));
        update = Marshal.GetDelegateForFunctionPointer<Update>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(context), 48 * IntPtr.Size)); Comp.As<IMaker>().CreateGraphicsDevice(device, out var p); maker = CompositionGraphicsDevice.FromAbi(p); Marshal.Release(p);
    }
    delegate int Reason(IntPtr me); static Reason? reason; public static bool Alive { get { if (Comp == null || device == IntPtr.Zero) return true; reason ??= Marshal.GetDelegateForFunctionPointer<Reason>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(device), 39 * IntPtr.Size)); return reason(device) >= 0; } }
    /// <summary>The graphics card was reset or changed: everything has to be made anew.</summary>
    public static void Lost() { if (Comp == null) return; try { Comp.Dispose(); } catch { } Comp = null!; if (context != IntPtr.Zero) Marshal.Release(context); if (device != IntPtr.Zero) Marshal.Release(device); context = device = IntPtr.Zero; reason = null; }
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate void Plain(IntPtr me); static Guid spare = new("6007896c-3244-4afd-bf18-a6d3beda5023");
    /// <summary>What the card's driver keeps only to be quicker next time is given back; the pictures stay.</summary>
    public static void Trim() { if (device == IntPtr.Zero || context == IntPtr.Zero) return; try { void Call(IntPtr o, int n) => Marshal.GetDelegateForFunctionPointer<Plain>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), n * IntPtr.Size))(o); Call(context, 110); Call(context, 111); if (Marshal.QueryInterface(device, in spare, out var d) == 0) { Call(d, 17); Marshal.Release(d); } } catch (Exception) { } }
    public static DesktopWindowTarget Target(IntPtr h, ContainerVisual root) { Comp.As<IDesk>().CreateDesktopWindowTarget(h, true, out var p); var t = DesktopWindowTarget.FromAbi(p); Marshal.Release(p); t.Root = root; return t; }
    /// <summary>A picture of its own on the card.</summary>
    public sealed class Sheet : IDisposable
    {
        CompositionDrawingSurface? s; int w, h; public readonly CompositionSurfaceBrush Brush = Comp.CreateSurfaceBrush(); public Sheet() { Brush.Stretch = CompositionStretch.Fill; Brush.BitmapInterpolationMode = CompositionBitmapInterpolationMode.Linear; }
        public void Put(BitmapSource b)
        {
            int nw = b.PixelWidth, nh = b.PixelHeight; if (s == null || nw != w || nh != h) { s?.Dispose(); w = nw; h = nh; s = maker.CreateDrawingSurface(new Windows.Foundation.Size(w, h), Windows.Graphics.DirectX.DirectXPixelFormat.B8G8R8A8UIntNormalized, Windows.Graphics.DirectX.DirectXAlphaMode.Premultiplied); Brush.Surface = s; } var p = new byte[w * h * 4]; b.CopyPixels(p, w * 4, 0); var i = s.As<ISheet>(); i.BeginDraw(IntPtr.Zero, ref texture, out var t, out var at);
            try { var box = new Box { L = (uint)at.X, T = (uint)at.Y, F = 0, R = (uint)(at.X + w), B = (uint)(at.Y + h), K = 1 }; update(context, t, 0, ref box, p, (uint)w * 4, 0); } finally { Marshal.Release(t); i.EndDraw(); }
        }
        public void Dispose() { Brush.Dispose(); s?.Dispose(); }
    }
    static bool Quick => Look.Still;
    /// <summary>Glides to where it should be from wherever it is just now, also in the middle of another glide.</summary>
    public static void Slide(Visual v, Vector2 to, Vector2? from = null, double ms = 340) { var t = new Vector3(to, 0); if (Quick) { v.StopAnimation("Offset"); v.Offset = t; return; } var a = Comp.CreateVector3KeyFrameAnimation(); if (from is { } f) a.InsertKeyFrame(0, new Vector3(f, 0)); a.InsertKeyFrame(1, t, ease); a.Duration = TimeSpan.FromMilliseconds(ms); v.StartAnimation("Offset", a); }
    public static void Grow(Visual v, float to, double ms = 220) { var t = new Vector3(to, to, 1); if (Quick) { v.StopAnimation("Scale"); v.Scale = t; return; } var a = Comp.CreateVector3KeyFrameAnimation(); a.InsertKeyFrame(1, t, ease); a.Duration = TimeSpan.FromMilliseconds(ms); v.StartAnimation("Scale", a); }
    public static void Fade(Visual v, float to, double ms = 200, float? from = null) { if (Quick) { v.StopAnimation("Opacity"); v.Opacity = to; return; } var a = Comp.CreateScalarKeyFrameAnimation(); if (from is { } f) a.InsertKeyFrame(0, f); a.InsertKeyFrame(1, to, ease); a.Duration = TimeSpan.FromMilliseconds(ms); v.StartAnimation("Opacity", a); }
}
