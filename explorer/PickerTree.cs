using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

namespace Onyx;

/// <summary>The old window with a tree of folders, which installers and older programs still show. It has no line to write a path into, so the tree is walked branch by branch by the names it shows, and what is chosen at the end is read back before it is pressed.</summary>
public sealed partial class Asked
{
    internal const string Branches = "SHBrowseForFolder ShellNameSpace Control"; readonly bool tree;
    [DllImport("user32")] static extern bool IsWindowEnabled(IntPtr h); [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHParseDisplayName(string n, IntPtr bc, out IntPtr id, uint a, out uint b); [DllImport("shell32", CharSet = CharSet.Unicode)] static extern int SHGetNameFromIDList(IntPtr id, uint how, out IntPtr name);
    /// <summary>How Windows calls a place in its own trees.</summary>
    static string Shown_(string path) { if (SHParseDisplayName(path, IntPtr.Zero, out var id, 0, out _) != 0) return ""; try { if (SHGetNameFromIDList(id, 0, out var n) != 0) return ""; try { return Marshal.PtrToStringUni(n) ?? ""; } finally { Marshal.FreeCoTaskMem(n); } } finally { Marshal.FreeCoTaskMem(id); } }
    static string Desk => Shown_("::{00021400-0000-0000-C000-000000000046}") is { Length: > 0 } d ? d : Shown_(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)); static string Pc => Shown_("::{20D04FE0-3AEA-1069-A2D8-08002B30309D}");

