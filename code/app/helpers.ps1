# Installs the language helpers that come with Onyx Code and are not in yet (list: home/languages.js).
$here = Split-Path $MyInvocation.MyCommand.Path; $app = "$env:LOCALAPPDATA\Programs\OnyxCode"
$env:ELECTRON_RUN_AS_NODE = '1'; $miss = @(& "$app\Onyx Code.exe" "$here\helpers.js" "$app\data\extensions" | Where-Object { $_ }); Remove-Item env:ELECTRON_RUN_AS_NODE
if (-not $miss.Count) { 'nothing missing'; exit 0 }; "getting $($miss.Count): $($miss -join ', ')"; $a = @('--do-not-include-pack-dependencies'); foreach ($m in $miss) { $a += '--install-extension', $m }; & "$app\bin\onyx-code.cmd" @a
