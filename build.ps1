[CmdletBinding(DefaultParameterSetName='Game')]
param(
    [Parameter(ParameterSetName='Tests')][switch]$Test,
    [Parameter(ParameterSetName='Classic')][switch]$Classic,
    [Parameter(ParameterSetName='Dominion')][switch]$Dominion,
    [Parameter(ParameterSetName='MoonProbe')][switch]$MoonProbe,
    [Parameter(ParameterSetName='Simulation')][switch]$Balance,
    [Parameter(ParameterSetName='Simulation')][int]$SeedOffset=0,
    [Parameter(ParameterSetName='Game')][switch]$Package
)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$cs="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$target=@('/target:winexe','/out:BloodMoon-II.exe')
if ($Test) {
    $target=@('/target:exe','/out:CombatTests.exe','/main:Game','tests/Combat.cs')
} elseif ($MoonProbe) {
    $target=@('/target:exe','/out:MoonProbe.exe','/main:Dominion','tests/MoonProbe.cs')
} elseif ($Dominion) {
    $target=@('/target:exe','/out:DominionRuns.exe','/main:Dominion','tests/DominionRuns.cs')
} elseif ($Classic) {
    $target=@('/target:exe','/out:ClassicRuns.exe','/main:Game','tests/ClassicRuns.cs')
} elseif ($Balance) {
    $target=@('/target:exe','/out:BalanceRuns.exe','/main:Game','tests/BalanceRuns.cs')
}
& $cs @target /nologo /codepage:65001 /optimize+ /utf8output /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:moon.ico /r:System.Web.Extensions.dll /resource:index.html /resource:art.js /resource:terrain.js /resource:hunt.js /resource:match.js /resource:classic.js /resource:dominion.js /resource:world.js /resource:voices.mp3 /resource:client.js /resource:qr.js Server.cs Game.cs Balance.cs Abilities.cs Items.cs Terrain.cs Environment.cs HuntEvents.cs Arena.cs MatchRules.cs Classic.cs Crypt.cs Dominion.cs Warfare.cs Gear.cs
if($LASTEXITCODE){throw 'Compilation failed'}
if ($Test) {
    & .\CombatTests.exe
    if ($LASTEXITCODE) {throw 'Combat tests failed'}
} elseif ($MoonProbe) {
    & .\MoonProbe.exe
    if ($LASTEXITCODE) {throw 'Combat probe failed'}
} elseif ($Dominion) {
    & .\DominionRuns.exe
    if ($LASTEXITCODE) {throw 'Dominion runs failed'}
} elseif ($Classic) {
    & .\ClassicRuns.exe
    if ($LASTEXITCODE) {throw 'Classic runs failed'}
} elseif ($Balance) {
    & .\BalanceRuns.exe $SeedOffset
    if ($LASTEXITCODE) {throw 'Balance run failed'}
} elseif ($Package) {
    $version=(Get-Item .\BloodMoon-II.exe).VersionInfo.ProductVersion
    $dest=New-Item -ItemType Directory -Force -Path .\release
    $archive=Join-Path $dest.FullName "BloodMoon-II-$version.zip"
    Compress-Archive -LiteralPath 'BloodMoon-II.exe','README.txt','tests\DOMINION.md' -DestinationPath $archive -Force
    Get-FileHash -LiteralPath 'BloodMoon-II.exe',$archive -Algorithm SHA256 |
        ForEach-Object { $_.Hash.ToLowerInvariant()+'  '+(Split-Path $_.Path -Leaf) } |
        Set-Content -Encoding ASCII -Path "$archive.sha256"
    Write-Output $archive
}
