# How Onyx works, and why it is safe to run

Onyx is not a patch for Windows. It is a handful of ordinary programs that run beside it, with the rights of the person who
started them. This page says what each of them does, what it changes, and how everything it changes comes back.

## The programs

| Program | What it is | Written in |
|---|---|---|
| `bar\onyx-bar.exe` | the bar, Start, search, Run, settings, Task Manager, Alt+Tab, window layouts, screenshots, clipboard, volume indicator | C++20, Direct3D 11, Direct2D, DirectComposition |
| `bar\onyx-guard.exe` | the guard of the bar: the same file under another name | |
| `bar\onyx-mail.exe` | hands the list of unread mail from the browser helper to the bar; runs only while the browser holds it | C++20 |
| `wall\onyx-wall.exe` | the moving wallpaper, its library and studio | C++20, HLSL |
| `view\onyx-view.exe` | the photo viewer | C++20, Direct3D 11 |
| `play\onyx-play.exe` | the player | C++20, Direct3D 11, Media Foundation |
| `Onyx.exe` | the explorer, the window for choosing files, the right-click menu, the desktop icons | C#, WPF, .NET 9 |
| `onyx-mind.exe` | the guard of the explorer: the same file under another name | |
| `onyx-open.exe` | tells the running explorer which folder to open, and ends | C++20 |

They find each other by their place relative to their own file, talk through named pipes and window messages, and read the
same small text files in `%LOCALAPPDATA%\Onyx`: `settings.txt` for switches, `theme.txt` for colours. Nothing is
written into the folder the programs lie in.

There is no service, no driver and no scheduled task.

## What Onyx does not do

- **It does not inject code.** There is no `CreateRemoteThread`, no `WriteProcessMemory`, no library that Windows loads into other
  programs. Onyx learns about windows from events that Windows delivers to it (`SetWinEventHook`, out of context).
