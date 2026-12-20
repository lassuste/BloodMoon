param([switch]$Test)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$cs="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$target=@('/target:winexe','/out:BloodMoon-II.exe')
if ($Test) {
    $target=@('/target:exe','/out:CombatTests.exe','/main:Game','tests/Combat.cs')
}
& $cs @target /nologo /codepage:65001 /optimize+ /utf8output /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:moon.ico /r:System.Web.Extensions.dll /resource:index.html /resource:art.js /resource:terrain.js /resource:hunt.js /resource:match.js /resource:client.js /resource:qr.js Server.cs Game.cs Balance.cs Abilities.cs Items.cs Terrain.cs Environment.cs HuntEvents.cs Arena.cs MatchRules.cs
if($LASTEXITCODE){throw 'Compilation failed'}
if ($Test) {
    & .\CombatTests.exe
    if ($LASTEXITCODE) {throw 'Combat tests failed'}
}
