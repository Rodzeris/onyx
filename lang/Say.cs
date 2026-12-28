// The words of Onyx in the language of the computer: the same files and rules as lang/say.h. The Lithuanian text in the source is the key.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Runtime.InteropServices; using System.Text;
namespace Onyx;
static class Say
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserPreferredUILanguages(uint flags, out uint n, [Out] char[]? b, ref uint size);
    static readonly string? folder = Find();
    public static readonly string Code = Pick();
    /// <summary>Dates, numbers and sorting: the user's own region when it speaks this language, else the usual one of the language.</summary>
    public static readonly CultureInfo Culture = Region();
    static readonly Dictionary<string, string> words = Read();
    static string? Find() { var d = AppContext.BaseDirectory; for (int i = 0; i < 7 && d != null; i++) { if (File.Exists(Path.Combine(d, "lang", "en.txt"))) return Path.Combine(d, "lang"); d = Path.GetDirectoryName(d.TrimEnd('\\')); } return null; }
    static bool Have(string c) => c == "lt" || folder != null && c.Length is 2 or 3 && File.Exists(Path.Combine(folder!, c + ".txt"));
    static string Plain(string c) { c = c.Trim().Replace('_', '-').ToLowerInvariant(); int k = c.IndexOf('-'); if (k > 0) c = c[..k]; return c is "no" or "nn" ? "nb" : c; }
    static string Pick()
    {
        var e = Environment.GetEnvironmentVariable("ONYX_LANG"); if (!string.IsNullOrEmpty(e) && Have(Plain(e))) return Plain(e);
        try { var home = Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"); var f = Path.Combine(home, "settings.txt"); if (File.Exists(f)) foreach (var l in File.ReadAllLines(f)) if (l.StartsWith("lang=") || l.StartsWith("lang\t")) { var v = Plain(l[5..]); if (v != "auto" && v != "" && Have(v)) return v; } } catch { }
        uint size = 0; if (GetUserPreferredUILanguages(8, out _, null, ref size) && size > 0) { var b = new char[size]; if (GetUserPreferredUILanguages(8, out _, b, ref size)) foreach (var p in new string(b).Split('\0', StringSplitOptions.RemoveEmptyEntries)) if (Have(Plain(p))) return Plain(p); }
        return Have("en") ? "en" : "lt";
    }
    static CultureInfo Region() { try { var u = CultureInfo.CurrentCulture; return Plain(u.Name) == Code ? u : CultureInfo.CreateSpecificCulture(Code); } catch { return CultureInfo.InvariantCulture; } }
    static string Open(string s) => s.Contains('\\') ? s.Replace("\\n", "\n").Replace("\\t", "\t") : s;
    static Dictionary<string, string> Read()
    {
        var m = new Dictionary<string, string>(); if (Code == "lt" || folder == null) return m;
        foreach (var c in Code == "en" ? new[] { "en" } : new[] { "en", Code }) try { foreach (var l in File.ReadAllLines(Path.Combine(folder, c + ".txt"), Encoding.UTF8)) { int t = l.IndexOf('\t'); if (t > 0 && t + 1 < l.Length && l[0] != '#') m[Open(l[..t])] = Open(l[(t + 1)..]); } } catch { }
        return m;
    }
    static int Form(long n)
    {
        n = Math.Abs(n); int a = (int)(n % 10), b = (int)(n % 100);
        return Code switch
        {
            "lt" => a == 1 && b != 11 ? 0 : a >= 2 && !(b is >= 11 and <= 19) ? 1 : 2,
            "ru" or "uk" => a == 1 && b != 11 ? 0 : a is >= 2 and <= 4 && !(b is >= 12 and <= 14) ? 1 : 2,
            "pl" => n == 1 ? 0 : a is >= 2 and <= 4 && !(b is >= 12 and <= 14) ? 1 : 2,
            "cs" or "sk" => n == 1 ? 0 : n is >= 2 and <= 4 ? 1 : 2,
            "ro" => n == 1 ? 0 : n == 0 || b is >= 1 and <= 19 ? 1 : 2,
            "lv" => a == 1 && b != 11 ? 1 : a == 0 || b is >= 11 and <= 19 ? 2 : 0,
            "fr" or "pt" => n <= 1 ? 0 : 1,
            "ja" or "ko" or "zh" => 0,
            _ => n == 1 ? 0 : 1
        };
    }
    static string Fill(string f, object[] a) { for (int i = 0; i < a.Length; i++) f = f.Replace("{" + i + "}", a[i] is IFormattable x ? x.ToString(null, Culture) : a[i]?.ToString() ?? ""); return f; }
    /// <summary>Marks a text in a table that is said later by T(name).</summary>
    public static string K(string lt) => lt;
    /// <summary>A plain text.</summary>
    public static string T(string lt) => Code == "lt" ? lt : words.TryGetValue(lt, out var v) ? v : lt;
    /// <summary>With things put in: F("Liko {0} min", 5).</summary>
    public static string F(string lt, params object[] a) => Fill(T(lt), a);
    /// <summary>Counted things: N(n, "{0} failas|{0} failai|{0} failų"); {0} is the count.</summary>
    public static string N(long n, string lt, params object[] a) { var p = T(lt).Split('|'); var all = new object[a.Length + 1]; all[0] = n; a.CopyTo(all, 1); return Fill(p[Math.Min(Form(n), p.Length - 1)], all); }
}
