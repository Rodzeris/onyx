# Puts the body of Onyx Code (patch.js, onyx.css) into the program. Close Onyx Code first. Afterwards run build.ps1, so that the updater knows the new look too.
param([string]$App = "$env:LOCALAPPDATA\Programs\OnyxCode")
$here = Split-Path $MyInvocation.MyCommand.Path; if (Get-Process 'Onyx Code' -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$App\*" }) { 'Onyx Code is open. Close it first.'; exit 1 }
$env:ELECTRON_RUN_AS_NODE = '1'; & "$App\Onyx Code.exe" "$here\patch.js" $App | Out-Host; Remove-Item env:ELECTRON_RUN_AS_NODE
# what was worked out in advance from the old files must not be used with the new ones
foreach ($d in "$App\data\user-data\CachedData", "$App\data\user-data\Code Cache") { if (Test-Path $d) { Remove-Item $d -Recurse -Force } }
