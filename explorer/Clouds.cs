using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace Onyx;

/// <summary>The folders that OneDrive, Dropbox, iCloud and others keep the same on several computers. Each of them tells Windows of its place in the same way, and Windows lists it at the side; so do we.</summary>
static class Clouds
{
    public readonly record struct Cloud(string Name, string Path); static volatile Cloud[] all = []; public static IReadOnlyList<Cloud> All => Kept.Get("clouds", "1") == "1" ? all : [];
    public static string? NameOf(string path) { foreach (var c in all) if (string.Equals(c.Path, path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return c.Name; return null; }
    /// <summary>Looks anew; true when something is different. Not on the window's thread.</summary>
    public static bool Look()
    {
        var l = new List<Cloud>(); void Add(string? name, string? path) { path = path?.TrimEnd('\\'); if (name is { Length: > 0 } && path is { Length: > 3 } && l.All(c => !c.Path.Equals(path, StringComparison.OrdinalIgnoreCase)) && Directory.Exists(path)) l.Add(new(name, path)); }
        /* for a test: name|folder;name|folder */ if (Environment.GetEnvironmentVariable("ONYX_CLOUDS") is { } made) { foreach (var p in made.Split(';')) if (p.Split('|') is { Length: 2 } a) Add(a[0], a[1]); }
        else if (Environment.GetEnvironmentVariable("ONYX_PLACES") == null) try
        {
            using var names = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Desktop\NameSpace"); foreach (var id in names?.GetSubKeyNames() ?? [])
            {
                using var k = Registry.CurrentUser.OpenSubKey($@"Software\Classes\CLSID\{id}"); /* the person can take it out of the list, in the program itself */ if (k?.GetValue("System.IsPinnedToNameSpaceTree") is not 1) continue; using var bag = k.OpenSubKey(@"Instance\InitPropertyBag"); Add(k.GetValue("") as string, bag?.GetValue("TargetFolderPath") as string);
            }
        }
        catch (Exception x) { App.Note(x); }
        var n = l.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToArray(); bool other = !n.SequenceEqual(all); all = n; return other;
    }
}
