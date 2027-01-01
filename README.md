<p align="center"><img src="docs/images/banner.webp" width="100%" alt="The bar along the foot of the screen over a still lake at dawn"></p>
<h1 align="center">Onyx</h1>
<p align="center">One dark, calm look for Windows 11: taskbar, Start, explorer, widgets, wallpapers, player, photos and settings.</p>
<p align="center"><a href="https://github.com/Rodzeris/onyx/releases/latest">Download</a> · <a href="CHANGELOG.md">What is new</a> · <a href="docs/DESIGN.md">How it works</a> · <a href="CONTRIBUTING.md">Take part</a></p>
<p align="center"><a href="https://buymeacoffee.com/psdievas"><img src="docs/images/coffee.svg" height="40" alt="Buy me a coffee"></a></p>
<p align="center">Onyx is free. If you like the work and want to help it get better, <a href="https://buymeacoffee.com/psdievas">a coffee</a> helps a lot. Thank you!</p>

Onyx takes the place of the parts of Windows that are in front of you all day, and gives them one design: neutral
glass, one accent colour, colour only where your own pictures and programs bring it. The bar, the wallpapers, the photo
viewer and the player are native programs in C++, drawn with Direct3D. The explorer is written in C#. There is no
browser engine, no account and no telemetry.

Each part can be handed back to Windows with one switch, and all of it with one button.

![The explorer and the player on a moving wallpaper of a ringed planet](docs/images/desktop.jpg)

