# Windows PowerShell 5.1. Run from a clean checkout, not a live game folder.
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & .\build.ps1 -Test
    $matchesCsv = @(& .\build.ps1 -Balance | ConvertFrom-Csv)
    if ($matchesCsv.Count -ne 444) { throw 'Incomplete simulation run' }
    $classicCsv = @(& .\build.ps1 -Classic | ConvertFrom-Csv)
    if ($classicCsv.Count -ne 24) { throw 'Incomplete Classic run' }
    & .\build.ps1 -Package
    $hostProcess = Start-Process -FilePath (Resolve-Path .\BloodMoon-II.exe).Path -ArgumentList '--test' -PassThru
    try {
        $endpoint = $null
        for ($i=0; $i -lt 40 -and !$endpoint; $i++) {
            Start-Sleep -Milliseconds 250
            if ($hostProcess.HasExited) { throw 'Server exited during startup' }
            $endpoint = Get-NetTCPConnection -OwningProcess $hostProcess.Id -State Listen -ErrorAction SilentlyContinue |
                Where-Object LocalAddress -eq '127.0.0.1' | Select-Object -First 1
        }
        if (!$endpoint) { throw 'No loopback listener' }
        $root = "http://127.0.0.1:$($endpoint.LocalPort)"
        foreach ($resource in '/','/client.js','/art.js','/terrain.js','/hunt.js','/match.js','/classic.js','/dominion.js','/world.js','/voices.mp3','/qr.js','/status') {
            $response = Invoke-WebRequest -UseBasicParsing -Uri "$root$resource" -TimeoutSec 5
            if ($response.StatusCode -ne 200 -or !$response.RawContentLength) { throw "Cannot read $resource" }
        }
        Write-Output "Framework HTTP smoke passed at $root"
    } finally {
        if (!$hostProcess.HasExited) { $hostProcess.Kill(); $hostProcess.WaitForExit() }
    }
} finally { Pop-Location }