    bool ReadTree()
    {
        Wish = Wish.Folder; Name = ""; IntPtr ok = IntPtr.Zero; while (!over && ((ok = Child(Dialog, "Button", 1)) == IntPtr.Zero || Child(Dialog, "Button", 2) == IntPtr.Zero)) { if (Age > 2500 || !Far.IsWindow(Dialog)) break; Thread.Sleep(5); }
        if (over) return false; if (ok == IntPtr.Zero) { End("not of a shape we know"); return false; } string Says() { var s = Far.Plain(Far.Name(Child(Dialog, "Static", 14146))); return s != "" ? s : Far.Name(Dialog); }
        Title = Says(); if (Asks.Left(this)) { End(null); return false; } told = true; ui.BeginInvoke(() => { if (over) return; try { Picker.Meet(this); } catch (Exception x) { App.Note(x); End("our window failed"); } }); sure = true; Tell("sure"); Late();
        while (!over && !seen.Wait(100)) if (!Far.IsWindow(Dialog) || Age > 15000) { Died(); return false; } if (over) return false;
        /* what a program has put into it itself has to be seen */ var known = new[] { 14146, 14145, 14152, 14148, 14153, 14150, 14151, 1, 2 }; foreach (var k in Far.Kids(Dialog)) if (Far.IsWindowVisible(k) && Native.GetAncestor(k, 1) == Dialog && !known.Contains(Far.GetDlgCtrlID(k)) && Native.ClassOf(k) != Branches) { Asks.Leave(this); End("it has parts of its own"); return false; }
        if (Says() is var t && t != Title) { Title = t; Tell("title"); }
        /* the program sets where it begins only when it already stands */ string? last = null; int same = 0; for (long t0 = Environment.TickCount64; !over && !handing && Environment.TickCount64 - t0 < 1000; Thread.Sleep(90)) { var p = Stands(); same = p == last ? same + 1 : 0; last = p; if (same >= 2 && p is { Length: > 0 }) break; }
        Folder = last ?? ""; Tell("folder"); if (over) return false;
        /* a program that shows only a part of the tree, or the network, wants something from there */ if (Trunk() is not { } e || Twigs(e) is var r && (r.Count != 1 || r[0].name != Desk && r[0].name != Pc)) { Asks.Leave(this); End("its tree begins somewhere else"); return false; }
        /* a tree that has far to open comes late to where the program wants it */ new Thread(() => { try { for (string? was = null; !over && !handing && Age < 6000; Thread.Sleep(150)) { var p = Stands(); if (p is { Length: > 0 } && p == was && !handing && p != Folder) { Folder = p; Tell("folder"); } was = p; } } catch (Exception x) { if (!over && !handing) App.Note(x); } }) { IsBackground = true, Name = "follows" }.Start(); return !over;
    }
    AutomationElement? Trunk() => Far.Kids(Dialog).FirstOrDefault(k => Native.ClassOf(k) == "SysTreeView32") is var h && h != IntPtr.Zero ? AutomationElement.FromHandle(h) : null;
    static List<(string name, AutomationElement e)> Twigs(AutomationElement e) { var c = new CacheRequest(); c.Add(AutomationElement.NameProperty); using (c.Activate()) return e.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.TreeItem)).Cast<AutomationElement>().Select(x => (x.Cached.Name, x)).ToList(); }
    /// <summary>The names from the root of the tree down to what is chosen in it.</summary>
    List<string>? Chosen()
    {
        if (Trunk() is not { } e || !e.TryGetCurrentPattern(SelectionPattern.Pattern, out var s)) return null; var now = ((SelectionPattern)s).Current.GetSelection(); if (now.Length != 1) return null; var l = new List<string>(); for (var x = now[0]; x != null && x.Current.ControlType == ControlType.TreeItem && l.Count < 90; x = TreeWalker.ControlViewWalker.GetParent(x)) l.Insert(0, x.Current.Name); return l.Count > 0 ? l : null;
    }
    /// <summary>The path of what is chosen; "" when it is no folder on a disc.</summary>
    string? Stands()
    {
        if (Chosen() is not { } l) return null; int i = 0; string at = ""; if (l[0] == Desk) i = 1; if (i >= l.Count) return ""; bool pc = l[i] == Pc; if (pc && ++i >= l.Count) return "";
        /* the first step may be a drive, one of the person's own places, or a folder that lies on the desktop */ var may = new List<string>(); if (PathOf(l[i]) is { } own) may.Add(own); if (pc) may.AddRange(DriveInfo.GetDrives().Select(d => d.Name).Where(d => Shown_(d) == l[i])); else if (i == 1) foreach (var d in new[] { Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolder.CommonDesktopDirectory }) if (Below(Environment.GetFolderPath(d), l[i]) is { Length: > 0 } b) may.Add(b);
        at = may.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1 ? may[0] : ""; i++; for (; at != "" && i < l.Count; i++) at = Below(at, l[i]); return at;
        static string Below(string dir, string name) { try { var straight = Path.Combine(dir, name); if (Directory.Exists(straight) && Named(straight) == name) return straight; return Directory.EnumerateDirectories(dir).FirstOrDefault(d => Named(d) == name) ?? ""; } catch { return ""; } }
    }
    /// <summary>Goes down the tree to this folder and chooses it. What went wrong, or null. Branches are opened by messages: asking for it the other way takes two seconds for each.</summary>
    string? Walk(string path)
    {
        if (path.StartsWith(@"\\") || Path.GetPathRoot(path) is not { Length: > 0 } root) return "this folder is on no drive"; var names = new List<string> { Desk, Pc, Shown_(root) }; { var at = root; foreach (var part in path[root.Length..].Split('\\', StringSplitOptions.RemoveEmptyEntries)) names.Add(Named(at = Path.Combine(at, part))); } if (names.Contains("")) return "one of the folders has no name";
        if (Trunk() is not { } trunk) return "it has no tree"; var tree = (IntPtr)trunk.Current.NativeWindowHandle; nint Next(nint how, nint of) => Far.Say(tree, 0x110A, how, of); List<nint> Under(nint of) { var l = new List<nint>(); for (var x = Next(4, of); x is not (0 or -2) && l.Count < 5000; x = Next(1, x)) l.Add(x); return l; }
        var begin = Twigs(trunk); if (begin.Count != 1) return "its tree has several roots"; /* only from a root that is one of a kind the way is sure: elsewhere there may be folders of the same names */ int i = begin[0].name == names[0] ? 0 : begin[0].name == names[1] ? 1 : -1; if (i < 0) return "its tree begins somewhere else"; var now = begin[0].e; var branch = Next(0, 0); var want = names.Skip(i).ToList();
        foreach (var n in want.Skip(1))
        {
            Far.Say(tree, 0x1102, 2, branch, 3000); for (long t0 = Environment.TickCount64; ; Thread.Sleep(25))
            {
                if (over || gone.IsSet || !Far.IsWindow(Dialog)) return "it is gone"; var under = Under(branch); var twigs = under.Count == 0 ? [] : Twigs(now); if (under.Count == twigs.Count) { var hits = Enumerable.Range(0, twigs.Count).Where(k => twigs[k].name == n).ToList(); if (hits.Count > 1) return "two folders of one name"; if (hits.Count == 1) { now = twigs[hits[0]].e; branch = under[hits[0]]; break; } }
                if (Environment.TickCount64 - t0 > 2500) return "the folder is not in its tree";
            }
        }
        /* what is chosen is read back by its names before it counts */ Far.Say(tree, 0x110B, 9, branch, 3000); var ok = Child(Dialog, "Button", 1); for (int k = 0; k < 30; k++) { if (Chosen() is { } l && l.SequenceEqual(want) && IsWindowEnabled(ok)) return null; Thread.Sleep(40); } return "it did not take the folder";
    }
    /// <summary>How a folder is called among its neighbours: that of the person has another name when it is asked for by itself.</summary>
    static string Named(string path) => Same(path, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)) ? Path.GetFileName(path.TrimEnd('\\')) : Shown_(path);
}
