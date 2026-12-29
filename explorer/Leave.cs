using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Onyx;

/// <summary>The end of the program never cuts through somebody's file: what is being carried is finished first, or stopped and cleaned up after.</summary>
public static class Leave
{
    static readonly HashSet<object> live = new(); static readonly object one = new(); static EventWaitHandle? sign, knows; static volatile bool going;
    static readonly string Name = "Onyx.One" + (Environment.GetEnvironmentVariable("ONYX_HOME") is null ? "" : ".test");
    /// <summary>Everything is to stop: nothing new begins, and nobody is asked any more.</summary>
    public static bool Going => going; public static bool Busy { get { lock (one) return live.Count > 0; } }
    /** asked by another start of ours: is the one that runs in the middle of something, and is it new enough to know the words of this page */ static bool Is(string end) { if (!EventWaitHandle.TryOpenExisting(Name + end, out var h)) return false; h.Dispose(); return true; }
    static EventWaitHandle? Make(string end) { try { return new EventWaitHandle(false, EventResetMode.ManualReset, Name + end); } catch (Exception x) { App.Note(x); return null; } } public static void Begin() => knows ??= Make(".knows");
    internal static void In(object o) { lock (one) if (live.Add(o) && live.Count == 1) sign = Make(".busy"); if (going && o is Job j) j.Stop = true; }
    internal static void Out(object o) { lock (one) if (live.Remove(o) && live.Count == 0) { sign?.Dispose(); sign = null; } }
    /// <summary>For what is not shown as a job and still must not be cut off.</summary>
    internal static IDisposable Hold() { var h = new Held(); In(h); return h; } sealed class Held : IDisposable { public void Dispose() => Out(this); }

    static void Halt() { going = true; Job[] l; lock (one) l = live.OfType<Job>().ToArray(); foreach (var j in l) { j.Stop = true; j.Paused = false; } Questions.Drop(); }
    static void Wait(Func<bool> over) { var t = new DispatcherTimer(DispatcherPriority.Normal) { Interval = TimeSpan.FromMilliseconds(40) }; t.Tick += (_, _) => { if (over()) t.Stop(); }; t.Start(); }
    /// <summary>Stops everything, waits until every piece has cleaned up after itself, then ends. What does not stop in time (a server that does not answer) keeps us here: rather a program that stays than half a file.</summary>
    public static void Now(Action end)
    {
        if (going) return; Halt(); long till = Environment.TickCount64 + Patience; Wait(() => { if (!Busy) { end(); return true; } if (Environment.TickCount64 < till) { Halt(); return false; } going = false; App.Note(new TimeoutException("still carrying files")); return true; });
    }
    const int Patience = 25000;
    /// <summary>Lets everything come to its end, then ends.</summary>
    public static void After(Action end) { lock (one) foreach (var j in live.OfType<Job>()) j.Paused = false; Wait(() => { if (Busy) return false; going = true; end(); return true; }); }
    /// <summary>Another program asks us to end. While files are carried only the one that says "now" is obeyed; "idle" leaves the open windows alone too.</summary>
    public static void Told(string how, Action end) { if (how == "now") { Now(end); return; } if (Busy || how == "idle" && Application.Current.Windows.OfType<Window>().Any(w => w is Browser { Spare: false } or InfoWindow or AskWindow)) return; going = true; end(); }
    /// <summary>--quit: 0 = the one that ran is gone, 1 = it stays because it carries files (with --idle: or because a window is open), 2 = it did not end for another reason.</summary>
    public static int Quit(string[] a, Func<bool> runs, Action<string> tell)
    {
        if (!runs()) return 0; bool now = a.Contains("--now"), idle = a.Contains("--idle"), busy = false; if (idle && !Is(".knows")) return 1; string told = ""; long began = Environment.TickCount64, at = 0;
        while (Environment.TickCount64 - began is var t && t < (now && busy ? Patience + 4000 : idle ? 3000 : 8000))
        {
            if (!runs()) return 0; bool is_ = Is(".busy"); busy |= is_; if (is_ && !now) { /* a short one is waited for */ if (t > 1500) return 1; Thread.Sleep(60); continue; }
            var what = idle ? "app:quit:idle" : now && Is(".knows") ? "app:quit:now" : "app:quit"; if (what != told || t - at > 2500 && what != "app:quit:now") { told = what; tell(what); at = t; } Thread.Sleep(60);
        }
        return !runs() ? 0 : idle || Is(".busy") ? 1 : 2;
    }
    /// <summary>Windows is being shut down: it waits for our answer, and the answer comes when all is clean.</summary>
    public static void Session()
    {
        if (!Busy) return; Halt(); var f = new DispatcherFrame(); long till = Environment.TickCount64 + 20000; Wait(() => { if (Busy && Environment.TickCount64 < till) { Halt(); return false; } f.Continue = false; return true; }); Dispatcher.PushFrame(f);
    }
    /// <summary>The person ends us by hand: asked only when something is being done.</summary>
    public static void Ask(Action end) { if (!Busy) { going = true; end(); return; } if (window != null) { window.Activate(); return; } var w = window = Window(() => Now(end), () => After(end)); w.Closed += (_, _) => window = null; w.Show(); w.Activate(); Native.Front(new System.Windows.Interop.WindowInteropHelper(w).Handle); }
    static AskWindow? window;
    internal static AskWindow Window(Action stop, Action after)
    {
        var w = new AskWindow(Say.T("Išjungti Onyx?"), 480); bool said = false; void Do(Action a) { if (said) return; said = true; a(); w.Close(); } var l = new JobList(true) { Margin = new Thickness(-22, 10, -22, -10) }; w.Body.Children.Add(l); /* when all is done meanwhile there is nothing left to ask */ void Look_() { if (!Busy) Do(after); } Jobs.Changed += Look_; w.Closed += (_, _) => { Jobs.Changed -= Look_; l.Stop(); };
        w.Feet.Children.Add(Quiet.Button(Say.T("Nutraukti ir išjungti"), () => Do(stop), false, true)); w.Feet.Children.Add(Quiet.Button(Say.T("Išjungti, kai baigs"), () => Do(after), true)); w.Yes = () => Do(after); w.Done(); return w;
    }
}

