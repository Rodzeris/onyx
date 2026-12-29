using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace Onyx;

public static partial class Carry
{
    /// <summary>Plain files on a disc inside this computer are carried by our own hands, several at a time: Windows' engine spends 5 to 12 ms on each of them, the disc itself less than one. Everything else is left to Windows as before, with its questions and its words: what stands for something else or lies in a cloud, a name that is taken, a file that is held, a right that is missing. Nothing is ever written over here.</summary>
    sealed class Hands(Job job, string? to = null)
    {
        delegate int Step(long all, long done, long partAll, long part, uint n, uint why, IntPtr a, IntPtr b, IntPtr data);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CopyFileExW(string from, string to, Step? step, IntPtr data, IntPtr cut, uint how);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateDirectoryExW(string like, string to, IntPtr s);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool MoveFileExW(string from, string to, uint how);
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool DeleteFileW(string p);
        [DllImport("cldapi", CharSet = CharSet.Unicode)] static extern int CfGetSyncRootInfoByPath(string p, int what, byte[] b, int n, out int got);
        [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern int GetNamedSecurityInfoW(string n, int kind, uint what, IntPtr o, IntPtr g, out IntPtr list, IntPtr s, out IntPtr all);
        [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern int SetNamedSecurityInfoW(string n, int kind, uint what, IntPtr o, IntPtr g, IntPtr list, IntPtr s);
        [DllImport("kernel32")] static extern IntPtr LocalFree(IntPtr p);

        /** files larger than this go one after another, and tell how far they are */ const long Large = 4 << 20;
        /** a link, a thing of a cloud, one that is locked or full of holes */ const FileAttributes Odd = FileAttributes.ReparsePoint | FileAttributes.Offline | FileAttributes.Encrypted | FileAttributes.SparseFile | FileAttributes.Device | (FileAttributes)(0x40000 | 0x400000 | 0x80000 | 0x100000);
        /// <summary>What has been done: of a folder only the folder is told of.</summary>
        internal static bool Theirs => Native.ClassOf(Native.GetForegroundWindow()) switch { "CabinetWClass" => true, "Progman" or "WorkerW" => /* when our desktop lies there it is not theirs */ Veil.Icons().list == IntPtr.Zero, _ => false }; public readonly List<(string was, string now)> Done = new(); /** the person was asked about the room already, and wants to go on */ public bool Asked { get; private set; }

        /** exactly this name: nothing in it is put right by Windows */ static string At(string p) => p.StartsWith(@"\\?\") ? p : @"\\?\" + p;
        readonly Dictionary<string, bool> ours = new(StringComparer.OrdinalIgnoreCase);
        /** a plain folder on a disc that lies in the computer */ bool Ours(string dir) { dir = dir.TrimEnd('\\'); if (ours.TryGetValue(dir, out var yes)) return yes; try { yes = Plain(dir + (dir.Length == 2 ? "\\" : "")); } catch { yes = false; } return ours[dir] = yes; }
        static bool Plain(string dir)
        {
            if (dir.Length < 3 || dir[1] != ':' || dir[2] != '\\' || dir.Length >= 248 || dir.Contains(".{") || Discs.Loose(dir)) return false; var d = new DriveInfo(dir[..3]); if (d.DriveType != DriveType.Fixed || d.DriveFormat != "NTFS") return false;
            var a = File.GetAttributes(At(dir)); if (dir.Length > 3 && ((a & Odd) != 0 || Own_(dir, a))) return false; try { if (CfGetSyncRootInfoByPath(dir, 0, new byte[64], 64, out _) >= 0) return false; } catch (DllNotFoundException) { } catch (EntryPointNotFoundException) { } return true;
        }
        /** a folder that Windows shows as something of its own */ static bool Own_(string dir, FileAttributes a) { if ((a & (FileAttributes.System | FileAttributes.ReadOnly)) == 0) return false; var i = Path.Combine(dir, "desktop.ini"); try { return File.Exists(i) && File.ReadAllText(i).Contains("CLSID", StringComparison.OrdinalIgnoreCase); } catch { /* what cannot be known is left to Windows */ return true; } }
        static bool Fair(string path) => path.Length < 248 && path[^1] is not ('.' or ' ' or '\\') && !path.Contains(".{") && !path.EndsWith(@"\desktop.ini", StringComparison.OrdinalIgnoreCase);
        /** a page and the folder with its pictures go together: Windows knows how */ static bool Paired(string path, bool folder) { string dir = Path.GetDirectoryName(path)!, n = Path.GetFileName(path); if (!folder) return Path.GetExtension(n).StartsWith(".htm", StringComparison.OrdinalIgnoreCase) && Directory.EnumerateDirectories(dir, Path.GetFileNameWithoutExtension(n) + "*").Any(); int k = n.LastIndexOfAny(['_', '.', '-', ' ']); return k > 0 && (File.Exists(Path.Combine(dir, n[..k] + ".htm")) || File.Exists(Path.Combine(dir, n[..k] + ".html"))); }

        /* ---- what there is to do ---- */
        sealed record Load(string From, string To, long Size, DateTime When, Nest? In, int Top);
        sealed class Nest(string from, string to, Nest? up, int top)
        {
            public readonly string From = from, To = to; public readonly Nest? Up = up; public readonly int Top = top; /** nothing lies in it: it keeps its date, as with Windows */ public DateTime? Bare; int state; public bool There => state > 0; public bool Refused { get; private set; }
            public bool Make() { if (state != 0) return state > 0; lock (this) { if (state != 0) return state > 0; if (Up != null && !Up.Make()) { state = -1; return false; } bool good = CreateDirectoryExW(At(From), At(To), IntPtr.Zero); if (good && Bare is { } t) try { Directory.SetLastWriteTimeUtc(At(To), t); } catch { } Refused = !good; state = good ? 1 : -1; return good; } }
        }
        readonly List<Load> loads = new(); readonly List<Nest> nests = new(); /** what is left to Windows, the folder it lies in, and the number of the thing it belongs to */ readonly List<(Take what, Nest? In, int Top)> rest = new();
        static readonly EnumerationOptions Every = new() { AttributesToSkip = 0, IgnoreInaccessible = false, ReturnSpecialDirectories = false, BufferSize = 65536 };
        /** a link or the like was met: Windows copies those in a way of its own, so the whole folder is left to it */ bool odd;
        void Walk(Nest n)
        {
            if (job.Stop || odd) return; job.Now = Path.GetFileName(n.From); List<(string name, FileAttributes a, long size, DateTime when)> in_; try { in_ = new FileSystemEnumerable<(string, FileAttributes, long, DateTime)>(At(n.From), (ref FileSystemEntry e) => (e.FileName.ToString(), e.Attributes, e.Length, e.LastWriteTimeUtc.UtcDateTime), Every).ToList(); }
            catch (Exception x) when (x is IOException or UnauthorizedAccessException) { rest.Add((new(n.From, Path.GetDirectoryName(n.To)!, null, null), n.Up, n.Top)); return; } nests.Add(n);
            foreach (var (name, a, size, when) in in_) { string f = n.From + "\\" + name, t = n.To + "\\" + name; bool folder = (a & FileAttributes.Directory) != 0; if ((a & Odd) != 0 || folder && Own_(f, a)) { odd = true; return; } if (!Fair(f) && !name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase) || f.Length >= 248 || t.Length >= 248) { rest.Add((new(f, n.To, null, null), n, n.Top)); continue; } if (folder) Walk(new(f, t, n, n.Top) { Bare = when }); else loads.Add(new(f, t, size, when, n, n.Top)); } if (in_.Count > 0) n.Bare = null;
        }
        /** a disc that turns has one arm: there one after another is the fastest */ int Many(params string[] places) => places.Any(Discs.Turns) ? 1 : Math.Clamp(Environment.ProcessorCount / 2, 1, Math.Min(4, loads.Count));

        /* ---- the doing ---- */
        long bytes, all; int items, count; volatile bool full; readonly object one = new();
        void Wait() { while (job.Paused && !job.Stop) Thread.Sleep(40); }
        void Did(long more) { lock (one) { bytes += more; items++; job.At((ulong)(bytes + items), (ulong)(all + count), (ulong)bytes, (ulong)all, (ulong)items, (ulong)count); } }
        void Each(int hands, Action<Load, int> what, bool sorted)
        {
            var many = new Queue<Load>(loads.Where(l => !sorted || l.Size < Large)); var few = new Queue<Load>(sorted ? loads.Where(l => l.Size >= Large) : []); Parallel.For(0, hands, new ParallelOptions { MaxDegreeOfParallelism = hands }, h =>
            {
                while (true) { Wait(); if (job.Stop || full) return; Load? l; if (few.Count > 0 && h == 0) l = few.Dequeue(); else lock (many) if (!many.TryDequeue(out l)) return; job.Now = Path.GetFileName(l.From) is var n && n.EndsWith(Mark) ? n[..^Mark.Length] : n; what(l, h); }
            });
        }
        /** by its number: copied, moved */ bool[] came = [];
        bool Copy(Load l, int h)
        {
            if (l.In != null && !l.In.Make()) return false; Going(l, h); long told = 0, at = Environment.TickCount64; Step? step = l.Size < Large ? null : (_, done, _, _, _, _, _, _, _) => { Wait(); if (job.Stop) return 1; /* still at it: the note stays as young as the file */ if (Environment.TickCount64 - at > 2000) { at = Environment.TickCount64; Going(l, h); } lock (one) { bytes += done - told; told = done; job.At((ulong)(bytes + items), (ulong)(all + count), (ulong)bytes, (ulong)all, (ulong)items, (ulong)count); } return 0; };
            /* 1 = never over another one. When it is stopped, or fails, Windows takes back the half of it */ if (CopyFileExW(At(l.From), At(l.To), step, IntPtr.Zero, IntPtr.Zero, 1)) { Went(h); if (l.In == null) came[l.Top] = true; Did(l.Size - told); return true; }
            int why = Marshal.GetLastWin32Error(); lock (one) bytes -= told; if (job.Stop) return false; if (why is 112 or 39) full = true; Leave_(l); return false;
        }
        void Leave_(Load l) { lock (rest) rest.Add((new(l.From, Path.GetDirectoryName(l.To)!, null, null), l.In, l.Top)); }
        /** what a file may be read by comes from the folder it lies in: after a move from the new one, as Windows does it */ static bool Renew(string p) { if (GetNamedSecurityInfoW(At(p), 1, 4, IntPtr.Zero, IntPtr.Zero, out var list, IntPtr.Zero, out var all) != 0) return false; try { return SetNamedSecurityInfoW(At(p), 1, 4, IntPtr.Zero, IntPtr.Zero, list, IntPtr.Zero) == 0; } finally { LocalFree(all); } }
        bool Shift(Load l) { if (!MoveFileExW(At(l.From), At(l.To), 0)) return false; /* its rights cannot be put right: back, and Windows may try */ return Renew(l.To) || !MoveFileExW(At(l.To), At(l.From), 0); }

        /* ---- a power cut, or somebody who ends us by force: each hand has a line of its own that says which file it is at, and the half of it is taken away at the next start ---- */
        const int Line = 2048; Microsoft.Win32.SafeHandles.SafeFileHandle? log; string logAt = "";
        void Log(bool on) { try { if (on) { logAt = Path.Combine(Directory.CreateDirectory(Path.GetDirectoryName(Book)!).FullName, $"carry.{Guid.NewGuid().ToString("N")[..8]}.now"); log = File.OpenHandle(logAt, FileMode.CreateNew, FileAccess.Write, FileShare.None); } else if (log != null) { log.Dispose(); log = null; File.Delete(logAt); } } catch (Exception x) { App.Note(x); } }
        void Going(Load l, int h) { if (log == null) return; try { var b = new byte[Line]; System.Text.Encoding.UTF8.GetBytes($"{l.To}\n{l.From}\n{l.Size}\n{l.When.Ticks}\n", b); RandomAccess.Write(log, b, h * Line); /* a large one is worth a note that outlives a power cut */ if (l.Size >= Large) RandomAccess.FlushToDisk(log); } catch (Exception x) when (x is IOException or ArgumentException or ObjectDisposedException) { } }
        /** whole: from now on it is the person's, and may be written to */ void Went(int h) { if (log == null) return; try { RandomAccess.Write(log, [0], h * Line); } catch (Exception x) when (x is IOException or ObjectDisposedException) { } }
        /// <summary>Asked once at the start. Only what was made while that work went on, is not what it should have become, and still lies whole where it came from is taken away.</summary>
        internal static void Mend()
        {
            string[] l; try { l = Directory.GetFiles(Path.GetDirectoryName(Book)!, "carry.*.now"); } catch { return; } foreach (var f in l) try
            {
                byte[] all; /* one that is held is not over yet */ using (var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.None)) { all = new byte[s.Length]; s.ReadExactly(all); } DateTime began = File.GetCreationTimeUtc(f).AddSeconds(-2), over = File.GetLastWriteTimeUtc(f).AddSeconds(10); for (int i = 0; i + 1 < all.Length; i += Line)
                {
                    if (all[i] == 0) continue; var p = System.Text.Encoding.UTF8.GetString(all, i, Math.Min(Line, all.Length - i)).Split('\n'); if (p.Length < 5 || !long.TryParse(p[2], out var size) || !long.TryParse(p[3], out var when) || !File.Exists(At(p[1]))) continue; var t = new FileInfo(At(p[0])); if (!t.Exists || t.Length == size && t.LastWriteTimeUtc.Ticks == when || t.CreationTimeUtc < began || t.CreationTimeUtc > over || t.LastWriteTimeUtc > over) continue; if (t.IsReadOnly) t.IsReadOnly = false; t.Delete();
                }
                File.Delete(f);
            }
            catch (Exception x) { App.Note(x); }
        }

        /// <summary>Does what it can, and gives back what is left to Windows.</summary>
        public List<Take> Bring(List<Take> what, bool move)
        {
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var left = new List<Take>(); came = new bool[what.Count]; var tops = new Nest?[what.Count];
            for (int i = 0; i < what.Count && !job.Stop; i++)
            {
                var t = what[i]; try
                {
                    var end = Path.Combine(t.Dir, t.Name ?? Path.GetFileName(t.From)); if (!taken.Add(end) || !Fair(t.From) || !Fair(end) || !Ours(t.Dir) || Path.GetDirectoryName(t.From) is not { } from || !Ours(from) || move && !string.Equals(t.From[..2], end[..2], StringComparison.OrdinalIgnoreCase)) { left.Add(t); continue; }
                    var f = new FileInfo(At(t.From)); var a = f.Attributes; bool folder = (a & FileAttributes.Directory) != 0; if ((int)a == -1 || (a & Odd) != 0 || move && folder || folder && Own_(t.From, a) || Paired(t.From, folder) || Look(At(end), out _)) { left.Add(t); continue; }
                    if (folder) { int l = loads.Count, n = nests.Count, r = rest.Count; odd = false; tops[i] = new(t.From, end, null, i) { Bare = f.LastWriteTimeUtc }; Walk(tops[i]!); if (odd) { loads.RemoveRange(l, loads.Count - l); nests.RemoveRange(n, nests.Count - n); rest.RemoveRange(r, rest.Count - r); tops[i] = null; left.Add(t); } } else loads.Add(new(t.From, end, move ? 0 : f.Length, f.LastWriteTimeUtc, null, i));
                }
                catch (Exception x) when (x is IOException or UnauthorizedAccessException or ArgumentException) { left.Add(t); }
            }
            if (job.Stop) return []; if (loads.Count + nests.Count + rest.Count == 0) return left; count = loads.Count; all = loads.Sum(l => l.Size);
            if (!move && to != null && Room(to) is >= 0 and var room && room < all) { job.Asking = true; if (!Questions.Room(to, all, room)) job.Stop = true; job.Asking = false; Asked = true; if (job.Stop) return []; }
            began = true; try
            {
                if (!move) Log(true); var some = loads.Count > 0 ? loads[0] : null; if (some != null) Each(/* names are changed by one hand: several would only stand in each other's way, 25 times slower */ move ? 1 : Many(some.From, some.To), move ? (l, _) => { if (Shift(l)) { came[l.Top] = true; Did(0); } else Leave_(l); } : (l, h) => Copy(l, h), !move); if (!job.Stop && !full) foreach (var n in nests) n.Make();
            }
            finally { Log(false); for (int i = 0; i < what.Count; i++) if (came[i]) Done.Add((what[i].From, Path.Combine(what[i].Dir, what[i].Name ?? Path.GetFileName(what[i].From)))); else if (tops[i] is { There: true } n) Done.Add((n.From, n.To)); }
            if (job.Stop) return []; if (full) { /* no more room: Windows says so for each that is left */ var told = rest.Select(r => r.what.From).ToHashSet(); foreach (var l in loads) if (!told.Contains(l.From) && (l.In == null ? !came[l.Top] : !Look(At(l.To), out _))) Leave_(l); }
            foreach (var n in nests) if (n.Refused) { if (n.Up == null) left.Add(what[n.Top]); else left.Add(new(n.From, n.Up.To, null, null)); } foreach (var (t, n, top) in rest) if (n == null) left.Add(what[top]); else if (n.Make()) left.Add(t); return left;
        }
        /// <summary>Away for good: only plain files, never what is in a folder. Gives back what is left to Windows.</summary>
        public List<string> Drop(List<string> what)
        {
            var left = new List<string>(); foreach (var f in what) try { if (!Fair(f) || Path.GetDirectoryName(f) is not { } dir || !Ours(dir)) { left.Add(f); continue; } var a = File.GetAttributes(At(f)); if ((a & (Odd | FileAttributes.Directory)) != 0 || Paired(f, false)) { left.Add(f); continue; } loads.Add(new(f, "", 0, default, null, 0)); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { left.Add(f); }
            if (loads.Count == 0) return left; began = true; count = loads.Count; Each(Many(loads[0].From), (l, _) => { var a = FileAttributes.Normal; try { a = File.GetAttributes(At(l.From)); if ((a & FileAttributes.ReadOnly) != 0) File.SetAttributes(At(l.From), a & ~FileAttributes.ReadOnly); } catch { } if (DeleteFileW(At(l.From))) { Did(0); return; } if ((a & FileAttributes.ReadOnly) != 0) try { File.SetAttributes(At(l.From), a); } catch { } lock (left) left.Add(l.From); }, false); return left;
        }
    }
}
