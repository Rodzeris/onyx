#!/bin/bash
# Builds onyx-window.exe, the helper behind "a Windows app in a tab", into the add-on.
cd "$(dirname "$0")"; B=${LLVM_MINGW:-$(ls -d "$HOME"/Desktop/*/.tools/llvm-mingw/llvm-mingw-*/bin 2>/dev/null | tail -1)}; mkdir -p ../home/window
"$B/x86_64-w64-mingw32-clang++" -std=c++20 -O2 -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0A00 -DWINVER=0x0A00 -DNTDDI_VERSION=0x0A00000C -Wall -Wno-missing-field-initializers -ffunction-sections -fdata-sections window.cpp -o ${OUT:-../home/window/onyx-window.exe} -static -municode -mconsole -s -Wl,--gc-sections -ld3d11 -ldxgi -ldwmapi -lwindowscodecs -lole32 -loleaut32 -luuid -lshell32 -lgdi32 -luser32 -ladvapi32 -lruntimeobject || exit 1
ls -la ${OUT:-../home/window/onyx-window.exe} | awk '{print $5,$9}'
