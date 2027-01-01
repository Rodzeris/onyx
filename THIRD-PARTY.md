# What others have made

Onyx is free software under the [GNU GPL, version 3](LICENSE), with an [additional permission](LICENSE-EXCEPTION.txt)
for the parts of Microsoft .NET and Windows it runs on. This list names everything in the repository and in the install
pack that comes from somebody else, and the pictures that were not drawn by a program of ours.

In the install pack the texts named here lie in the folder `licences` of the installed program, and beside the parts
they belong to.

## In the repository and in the pack

| Part | Where | From | Licence |
|---|---|---|---|
| Depth Anything V2 Small, the network that measures the depth of a picture (int8, ONNX, unchanged) | `wall/depth.onnx` | L. Yang, B. Kang, Z. Huang, Z. Zhao, X. Xu, J. Feng, H. Zhao, <https://github.com/DepthAnything/Depth-Anything-V2> | Apache 2.0, text in `wall/depth-licence.txt` |
| The sum of waves in the scene "Ocean" | `wall/wall.hlsl`, functions `waveOne` and `sea` | "Very fast procedural ocean" by afl_ext, <https://www.shadertoy.com/view/MdXyzX> | MIT, text in `licences/sea-waves.txt` |
| rcedit 2.0.0, writes name and icon into a program | `code/app/tools/rcedit-x64.exe` | GitHub Inc. and the Electron project, <https://github.com/electron/rcedit> | MIT, text beside it |
| scrcpy server 5.2, shows the screen of an Android phone (unchanged) | `code/home/phone/scrcpy-server-v5.2` | Genymobile and Romain Vimont, <https://github.com/Genymobile/scrcpy> | Apache 2.0, text beside it |

## Fetched by the installer of Onyx Code, not carried along

| Part | From | Licence |
|---|---|---|
| VSCodium, the free build of Visual Studio Code | <https://github.com/VSCodium/vscodium> | MIT |
| Extensions for Claude Code, Codex and the languages | <https://open-vsx.org>, each by its own maker | each its own; those of Anthropic and OpenAI are not free software |

## Only in the pack

| Part | Where | From | Licence |
|---|---|---|---|
| .NET 9 runtime and Windows Desktop runtime | `runtime/` | Microsoft, <https://dotnet.microsoft.com> | `runtime/LICENSE.txt`, and `runtime/ThirdPartyNotices.txt` for what .NET itself contains |
| Projection of the Windows Runtime for .NET | `Microsoft.Windows.SDK.NET.dll`, `WinRT.Runtime.dll` | Microsoft, NuGet package `Microsoft.Windows.SDK.NET.Ref`; C#/WinRT: <https://github.com/microsoft/CsWinRT> | licence of the Windows SDK, <https://aka.ms/WinSDKLicenseURL>; C#/WinRT: MIT |
| C++ library and compiler runtime (libc++, libc++abi, libunwind, compiler-rt), linked into the programs | `onyx-*.exe` | The LLVM Project, by way of llvm-mingw, <https://github.com/mstorsjo/llvm-mingw> | Apache 2.0 with LLVM exceptions, text in `licences/llvm.txt` |
| C runtime of mingw-w64, linked into the programs | `onyx-*.exe` | mingw-w64, <https://www.mingw-w64.org> | several permissive licences, text in `licences/mingw-w64-runtime.txt` |

## Pictures

| Pictures | Where | How they were made |
|---|---|---|
| The five still wallpapers: stone, glass, dunes, agate, monolith | `wallpapers/` | generated with AI models for Onyx, from descriptions only; no photo was used |
| Small pictures of the moving scenes | `wall/res/` | rendered by the scenes of Onyx themselves |
| Icons of the programs | `*.ico`, `bar/mail/icon.png`, `web/chrome/onyx-tab/icons/` | drawn for Onyx |
| Pictures of Onyx at work | `docs/images/` | taken of Onyx with made-up files, names and messages |

## Written from a published standard

The sound decoder for AC-3 and E-AC-3 in `play/dolby.cpp` was written for Onyx from the public standard ATSC A/52. Its
tables hold the numbers of that standard. They were checked, and those in `play/dolby_vq.h` obtained, by decoding test
streams made for the purpose with FFmpeg as the reference; no code of FFmpeg is in Onyx. Dolby and Dolby Digital are
trademarks of Dolby Laboratories, which has no part in this project.

## Used from Windows, not carried along

Fonts and the signs of the interface (Segoe UI Variable, Segoe Fluent Icons, Segoe UI Emoji), the decoders of films,
music and pictures, text recognition, the names of emoji (ICU) and all system sounds are those of the Windows the
program runs on.

## Names

Windows, Microsoft, Outlook and Segoe are trademarks of Microsoft. YouTube, Gmail, Chrome and Google are trademarks of Google. Firefox and Mozilla are trademarks of the
Mozilla Foundation.
Claude is a trademark of Anthropic, Codex of OpenAI, Visual Studio Code of Microsoft. Photoshop is a trademark of Adobe. They are named only to say what Onyx works with. Onyx is an independent project, not
affiliated with or endorsed by any of them.
