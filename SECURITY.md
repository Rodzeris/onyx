# Reporting a security problem

Please do not open a public issue for something that could be used against the people who run Onyx. Use
[Report a vulnerability](https://github.com/Rodzeris/onyx/security/advisories/new) on GitHub; only the maintainer sees it.

Say what an attacker could do, how to see it happen, and which version of Onyx and of Windows you have (the version stands
in *Settings → Apps → Installed apps*). Please leave out private files and pictures of your desktop.

Onyx is looked after by one person, in their own time. You will get an answer, but no fixed time can be promised.

Only the newest version is repaired.

## What Onyx is trusted with

Worth a close look, and described in [docs/DESIGN.md](docs/DESIGN.md):

- the keyboard and mouse hooks of the bar, which see every key while Onyx runs, and only compare it with their own list;
- the clipboard list, and the pins that are kept on the disk, encrypted with DPAPI for the Windows account;
- the window for choosing files, which stands in for that of other programs;
- archives, wallpaper files (`.onyxwall`), pictures, subtitles, lyrics and films from strangers;
- the pipes through which the programs of Onyx talk to each other;
- the browser helper for mail and the program it talks to, `onyx-mail.exe`;
- `setup.ps1`, which installs, updates and removes.
