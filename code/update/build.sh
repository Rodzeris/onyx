#!/bin/bash
# Builds onyx-update.exe, the helper of the updater, into the add-on. LLVM_MINGW: the bin folder of llvm-mingw, if it isn't found by itself.
cd "$(dirname "$0")"; B=${LLVM_MINGW:-$(ls -d "$HOME"/Desktop/*/.tools/llvm-mingw/llvm-mingw-*/bin 2>/dev/null | tail -1)}; mkdir -p ../home/update
"$B/x86_64-w64-mingw32-clang++" -std=c++20 -Os -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0A00 -DWINVER=0x0A00 -DNTDDI_VERSION=0x0A00000C -Wall -Wno-missing-field-initializers -fno-exceptions -ffunction-sections -fdata-sections update.cpp -o "${OUT:-../home/update/onyx-update.exe}" -static -municode -mwindows -s -Wl,--gc-sections -lole32 -luuid -lshell32 -luser32 -ladvapi32 || exit 1
ls -la "${OUT:-../home/update/onyx-update.exe}" | awk '{print $5,$9}'
