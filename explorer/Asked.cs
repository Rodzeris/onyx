using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace Onyx;

/// <summary>What else can be written into the line of the path: a place of Windows, an address, or a program that is to begin in this folder. And what is done with a disc: let go, unlocked.</summary>
public sealed partial class Browser
{
    /// <summary>shell:startup, ::{…}, https://…, ms-settings:… True when it was one of these.</summary>
    async Task<bool> Asked_(string s)
    {
        s = Environment.ExpandEnvironmentVariables(s.Trim().Trim('"')); if (!Regex.IsMatch(s, @"^(::\{|[a-z][a-z0-9+.\-]+:)", RegexOptions.IgnoreCase)) return false; int mine = place; bool place_ = s.StartsWith("::") || s.StartsWith("shell:", StringComparison.OrdinalIgnoreCase);
        try
        {
            if (place_) { var p = await Side.Ask(() => { try { return Shell.PathOf(Shell.Item(s)) ?? ""; } catch { return null; } }, 6000); if (mine != place) return true; if (p == null) return false; if (Path.IsPathFullyQualified(p) && await Task.Run(() => Directory.Exists(p))) { Way(false); if (p == now.Path) Read(true); else Go(p); return true; } /* it lies on no disc: only Windows' own window can show it */ Way(false); Side.Do(() => Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), $"\"{s}\"") { UseShellExecute = false })?.Dispose()); return true; }
            await Side.Ask(() => { Process.Start(new ProcessStartInfo(s) { UseShellExecute = true })?.Dispose(); return 0; }, 6000); if (mine == place) Way(false); return true;
        }
        catch (Exception x) when (x is System.ComponentModel.Win32Exception or TimeoutException) { return x is TimeoutException; }
    }
    /// <summary>"cmd", "powershell", "notepad x.txt": a program Windows knows by its name begins in this folder. What only lies in the folder itself is not begun by a slip of the hand.</summary>
    async Task<bool> Started(string s)
    {
        s = Environment.ExpandEnvironmentVariables(s.Trim()); int cut = s.StartsWith('"') ? s.IndexOf('"', 1) + 1 : s.IndexOf(' '); if (cut <= 0) cut = s.Length; string name = s[..cut].Trim('"'), rest = s[cut..].Trim(); if (name == "") return false; var dir = Real ? now.Path : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        try { return await Side.Ask(() => { if (Program(name) is not { } f) return false; Native.AllowSetForegroundWindow(-1); Process.Start(new ProcessStartInfo(f, rest) { UseShellExecute = true, WorkingDirectory = dir })?.Dispose(); return true; }, 6000); } catch (TimeoutException) { return true; } catch (Exception x) { App.Note(x); return false; }
    }
    static readonly string[] sorts = [".exe", ".com", ".cmd", ".bat", ".msc"];
    static string? Program(string name)
    {
        bool own = sorts.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase); if (Path.IsPathFullyQualified(name)) return own && File.Exists(name) ? name : null; if (name.IndexOfAny(['\\', '/', ':', '*', '?']) >= 0) return null; var names = own ? [name] : sorts.Select(e => name + e).ToArray();
        foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';').Select(d => d.Trim('"', ' ')).Where(Path.IsPathFullyQualified)) foreach (var n in names) try { var f = Path.Combine(d, n); if (File.Exists(f)) return f; } catch { }
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine }) { using var k = hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\" + names[0]); if (k?.GetValue("") is string f && File.Exists(f = Environment.ExpandEnvironmentVariables(f.Trim('"')))) return f; } return null;
    }

    /* ---- discs ---- */
    /// <summary>A stick or a card is let go: nobody of us looks into it any more, then Windows writes down what is left and says whether it may be pulled out.</summary>
    void Unplug(string root) { foreach (var o in System.Windows.Application.Current.Windows.OfType<Browser>().SelectMany(x => new[] { x, x.twin })) if (o?.now != null && o.now.Path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) o.Go(""); var h = Hand_; Side.Do(() => { System.Threading.Thread.Sleep(250); Shell.Verb([root], "eject", h); System.Threading.Thread.Sleep(900); _ = Discs.Look(); }); }
    void Unlock(string root) => Side.Do(() => Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "bdeunlock.exe"), root) { UseShellExecute = true })?.Dispose());
    /** as soon as its word was given it is shown by itself */ async void Opens(string root, string of) { for (int i = 0; i < 900 && !over_ && vacantOf == of; i++) { await Task.Delay(1500); if (vacantOf != of || over_) return; if (!await Task.Run(() => Discs.Sealed(root))) { _ = Discs.Look(); Read(true); return; } } }
}
