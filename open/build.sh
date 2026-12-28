#!/bin/bash
# Builds onyx-open.exe, the small hand that says to the running explorer what to open.
cd "$(dirname "$0")"; . ../compiler.sh || exit 1; mkdir -p out; [ -f res.rc ] && { $B/llvm-windres.exe res.rc -O coff -o out/res.obj || exit 1; }
$B/x86_64-w64-mingw32-clang++ -std=c++20 -Os -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0A00 -fno-exceptions -fno-rtti -Wall -Wno-missing-field-initializers onyx-open.cpp $([ -f out/res.obj ] && echo out/res.obj) -o out/onyx-open.exe -static -municode -mwindows -s -Wl,--gc-sections -lshell32 -luser32 && ls -la out/onyx-open.exe | awk '{print $5,$9}'
