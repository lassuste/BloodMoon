[CmdletBinding()]
param([string]$Godot='godot', [switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
function Invoke-BloodMoonGodot {
    & $Godot --headless --path desktop @args
    if ($LASTEXITCODE) {throw "Godot exited with code $LASTEXITCODE"}
}
& .\build.ps1
Invoke-BloodMoonGodot --import
if ($Test) {
    & .\build.ps1 -Test
    foreach ($testPath in 'tests\desktop_smoke.gd','tests\desktop_lan.gd','tests\desktop_developer.gd') {
        Invoke-BloodMoonGodot --script (Join-Path $PSScriptRoot $testPath)
    }
}
$dest=New-Item -ItemType Directory -Force -Path .\release\Godot
Invoke-BloodMoonGodot --export-release 'Windows Desktop' (Join-Path $dest.FullName 'BloodMoon.exe')
Copy-Item .\BloodMoon-II.exe (Join-Path $dest.FullName 'BloodMoonServer.exe') -Force
Copy-Item .\desktop\PLAY.txt,.\desktop\licenses\*.txt $dest.FullName -Force
$version=(Select-String '^config/version="(.+)"' .\desktop\project.godot).Matches[0].Groups[1].Value
$archive=Join-Path $PSScriptRoot "release\BloodMoon-II-Godot-$version-win64.zip"
$files='BloodMoon.exe','BloodMoonServer.exe','BloodMoon.pck','PLAY.txt','DejaVu.txt','Godot.txt','GodotThirdParty.txt'
Compress-Archive -LiteralPath ($files | ForEach-Object {Join-Path $dest.FullName $_}) -DestinationPath $archive -Force
Get-FileHash -LiteralPath $archive -Algorithm SHA256
