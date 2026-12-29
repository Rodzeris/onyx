using System; using System.IO;
namespace Onyx;
/// <summary>How much this computer is to be spared: the bar finds it out and writes it down (lang/weak.h). 0 not at all, 1 a little, 2 as much as possible.</summary>
static class Weak
{
    static long asked = -99999; static int now; static DateTime stamp = DateTime.MaxValue;
    public static int Light { get {
        long t = Environment.TickCount64; if (t - asked < 3000) return now; asked = t;
        try { var f = Path.Combine(Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"), "sparing.txt"); var s = File.GetLastWriteTimeUtc(f); if (s == stamp) return now; stamp = s; string wish = "auto"; int grade = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes < 5L << 30 ? 2 : 0; if (File.Exists(f)) foreach (var l in File.ReadAllLines(f)) { if (l.StartsWith("onyx=")) wish = l[5..].Trim(); if (l.StartsWith("grade=") && int.TryParse(l[6..], out int g)) grade = Math.Clamp(g, 0, 2); } now = wish == "on" ? 2 : wish == "off" ? 0 : grade; } catch { }
        return now; } }
}
