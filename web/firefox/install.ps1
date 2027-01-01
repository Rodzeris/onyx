# Puts the Onyx look into Firefox, or takes it out again with -Remove. Nothing is changed in Firefox itself, only three small files in your profile.
param([switch]$Remove, [string]$Root = "$env:APPDATA\Mozilla\Firefox")
$ErrorActionPreference = 'Stop'; $here = Split-Path $MyInvocation.MyCommand.Path; $mark = 'Onyx for Firefox'; $enc = New-Object Text.UTF8Encoding $false
$ini = Join-Path $Root 'profiles.ini'; if (!(Test-Path $ini)) { 'Firefox has no profile here yet: open it once, then run this again.'; exit 1 }
# the profiles Firefox really opens, else every one that has been used
$t = Get-Content $ini; $dirs = @(); $in = ''; foreach ($l in $t) { if ($l -match '^\[(.+)\]') { $in = $matches[1] } elseif ($in -like 'Install*' -and $l -match '^Default=(.+)$') { $dirs += $matches[1] } }
if (!$dirs) { foreach ($l in $t) { if ($l -match '^Path=(.+)$') { $dirs += $matches[1] } } }
$dirs = @($dirs | Select-Object -Unique | % { $d = $_ -replace '/', '\'; if ([IO.Path]::IsPathRooted($d)) { $d } else { Join-Path $Root $d } } | ? { Test-Path (Join-Path $_ 'prefs.js') })
if (!$dirs) { 'No used Firefox profile found: open Firefox once, then run this again.'; exit 1 }
foreach ($d in $dirs) {
  $c = Join-Path $d 'chrome'; $u = Join-Path $d 'user.js'
  foreach ($n in 'userChrome.css', 'userContent.css') {
    $f = Join-Path $c $n; $ours = (Test-Path $f) -and ((Get-Content $f -TotalCount 1) -like "*$mark*"); $old = "$f.before-onyx"
    if ($Remove) { if ($ours) { Remove-Item $f; if (Test-Path $old) { Move-Item $old $f } } }
    else { New-Item -ItemType Directory -Force $c | Out-Null; if ((Test-Path $f) -and !$ours) { Move-Item $f $old -Force; "kept your own $n as $(Split-Path $old -Leaf)" }; Copy-Item (Join-Path $here $n) $f -Force }
  }
  # our lines stand between two marks, whatever else is in the file stays
  $have = if (Test-Path $u) { [IO.File]::ReadAllText($u) } else { '' }; $have = [regex]::Replace($have, '(?s)// >>> Onyx\r?\n.*?// <<< Onyx\r?\n?', '')
  if (!$Remove) { if ($have -and !$have.EndsWith("`n")) { $have += "`r`n" }; $have += "// >>> Onyx`r`n" + ([IO.File]::ReadAllText((Join-Path $here 'user.js')).Trim() -replace "`r?`n", "`r`n") + "`r`n// <<< Onyx`r`n" }
  if ($have.Trim()) { [IO.File]::WriteAllText($u, $have, $enc) } elseif (Test-Path $u) { Remove-Item $u }
  if ($Remove) { # Firefox remembers what user.js once said
    $p = Join-Path $d 'prefs.js'; if (Get-Process firefox -ErrorAction SilentlyContinue) { 'Firefox is open: the files are gone, the switch that reads them stays on and does nothing.' } else { $x = [IO.File]::ReadAllText($p); $x = [regex]::Replace($x, '(?m)^user_pref\("(toolkit\.legacyUserProfileCustomizations\.stylesheets|widget\.windows\.mica(\.toplevel-backdrop|\.popups)?)".*\r?\n', ''); [IO.File]::WriteAllText($p, $x, $enc) } }
  "$(if ($Remove) { 'taken out of' } else { 'put into' }) $(Split-Path $d -Leaf)"
}
if (!$Remove) { 'Close Firefox and open it again to see it.' }
