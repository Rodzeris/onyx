#!/bin/bash
# Puts the helper for Firefox together. Firefox keeps only what Mozilla has signed: the zip goes to addons.mozilla.org ("On your own"), what comes back is saved as mail/firefox.xpi.
cd "$(dirname "$0")"; d=../../obj/fox; rm -rf $d; mkdir -p $d ../../out; cp manifest.json back.html ../back.js ../outlook.js ../icon.png $d/; z=$(pwd)/../../out/onyx-mail-firefox.zip; rm -f "$z"
cd $d && /c/Windows/System32/tar.exe -a -cf "$(cygpath -w "$z")" manifest.json back.html back.js outlook.js icon.png && ls -la "$z"
