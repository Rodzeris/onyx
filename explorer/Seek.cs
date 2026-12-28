using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Enumeration;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;

namespace Onyx;

/// <summary>What somebody looks for: several words must all be there, in any order, with or without their dots and hooks; `*` and `?` stand for anything.</summary>
public sealed class Quest
{
    static readonly CompareInfo How = CultureInfo.InvariantCulture.CompareInfo; const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace; public readonly string Text; public readonly string[] Words; readonly bool[] plain, wild;
    public Quest(string text)
    {
        Text = text.Trim(); var l = new List<string>(); foreach (var (part, i) in Text.Split('"').Select((p, i) => (p, i))) if (i % 2 == 1) { if (part.Trim() != "") l.Add(part.Trim()); } else l.AddRange(part.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        Words = l.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(); plain = Words.Select(w => w.All(char.IsAscii)).ToArray(); wild = Words.Select(w => w.AsSpan().IndexOfAny('*', '?') >= 0).ToArray();
    }
    public bool Empty => Words.Length == 0;
    public bool Fits(string name) { for (int i = 0; i < Words.Length; i++) if (At(name, i).at < 0) return false; return Words.Length > 0; }
    /** where a word stands in the name; -1 = it does not */ (int at, int n) At(string name, int i)
    {
        var w = Words[i]; if (wild[i]) { int cut = w.Trim('*').IndexOfAny(['*', '?']); if (!FileSystemName.MatchesSimpleExpression(w, name)) return (-1, 0); var bare = w.Trim('*'); int p = cut >= 0 || bare == "" ? -1 : name.LastIndexOf(bare, StringComparison.OrdinalIgnoreCase); return p < 0 ? (0, 0) : (p, bare.Length); }
        int at = name.IndexOf(w, StringComparison.OrdinalIgnoreCase); if (at >= 0) return (at, w.Length); if (plain[i] && Plain(name)) return (-1, 0); at = How.IndexOf(name, w, Loose, out int n); return (at, n);
    }
    static bool Begins(string s, int at) => at == 0 || !char.IsLetterOrDigit(s[at - 1]) || char.IsUpper(s[at]) && char.IsLower(s[at - 1]);
    /** the same, but where a word of the name begins with it rather than in the middle of one */ (int at, int n) Best(string name, int i) { var a = At(name, i); if (a.at <= 0 || a.n == 0 || wild[i] || Begins(name, a.at)) return a; for (int from = a.at + 1; from < name.Length;) { int p = How.IndexOf(name, Words[i], from, name.Length - from, Loose); if (p < 0) break; if (Begins(name, p)) { How.IndexOf(name.AsSpan(p), Words[i], Loose, out int n); return (p, n); } from = p + 1; } return a; }
    static bool Plain(string s) { foreach (var c in s) if (c > 127) return false; return true; }
    /// <summary>How well a name fits, 0 the best: the name itself, its beginning, the beginning of a word, somewhere.</summary>
    public int Rank(string name)
    {
        var bare = Path.GetFileNameWithoutExtension(name); if (How.Compare(bare, Text, Loose) == 0 || How.Compare(name, Text, Loose) == 0) return 0; int worst = 1; for (int i = 0; i < Words.Length; i++) { int at = Best(name, i).at; int r = at == 0 ? 1 : at > 0 && Begins(name, at) ? 2 : 3; if (i == 0 || r > worst) worst = Math.Max(worst, r); } return worst;
    }
    /// <summary>The letters of the name that were asked for.</summary>
    public IEnumerable<(int at, int n)> Marks(string name) { for (int i = 0; i < Words.Length; i++) { var (at, n) = Best(name, i); if (at >= 0 && n > 0 && at + n <= name.Length) yield return (at, n); } }
}

/// <summary>Looks through everything below a place: Windows' own index answers at once and knows the words inside files, several hands walk through the folders and find what it does not know.</summary>
static class Seek
{
    public const int Most = 1000; /** the index of Windows is asked too */ public static bool On => Kept.Get("seekindex", "1") == "1"; public readonly record struct Hit(FileSystemInfo What, string Root, bool Within);
    /// <summary>Tells of every thing found, from several threads at once; ends when all is seen, `on` says no or the time is over.</summary>
    public static void Go(IReadOnlyList<string> roots, Quest w, Func<bool> on, Action<Hit> each)
    {
        var end = DateTime.UtcNow.AddSeconds(25); bool Goes() => on() && DateTime.UtcNow < end; Thread? asked = null; if (On && Environment.TickCount64 > rests && roots.Any(Fast)) { asked = new Thread(() => { try { if (Runs()) Index(roots.Where(Fast).ToList(), w, Goes, each); else rests = Environment.TickCount64 + 60000; } catch (Exception x) { /* it does not answer: the hands go on without it, and it is asked again later */ rests = Environment.TickCount64 + 600000; App.Note(x.InnerException ?? x); } }) { IsBackground = true, Name = "seek index" }; asked.Start(); }
        Walk(roots, Goes, (i, root) => { if (w.Fits(i.Name)) each(new(i, root, false)); }); if (asked != null) { /* the hands have seen every name: only words inside files can still come */ long last = Environment.TickCount64 + 6000; while (Goes() && Environment.TickCount64 < last && !asked.Join(100)) { } }
    }
    static long rests; [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern IntPtr OpenSCManagerW(string? machine, string? book, uint access); [DllImport("advapi32", CharSet = CharSet.Unicode)] static extern IntPtr OpenServiceW(IntPtr m, string name, uint access); [DllImport("advapi32")] static extern bool QueryServiceStatus(IntPtr s, int[] status); [DllImport("advapi32")] static extern bool CloseServiceHandle(IntPtr h);
    /// <summary>Is Windows' index at work? On some computers it is turned off, and asking would only make one wait.</summary>
    internal static bool Runs() { var m = OpenSCManagerW(null, null, 1); if (m == IntPtr.Zero) return true; try { var s = OpenServiceW(m, Environment.GetEnvironmentVariable("ONYX_INDEX") ?? "WSearch", 4); if (s == IntPtr.Zero) return false; try { var i = new int[7]; return !QueryServiceStatus(s, i) || i[1] == 4; } finally { CloseServiceHandle(s); } } finally { CloseServiceHandle(m); } }
    /// <summary>The same, kept as things in one list that is told of as it grows; `make` says what a find looks like, or null when it is not wanted.</summary>
    public static void Gather(IReadOnlyList<string> roots, Quest w, Func<bool> on, Func<Hit, Thing?> make, Action<List<Thing>> tell)
    {
        var found = new Dictionary<string, Thing>(StringComparer.OrdinalIgnoreCase); int news = 0; bool over = false; using var clock = new Timer(_ => { List<Thing> l; lock (found) { if (over || news == 0) return; news = 0; l = found.Values.ToList(); } tell(l); }, null, 120, 350);
        try
        {
            Go(roots, w, () => on() && found.Count < Most, h =>
            {
                var p = h.What.FullName; bool named = false; lock (found) if (found.TryGetValue(p, out var had)) { /* known by its words, now by its name */ if (!had.Within || h.Within) return; named = true; } var t = make(h); if (t != null) { t.Within = h.Within; t.Sought = w; } else if (!named) return;
                lock (found) { if (t == null) { found.Remove(p); news++; } else if (found.TryGetValue(p, out var now) ? now.Within && !t.Within : found.Count < Most) { found[p] = t; news++; } }
            });
        }
        catch (Exception x) { App.Note(x); }
        List<Thing>? last = null; lock (found) { over = true; if (news > 0) last = found.Values.ToList(); } if (last != null) tell(last);
    }
    static bool Fast(string root) { try { return root.Length > 1 && root[1] == ':' && !Discs.Loose(root); } catch { return false; } }

    /* ---- by hand ---- */
    static readonly HashSet<string> never = new(StringComparer.OrdinalIgnoreCase) { "node_modules", ".git", "$Recycle.Bin", "System Volume Information" }, late = new(StringComparer.OrdinalIgnoreCase) { "Windows", "Program Files", "Program Files (x86)", "ProgramData", "Windows.old" };
    /** a link to another place would be gone through twice, or for ever; what lies in the cloud only looks like one */ static bool Link(FileSystemInfo i) { if ((i.Attributes & FileAttributes.ReparsePoint) == 0) return false; try { return i.LinkTarget != null; } catch { return true; } }
    static void Walk(IReadOnlyList<string> roots, Func<bool> on, Action<FileSystemInfo, string> each)
    {
        var near = new Queue<(string dir, string root)>(roots.Select(r => (r, r))); var far = new Queue<(string dir, string root)>(); int busy = 0; var key = new object(); var how = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = Ends.Unseen, BufferSize = 32768 };
        void Hand()
        {
            while (true)
            {
                (string dir, string root) a; bool back; lock (key) { while (near.Count == 0 && far.Count == 0) { if (busy == 0 || !on()) { Monitor.PulseAll(key); return; } Monitor.Wait(key, 100); } back = near.Count == 0; a = back ? far.Dequeue() : near.Dequeue(); busy++; }
                var more = new List<(string, bool)>(); try { bool drive = a.dir.Length <= 3; foreach (var i in new DirectoryInfo(a.dir).EnumerateFileSystemInfos("*", how)) { if (!on()) break; each(i, a.root); if (i is DirectoryInfo && !never.Contains(i.Name) && !Link(i)) more.Add((i.FullName, back || drive && late.Contains(i.Name))); } } catch { }
                lock (key) { foreach (var (d, l) in more) (l ? far : near).Enqueue((d, a.root)); busy--; Monitor.PulseAll(key); } if (!on()) return;
            }
        }
        int hands = roots.All(Fast) ? Math.Clamp(Environment.ProcessorCount / 2, 2, 5) : 2; var l = Enumerable.Range(1, hands - 1).Select(_ => { var t = new Thread(Hand) { IsBackground = true, Name = "seek", Priority = ThreadPriority.BelowNormal }; t.Start(); return t; }).ToList(); Hand(); foreach (var t in l) t.Join();
    }

