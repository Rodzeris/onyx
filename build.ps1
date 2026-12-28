# Builds all of Onyx and the install pack:  build.cmd        (or: powershell -ExecutionPolicy Bypass -File build.ps1)
#
#   build.cmd                 everything; the result is pack\out\Onyx-<version>.zip
#   build.cmd -Part bar       one part only: open, bar, wall, view, play, explorer or pack
#
# What has to be on the computer (nothing here is installed or changed by this script):
#   llvm-mingw   for UCRT, x86_64     https://github.com/mstorsjo/llvm-mingw/releases   LLVM_MINGW = its folder
#   .NET SDK     9.0                  https://dotnet.microsoft.com/download/dotnet/9.0
#   Python       3.10 or newer        https://www.python.org/downloads/                 on the PATH, or PYTHON = python.exe
#   Git          for its bash         https://git-scm.com/download/win                  on the PATH, or GIT_BASH = bash.exe
param([ValidateSet('all', 'open', 'bar', 'wall', 'view', 'play', 'explorer', 'pack')][string]$Part = 'all')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$lack = New-Object System.Collections.Generic.List[string]
function Wants([string[]]$parts) { $Part -eq 'all' -or $parts -contains $Part }

# the bash of Git; the one in System32 belongs to WSL and does not know Windows paths
$bash = $env:GIT_BASH
if (-not $bash) {
  $git = Get-Command git.exe -ErrorAction SilentlyContinue | Select-Object -First 1
  $near = @(); if ($git) { $d = Split-Path -Parent $git.Source; $near += (Join-Path $d '..\bin\bash.exe'), (Join-Path $d '..\..\bin\bash.exe') }
  $bash = @($near) + "$env:ProgramFiles\Git\bin\bash.exe", "$env:LOCALAPPDATA\Programs\Git\bin\bash.exe" | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (Wants 'open', 'bar', 'wall', 'view', 'play') {
  if (-not $bash -or -not (Test-Path -LiteralPath $bash)) { $lack.Add('Git for Windows: https://git-scm.com/download/win (or GIT_BASH = path of its bash.exe)') }
  $c = 'x86_64-w64-mingw32-clang++.exe'
  if (-not (($env:LLVM_MINGW -and ((Test-Path -LiteralPath (Join-Path $env:LLVM_MINGW "bin\$c")) -or (Test-Path -LiteralPath (Join-Path $env:LLVM_MINGW $c)))) -or (Get-Command $c -ErrorAction SilentlyContinue))) { $lack.Add('llvm-mingw (ucrt, x86_64): https://github.com/mstorsjo/llvm-mingw/releases, then LLVM_MINGW = the folder it was unpacked to') }
}
if (Wants 'explorer') {
  $sdk = @(); if (Get-Command dotnet.exe -ErrorAction SilentlyContinue) { $sdk = @(& dotnet.exe --list-sdks | Where-Object { $_ -like '9.0.*' }) }
  if (-not $sdk) { $lack.Add('.NET SDK 9.0: https://dotnet.microsoft.com/download/dotnet/9.0') }
}
$python = $null
if (Wants 'pack') {
  # "python" may be only the sign that leads to the Store: it has to answer
  foreach ($p in $env:PYTHON, 'python.exe', 'python3.exe', 'py.exe') { if ($p) { try { $v = & $p -c 'import sys; print(sys.version_info >= (3, 10))' 2>$null; if ("$v" -eq 'True') { $python = $p; break } } catch { } } }
  if (-not $python) { $lack.Add('Python 3.10 or newer: https://www.python.org/downloads/ (or PYTHON = path of python.exe)') }
}
if ($lack.Count) { Write-Host 'Not found on this computer:' -ForegroundColor Yellow; $lack | ForEach-Object { Write-Host "  $_" }; exit 1 }

function Step([string]$name, [scriptblock]$what) { Write-Host "== $name" -ForegroundColor White; $global:LASTEXITCODE = 0; & $what; if ($LASTEXITCODE) { Write-Host "$name was not built (code $LASTEXITCODE)" -ForegroundColor Red; exit 1 } }
$started = Get-Date
Push-Location $root
try {
  # "install" lays the finished program into out\, where the pack takes it from
  if (Wants 'open') { Step 'open' { & $bash open/build.sh } }
  if (Wants 'bar')  { Step 'bar'  { & $bash bar/build.sh } }
  if (Wants 'wall') { Step 'wall' { & $bash wall/build.sh } }
  if (Wants 'view') { Step 'view' { & $bash view/build.sh install } }
  if (Wants 'play') { Step 'play' { & $bash play/build.sh install } }
  # the explorer, with the .NET it runs on beside it, taken from the SDK of this computer
  if (Wants 'explorer') { Step 'explorer' { & dotnet.exe publish explorer/Onyx.csproj -c Release -p:OnyxPack=1 -nologo -v minimal } }
  if (Wants 'pack') { Step 'pack' { & $python -X utf8 pack/make.py } }
} finally { Pop-Location }
Write-Host ('Done in {0:0} s' -f ((Get-Date) - $started).TotalSeconds) -ForegroundColor White
