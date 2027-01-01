# Onyx: installs, updates and removes it for the present user only. No administrator rights, no downloads.
#   setup.ps1            install or update
#   setup.ps1 -Remove    give Windows back as it was and take everything away
param([switch]$Remove, [switch]$Quiet)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$trial = [bool]$env:ONYX_TO                                                   # a trial for the makers: another folder, another branch of the registry, nothing started
$to = if ($trial) { $env:ONYX_TO } else { Join-Path $env:LOCALAPPDATA 'Programs\Onyx' }
$reg = if ($trial) { 'HKCU:\Software\OnyxTrial' } else { 'HKCU:\Software' }
$menu = if ($trial) { "$to.menu" } else { Join-Path ([Environment]::GetFolderPath('Programs')) 'Onyx' }
$data = if ($trial) { "$to.data" } else { Join-Path $env:LOCALAPPDATA 'Onyx' }      # settings, pictures, pinned clips, and the notes of what Windows was like before
$version = '1.2.0'

# ---- words, from the same files as the programs ----
$words = @{}
$langs = @($here, $to) | ForEach-Object { Join-Path $_ 'lang' } | Where-Object { Test-Path (Join-Path $_ 'en.txt') } | Select-Object -First 1
$code = if ($env:ONYX_LANG) { $env:ONYX_LANG } else { (Get-UICulture).TwoLetterISOLanguageName }
if ($code -in 'no', 'nn') { $code = 'nb' }
if ($langs -and $code -ne 'lt') {
  foreach ($f in 'en', $code) {
    $p = Join-Path $langs "$f.txt"
    if (Test-Path $p) { foreach ($l in [IO.File]::ReadAllLines($p)) { $i = $l.IndexOf("`t"); if ($i -gt 0) { $words[$l.Substring(0, $i)] = $l.Substring($i + 1) } } }
  }
}
function T([string]$lt) { if ($code -ne 'lt' -and $words.ContainsKey($lt)) { $words[$lt] } else { $lt } }
function Say([string]$s, [string]$c = 'Gray') { Write-Host "   $s" -ForegroundColor $c }

try { [Console]::OutputEncoding = [Text.Encoding]::UTF8; $Host.UI.RawUI.WindowTitle = 'Onyx'; $Host.UI.RawUI.BackgroundColor = 'Black'; if (-not $Quiet) { Clear-Host } } catch { }
Write-Host ''; Write-Host '   O N Y X' -ForegroundColor White; Write-Host ''

# ---- file types: Onyx is offered in "Open with", the default stays the person's own choice ----
$types = @(
  @{ id = 'OnyxView'; name = 'Onyx Nuotraukos'; exe = 'view\onyx-view.exe'; ext = 'jpg jpeg jpe jfif png bmp dib gif webp heic heif hif avif tif tiff jxr wdp ico psd psb dng cr2 cr3 nef arw raf orf rw2 pef srw' },
  @{ id = 'OnyxPlay'; name = 'Onyx Grotuvas'; exe = 'play\onyx-play.exe'; ext = 'mp4 m4v mov 3gp mkv webm avi divx wmv mpg mpeg ts m2ts vob mp3 m4a aac flac wav wma ogg oga opus aiff aif mka' }
)
function Put([string]$key, [string]$name, $value, [string]$kind = 'String') { if (-not (Test-Path -LiteralPath $key)) { New-Item -Path $key -Force | Out-Null }; if ($name) { New-ItemProperty -LiteralPath $key -Name $name -Value $value -PropertyType $kind -Force | Out-Null } else { Set-Item -LiteralPath $key -Value $value } }
function Forget([string]$key) { if (Test-Path -LiteralPath $key) { Remove-Item -LiteralPath $key -Recurse -Force } }
# a key goes only when it holds nothing at all, neither values nor other keys
function Hollow([string[]]$keys) { foreach ($k in $keys) { $i = Get-Item -LiteralPath $k -ErrorAction SilentlyContinue; if ($i -and $i.ValueCount -eq 0 -and $i.SubKeyCount -eq 0) { $i.Close(); Remove-Item -LiteralPath $k -Force -ErrorAction SilentlyContinue } } }
function Unset([string]$key, [string]$name) { if (Test-Path -LiteralPath $key) { Remove-ItemProperty -LiteralPath $key -Name $name -Force -ErrorAction SilentlyContinue } }
function Offer([bool]$on) {
  foreach ($t in $types) {
    $c = "$reg\Classes"; $exe = Join-Path $to $t.exe; $cap = "$reg\Onyx\$($t.id)\Capabilities"; $name = T $t.name
    if ($on) {
      Put "$c\$($t.id)" '' $name; Put "$c\$($t.id)" 'FriendlyTypeName' $name; Put "$c\$($t.id)\DefaultIcon" '' "$exe,0"; Put "$c\$($t.id)\shell\open\command" '' "`"$exe`" `"%1`""
      Put "$c\$($t.id)\Application" 'ApplicationName' $name; Put "$c\$($t.id)\Application" 'ApplicationIcon' "$exe,0"
      Put $cap 'ApplicationName' $name; Put $cap 'ApplicationDescription' $name; Put $cap 'ApplicationIcon' "$exe,0"
      Put "$reg\RegisteredApplications" $t.id "$($cap -replace '^HKCU:\\', '')"
    } else { Forget "$c\$($t.id)"; Forget "$reg\Onyx\$($t.id)"; Hollow "$reg\Onyx"; Unset "$reg\RegisteredApplications" $t.id }
    foreach ($e in $t.ext.Split(' ')) {
      if ($on) { Put "$c\.$e\OpenWithProgids" $t.id ([byte[]]@()) 'None'; Put "$cap\FileAssociations" ".$e" $t.id } else { Unset "$c\.$e\OpenWithProgids" $t.id; Hollow "$c\.$e\OpenWithProgids", "$c\.$e" }
    }
  }
  if (-not $trial) { Add-Type -Namespace Onyx -Name Shell -MemberDefinition '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);'; [Onyx.Shell]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero) }
}

