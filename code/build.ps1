# Packs Home into an add-on file and installs it in Onyx Code. Close Onyx Code first, or reload its window afterwards.
# -App: another copy of the program. -Out: only write the add-on file there.
param([string]$App = "$env:LOCALAPPDATA\Programs\OnyxCode", [string]$Out)
$here = Split-Path $MyInvocation.MyCommand.Path; $p = Get-Content "$here\home\package.json" -Raw | ConvertFrom-Json
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem; $file = if ($Out) { $Out } else { Join-Path $env:TEMP "onyx-home-$($p.version).vsix" }; if (Test-Path $file) { Remove-Item $file }
$zip = [IO.Compression.ZipFile]::Open($file, 'Create')
function Add-Text($name, $text) { $w = New-Object IO.StreamWriter ($zip.CreateEntry($name).Open()), (New-Object Text.UTF8Encoding $false); $w.Write($text); $w.Dispose() }
function Add-Folder($from, $to) { Get-ChildItem $from -Recurse -File | ForEach-Object { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $to + $_.FullName.Substring($from.Length + 1).Replace('\', '/')) } }
$types = 'json', 'js', 'css', 'svg', 'exe', 'ico', 'png', 'txt' | ForEach-Object { "<Default Extension=`"$_`" ContentType=`"application/octet-stream`"/>" }
Add-Text '[Content_Types].xml' "<?xml version=`"1.0`" encoding=`"utf-8`"?><Types xmlns=`"http://schemas.openxmlformats.org/package/2006/content-types`">$($types -join '')<Default Extension=`"vsixmanifest`" ContentType=`"text/xml`"/></Types>"
Add-Text 'extension.vsixmanifest' "<?xml version=`"1.0`" encoding=`"utf-8`"?><PackageManifest Version=`"2.0.0`" xmlns=`"http://schemas.microsoft.com/developer/vsx-schema/2011`"><Metadata><Identity Language=`"en-US`" Id=`"$($p.name)`" Version=`"$($p.version)`" Publisher=`"$($p.publisher)`"/><DisplayName>$($p.displayName)</DisplayName><Description>$($p.description)</Description></Metadata><Installation><InstallationTarget Id=`"Microsoft.VisualStudio.Code`"/></Installation><Dependencies/><Assets><Asset Type=`"Microsoft.VisualStudio.Code.Manifest`" Path=`"extension/package.json`" Addressable=`"true`"/></Assets></PackageManifest>"
Add-Folder "$here\home" 'extension/'
# the name and the look go along: the updater puts them on each new version
foreach ($f in 'where.js', 'brand.js', 'patch.js', 'onyx.css', 'onyx.js', 'claude.css') { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, "$here\app\$f", "extension/update/body/$f") }; Add-Folder "$here\app\marks" 'extension/update/body/marks/'; Add-Folder "$here\app\tools" 'extension/update/body/tools/'
$zip.Dispose(); if (-not $Out) { & "$App\bin\onyx-code.cmd" --install-extension $file --force; Remove-Item $file }