> **Version 1.2.0 is young.** It has run on one computer and one build of Windows so far (26300). If something is
> wrong on yours, please [report it](https://github.com/Rodzeris/onyx/issues).

## What it does

### The bar

![The pointer moves over three programs in the bar and the glass with their window previews glides from one to the next, while a song plays in the middle](docs/images/bar.webp)

The song that is playing stands in the middle, with the start button left of it and your programs right of it. Widgets,
weather and the load of the computer are at the left corner; mail, keyboard language, network, sound, battery and the clock at the right.
Point at a program to see its windows, and at a window to see it large in its own place. Right-click a program for its
recent files. Drop files on it to open them there. Progress and unread counts stand on the icons, as programs report them.

The player on the bar is for music: YouTube, Spotify, SoundCloud and other music services, in the browser or as programs,
and players on your computer. A video on a news page or in a social network does not appear there.

The bar lies along the whole lower edge, and maximised windows end above it. The programs can also stand in the middle or at
the left. Or let it float: a slab of glass that is smaller over a maximised window and grows when you point at it. It can be
on every display or on the main one only, and over games and films in full screen it goes away.

![The bar over four wallpapers: clouds at dusk, a ringed planet, a summer field and northern lights. Each time the glass has the colours of the picture](docs/images/wide.webp)

The glass takes its tone from the wallpaper and fades into it without an edge. Choose another wallpaper, and the bar
follows within seconds. How strongly it blends is a slider in the settings, from a plain dark pane to glass that all but disappears.

The light in the glass follows the music that is playing. It can be another colour, dimmer, or off.

Quick settings, the calendar, the notifications and the volume of every program open from the right side of the bar, here
in its floating shape.

![Quick settings rise from the bar, the volume is dragged, the Bluetooth list slides in, then the calendar opens from the clock](docs/images/quick.webp)

### Start and search

![Start opens, a few letters are typed and the results come](docs/images/start.webp)

The Windows key opens Start: pinned programs, your places and drives, recent files. Type, and it finds programs, files,
pages of the settings, works out sums and converts measures (`15% of 200`, `12 km in miles`), and offers the web last.
Files come from the index Windows keeps on your computer.

<kbd>Win</kbd>+<kbd>R</kbd> opens a line that shows what it is about to start before you press <kbd>Enter</kbd>.

### The explorer

![The first page of the explorer: files opened lately as cards with their pictures, folders used often, the newest downloads and the drive](docs/images/explorer.webp)

*Home* begins where you left off: the files you had open, the folders you use, what was downloaded last, and how full the
drives are.

![A folder of pictures: folders as low cards at the top, photos below them in their own shape](docs/images/folder.webp)

In a folder every file is a card. Photos and films keep their own shape, documents show their first page or a coloured sheet.
There are tabs, two folders side by side, tiles or a list with the columns you choose. Rest the pointer on a file, and a
label tells what it is, how large and from when. Press <kbd>Space</kbd> to see it large without opening a program.

![A window over a folder shows two jobs: one deletes 200,845 files, the other copies 7 GB, each with its speed as a curve, the time that is left, pause and stop](docs/images/jobs.webp)

Copying, moving and deleting have a window of their own: how far it is, how fast, how long still, with pause and stop. Several jobs
stand under one another in it. It asks about files of the same name before it replaces anything, and <kbd>Ctrl</kbd>+<kbd>Z</kbd> undoes the last job.

![Six chosen photos and the panel that gives them all new names](docs/images/rename.webp)

Click the name of a chosen file once more, unhurried, or press <kbd>F2</kbd>, and it is written where it stands;
<kbd>Tab</kbd> goes on to the next file. Many files are renamed at once, with the new names shown under them while you type.

![The right-click menu of a photo, with cut, copy, rename and delete as large buttons at the top](docs/images/menu.webp)

Many small files are copied, moved and deleted several at a time; [What it costs](#what-it-costs) has the numbers.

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
while a game or another program fills the screen.

The wallpaper is drawn in two sheets: what stands still is drawn once, and only what moves is drawn again. [What it
costs](#what-it-costs) has the numbers.

![One wallpaper in six moods: clear, fog, rain, snow, storm and night](docs/images/moods.webp)

With *Weather mood* in the studio, the weather outside comes over the wallpaper you have: light on a clear day,
fog, rain that runs down the glass, snow, the dark of the night. It works over scenes, pictures and films, and is off until you switch it
on. It uses the city of the weather widget, or a mood that you choose yourself.

### Photos and films

![The photo viewer with its sliders for light and colour, and the player](docs/images/media.webp)

**Onyx Photos** opens a folder of pictures as one strip: zoom, two photos side by side, light and colour, crop and
straighten, print. It reads what Windows can decode, and Photoshop files.

![A film of a ringed planet in the photo viewer; the line of time and the buttons lie below the picture](docs/images/film.webp)

It plays videos too, and nothing lies over them: the line of time, the clock and the sound stand below the picture, on the
whole screen as well. Only when you zoom in does the picture reach under them.

![The player with the words of the song](docs/images/player.webp)

**Onyx Player** plays films and music: lyrics in time with the song, an equaliser, a queue, subtitles, a loop between two
points, and single frames forward and back. Pictures out of a film are saved with one key.

### Settings

![The first page of the settings: the computer with its wallpaper, the version of Onyx, switches for Wi-Fi, Bluetooth and night light, and plates with processor, memory, drive and battery](docs/images/settings.webp)

![The page of the bar: a preview over the wallpaper, below it small pictures of its shapes and of the places its parts can have](docs/images/taskbar.webp)

The preview on the page of the bar is drawn with the glass of the bar itself, over your wallpaper, so a slider shows what you
will get. Eight themes, from Graphite to Night, and any accent colour give every part of Onyx its look.

One window for this computer and for Onyx: displays, sound, network, Bluetooth, power, programs, startup, storage with a
map of what takes up space, notifications, privacy, updates. What Windows keeps to itself is one click further, in its
own settings.

### A lighter Windows

![The Speed page: a button that makes Windows lighter, and a switch for every part, each with a sentence that says what it does](docs/images/speed.webp)

*Settings → Speed* switches off what works in the background although hardly anybody needs it: the widgets and web results of Windows,
background recording, suggestions and advertisements, usage reports, sending updates to other computers. One button does it, or one switch for
each, and every one can be given back. Nothing is changed before you press. Some of them need an administrator, and Windows asks. Security and
Windows Update are never touched.

Expect little on a computer that is already quick: on the one it was made on it was seven or eight processes less and about 26 MB.

Onyx also spares itself. On a weak computer it draws fewer pictures of the wallpaper, the widgets and the light, and keeps less in
memory. It finds out by itself; you can also say so.

### Task Manager

![The task manager shows which program uses the processor as flowing bands, with a list of programs, memory, drive, network and graphics below](docs/images/tasks.webp)

The last minute runs through the window as a stream, each program a band as wide as what it takes. What makes the
computer slow is the widest band. One click changes from processor to memory, drive, network or graphics; another ends
the program.

### Widgets

![The board of widgets over a floating island: clock, weather, calendar, the song, processor, graphics, memory, drives, a list of things to do, a timer and a photo](docs/images/widgets.webp)

<kbd>Win</kbd>+<kbd>W</kbd> opens a board with a clock, the weather, a calendar, the song, the load of the computer, a timer, a list of
things to do, the drives and one of your photos. Drag a tile to another place, right-click it to remove it, press + to add one. There are
no news and no advertisements, and a closed board draws nothing. Weather data by [Open-Meteo.com](https://open-meteo.com/) (CC BY 4.0).

Pull the corner of a widget to any size, up to the whole width of the board; what it shows is laid out anew for each. No city is set from the start: click
the weather and type one, and click its name later to choose another. Right-click a widget for more. The same menu
puts it on the desktop, where it lies under your windows and can be drawn larger or smaller. CPU, graphics, memory, disk and network can also stand
on the bar with their percentages; they turn amber, then red, when the load is high.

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

### Onyx Code

![Onyx Code: a script on the left, the page it belongs to runs live on the right, below the code a line to ask Claude](docs/images/code.webp)

An editor for programs, made for working with Claude and Codex. It is [VSCodium](https://vscodium.com), the free build of VS Code, in the
look of Onyx and with a page and tools of our own. It is a program for itself: you can have it without the rest of Onyx, and the rest without it.

- *Home* shows your projects and goes on where you stopped.
- <kbd>Ctrl</kbd>+<kbd>I</kbd>, or the bar in the editor, asks Claude about the open file or has it changed; you keep the change or undo it. <kbd>Tab</kbd>
  takes the next piece that Claude suggests while you type.
- After Claude has worked, a list shows what it changed, line by line, also in projects without git. Safety copies from before are on your computer.
- Pages, pictures, tables and web apps are shown live beside the code. An Android phone, the engine of Safari or a Windows app can run in a tab.
- Help for 67 languages: part of it comes along, the rest is one click away.

**No account comes with it.** You sign in to Claude or Codex inside the program, with your own account. Those two keep the sign-in on your
computer, in the folders `.claude` and `.codex` of your Windows user, where they are also found when you use them outside this program.

To get it, download this repository as a zip (*Code → Download ZIP*), extract it, and start `code\Install Onyx Code.cmd`. It fetches VSCodium
from its own releases, checks it against the checksum published there, and installs it for you alone in `%LOCALAPPDATA%\Programs\OnyxCode`;
the extensions, those of Anthropic and OpenAI too, come from [Open VSX](https://open-vsx.org). Removing it is deleting that folder and the entry
*Onyx Code* in Start; settings and safety copies go with it. The two folders with the sign-ins stay until you sign out or delete them.

### Browsers

![A new tab in Chrome: bookmarks as a tree on the left, on the right the clock, a line for searching and favourite sites as cards in the colours of their signs](docs/images/browser.webp)

Firefox, Chrome and Edge can wear the look of Onyx. It is a matter of choice and not switched on by the installer. After installing, the files lie in
`%LOCALAPPDATA%\Programs\Onyx\web`; paste that line into the address bar of the explorer to get there.

- **Firefox**: open the folder `firefox`, start *Install in Firefox* and open Firefox anew. Tabs, menus and the side stand on dark glass, the page is a sheet
  with round corners. It puts three small files into your Firefox profile; a look of your own that was there is kept beside them. To take it out, run
  `powershell -ExecutionPolicy Bypass -File install.ps1 -Remove` in that folder, before you remove Onyx.
- **Chrome and Edge**: open `chrome://extensions` or `edge://extensions`, switch on *Developer mode*, choose *Load unpacked* and take the folder `onyx-look`
  inside `chrome`, then the same with `onyx-tab`. The first is the colours, the second the page of a new tab. These browsers let nobody change their
  shapes, so there is no glass in them. *Remove* on the same page takes them out.

The start page asks nobody for anything: bookmarks, most visited sites and their signs come from the browser itself, and what you type goes to
the search engine you have chosen there. It speaks English, German and Lithuanian so far.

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
  *Plain folder icons* and some switches of the page *Speed* do, and Windows asks.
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

The result is `pack\out\Onyx-1.2.0.zip`, the same zip as in a release. The first build fetches one package from NuGet, the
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
| Weather mood over a moving scene, in cloudy weather | about 3 % of one core and 1 % of the graphics more |
| Installed | 213 MB, most of it the .NET runtime and the depth network |

What moving wallpapers take of the graphics, 1.1 against 1.0, both measured at the same time on the same computer:

| | 1.0 | 1.1 |
|---|---|---|
| Rain on a still picture | 18 % | 6 % |
| A picture that drifts slowly | 5 % | 0.6 % |
| A camera that moves through the depth of a picture | 24 % | 5 % |
| Painted water, wind and light | 28 % | 10 to 14 % |
| A video | 18 % | 10 % |
| The heaviest moving scenes | 20 % | 13 % |

The explorer in 1.1 against 1.0, on the same computer and its internal drive:

| | 1.0 | 1.1 |
|---|---|---|
| Copy 1,000 small files | 7.0 s | 0.7 s |
| Move 500 files | 5.9 s | 0.6 s |
| Undo that | 5.8 s | 0.5 s |
| Delete 500 files for good | 5.7 s | 0.1 s |
| Unpack an archive of 1,000 files | 4.3 s | 0.9 s |
| Open a folder of 20,000 files once more, until its first files show | 0.67 s | 0.34 s |
| Refresh it | 0.56 s | 0.17 s |

Single large files, folders moved on the same drive and folders of up to about 2,000 files are no quicker than before. Measured with files on one internal drive; USB sticks and network drives were not tried.

## Privacy

There is no telemetry, no account and no check for new versions. Onyx has two parts that go to the internet by themselves,
and both are off until you switch them on. This is the whole list:

| What | When | What is sent, and to whom |
|---|---|---|
| Sharp song covers from YouTube | **off from the start**; *Settings → Onyx* | the title and artist of a song that plays in a YouTube tab, to youtube.com; the cover comes from i.ytimg.com. No cookies |
| Weather | **off from the start**; no city is set; begins when you enter one in the weather widget | what you typed, to geocoding-api.open-meteo.com; then every half hour, or when the widgets are opened, the place of that city, rounded to about a kilometre, to api.open-meteo.com. No account, no cookies. *Forget the city* in the menu of the widget switches it off. *Weather mood* uses the same answer and asks for nothing more |
| Mail in the bar | only after you have added the helper to your browser yourself | the helper runs in your browser and asks Gmail for the list of unread mail every 30 seconds, with the browser's own sign-in; only for the main part of the inbox. For Outlook it reads the page you have open. The result goes to the bar on your computer. Onyx never sees a password |
| Web search | when you choose the line *Search the web* | your default browser opens google.com with the words you typed |
| *Get codec* | when you press it | the Microsoft Store opens |

*Onyx Code* is a program for itself and has a list of its own. The extensions in it follow the rules of those who make them.

| What | When | What is sent, and to whom |
|---|---|---|
| Installing it | when you start its installer | VSCodium comes from github.com, the extensions from open-vsx.org |
| New versions | once a day; the setting `onyx.updates` switches it off | a question for the newest VSCodium, to api.github.com. Nothing is fetched before you click |
| Asking Claude, changes, suggestions while you type | when you have signed in and use them; suggestions have a switch of their own | your question and the code around it, to Anthropic, with your own account |
| The iPhone view, languages, an Android phone | when you ask for them | the tools for it come from those who make them |

Everything else stays on your computer: search uses the index of Windows, text in pictures is read by Windows, the depth
network runs on your processor. The list of nearby Wi-Fi networks needs the location permission of Windows; Onyx does not
ask where you are. Files that lie only in OneDrive or another cloud are fetched by that service when you open them, as they
are in Windows.

What Onyx remembers lies in `%LOCALAPPDATA%\Onyx`: settings, what you pinned, recent places and searches, and what Windows was
like before.

## Known limits

- Of the weather moods, rain, snow and storm were seen in test pictures, not yet on a day with such weather. Rain over a 4K film
  is hard work for built-in graphics: by calculation about half of what the card can do.
- Several displays were tried only with simulated ones, not yet with a second display that is really connected.
- While a program that runs as administrator is in front, Windows keeps its keys from ordinary programs. The Windows key,
  <kbd>Alt</kbd>+<kbd>Tab</kbd> and the others then do what they do without Onyx.
- A window for opening files that belongs to a program run as administrator stays that of Windows, for the same reason.
- The look for Firefox reaches into parts of Firefox that change from version to version. It was made with version 162; a later one may need a repair.
- Joining a Wi-Fi network was written without being tried on a real one. The same goes for Outlook mail and for phones
  and cameras on a cable.
- *Onyx Code* was put together from nothing on the computer it was made on, not yet on another. Its own part does not renew itself: start its
  installer again for that. VSCodium in it does, when you agree.
- Not tried at all: touch screens, ARM64, games in exclusive full screen, Windows Hello, a Windows account that is
  completely new.
- Windows 10 is not supported.
- Films and pictures need the decoders of Windows. For some kinds (HEVC, AV1) these come from the Microsoft Store.

## The code

| | |
|---|---|
| [`bar`](bar) | the bar, Start, search, settings, Task Manager, window layouts, screenshots, clipboard; C++20 |
| [`wall`](wall) | the wallpapers, their library and studio; the scenes are in `*.hlsl` |
| [`web`](web) | the look for Firefox, Chrome and Edge; CSS, JavaScript |
| [`view`](view) | Onyx Photos |
| [`play`](play) | Onyx Player |
| [`explorer`](explorer) | the explorer, the window for choosing files, the right-click menu and the desktop; C#, WPF, .NET 9 |
| [`open`](open) | the small program that tells the running explorer what to open |
| [`lang`](lang) | every text in 23 languages; Lithuanian, the language of the source, is the key |
| [`pack`](pack) | the installer and the script that makes the zip |
| [`code`](code) | Onyx Code: what is laid over VSCodium, our page and tools in it, its installer; JavaScript, two small programs in C++ |

The C++ parts use nothing but the Windows interfaces and the standard library. [CONTRIBUTING.md](CONTRIBUTING.md) says how
to change something, [SECURITY.md](SECURITY.md) how to report a problem that should not be public.

## Licence

Onyx is free software under the [GNU GPL, version 3](LICENSE), with an [additional permission](LICENSE-EXCEPTION.txt) for
Microsoft .NET and Windows libraries. Copyright © 2026 Rodzeris. What comes from others is listed in
[THIRD-PARTY.md](THIRD-PARTY.md).

## Support

If Onyx makes your time at the computer nicer, you can help it grow. [A coffee](https://buymeacoffee.com/psdievas) keeps the work on new features going. A star, a fault you describe or a better translation helps too.

Onyx is an independent project, not affiliated with or endorsed by Microsoft. Windows is a trademark of Microsoft.
