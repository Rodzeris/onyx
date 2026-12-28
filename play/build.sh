#!/bin/bash
# Builds onyx-play.exe with llvm-mingw (../compiler.sh says where it is).
cd "$(dirname "$0")"; . ../compiler.sh || exit 1; mkdir -p obj out
F="-std=c++20 -O2 -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0A00 -DWINVER=0x0A00 -DNTDDI_VERSION=0x0A00000C -fno-rtti -Wall -Wno-missing-field-initializers -Wno-unused-value -Wno-unknown-pragmas -ffunction-sections -fdata-sections"
if [ ! -f obj/shader.h ] || [ glass.hlsl -nt obj/shader.h ] || [ tools/hlsl.cpp -nt obj/shader.h ]; then [ obj/hlsl.exe -nt tools/hlsl.cpp ] || $B/x86_64-w64-mingw32-clang++ -static tools/hlsl.cpp -o obj/hlsl.exe -ld3dcompiler_47 || exit 1; obj/hlsl.exe glass.hlsl obj/shader.h || exit 1; touch gfx.cpp; fi
P=(); bad=0
for f in *.cpp; do o=obj/${f%.cpp}.o; n=0; [ -f $o ] || n=1; for h in $f *.h ../lang/say.h; do [ $h -nt $o ] && n=1; done; [ $n = 1 ] && { $B/x86_64-w64-mingw32-clang++ $F -c $f -o $o 2>obj/$f.log || rm -f $o; [ -f $o ]; } & P+=("$!:$f"); while [ $(jobs -rp | wc -l) -ge 10 ]; do wait -n; done; done
for q in "${P[@]}"; do wait ${q%%:*}; f=${q#*:}; [ -f obj/${f%.cpp}.o ] || bad=1; [ -f obj/$f.log ] && grep -E "error|warning" -A3 obj/$f.log | cut -c1-400 | head -${LINES_MAX:-24}; rm -f obj/$f.log; done
[ $bad = 0 ] || exit 1; for o in obj/*.o; do f=${o#obj/}; [ -f ${f%.o}.cpp ] || [ $f = res.o ] || rm $o; done
[ -f res/play.rc ] && { [ -f obj/res.o ] && [ obj/res.o -nt res/play.rc ] && [ obj/res.o -nt res/play.ico ] || $B/llvm-windres.exe -I res res/play.rc obj/res.o || exit 1; }
$B/x86_64-w64-mingw32-clang++ obj/*.o -o obj/onyx-play.exe -static -municode -mwindows -Wl,--gc-sections,-Map,obj/onyx-play.map,--delayload=mfplat.dll,--delayload=mf.dll,--delayload=mfreadwrite.dll -s -ld3d11 -ldxgi -ld2d1 -ldwrite -ldcomp -ldwmapi -lwindowscodecs -lole32 -loleaut32 -luuid -lshell32 -lshlwapi -lshcore -lgdi32 -luser32 -ladvapi32 -lpropsys -lruntimeobject -ldxguid -lmfplat -lmf -lmfreadwrite -lmfuuid -lavrt -lwmcodecdspuuid -lcomdlg32 -ldelayimp || exit 1
# ./build.sh install : put in place beside a running one, which keeps its old file until it is closed
if [ "$1" = install ]; then rm -f out/onyx-play.old*.exe 2>/dev/null; cp obj/onyx-play.exe out/onyx-play.new.exe; [ -f out/onyx-play.exe ] && mv -f out/onyx-play.exe out/onyx-play.old$$.exe; mv out/onyx-play.new.exe out/onyx-play.exe; rm -f out/onyx-play.old*.exe 2>/dev/null; ls -la out; fi
ls -la obj/onyx-play.exe | awk '{print $5,$9}'
