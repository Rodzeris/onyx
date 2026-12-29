using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32.SafeHandles;

namespace Onyx;

/// <summary>Windows' own reader of pictures, asked without WPF between: WPF counts the whole photo, some fifty megabytes, for every small picture made of it, and has all of the program stand still to sweep them away. What cannot be read here is read as before.</summary>
static unsafe class Reader
{
    [DllImport("ole32")] static extern int CoCreateInstance(in Guid c, IntPtr outer, uint where, in Guid i, out IntPtr p); [DllImport("ole32")] static extern int PropVariantClear(byte* v);
    static readonly Guid Maker = new("cacaf262-9370-4615-a13b-9f5539da4c0a"), Face = new("ec5ec8a9-c395-4314-9c77-54d7a935ff70"), Solid = new("6fddc324-4e03-4bfe-b185-3d77768dc910");
    static readonly Lazy<IntPtr> maker = new(() => { Marshal.ThrowExceptionForHR(CoCreateInstance(Maker, IntPtr.Zero, 1, Face, out var p)); return p; });
    static void** Of(IntPtr p) => *(void***)p; static void Good(int hr) { if (hr < 0) throw new COMException("picture", hr); } static void Free(IntPtr p) { if (p != IntPtr.Zero) Marshal.Release(p); }
    static IntPtr Make(int n) { IntPtr p; var m = maker.Value; Good(((delegate* unmanaged<IntPtr, IntPtr*, int>)Of(m)[n])(m, &p)); return p; }

    /// <summary>How large it is as it lies in the file, and how it was held (1 to 8). With a size also the picture, no larger than that, not turned yet.</summary>
    public static (int w, int h, int turn, BitmapSource? pic)? Read(SafeFileHandle file, int size)
    {
        IntPtr whole = 0, one = 0, less = 0, plain = 0; try
        {
            var m = maker.Value; Good(((delegate* unmanaged<IntPtr, IntPtr, IntPtr, int, IntPtr*, int>)Of(m)[5])(m, file.DangerousGetHandle(), 0, 0, &whole)); Good(((delegate* unmanaged<IntPtr, uint, IntPtr*, int>)Of(whole)[13])(whole, 0, &one)); int w, h; Good(((delegate* unmanaged<IntPtr, int*, int*, int>)Of(one)[3])(one, &w, &h)); int turn = Turn(one); if (size == 0) return (w, h, turn, null);
            /* one with a colour profile of its own: WPF turns its colours into ours, here they would stay pale */ uint tones = 0; ((delegate* unmanaged<IntPtr, uint, IntPtr*, uint*, int>)Of(one)[9])(one, 0, null, &tones); if (tones > 0) return null;
            int tw = w, th = h; var now = one; if (Math.Max(w, h) > size) { if (w >= h) { tw = size; th = Math.Max(1, (int)((long)size * h / w)); } else { th = size; tw = Math.Max(1, (int)((long)size * w / h)); } less = Make(11); Good(((delegate* unmanaged<IntPtr, IntPtr, int, int, int, int>)Of(less)[8])(less, one, tw, th, 3)); now = less; }
            plain = Make(10); var p = Solid; Good(((delegate* unmanaged<IntPtr, IntPtr, Guid*, int, IntPtr, double, int, int>)Of(plain)[8])(plain, now, &p, 0, 0, 0, 0)); int all = checked(tw * th * 4); using var px = new Images.Points(all); Good(((delegate* unmanaged<IntPtr, IntPtr, int, int, byte*, int>)Of(plain)[7])(plain, 0, tw * 4, all, px.At));
            var s = BitmapSource.Create(tw, th, 96, 96, PixelFormats.Pbgra32, null, (IntPtr)px.At, all, tw * 4); s.Freeze(); return (w, h, turn, s);
        }
        catch (COMException) { return null; } finally { Free(plain); Free(less); Free(one); Free(whole); }
    }
    static int Turn(IntPtr one)
    {
        IntPtr about; if (((delegate* unmanaged<IntPtr, IntPtr*, int>)Of(one)[8])(one, &about) < 0 || about == 0) return 1; var v = stackalloc byte[24]; new Span<byte>(v, 24).Clear(); try { fixed (char* name = "System.Photo.Orientation") if (((delegate* unmanaged<IntPtr, char*, byte*, int>)Of(about)[5])(about, name, v) >= 0 && *(ushort*)v == 18) return *(ushort*)(v + 8); return 1; } finally { PropVariantClear(v); Free(about); }
    }
}
