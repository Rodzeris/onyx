using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Onyx;

/// <summary>What a document looks like from outside: the first page of a PDF. Windows itself has none without other programs.</summary>
static class Covers
{
    public static bool On => Kept.Get("pages", "1") == "1"; static bool Is(string p, params string[] ends) => ends.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase); public static bool Page(string p) => On && Is(p, ".pdf");
    static readonly Dictionary<string, BitmapSource?> had = new(); public static void Clear() { lock (had) had.Clear(); }
    /** it can still be moved, renamed and thrown away while we look at it */ static FileStream Read(string p) => new(p, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    /// <summary>A PDF to be read page by page; the file stays free for everybody else.</summary>
    public static async Task<(Windows.Data.Pdf.PdfDocument doc, IDisposable file)> Open(string path) { var s = Read(path); try { return (await Windows.Data.Pdf.PdfDocument.LoadFromStreamAsync(s.AsRandomAccessStream()), s); } catch { s.Dispose(); throw; } }
    /// <summary>The first page, so large on its longer side. Null when it is locked with a word or broken. For the threads of the pictures only.</summary>
    public static BitmapSource? First(string path, int size)
    {
        string key; try { var i = new FileInfo(path); if (i.Length is 0 or > 200 << 20) return null; key = $"{path}|{i.LastWriteTimeUtc.Ticks}|{size}"; } catch { return null; } lock (had) if (had.TryGetValue(key, out var b)) return b;
        BitmapSource? made = null; try { var t = Task.Run(async () => { var (doc, file) = await Open(path); using (file) { if (doc.PageCount == 0) return null; using var p = doc.GetPage(0); double k = size / Math.Max(p.Size.Width, p.Size.Height); using var o = new Windows.Storage.Streams.InMemoryRandomAccessStream(); await p.RenderToStreamAsync(o, new Windows.Data.Pdf.PdfPageRenderOptions { DestinationWidth = (uint)Math.Max(1, Math.Round(p.Size.Width * k)), DestinationHeight = (uint)Math.Max(1, Math.Round(p.Size.Height * k)) }); var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = o.AsStreamForRead(); i.EndInit(); i.Freeze(); return (BitmapSource?)i; } }); if (t.Wait(6000)) made = t.Result; } catch (Exception) { }
        lock (had) { if (had.Count > 160) had.Clear(); had[key] = made; } return made;
    }
}