# ---- our own programs end by themselves; what does not answer is closed, and only from our own folder ----
# what it answers with; -1: it is not here, -2: it could not be started or did not answer in time
function Ask([string]$exe, [string]$what, [int]$seconds = 15) { $p = Join-Path $to $exe; if (-not (Test-Path -LiteralPath $p)) { return -1 }; try { $q = Start-Process -FilePath $p -ArgumentList $what -PassThru; $null = $q.Handle; if (-not $q.WaitForExit($seconds * 1000)) { return -2 }; return $q.ExitCode } catch { return -2 } }
function Living { $root = $to.TrimEnd('\') + '\'; @(Get-Process -Name 'Onyx', 'onyx-*' -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($root, 'OrdinalIgnoreCase') }) }
# 'busy': files are being copied, so nothing was touched; 'good': all has ended and, when it is for good, Windows has everything back; 'bad': something of Windows may still be ours
function Halt([bool]$forGood) {
  if ($trial) { if ($env:ONYX_HALT) { return $env:ONYX_HALT }; return 'good' }
  if ((Ask 'Onyx.exe' '--quit' 20) -eq 1) { return 'busy' }
  $good = $true
  if ($forGood) {
    if ((Ask 'wall\onyx-wall.exe' '--off' 30) -ne 0) { $good = $false }
    $n = Ask 'bar\onyx-bar.exe' '--restore' 60; if ($n -eq 4) { return 'busy' }; if ($n -notin 0, -1) { $n = Ask 'bar\onyx-bar.exe' '--restore' 60 }; if ($n -ne 0) { $good = $false }
    $once = "$reg\Microsoft\Windows\CurrentVersion\RunOnce"; if ((Get-ItemProperty -LiteralPath $once -ErrorAction SilentlyContinue).'Onyx taskbar') { if ((Ask 'bar\onyx-guard.exe' '--taskbar-back' 80) -ne 0) { $good = $false } }      # the taskbar is still hidden
    $kept = Join-Path $data 'wall.txt'; if ((Test-Path -LiteralPath $kept) -and (Select-String -LiteralPath $kept -Pattern '^was\.' -Quiet)) { $good = $false }
  }
  $null = Ask 'wall\onyx-wall.exe' '--quit'; $null = Ask 'bar\onyx-bar.exe' '--quit'
  for ($i = 0; $i -lt 24; $i++) {
    $left = Living; if (-not $left) { break }
    if ($i -eq 0) { $left | ForEach-Object { $null = $_.CloseMainWindow() } }
    if ($i -eq 20) { $left | Stop-Process -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 250
  }
  if ($good) { 'good' } else { 'bad' }
}
# folders must open also when the bar could not give Windows its own command back
function Folders {
  foreach ($k in 'Directory', 'Drive') {
    $s = "$reg\Classes\$k\shell"; $i = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey(($s -replace '^HKCU:\\', ''), $true); if (-not $i) { continue }
    if ($i.GetValue('') -eq 'OnyxOpen') { $i.DeleteValue('', $false) }; $i.Close()
    Forget "$s\OnyxOpen"; Hollow $s, "$reg\Classes\$k"
  }
}
function Busy { Say (T 'Onyx dar kopijuoja failus. Palaukite, kol baigs, ir bandykite iš naujo.') 'White'; if ($Remove) { Hold } }
function Hold { if (-not $Quiet) { $null = Read-Host '   Enter' } }
# a file may be held for a moment by a scanner: tried again
function Move-Calmly([string]$from, [string]$into) { for ($i = 0; ; $i++) { try { [IO.Directory]::Move($from, $into); return } catch { if ($i -ge 12) { throw }; Start-Sleep -Milliseconds 500 } } }
function Clear-Calmly([string]$what) { for ($i = 0; $i -lt 8 -and (Test-Path -LiteralPath $what); $i++) { Remove-Item -LiteralPath $what -Recurse -Force -ErrorAction SilentlyContinue; if (Test-Path -LiteralPath $what) { Start-Sleep -Milliseconds 400 } } }
# shortcuts through the wide interface: the usual shell object fails when the user's name has letters of another alphabet
function Link([string]$at, [string]$exe, [string]$how) {
  if (-not ('Onyx.Link' -as [type])) { Add-Type -TypeDefinition @"
using System; using System.Runtime.InteropServices; using System.Runtime.InteropServices.ComTypes; using System.Text;
namespace Onyx {
[ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
[ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")] interface IShellLinkW {
  void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr d, int x); void GetIDList(out IntPtr p); void SetIDList(IntPtr p); void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
  void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s); void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n); void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
  void GetHotkey(out short k); void SetHotkey(short k); void GetShowCmd(out int c); void SetShowCmd(int c); void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i); void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i); void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, int r); void Resolve(IntPtr h, int f); void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s); }
