#!/bin/bash
# Builds onyx-view.exe with llvm-mingw (../compiler.sh says where it is).
cd "$(dirname "$0")"; . ../compiler.sh || exit 1; mkdir -p obj out
F="-std=c++20 -O2 -mssse3 -DUNICODE -D_UNICODE -D_WIN32_WINNT=0x0A00 -DWINVER=0x0A00 -DNTDDI_VERSION=0x0A00000C -fno-rtti -Wall -Wno-missing-field-initializers -Wno-unused-value -Wno-unknown-pragmas -ffunction-sections -fdata-sections"
if [ ! -f obj/shader.h ] || [ look.hlsl -nt obj/shader.h ]; then [ -f obj/hlsl.exe ] || $B/x86_64-w64-mingw32-clang++ -static tools/hlsl.cpp -o obj/hlsl.exe -ld3dcompiler_47 || exit 1; obj/hlsl.exe look.hlsl obj/shader.h vs:vs_5_0 vs_glass:vs_5_0 ps_across:ps_5_0 ps_down:ps_5_0 ps_exact:ps_5_0 ps_spin:ps_5_0 ps_small:ps_5_0 ps_blur:ps_5_0 ps_copy:ps_5_0 ps_glass:ps_5_0 ps_tone:ps_5_0 ps_room:ps_5_0 ps_back:ps_5_0 || exit 1; touch gfx.cpp; fi
P=(); bad=0
for f in *.cpp; do o=obj/${f%.cpp}.o; new=0; for h in $f ox.h photo.h film.h edit.h view.h ../lang/say.h; do [ -f $h ] && [ $h -nt $o ] && new=1; done; if [ ! -f $o ] || [ $new = 1 ]; then rm -f $o; $B/x86_64-w64-mingw32-clang++ $F -c $f -o $o 2>obj/$f.log & P+=("$!:$f"); while [ $(jobs -rp | wc -l) -ge 10 ]; do wait -n; done; fi; done
for q in "${P[@]}"; do wait ${q%%:*} || bad=1; f=${q#*:}; grep -E "error|warning" -A3 obj/$f.log | cut -c1-220 | head -${LINES_MAX:-14}; done
[ $bad = 0 ] || exit 1
R=""; if [ -f app.rc ]; then $B/x86_64-w64-mingw32-windres.exe app.rc -O coff -o obj/app.res.o || exit 1; R=obj/app.res.o; fi
O=$(ls obj/*.o | grep -v app.res.o)
$B/x86_64-w64-mingw32-clang++ $O $R -o obj/onyx-view.exe -static -municode -mwindows -Wl,--gc-sections,-Map,obj/onyx-view.map -s -ld3d11 -ldxgi -ld2d1 -ldwrite -ldwmapi -lwindowscodecs -lmscms -lcomdlg32 -lole32 -loleaut32 -luuid -lshell32 -lshlwapi -lshcore -lgdi32 -luser32 -ladvapi32 -lpropsys -ldxguid -lpsapi -lntdll -lmfuuid -lstrmiids -lversion || exit 1
# ./build.sh install : put in place beside a running one, which keeps its old file until it is closed
if [ "$1" = install ]; then rm -f out/onyx-view.old*.exe 2>/dev/null; cp obj/onyx-view.exe out/onyx-view.new.exe; [ -f out/onyx-view.exe ] && mv -f out/onyx-view.exe out/onyx-view.old$.exe; mv out/onyx-view.new.exe out/onyx-view.exe; rm -f out/onyx-view.old*.exe 2>/dev/null; ls -la out; fi
ls -la obj/onyx-view.exe | awk '{print $5,$9}'
