# The one place that says where the compiler is; every build.sh reads it.
# LLVM_MINGW is the folder of llvm-mingw (the one with "bin" in it). Without it the compiler is looked for on the PATH.
B=
for d in "$LLVM_MINGW/bin" "$LLVM_MINGW" "$(dirname "$(command -v x86_64-w64-mingw32-clang++.exe 2>/dev/null || echo /none/x)")"; do
  [ -n "${d#/bin}" ] && [ -x "$d/x86_64-w64-mingw32-clang++.exe" ] && [ -x "$d/llvm-windres.exe" ] && { B=$(cygpath -m "$d"); break; }
done
case "$B" in *" "*) B=$(cygpath -m -s "$B") ;; esac   # the scripts take the path as one word
if [ -z "$B" ]; then
  echo "llvm-mingw was not found. Unpack llvm-mingw (ucrt, x86_64) from https://github.com/mstorsjo/llvm-mingw/releases" >&2
  echo "and set LLVM_MINGW to its folder, for example: set LLVM_MINGW=C:\\tools\\llvm-mingw" >&2
  false
fi
