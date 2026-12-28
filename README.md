<p align="center"><img src="docs/images/banner.webp" width="100%" alt="The bar over a still lake at dawn"></p>
<h1 align="center">Onyx</h1>
<p align="center">One dark, calm look for Windows 11: taskbar, Start, explorer, wallpapers, player, photos and settings.</p>
<p align="center"><a href="https://github.com/Rodzeris/onyx/releases/latest">Download</a> · <a href="CHANGELOG.md">What is new</a> · <a href="docs/DESIGN.md">How it works</a> · <a href="CONTRIBUTING.md">Take part</a></p>
<p align="center"><a href="https://buymeacoffee.com/psdievas"><img src="docs/images/coffee.svg" height="40" alt="Buy me a coffee"></a></p>
<p align="center">Onyx is free. If you like the work and want to help it get better, <a href="https://buymeacoffee.com/psdievas">a coffee</a> helps a lot. Thank you!</p>

Onyx takes the place of the parts of Windows that are in front of you all day, and gives them one design: neutral
glass, one accent colour, colour only where your own pictures and programs bring it. The bar, the wallpapers, the photo
viewer and the player are native programs in C++, drawn with Direct3D. The explorer is written in C#. There is no
browser engine, no account and no telemetry.

Each part can be handed back to Windows with one switch, and all of it with one button.

![The explorer and the player on a moving wallpaper of a ringed planet](docs/images/desktop.jpg)