public static class Link { public static void Make(string at, string exe, string how, string dir) { var l = (IShellLinkW)new ShellLink(); l.SetPath(exe); l.SetArguments(how); l.SetWorkingDirectory(dir); ((IPersistFile)l).Save(at, true); } } }
"@ }
  [Onyx.Link]::Make($at, $exe, $how, $to)
}
$ran = @(); $new = ''
# after an update what ran before runs again; the first time the bar asks what is wanted
function Wake { if ($trial) { return }; if (-not $before) { Start-Process -FilePath (Join-Path $to 'bar\onyx-bar.exe') -WorkingDirectory $to; return }; foreach ($x in @('onyx-bar.exe', 'bar\onyx-bar.exe', '--quiet'), @('Onyx.exe', 'Onyx.exe', '--quiet'), @('onyx-wall.exe', 'wall\onyx-wall.exe', '--quiet')) { if ($ran -contains $x[0]) { Start-Process -FilePath (Join-Path $to $x[1]) -ArgumentList $x[2] -WorkingDirectory $to } } }
function Ours([string]$folder) { (Split-Path -Leaf $folder) -like 'Onyx*' -and (Test-Path -LiteralPath (Join-Path $folder 'onyx.version')) }

try {
  if ($Remove) {
    if ($here -eq $to) {                                                       # the folder goes too: go on from a copy
      $copy = Join-Path ([IO.Path]::GetTempPath()) 'onyx-remove'; New-Item -ItemType Directory -Force $copy | Out-Null; Copy-Item (Join-Path $to 'setup.ps1') $copy -Force; Copy-Item (Join-Path $to 'lang') $copy -Recurse -Force
      $more = @('-NoLogo', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $copy 'setup.ps1'), '-Remove'); if ($Quiet) { $more += '-Quiet' }; & powershell.exe @more; exit $LASTEXITCODE
    }
    $keep = $true
    if (-not $Quiet -and (Test-Path -LiteralPath $data)) {
      Say (T 'Palikti jūsų nustatymus, paveikslėlius ir prisegtą iškarpinę?') 'White'; Say "1  $(T 'Palikti')"; Say "2  $(T 'Ištrinti')"; $keep = (Read-Host '   1 / 2').Trim() -ne '2'; Write-Host ''
    }
    Say (T 'Šalinama…'); Set-Location ([IO.Path]::GetTempPath()); $how = Halt $true; if ($how -eq 'busy') { Busy; exit 1 }; $good = $how -eq 'good'
    Folders
    if (Ours $to) { $gone = "$to.gone$([DateTime]::Now.ToString('HHmmss'))"; Move-Calmly $to $gone } else { $gone = '' }      # all or nothing: a held file stops it here, and it can be started again
    Offer $false; Forget "$reg\Onyx"
    foreach ($n in 'Onyx', 'Onyx juosta', 'Onyx fonas') { Unset "$reg\Microsoft\Windows\CurrentVersion\Run" $n }; Unset "$reg\Microsoft\Windows\CurrentVersion\RunOnce" 'Onyx taskbar'
    if (Test-Path -LiteralPath $menu) { Remove-Item -LiteralPath $menu -Recurse -Force -ErrorAction SilentlyContinue }
    if ($gone) { Clear-Calmly $gone }; Clear-Calmly "$to.old"; Clear-Calmly "$to.new"
    if ($good -and -not $keep) { Clear-Calmly $data }                                        # what Windows still has to get back is written there: kept when something failed
    Forget "$reg\Microsoft\Windows\CurrentVersion\Uninstall\Onyx"
    if ($good) { Say (T 'Onyx pašalintas') 'White'; if (-not $Quiet) { Start-Sleep -Seconds 2 }; exit 0 }
    Say (T 'Onyx pašalintas, bet ne viskas „Windows“ grąžinta, kaip buvo.') 'White'; Say (T 'Įdiekite Onyx dar kartą ir vėl pašalinkite: jo užrašai palikti.'); Say $data 'DarkGray'; Hold; exit 2
  }

  if ([Environment]::OSVersion.Version.Build -lt 22000 -or -not [Environment]::Is64BitOperatingSystem) { Say (T 'Reikia „Windows 11“') 'White'; exit 1 }
  $files = Join-Path $here 'files.zip'; if (-not (Test-Path -LiteralPath $files)) { Say (T 'Trūksta failų: išskleiskite visą aplanką') 'White'; exit 1 }
  Say (T 'Diegiama…')
  $new = "$to.new"; $old = "$to.old"; Clear-Calmly $new; Clear-Calmly $old; New-Item -ItemType Directory -Force $new | Out-Null
  Add-Type -AssemblyName System.IO.Compression.FileSystem; [IO.Compression.ZipFile]::ExtractToDirectory($files, $new)
  if (-not (Ours $new)) { throw 'files' }
  $before = Test-Path -LiteralPath $to; if ($before -and -not (Ours $to)) { throw $to }
  if ($before) { if (-not $trial) { $ran = @(Living | ForEach-Object { Split-Path -Leaf $_.Path } | Sort-Object -Unique) }; if ((Halt $false) -eq 'busy') { Clear-Calmly $new; Busy; exit 1 }; if (Test-Path -LiteralPath $old) { $old = "$to.old$([DateTime]::Now.ToString('HHmmss'))" }; Move-Calmly $to $old }
  try { Move-Calmly $new $to } catch { if ($before) { Move-Calmly $old $to }; throw }

  $u = "$reg\Microsoft\Windows\CurrentVersion\Uninstall\Onyx"; $cmd = "`"$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe`" -NoLogo -NoProfile -ExecutionPolicy Bypass -File `"$to\setup.ps1`" -Remove"
  Put $u 'DisplayName' 'Onyx'; Put $u 'DisplayVersion' $version; Put $u 'Publisher' 'Onyx'; Put $u 'DisplayIcon' "$to\bar\onyx-bar.exe,0"; Put $u 'InstallLocation' $to; Put $u 'UninstallString' $cmd; Put $u 'QuietUninstallString' "$cmd -Quiet"; Put $u 'NoModify' 1 'DWord'; Put $u 'NoRepair' 1 'DWord'
  Put $u 'EstimatedSize' ([int]((Get-ChildItem -LiteralPath $to -Recurse -File | Measure-Object Length -Sum).Sum / 1KB)) 'DWord'
  Offer $true
  New-Item -ItemType Directory -Force $menu | Out-Null; Get-ChildItem -LiteralPath $menu -Filter '*.lnk' | Remove-Item -Force
  foreach ($s in @('Onyx', 'bar\onyx-bar.exe', ''), @((T 'Onyx Naršyklė'), 'Onyx.exe', ''), @((T 'Onyx Nuotraukos'), 'view\onyx-view.exe', ''), @((T 'Onyx Grotuvas'), 'play\onyx-play.exe', ''), @((T 'Onyx Fonas'), 'wall\onyx-wall.exe', '--pick')) { Link (Join-Path $menu "$($s[0]).lnk") (Join-Path $to $s[1]) $s[2] }
  if ($before) { Clear-Calmly $old }
  Wake; Say (T 'Paruošta') 'White'; if (-not $Quiet) { Start-Sleep -Milliseconds 1200 }; exit 0
}
catch {
  if ($Remove) { Say (T 'Nepavyko pašalinti') 'White' } else { if ($new) { Clear-Calmly $new }; if ($ran -and (Test-Path -LiteralPath $to)) { try { Wake } catch { } }; Say (T 'Nepavyko įdiegti') 'White' }
  Say $_.Exception.Message 'DarkGray'; exit 1
}
