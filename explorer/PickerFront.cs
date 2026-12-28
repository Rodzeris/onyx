using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Onyx;

/// <summary>Whoever sees our window types into it. Windows gives the keyboard to its own dialog, which nobody sees, so it is fetched from there, looked after, and what was already typed comes along.</summary>
public sealed partial class Picker
{
    int holding; bool had, barred; long shownAt; internal static readonly List<string> Grips = new();
    static bool Shell_(IntPtr h) => Native.ClassOf(h) is "Shell_TrayWnd" or "Progman" or "WorkerW" or "Onyx.BarHost" or "Onyx.Pane";
    /// <summary>first: it has just come. Else its place at the front was taken by the dialog behind it.</summary>
    async void Front(bool first)
    {
        if (asked is not { } a || given || !IsVisible) return; int mine = ++holding, tries = 0; if (first) { had = false; shownAt = 0; } var root = a.Owner == IntPtr.Zero ? IntPtr.Zero : Native.GetAncestor(a.Owner, 2); uint one = Of(a.Dialog), two = Of(a.Owner); static uint Of(IntPtr h) { Native.GetWindowThreadProcessId(h, out var p); return p; }
        try
        {
            for (int i = 0; i < 45; i++)
            {
                if (mine != holding || asked != a || given || a.Ended || !IsVisible) return; var now = Native.GetForegroundWindow(); if (shownAt == 0 && Far.IsWindowVisible(a.Dialog)) shownAt = Environment.TickCount64;
                if (Asks.Ours(now)) { if (!had || tries > 0) Got(a, !had); had = true; tries = 0; if (barred && shownAt != 0 && Environment.TickCount64 - shownAt > 700) Bar(false); }
                else if (now != IntPtr.Zero)
                {
                    /* of the program that asked: its dialog, its window, and at the beginning whatever of it was in front */ bool its = now == a.Dialog || now == a.Ask || now == root && root != IntPtr.Zero || !had && (Of(now) == one || Of(now) == two || Shell_(now));
                    if (!its) { /* somebody else is worked with just now: it waits behind that one, as Windows' own would */ if (!had) Native.SetWindowPos(me, now, 0, 0, 0, 0, 0x13); return; }
                    if (tries == 6) { lock (Grips) App.Note(new InvalidOperationException("the front was not to be had: " + string.Join(", ", Grips))); a.End("the keyboard stays with it"); return; } Bar(false); await Grip.Try(me, now, tries++);
                }
                await Task.Delay(tries > 0 ? 25 : i < 15 ? 40 : 80);
            }
        }
        finally { if (mine == holding) Bar(false); }
    }
    void Got(Asked a, bool begin) { /* the dialog behind it is not even made to the end: until it stands nobody else may push itself to the front */ if (begin) { Bar(true); Aim_(); } a.Stray(); _ = Task.Delay(260).ContinueWith(_ => a.Stray()); }
    void Bar(bool on) { if (on == barred) return; barred = on; Grip.Bar(on); }

    /// <summary>What was typed into the unseen line comes before what has been typed here since then.</summary>
    void Strayed(string s)
    {
        if (asked == null || given || s == "") return; if (wish == Wish.Save) { var end = Path.GetExtension(asked.Name ?? ""); int stem = end != "" && s.Length > end.Length && s.EndsWith(end, StringComparison.OrdinalIgnoreCase) ? s.Length - end.Length : s.Length, at = stem; if (touched) { at = stem + name.CaretIndex; s = s[..stem] + name.Text; } touched = true; name.Text = s; name.Focus(); name.CaretIndex = Math.Min(at, s.Length); return; }
        if (System.Windows.Input.Keyboard.FocusedElement is System.Windows.Controls.TextBox t) { int c = t.CaretIndex; t.Text = s + t.Text; t.CaretIndex = c + s.Length; return; } typed = s + typed; typedAt = (uint)Environment.TickCount; Jump();
    }
}

/// <summary>The ways to the front, one after the other. Each on a thread of its own, so that a program that hangs does not hang us.</summary>
static class Grip
{
    [DllImport("user32")] static extern bool AttachThreadInput(uint a, uint b, bool on); [DllImport("user32")] static extern bool BringWindowToTop(IntPtr h); [DllImport("user32")] static extern void SwitchToThisWindow(IntPtr h, bool alt); [DllImport("user32")] static extern bool LockSetForegroundWindow(uint how); [DllImport("user32")] static extern bool PeekMessageW(out Native.Msg m, IntPtr h, uint a, uint b, uint how);
    /// <summary>While it is barred no program can put itself in front; what the user presses still does.</summary>
    public static void Bar(bool on) => LockSetForegroundWindow(on ? 1u : 2u);
    public static Task Try(IntPtr me, IntPtr now, int round)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var t = new Thread(() => { try { bool yes = Do(me, now, round); lock (Picker.Grips) { if (Picker.Grips.Count > 30) Picker.Grips.Clear(); Picker.Grips.Add($"{Native.ClassOf(now)} way {round} {(yes ? "yes" : "no")}"); } } catch (Exception x) { App.Note(x); } finally { done.TrySetResult(); } }) { IsBackground = true, Name = "front" }; t.Start(); return Task.WhenAny(done.Task, Task.Delay(150));
    }
    static bool Do(IntPtr me, IntPtr now, int round)
    {
        PeekMessageW(out _, IntPtr.Zero, 0, 0, 0); uint self = Native.GetCurrentThreadId(), ours = Native.GetWindowThreadProcessId(me, out _), there = Native.GetWindowThreadProcessId(now, out _);
        /* the last word from outside has to be ours: a key that means nothing */ if (round != 1) Native.Blank(); if (round is 0 or 3) { Native.SetForegroundWindow(me); return Is(me); }
        if (round is 2 or 5) { SwitchToThisWindow(me, true); if (Is(me)) return true; }
        /* tied to the one in front for a moment we may do what it may. Only when it listens */ if (there == 0 || there == ours || Far.Say(now, 0, 0, 0, 60) == -2) { Native.SetForegroundWindow(me); return Is(me); }
        bool a = false, b = false; try { a = AttachThreadInput(self, there, true); if (round >= 4) b = AttachThreadInput(ours, there, true); BringWindowToTop(me); Native.SetForegroundWindow(me); } finally { if (b) AttachThreadInput(ours, there, false); if (a) AttachThreadInput(self, there, false); } return Is(me);
    }
    static bool Is(IntPtr me) { for (int i = 0; i < 4; i++) { if (Native.GetForegroundWindow() == me) return true; Thread.Sleep(4); } return false; }
}
