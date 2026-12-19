$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$cs="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $cs /nologo /codepage:65001 /optimize+ /utf8output /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:BloodMoon-II.exe /win32icon:moon.ico /r:System.Web.Extensions.dll /resource:index.html /resource:art.js /resource:client.js /resource:qr.js Server.cs Game.cs Balance.cs
if($LASTEXITCODE){throw 'Compilation failed'}


