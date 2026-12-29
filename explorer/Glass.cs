using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Onyx;

/// <summary>Smoked glass: takes what lies behind a place on the screen, blurs and darkens it, and bends it along the edge the way a thick pane does.</summary>
public static unsafe class Glass
{
    public static byte[]? Behind(int x, int y, int w, int h)
    {
        var screen = Native.GetDC(IntPtr.Zero); var dc = Native.CreateCompatibleDC(screen); var info = new Native.BitmapInfo { Size = 40, Width = w, Height = -h, Planes = 1, Bits = 32 };
        var bmp = Native.CreateDIBSection(dc, ref info, 0, out var bits, IntPtr.Zero, 0); try { if (bmp == IntPtr.Zero) return null; var old = Native.SelectObject(dc, bmp); Native.BitBlt(dc, 0, 0, w, h, screen, x, y, 0x00CC0020); Native.SelectObject(dc, old); var px = new byte[w * h * 4]; Marshal.Copy(bits, px, 0, px.Length); return px; }
        finally { Native.DeleteObject(bmp); Native.DeleteDC(dc); Native.ReleaseDC(IntPtr.Zero, screen); }
    }
    /// <summary>The whole pane with its shadow, w × h pixels; the pane itself begins `pad` pixels in. `s` = pixels per unit.</summary>
    public static BitmapSource Pane(byte[] from, int w, int h, int pad, double radius, double s, Color? tone = null)
    {
        const int K = 4; int sw = (w + K - 1) / K, sh = (h + K - 1) / K; var small = new float[sw * sh * 3];
        Parallel.For(0, sh, y => { for (int x = 0; x < sw; x++) { float r = 0, g = 0, b = 0; int n = 0; for (int j = y * K; j < Math.Min(h, y * K + K); j++) for (int i = x * K; i < Math.Min(w, x * K + K); i++) { int o = (j * w + i) * 4; b += from[o]; g += from[o + 1]; r += from[o + 2]; n++; } int q = (y * sw + x) * 3; if (n > 0) { small[q] = b / n; small[q + 1] = g / n; small[q + 2] = r / n; } } });
        var soft = small; int rad = Math.Max(2, (int)(7 * s)); for (int i = 0; i < 3; i++) { soft = Row(soft, sw, sh, rad); soft = Turn(Row(Turn(soft, sw, sh), sh, sw, rad), sh, sw); }
        var bent = small; for (int i = 0; i < 2; i++) { bent = Row(bent, sw, sh, 1); bent = Turn(Row(Turn(bent, sw, sh), sh, sw, 1), sh, sw); }
        double pw = w - pad * 2, ph = h - pad * 2, cx = w / 2.0, cy = h / 2.0, rim = 11 * s, t0 = tone?.B ?? 16, t1 = tone?.G ?? 13, t2 = tone?.R ?? 14; var o2 = new byte[w * h * 4]; radius *= s;
        double[] ink = tone == null ? [Theme.Shade(.035).B, Theme.Shade(.035).G, Theme.Shade(.035).R] : [12 + t0 * .1, 11 + t1 * .1, 12 + t2 * .1];
        Parallel.For(0, h, y =>
        {
            Span<double> c = stackalloc double[3], f = stackalloc double[3];
            for (int x = 0; x < w; x++)
            {
                double px = x + .5 - cx, py = y + .5 - cy, qx = Math.Abs(px) - pw / 2 + radius, qy = Math.Abs(py) - ph / 2 + radius, mx = Math.Max(qx, 0), my = Math.Max(qy, 0), len = Math.Sqrt(mx * mx + my * my), d = len + Math.Min(Math.Max(qx, qy), 0) - radius; int o = (y * w + x) * 4;
                double inside = Math.Clamp(.5 - d, 0, 1), sd = Shadow(px, py - 9 * s, pw, ph, radius), shade = .36 * Math.Exp(-Math.Pow(Math.Max(sd + 6 * s, 0) / (17 * s), 2)) + .12 * Math.Exp(-Math.Pow(Math.Max(d, 0) / (2.5 * s), 2)); if (shade < .003 && inside <= 0) continue;
                double nx, ny; if (len > 0) { nx = mx / len * Math.Sign(px); ny = my / len * Math.Sign(py); } else if (qx > qy) { nx = Math.Sign(px); ny = 0; } else { nx = 0; ny = Math.Sign(py); }
                double b = 0, g = 0, r = 0;
                if (inside > 0)
                {
                    double e = Math.Clamp(1 + d / rim, 0, 1), lens = e * e * e, push = -lens * 26 * s; Sample(soft, sw, sh, x / (double)K, y / (double)K, c); Sample(bent, sw, sh, (x + nx * push) / K, (y + ny * push) / K, f);
                    double k = Math.Min(1, e * 1.5) * .75; for (int i = 0; i < 3; i++) c[i] += (f[i] - c[i]) * k; double l = c[0] * .11 + c[1] * .59 + c[2] * .3; for (int i = 0; i < 3; i++) c[i] = Math.Max(0, l + (c[i] - l) * 1.2);
                    /* what lies behind only breathes through: the words come first */ double dark = .84 - .14 * lens, high = Math.Clamp(1 - (py + ph / 2) / (190 * s), 0, 1), lift = 11 * high * high; for (int i = 0; i < 3; i++) c[i] = Math.Min(c[i], 210) * (1 - dark) + ink[i] * dark;
                    /* light from above lands on the upper edge and comes out, weaker, at the lower one */
                    double line = Math.Clamp(1 - Math.Abs(d + .75 * s) / (.8 * s), 0, 1), lit = .075 + .15 * Math.Pow(Math.Max(0, -ny * .85 - nx * .4), 1.4) + .03 * Math.Pow(Math.Max(0, ny * .8 + nx * .5), 2), add = line * lit * 255 + lens * 3 + lift; b = c[0] + add; g = c[1] + add; r = c[2] + add;
                }
                double grain = ((x * 73856093 ^ y * 19349663) & 255) / 255.0 - .5; double a = inside + (1 - inside) * shade;
                o2[o] = Byte(b * inside + grain * inside); o2[o + 1] = Byte(g * inside + grain * inside); o2[o + 2] = Byte(r * inside + grain * inside); o2[o + 3] = Byte(a * 255); if (o2[o] > o2[o + 3]) o2[o] = o2[o + 3]; if (o2[o + 1] > o2[o + 3]) o2[o + 1] = o2[o + 3]; if (o2[o + 2] > o2[o + 3]) o2[o + 2] = o2[o + 3];
            }
        });
        var bs = BitmapSource.Create(w, h, 96 * s, 96 * s, PixelFormats.Pbgra32, null, o2, w * 4); bs.Freeze(); return bs;
    }
    static double Shadow(double x, double y, double w, double h, double r) { double qx = Math.Abs(x) - w / 2 + r, qy = Math.Abs(y) - h / 2 + r, a = Math.Max(qx, 0), b = Math.Max(qy, 0); return Math.Sqrt(a * a + b * b) + Math.Min(Math.Max(qx, qy), 0) - r; }
    static byte Byte(double v) => (byte)Math.Clamp(v + .5, 0, 255);
    static void Sample(float[] p, int w, int h, double x, double y, Span<double> o) { x = Math.Clamp(x - .5, 0, w - 1.001); y = Math.Clamp(y - .5, 0, h - 1.001); int i = (int)x, j = (int)y; double u = x - i, v = y - j; int i2 = Math.Min(i + 1, w - 1), j2 = Math.Min(j + 1, h - 1); for (int c = 0; c < 3; c++) o[c] = (p[(j * w + i) * 3 + c] * (1 - u) + p[(j * w + i2) * 3 + c] * u) * (1 - v) + (p[(j2 * w + i) * 3 + c] * (1 - u) + p[(j2 * w + i2) * 3 + c] * u) * v; }
    static float[] Row(float[] p, int w, int h, int r) { var o = new float[p.Length]; float k = 1f / (2 * r + 1); Parallel.For(0, h, y => { for (int c = 0; c < 3; c++) { float sum = 0; int At(int x) => (y * w + Math.Clamp(x, 0, w - 1)) * 3 + c; for (int i = -r; i <= r; i++) sum += p[At(i)]; for (int x = 0; x < w; x++) { o[(y * w + x) * 3 + c] = sum * k; sum += p[At(x + r + 1)] - p[At(x - r)]; } } }); return o; }
    static float[] Turn(float[] p, int w, int h) { var o = new float[p.Length]; Parallel.For(0, h, y => { for (int x = 0; x < w; x++) for (int c = 0; c < 3; c++) o[(x * h + y) * 3 + c] = p[(y * w + x) * 3 + c]; }); return o; }
}