    /* ---- the index of Windows ---- */
    static object? Call(object o, string name, BindingFlags how, params object?[] a) => o.GetType().InvokeMember(name, how, null, o, a, CultureInfo.InvariantCulture);
    static void Ask(string sql, Func<bool> on, Action<string> each)
    {
        var kind = Type.GetTypeFromProgID("ADODB.Connection"); if (kind == null) return; var c = Activator.CreateInstance(kind)!; object? r = null;
        try
        {
            Call(c, "ConnectionTimeout", BindingFlags.SetProperty, 4); Call(c, "CommandTimeout", BindingFlags.SetProperty, 8); Call(c, "Open", BindingFlags.InvokeMethod, "Provider=Search.CollatorDSO;Extended Properties='Application=Windows';"); if (!on()) return; r = Call(c, "Execute", BindingFlags.InvokeMethod, sql); if (r == null) return;
            while (on() && Call(r, "EOF", BindingFlags.GetProperty) is false) if (Call(r, "GetRows", BindingFlags.InvokeMethod, 40) is object[,] rows) for (int i = 0; i <= rows.GetUpperBound(1); i++) if (rows[rows.GetLowerBound(0), i] is string s) each(s);
        }
        finally { foreach (var o in new[] { r, c }) if (o != null) { try { Call(o, "Close", BindingFlags.InvokeMethod); } catch { } Marshal.FinalReleaseComObject(o); } }
    }
    static string Quoted(string s) => s.Replace("'", "''"); /** a sign that means something to the index stands for any one letter; what comes back is looked at again */ static string Like(string w) { bool wild = w.AsSpan().IndexOfAny('*', '?') >= 0; var s = Quoted(w).Replace('%', '_').Replace('[', '_').Replace(']', '_'); return wild ? s.Replace('*', '%').Replace('?', '_') : "%" + s + "%"; }
    static void Index(IReadOnlyList<string> roots, Quest w, Func<bool> on, Action<Hit> each)
    {
        var scope = "(" + string.Join(" OR ", roots.Select(r => $"SCOPE='file:{Quoted(r.TrimEnd('\\')).Replace('\\', '/')}/'")) + ")"; var tidy = roots.Select(r => (root: r, begin: r.TrimEnd('\\') + "\\")).OrderByDescending(r => r.begin.Length).ToList(); var unseen = Ends.Unseen; var shy = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        /* hidden, or below something hidden: what the hands would not find either */ bool Shy(string dir, string begin) { if (dir.Length < begin.Length) return false; if (shy.TryGetValue(dir, out var s)) return s; try { s = never.Contains(Path.GetFileName(dir)) || (File.GetAttributes(dir) & unseen) != 0; } catch { s = true; } return shy[dir] = s || Shy(Path.GetDirectoryName(dir) ?? "", begin); }
        void Got(string url, bool within)
        {
            if (!url.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return; var p = url[5..].TrimStart('/').Replace('/', '\\'); var (root, begin) = tidy.FirstOrDefault(r => p.StartsWith(r.begin, StringComparison.OrdinalIgnoreCase)); if (root == null) return; bool names = w.Fits(Path.GetFileName(p)); if (!within && !names) return;
            try { var a = File.GetAttributes(p); if ((a & unseen) != 0 || Shy(Path.GetDirectoryName(p)!, begin)) return; each(new((a & FileAttributes.Directory) != 0 ? new DirectoryInfo(p) : new FileInfo(p), root, !names)); } catch { }
        }
        Ask($"SELECT TOP {Most} System.ItemUrl FROM SystemIndex WHERE {scope} AND " + string.Join(" AND ", w.Words.Select(x => $"System.FileName LIKE '{Like(x)}'")), on, u => Got(u, false));
        /* words in files: only whole words and beginnings of words, as the index keeps them */ var said = w.Words.Select(x => new string(x.Where(c => c is not ('"' or '*' or '?')).ToArray())).Where(x => x.Any(char.IsLetterOrDigit)).ToList(); if (said.Count == 0 || said.Count != w.Words.Length || said.All(x => x.Length < 3) || w.Words.Any(x => x.StartsWith('.') || x.StartsWith("*."))) return;
        Ask($"SELECT TOP 120 System.ItemUrl FROM SystemIndex WHERE {scope} AND CONTAINS(System.Search.Contents, '" + string.Join(" AND ", said.Select(x => $"\"{Quoted(x)}*\"")) + "') ORDER BY System.Search.Rank DESC", on, u => Got(u, true));
    }
}