public static partial class Carry
{
    /* ---- a power cut, or somebody who ended us by force: what lies half brought under a passing name is remembered, and put right at the next start ---- */
    static readonly string Book = Path.Combine(Environment.GetEnvironmentVariable("ONYX_HOME") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Onyx"), "carry.txt"); /** H = on its way, A = arrived whole and waiting for its place, P = a piece of no worth */ internal sealed record Piece(char Kind, string From, string Passing, string Place); static readonly Dictionary<object, List<Piece>> open_ = new();
    internal static void Note(object job, IEnumerable<Piece>? l)
    {
        lock (open_) { if (l == null) { if (!open_.Remove(job)) return; } else { var p = l.ToList(); if (p.Count == 0) return; open_[job] = p; } try { if (open_.Count == 0) File.Delete(Book); else { Directory.CreateDirectory(Path.GetDirectoryName(Book)!); File.WriteAllLines(Book + ".new", open_.Values.SelectMany(x => x).Select(p => $"{p.Kind}\t{p.From}\t{p.Passing}\t{p.Place}")); File.Move(Book + ".new", Book, true); } } catch (Exception x) { App.Note(x); } }
    }
    /// <summary>Asked once at the start. Only what the book names and what bears our own ending is touched.</summary>
    public static void Mend()
    {
        Hands.Mend(); if (!File.Exists(Book)) return; string[] all; lock (open_) { if (open_.Count > 0) return; try { all = File.ReadAllLines(Book); File.Delete(Book); } catch (Exception x) { App.Note(x); return; } }
        foreach (var p in all.Select(l => l.Split('\t')).Where(p => p.Length == 4 && p[2].EndsWith(Mark, StringComparison.Ordinal) && There(p[2]))) try
        {
            if (p[0] == "P") { if (Directory.Exists(p[2])) Directory.Delete(p[2], true); else File.Delete(p[2]); continue; }
            /* it had arrived whole, and the old one was already away: it takes its place. Else the first one is still there, or this is the only one */ if (p[0] == "A" && !There(p[3])) File.Move(p[2], p[3]); else if (File.Exists(p[1])) File.Delete(p[2]); else File.Move(p[2], There(p[3]) ? Free(p[3]) : p[3]);
        }
        catch (Exception x) { App.Note(x); }
        Told();
    }
}
