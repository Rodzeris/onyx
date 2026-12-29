# Makes Onyx Code on this computer, or renews our part of it when it is there already:
#   powershell -ExecutionPolicy Bypass -File install.ps1
#
# It fetches VSCodium from its own releases, compares it with the checksum that lies beside it, gives it our name and look,
# adds our Home, and asks Open VSX for the extensions. No account comes along: the folder data\ begins empty,
# and everybody signs in to Claude or Codex with an account of their own, inside the program.
# -App: another folder (it must be one you can write to). -Version: another VSCodium; only the one below was tried.
# -Few: without the helpers for the languages. -NoShortcut: nothing in the Start menu.
param([string]$App = "$env:LOCALAPPDATA\Programs\OnyxCode", [string]$Version = '1.143.17232', [switch]$Few, [switch]$NoShortcut)
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$here = Split-Path -Parent $MyInvocation.MyCommand.Path; $App = [IO.Path]::GetFullPath($App).TrimEnd('\'); $exe = "$App\Onyx Code.exe"
function Say($t) { Write-Host $t -ForegroundColor White }
function Stop-Here($t) { Write-Host $t -ForegroundColor Yellow; exit 1 }
# a script of ours, run by the program itself: it carries the Node that is needed
function Node([string]$with, [string[]]$what) {
  $was = $env:ELECTRON_RUN_AS_NODE; $env:ELECTRON_RUN_AS_NODE = '1'; $ErrorActionPreference = 'Continue'
  try { & $with @what | ForEach-Object { "$_" } | Out-Host; return $LASTEXITCODE } finally { $env:ELECTRON_RUN_AS_NODE = $was; $ErrorActionPreference = 'Stop' }
}
if (Get-Process 'Onyx Code' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) { Stop-Here 'Onyx Code is open. Close it first, then start this again.' }
if (-not (Test-Path -LiteralPath $exe)) {
  if ((Test-Path -LiteralPath $App) -and (Get-ChildItem -LiteralPath $App -Force | Select-Object -First 1)) { Stop-Here "$App is there and holds something else. Nothing was changed. Choose another folder with -App." }
  $name = "VSCodium-win32-x64-$Version.zip"; $from = "https://github.com/VSCodium/vscodium/releases/download/$Version/$name"; $tmp = Join-Path $env:TEMP ('onyx-code-' + [guid]::NewGuid().ToString('N')); $new = "$App.new"
  if (Test-Path -LiteralPath $new) { Stop-Here "$new is left from an earlier try. Delete it, then start this again." }
  New-Item -ItemType Directory $tmp | Out-Null
  try {
    Say "Fetching VSCodium $Version from github.com"; Invoke-WebRequest -UseBasicParsing "$from.sha256" -OutFile "$tmp\sum"; Invoke-WebRequest -UseBasicParsing $from -OutFile "$tmp\$name"
    $sum = ((Get-Content "$tmp\sum" -Raw).Trim() -split '\s+')[0]; if ($sum -notmatch '^[0-9a-fA-F]{64}$' -or (Get-FileHash "$tmp\$name" -Algorithm SHA256).Hash -ne $sum) { Stop-Here 'What came is not what VSCodium published: the checksum is another one. Nothing was installed.' }
    Say 'Unpacking'; Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::ExtractToDirectory("$tmp\$name", $new)
    Say 'Name and look'; New-Item -ItemType Directory "$new\data\user-data\User" -Force | Out-Null
    # brand.js writes into VSCodium.exe, so a copy of it has to do the work
    Copy-Item "$new\VSCodium.exe" "$new\node-for-a-moment.exe"; $end = Node "$new\node-for-a-moment.exe" @("$here\app\brand.js", $new); Remove-Item "$new\node-for-a-moment.exe" -Force
    if ($end) { Stop-Here 'This VSCodium is not the one our changes were made for (see NOT DONE above). Nothing was installed.' }
    if (Node "$new\Onyx Code.exe" @("$here\app\patch.js", $new)) { Stop-Here 'This VSCodium is not the one our changes were made for (see NOT DONE above). Nothing was installed.' }
    if (Node "$new\Onyx Code.exe" @("$here\app\settings.js", "$new\data\user-data\User\settings.json")) { Stop-Here 'The settings could not be written. Nothing was installed.' }
    if (Test-Path -LiteralPath $App) { Remove-Item -LiteralPath $App -Force }   # it is empty, see above
    Move-Item -LiteralPath $new $App
  } finally { Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue; if (Test-Path -LiteralPath $new) { Remove-Item -LiteralPath $new -Recurse -Force -ErrorAction SilentlyContinue } }
} else {
  Say 'Onyx Code is there already; its look and our Home are renewed, settings and sign-ins stay'
  if (Node $exe @("$here\app\patch.js", $App)) { Stop-Here 'Some changes did not fit this version of VSCodium (see NOT DONE above).' }
}
Say 'Our Home'; $ErrorActionPreference = 'Continue'; & "$here\build.ps1" -App $App
Say 'Extensions from open-vsx.org'; $want = @('anthropic.claude-code', 'openai.chatgpt', 'muhammad-sammy.csharp', 'jeanp413.open-remote-ssh')
if (-not $Few) { $env:ELECTRON_RUN_AS_NODE = '1'; New-Item -ItemType Directory "$App\data\extensions" -Force | Out-Null; $want += @(& $exe "$here\app\helpers.js" "$App\data\extensions" | Where-Object { $_ }); Remove-Item env:ELECTRON_RUN_AS_NODE }
$want = @($want | Select-Object -Unique)
# twice: a file somebody else is just reading (a virus scanner, say) makes a single one fail
foreach ($turn in 1, 2) {
    $a = @('--do-not-include-pack-dependencies'); foreach ($w in $want) { $a += '--install-extension', $w }; & "$App\bin\onyx-code.cmd" @a; if (-not $LASTEXITCODE) { break }
    if ($turn -eq 1) { $have = @(Get-ChildItem "$App\data\extensions" -Directory | ForEach-Object { $_.Name }); $want = @($want | Where-Object { $w = $_; -not ($have | Where-Object { $_ -like "$w-*" }) }); if (-not $want) { break }; Say "Once more: $($want -join ', ')"; Start-Sleep 3 }
}
if ($LASTEXITCODE -and $want) { Write-Host 'Some extensions did not come. Start this again later, or add them inside the program.' -ForegroundColor Yellow }
if (-not $NoShortcut) { $s = (New-Object -ComObject WScript.Shell).CreateShortcut("$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Onyx Code.lnk"); $s.TargetPath = $exe; $s.WorkingDirectory = $App; $s.Save() }
Say "Done: $exe"