> **State: 1.0.0 is being prepared, there is no release yet.** Until there is one, the download link leads nowhere and
> Onyx has to be [built from the source](#building-it-yourself). It has run on one computer and one build of Windows
> so far (26300).

## What it does

### The bar

![The pointer moves over three programs in the bar and the glass with their window previews glides from one to the next, while a song plays in the bar](docs/images/bar.webp)

A floating slab of glass at the foot of every display, or of the main one only, as you choose in the settings, with your
pinned and open programs, the song that is playing, load, mail, keyboard language, network, sound, battery and the clock. Point at a program to see its windows, and at a
window to see it large in its own place. Right-click a program for its recent files. Drop files on it to open them
there. Progress and unread counts stand on the icons, as programs report them.

A maximised window uses the whole display, down to its lower edge. Over such a window the bar is the same bar at about
half its size, so the page beside and above it stays free. Point at it and it is large again; five seconds after the
pointer has left, it is small. The size and the delay are sliders in the settings. Over games and films in full screen it
goes away.

The light in the glass follows the music that is playing. It can be another colour, dimmer, or off.

Quick settings, the calendar, the notifications and the volume of every program open from the right side of the bar.

![Quick settings rise from the bar, the volume is dragged, the Bluetooth list slides in, then the calendar opens from the clock](docs/images/quick.webp)

### Start and search

![Start opens, a few letters are typed and the results come](docs/images/start.webp)

The Windows key opens Start: pinned programs, your places and drives, recent files. Type, and it finds programs, files,
pages of the settings, works out sums and converts measures (`15% of 200`, `12 km in miles`), and offers the web last.
Files come from the index Windows keeps on your computer.

<kbd>Win</kbd>+<kbd>R</kbd> opens a line that shows what it is about to start before you press <kbd>Enter</kbd>.

### The explorer

![A folder of pictures opens, the tiles grow and shrink with the slider, and the space bar shows a picture large](docs/images/explorer.webp)

Tabs, two folders side by side, tiles or a list with the columns you choose. Rest the pointer on a file, and a label tells
what it is, how large and from when. Press <kbd>Space</kbd> to see it large without opening a program.

![A name is clicked twice, slowly, and written anew in its place; then a label tells what a file is](docs/images/rename.webp)

Click the name of a chosen file once more, unhurried, or press <kbd>F2</kbd>, and it is written where it stands;
<kbd>Tab</kbd> goes on to the next file. Many files are renamed at once, with the new names shown under them while you
type. Copying has a window that can pause, resume and undo, and asks about files of the same name before it replaces
anything.

![The right-click menu of a picture opens, and its entry for turning the picture opens beside it](docs/images/menu.webp)

Archives open as folders. Phones, cameras and cloud folders stand at the side. The right-click menu and the icons on the
desktop have the same look, here and on the desktop, and keep the entries your other programs add.

### Opening and saving, in every program

![The window for opening a file](docs/images/dialog.webp)

When a program asks for a file, the window that comes is the one of Onyx: places, recent folders, search and large
previews. The window of Windows waits behind it and receives the answer, so the program notices nothing. If ours cannot
be shown, that of Windows is there.

### Wallpapers

![Six moving scenes: rain on a window, a sea at night, northern lights, a black hole, a ringed planet, a fire](docs/images/scenes.webp)

A library of moving scenes that the graphics card draws while you watch: rain on a window, a sea at night, northern
lights, a black hole. Your own pictures, films and GIFs join them.

![The library of wallpapers](docs/images/wallpapers.webp)

![The studio with the layers of a wallpaper](docs/images/studio.webp)

In the studio you lay things over a wallpaper: weather, light, a clock, words, another picture. *Bring to life* finds
the sky, the water and the lamps in a still picture and moves them. A small network that runs on your computer measures
how far away everything is, so that a clock can stand behind a mountain. Playlists change the wallpaper by the hour or
by the time of day. Each display has a wallpaper of its own, or one picture goes across all of them. It stands still
while a game fills the screen.

### Photos and films

![The photo viewer with its sliders for light and colour, and the player](docs/images/media.webp)

**Onyx Photos** opens a folder of pictures as one strip: zoom, two photos side by side, light and colour, crop and
straighten, print. It reads what Windows can decode, and Photoshop files.

![The player with the words of the song](docs/images/player.webp)

**Onyx Player** plays films and music: lyrics in time with the song, an equaliser, a queue, subtitles, a loop between two
points, and single frames forward and back. Pictures out of a film are saved with one key.

### Settings

![The Appearance page of the settings with a preview of the desktop, a colour ring and eight themes from Graphite to Night](docs/images/settings.webp)

One window for this computer and for Onyx: displays, sound, network, Bluetooth, power, programs, startup, storage with a
map of what takes up space, notifications, privacy, updates. What Windows keeps to itself is one click further, in its
own settings.

### Task Manager

![The task manager shows which program uses the processor as flowing bands, with a list of programs, memory, drive, network and graphics below](docs/images/tasks.webp)

The last minute runs through the window as a stream, each program a band as wide as what it takes. What makes the
computer slow is the widest band. One click changes from processor to memory, drive, network or graphics; another ends
the program.

### Windows in their places

![A window is dragged to the top of the screen, a strip with ways to share the screen comes down, the window takes the left half and a photo is chosen for the right half](docs/images/snap.webp)

Drag a window to the top of the screen and a strip comes down with the ways to share it. Let go on a place and the window
is there; the other windows are offered for what is left. <kbd>Alt</kbd>+<kbd>Tab</kbd> and <kbd>Win</kbd>+<kbd>Tab</kbd>
show live windows, with typing to find one among many.

### Screenshots, recordings, clipboard

![The screenshot tool: part of the desktop is selected, one photo is framed and marked with an arrow and a note, with the drawing tools and colours below](docs/images/screenshot.webp)

A screenshot is marked, drawn on, blurred where it should be, or read as text, before it goes to the clipboard or a file.
A part of the screen can be recorded as an MP4 with the sound of the computer.

![The clipboard window: copied text, a picture, a link, a colour with its swatch, files and a pinned line, kept in one list](docs/images/clipboard.webp)

<kbd>Win</kbd>+<kbd>V</kbd> shows what you copied, up to eighty things. They stay in memory only. What you pin is kept on
the disk, encrypted for your Windows account. What password managers mark as private is never taken in.
<kbd>Win</kbd>+<kbd>.</kbd> opens emoji and symbols, found by words in your language.

### Languages

Onyx speaks the language of your Windows, or the one you choose in the settings: Čeština, Dansk, Deutsch, Eesti, English,
Español, Français, Italiano, Latviešu, Lietuvių, Magyar, Nederlands, Norsk bokmål, Polski, Português, Română, Suomi,
Svenska, Türkçe, Русский, Українська, 中文, 日本語, 한국어. Dates, numbers and units follow your region. The
translations have not been checked by native speakers yet; [a better word is a small change](CONTRIBUTING.md#languages).

## Keys

| Keys | |
|---|---|
| <kbd>Win</kbd> | Start and search |
| <kbd>Win</kbd>+<kbd>R</kbd> | Run |
| <kbd>Win</kbd>+<kbd>E</kbd> | explorer |
| <kbd>Win</kbd>+<kbd>V</kbd> | clipboard |
| <kbd>Win</kbd>+<kbd>.</kbd> | emoji and symbols |
| <kbd>Win</kbd>+<kbd>Shift</kbd>+<kbd>S</kbd> or <kbd>Print Screen</kbd> | screenshot |
| <kbd>Win</kbd>+<kbd>Shift</kbd>+<kbd>R</kbd> | record a part of the screen |
| <kbd>Alt</kbd>+<kbd>Tab</kbd> | windows; type to filter |
| <kbd>Win</kbd>+<kbd>Tab</kbd> | all windows and desktops |
| <kbd>Win</kbd>+<kbd>Z</kbd> | window layouts |
| <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>Esc</kbd> | Task Manager |
| **Explorer** | |
| <kbd>Space</kbd> | show the file large |
| <kbd>F2</kbd> | rename, one file or many |
| <kbd>F6</kbd> | the other side, when two folders are open |
| <kbd>Ctrl</kbd>+<kbd>T</kbd>, <kbd>Ctrl</kbd>+<kbd>W</kbd>, <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>T</kbd> | new tab, close it, bring it back |
| <kbd>Ctrl</kbd>+<kbd>F</kbd>, <kbd>Ctrl</kbd>+<kbd>L</kbd>, <kbd>Ctrl</kbd>+<kbd>H</kbd> | search, path, hidden files |
| <kbd>Ctrl</kbd>+<kbd>Z</kbd> | undo the last copy, move, new name or deletion |

The keys that Onyx takes from Windows go back to it one by one under *Settings → Onyx → Handled by*.

## Windows always comes back

A program that replaces a part of the system must never leave you without it.

- What the taskbar was like is written down **before** it is hidden. It is hidden, never changed or ended.
- A second small process waits for the bar. If the bar ends in any way, the taskbar is back within about a second, and if
  the bar has crashed it is started again. If the power fails, the taskbar returns at the next sign-in.
- The desktop icons and the window for opening files have such a guard too.
- Nothing is injected into other programs and no system file is changed. Installing and running needs no administrator.
  One switch does, *Plain folder icons*, and it asks.
- *Settings → Onyx → Restore everything* gives Windows back as it was. By hand: `onyx-bar.exe --restore`.

[docs/DESIGN.md](docs/DESIGN.md) describes each of these.

## Getting it

Needs Windows 11 on a 64-bit Intel or AMD processor.

1. Download the zip from the [latest release](https://github.com/Rodzeris/onyx/releases/latest), right-click it and choose
   *Extract All*.
2. Open the extracted folder and start *Install Onyx*.
3. Choose what you want: the bar, the desktop, the moving wallpaper, starting with Windows. Nothing in Windows is touched
   before you press the button.

**What to expect from Windows.** Onyx has no paid signature. Windows says so when you start the installer, with a warning
about a file from the internet or an unknown publisher; you decide whether to go on. The checksum of the zip stands
beside each release. If *Smart App Control* is switched on in Windows Security, it blocks Onyx, and Onyx cannot be used on
that computer.

**What the installer does.** It is a readable script, `Onyx\setup.ps1`. It copies Onyx to `%LOCALAPPDATA%\Programs\Onyx`
for you alone, adds it to the Start menu, to *Installed apps* and to the *Open with* lists, and downloads nothing. Your
default programs stay as they are. The private .NET runtime the explorer needs is in the zip.

**Updating** is the same again: a newer zip, *Install Onyx*. Settings stay. If the new files cannot be put in place, the old
version stays where it was. Onyx does not look for new versions by itself.

**Removing it:** *Settings → Apps → Installed apps → Onyx → Uninstall*. The taskbar, the wallpaper, the colours and the
keys return to what they were, and you are asked whether to keep your settings, pictures and pinned clipboard. One thing has to
be chosen again by hand: a *Windows Spotlight* background that changes every day.

### Building it yourself

You need Windows, [llvm-mingw](https://github.com/mstorsjo/llvm-mingw/releases) (ucrt, x86_64), the
[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0), [Python](https://www.python.org/downloads/) 3.10 or newer
and [Git](https://git-scm.com/download/win), whose bash runs the build scripts. In a command prompt:

```
git clone https://github.com/Rodzeris/onyx
cd onyx
set LLVM_MINGW=C:\tools\llvm-mingw
.\build.cmd
```

In PowerShell the third line is `$env:LLVM_MINGW = "C:\tools\llvm-mingw"`. If one of the tools is missing, the script names it and
stops.

The result is `pack\out\Onyx-1.0.0.zip`, the same zip as in a release. The first build fetches one package from NuGet, the
description of the Windows Runtime for .NET; nothing else is downloaded.

## What it costs

Measured on a laptop from 2020 with a Ryzen 5 PRO 4650U and its built-in graphics, one 4K display at 175 %, Windows 11
build 26300, December 2026:

| | |
|---|---|
| A folder window, from the click to the finished picture | 0.15 to 0.27 s |
| First results of a search in Start | 0.20 s |
| Photo viewer, first picture | 0.33 to 0.46 s |
| Settings | 0.29 s |
| Task Manager | 0.14 s; 14 % of one core while open, 2.5 % minimised |
| Taskbar back after the bar was ended by force | 0.9 s |
| Processor, the bar while music plays | 6.7 % of one core on average over 12 minutes |
| Private memory, middle of one night of use | bar 60 MB, wallpaper 70 MB, explorer 230 MB |
| Installed | 213 MB, most of it the .NET runtime and the depth network |

## Privacy

There is no telemetry, no account and no check for new versions. Onyx has one part that goes to the internet by itself,
and it is off until you switch it on. This is the whole list:

| What | When | What is sent, and to whom |
|---|---|---|
| Sharp song covers from YouTube | **off from the start**; *Settings → Onyx* | the title and artist of a song that plays in a YouTube tab, to youtube.com; the cover comes from i.ytimg.com. No cookies |
| Mail in the bar | only after you have added the helper to your browser yourself | the helper runs in your browser and asks Gmail for the list of unread mail every 30 seconds, with the browser's own sign-in. For Outlook it reads the page you have open. The result goes to the bar on your computer. Onyx never sees a password |
| Web search | when you choose the line *Search the web* | your default browser opens google.com with the words you typed |
| *Get codec* | when you press it | the Microsoft Store opens |

Everything else stays on your computer: search uses the index of Windows, text in pictures is read by Windows, the depth
network runs on your processor. The list of nearby Wi-Fi networks needs the location permission of Windows; Onyx does not
ask where you are. Files that lie only in OneDrive or another cloud are fetched by that service when you open them, as they
are in Windows.

What Onyx remembers lies in `%LOCALAPPDATA%\Onyx`: settings, what you pinned, recent places and searches, and what Windows was
like before.

## Known limits

- Several displays were tried only with simulated ones, not yet with a second display that is really connected.
- While a program that runs as administrator is in front, Windows keeps its keys from ordinary programs. The Windows key,
  <kbd>Alt</kbd>+<kbd>Tab</kbd> and the others then do what they do without Onyx.
- A window for opening files that belongs to a program run as administrator stays that of Windows, for the same reason.
- Joining a Wi-Fi network was written without being tried on a real one. The same goes for Outlook mail and for phones
  and cameras on a cable.
- Not tried at all: touch screens, ARM64, games in exclusive full screen, Windows Hello, a Windows account that is
  completely new.
- Windows 10 is not supported.
- Films and pictures need the decoders of Windows. For some kinds (HEVC, AV1) these come from the Microsoft Store.

## The code

| | |
|---|---|
| [`bar`](bar) | the bar, Start, search, settings, Task Manager, window layouts, screenshots, clipboard; C++20 |
| [`wall`](wall) | the wallpapers, their library and studio; the scenes are in `*.hlsl` |
| [`view`](view) | Onyx Photos |
| [`play`](play) | Onyx Player |
| [`explorer`](explorer) | the explorer, the window for choosing files, the right-click menu and the desktop; C#, WPF, .NET 9 |
| [`open`](open) | the small program that tells the running explorer what to open |
| [`lang`](lang) | every text in 23 languages; Lithuanian, the language of the source, is the key |
| [`pack`](pack) | the installer and the script that makes the zip |

The C++ parts use nothing but the Windows interfaces and the standard library. [CONTRIBUTING.md](CONTRIBUTING.md) says how
to change something, [SECURITY.md](SECURITY.md) how to report a problem that should not be public.

## Licence

Onyx is free software under the [GNU GPL, version 3](LICENSE), with an [additional permission](LICENSE-EXCEPTION.txt) for
Microsoft .NET and Windows libraries. Copyright © 2026 Rodzeris. What comes from others is listed in
[THIRD-PARTY.md](THIRD-PARTY.md).

## Support

If Onyx makes your time at the computer nicer, you can help it grow. [A coffee](https://buymeacoffee.com/psdievas) keeps the work on new features going. A star, a fault you describe or a better translation helps too.

Onyx is an independent project, not affiliated with or endorsed by Microsoft. Windows is a trademark of Microsoft.