- **It does not change system files**, nor the memory or files of other programs.
- **It does not run as administrator.** A few switches need consent, and Windows asks for it at that moment: see
  [below](#what-needs-an-administrator). Beside that, only what you start yourself with *Run as administrator* does.
- **It does not go to the internet** on its own. The [table in the README](../README.md#privacy) lists what can be switched on.

## The keyboard and the mouse

To answer to the Windows key and Alt+Tab, the bar sets a low-level keyboard hook, the interface Windows has for this. The hook
runs inside the bar. It compares each key with a small table, posts a message when one matches, and lets every other key pass.
Keys are neither stored nor sent. The explorer has two hooks of the same kind: one for the right mouse button, which opens its menu
on files and on the desktop, and one for <kbd>Win</kbd>+<kbd>E</kbd>.

If the bar does not answer for 0.7 seconds, the hook stops taking keys, so that a program that hangs cannot take the keyboard
with it. Windows then does with the keys what it does without Onyx.

While a program that runs as administrator is in front, Windows does not show its keys to ordinary programs. Onyx accepts that.

## The taskbar

The taskbar of Windows is hidden and asked to give up its space. It is never ended or changed.

Before it is hidden, its state is noted. If the note cannot be written, the taskbar stays. The state is kept in four places:

1. in the memory of the bar;
2. in the file `taskbar.was`, with the number of the process it belongs to;
3. with `onyx-guard.exe`, which waits for the end of the bar and does nothing else;
4. in a `RunOnce` entry of the user, which Windows carries out at the next sign-in if the power fails.

| What happens | What follows |
|---|---|
| The bar is closed | it gives the taskbar back itself |
| The bar is ended in a task manager | the guard gives the taskbar back; measured: 0.9 s |
| The bar crashes | the guard starts it again, at most twice in ten minutes; after that the taskbar comes back and stays |
| All programs of Onyx are ended by name | the guard has another name and is still there |
| The computer loses power | the taskbar returns at the next sign-in |
| Windows Explorer starts anew | the bar notes the new taskbar and hides it |
| Nothing of this helped | `onyx-bar.exe --restore` |

`onyx-bar.exe --beside` runs the bar without touching the taskbar at all.

The small icons of other programs are sent by them to the window of the taskbar. The bar stands in front of it, keeps a copy and
passes every message on, so the taskbar of Windows knows them too when it returns.

## The desktop and the wallpaper

The moving wallpaper is a window for each display, laid between the picture of Windows and the icons. The setting of the wallpaper
itself is not touched while it runs, so closing it is enough to have the old picture back. A still picture chosen in Onyx is
set the usual way, and the one from before is noted and put back when Onyx is removed. A Windows Spotlight background that
changes every day is the exception: it has to be chosen again by hand.

The explorer draws the icons of the desktop in its own pane and hides those of Windows. When it ends in any way, `onyx-mind.exe` shows
them again (measured: 1.4 s after the process was killed).

## The window for opening and saving files

When a program opens the file dialog of Windows, Onyx puts its own window in that place. The dialog of Windows stays open behind it,
made transparent and marked as put away. What you choose is entered into it, and it gives the answer to the program. So the
program works with the dialog it knows, and the rules of Windows, for example about allowed names, still hold. A question
Windows asks, such as whether to replace a file, is shown by Onyx with the words and the buttons of Windows, and the careful
answer is the one <kbd>Enter</kbd> gives.

If the window of Onyx does not appear, does not answer or ends, `onyx-mind.exe` brings the dialog of Windows to the front.

## Files

Copying, moving and deleting is done by the copy engine of Windows. Onyx shows its progress and its questions and remembers what
was done, so that it can be undone. If Onyx is told to end while files are being copied, it says so and waits; no file is left
half written.

An edited photo is written to a new file first and takes the place of the old one only when it is complete.

Archives are opened with the libraries of Windows. Paths inside an archive that lead out of its folder are refused.

## What is changed in Windows

Everything is changed for the current user only. Before a value is changed, the old one is noted in `%LOCALAPPDATA%\Onyx`. When it is
given back, a value that somebody else has changed in the meantime is left alone.

| What | When | Given back |
|---|---|---|
| State of the taskbar | while the bar runs | when it ends |
| The strip of Windows for window layouts | while that of Onyx is on | when it is switched off or the bar ends |
| Accent colour and colour of window edges | when you choose them in Onyx | *Restore everything*, or removal |
| Icons of the folders of the user (Documents, Pictures and so on) | with *Folder icons* | the same switch, *Restore everything*, or removal |
| Folders open in Onyx | with *Folders* | the same switch, *Restore everything*, or removal |
| Start with Windows (`Run`) | with *Start with Windows* | the same switch, or removal |
| *Open with* lists, entry under *Installed apps*, folder in Start | when Onyx is installed | removal |
| Parts of Windows on the page *Speed* | when you press the button or a switch there | the same switch, *Restore everything*, or removal |

### What needs an administrator

On the page *Speed* these reach beyond the current user: the widgets of Windows and the background work of Edge (policies under
`HKEY_LOCAL_MACHINE`), sending updates to other computers (the same), usage reports (the service `DiagTrack` and tasks of the customer
experience programme) and the compatibility check (tasks). For them a second copy of the bar is started with your consent, changes exactly the
values it was told and ends. What was there before is noted first; if the note cannot be written, nothing is changed. The list of
everything the page can change stands in [`bar/light-win.cpp`](../bar/light-win.cpp). Microsoft Defender and Windows Update are not in it.

The plain yellow folder is one picture for all people who use the computer. *Plain folder icons* in the settings changes it, which
takes a value under `HKEY_LOCAL_MACHINE` and a picture in `%ProgramData%\Onyx`. Windows asks for consent when you use the
switch, and again when it is given back. The switch is off from the start.

## Clipboard

What you copy is kept in the memory of the bar, up to eighty things and 64 MB. It is written nowhere. A pinned thing is written to
`%LOCALAPPDATA%\Onyx\clip`, encrypted by Windows for your account (DPAPI). Onyx leaves out what a program marks as not
meant for a history, as password managers do, and what comes from a list of known password managers. A switch clears
the list whenever the computer is locked.

## Mail

The bar never signs in anywhere. A small extension, which you load into your browser yourself, asks Gmail for the list of unread mail
with the sign-in the browser already has, or reads the open page of Outlook on the web. It gives sender, subject and the first
words to `onyx-mail.exe` through the interface browsers have for this (native messaging), and that program gives them to the
bar. The source of the extension is in [`bar/mail`](../bar/mail). Of Gmail it asks only for the main part of the inbox.

Chrome, Edge and Brave load it from the folder of Onyx. Firefox takes only what Mozilla has signed: that is `bar/mail/firefox.xpi`, made
from the same source with the manifest in [`bar/mail/firefox`](../bar/mail/firefox). Whoever changes the source needs a signature of their own
from addons.mozilla.org; until then Firefox keeps running the signed one.

## Drawing

A window of Onyx draws only what has changed, and nothing at all while nothing moves. The compositor of Windows moves and blends
finished pictures. The moving wallpaper lets every other program go first on the graphics card, draws fewer pictures on battery
if you say so, and stops while a program fills the screen. A picture that stands still is drawn once, on a lower sheet; only what
moves is drawn again, on a clear sheet above it. A slow drift of the whole picture is left to the compositor.

The glass is made of the wallpaper behind it, softened once and kept, not of the windows that lie there.

## Installing, updating, removing

`Install Onyx.cmd` starts `setup.ps1`, which can be read before it is run. It unpacks into a new folder beside the old one, asks
the running programs to end, exchanges the folders and puts the old one back if that fails. If files are being copied by
Onyx at that moment, it touches nothing and says so.

Removing first lets each program give Windows back what it changed, and only then takes the files away. If something could not be
given back, the notes about it are kept and you are told.

The explorer runs on a private copy of .NET inside its folder, so no runtime has to be installed and none is shared.
