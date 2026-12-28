# Taking part

Reports, translations and code are welcome. Before you write something large, open an issue and say what you have in mind.

## Reporting a problem

Say what you did, what happened and what you expected, which build of Windows you have (`winver`), and how your displays are
set up. Each program keeps a log in `%LOCALAPPDATA%\Onyx` (`bar.log`, `wall.log`, `view.log`, `play.log`, `onyx.log`). If one has
ended by itself, the last lines help. Read them before you attach them, since they can contain names of files. Please crop pictures of your desktop to what matters.

Security problems go [another way](SECURITY.md).

## Building

[What is needed](README.md#building-it-yourself) stands in the README. `build.cmd` makes everything, `build.cmd -Part bar`
only one part. The parts are `open`, `bar`, `wall`, `view`, `play`, `explorer` and `pack`. A part is built again only where
something has changed.

`compiler.sh` is the one place that knows where the compiler is. Each `build.sh` can also be run by itself in the bash of Git:

```
export LLVM_MINGW=/c/tools/llvm-mingw
bash bar/build.sh
```

## Trying a change

These keep a trial away from your own Onyx:

| In the environment | |
|---|---|
| `ONYX_HOME` | the folder for settings and notes, instead of `%LOCALAPPDATA%\Onyx` |
| `ONYX_DRY=1` | together with `ONYX_HOME`: what the bar would start or change outside that folder is only written into its log |
| `ONYX_LANG` | the language, for example `de` |

`onyx-bar.exe --beside` leaves the taskbar of Windows where it is. Without it the bar hides the taskbar as soon as it
starts; `onyx-bar.exe --restore` brings it back whatever has happened.

`ONYX_TO=<folder>` lets `setup.ps1` install into that folder, with a branch of the registry of its own and without
starting anything. Remove the trial with the same variable and `setup.ps1 -Remove`.

## Rules of the house

- **Windows must always come back.** Whatever hides or replaces something of Windows writes down first what was there, has a
  switch in the settings, and gives it back when it is switched off, when it fails, when it is ended and when Onyx is removed.
- **Nothing goes to the internet** unless the person has switched it on, and it is then written into the table in the README.
- **Nothing is injected** into other programs. Functions of Windows without documentation are loaded by name, checked, and
  have another way when they are missing.
- **Nothing is drawn while nothing moves**, and nothing that can wait runs on the thread that draws.
- **No text is written into the code alone.** See below.
- The C++ parts use the Windows interfaces and the standard library, nothing else. A new dependency needs a good reason and
  a line in [THIRD-PARTY.md](THIRD-PARTY.md).
- Code warnings count as errors in a review.

## Languages

Every text a person can see lies in `lang/`, one file for each language: `lang/de.txt`, `lang/fr.txt` and so on. A line is the key,
a tab, and the translation. The keys are Lithuanian, the language the source is written in, and are copied exactly.
`lang/en.txt` tells you what each one means.

**A better word.** Change the part after the tab and send the change. That is all; no compiler is needed. To see it, put
the file into the `lang` folder of an installed Onyx and start Onyx again.

**A new language.** Copy `lang/en.txt` to `lang/<code>.txt` with the two letters of the language and translate the part after
the tab. Languages with more than two forms for counted things also need their rule in `lang/say.h` and `lang/Say.cs`.

[lang/TRANSLATE.md](lang/TRANSLATE.md) holds the rules. The most important ones:

- Use the words Windows 11 itself uses in that language.
- Labels are short and have no full stop.
- `{0}` and `{1}` stay; their place may change. A text with `|` holds the forms for counted things.
- Names of products stay as they are.

`python lang/collect.py` shows what a language lacks or has wrong.

**In the code**, C++ says a text with `tr(L"…")`, `trf(L"… {0}", n)` and `trn(n, L"…|…|…")`, C# with `Say.T`, `Say.F` and `Say.N`.
Dates, numbers and units go through the functions beside them. If you add a text and do not speak Lithuanian, write the key in
English and say so; it will be put in order.

## Sending a change

One change for each pull request, with a sentence about why. Say how you tried it and what you could not try. By sending it you
agree that it is published under the [GPL, version 3](LICENSE), with the [additional permission](LICENSE-EXCEPTION.txt) of this
project.
