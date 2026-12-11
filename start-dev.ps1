$ErrorActionPreference = "Stop"

$dotnetExe = if (Get-Command dotnet -ErrorAction SilentlyContinue) {
    "dotnet"
} elseif (Test-Path "$env:USERPROFILE\.dotnet\dotnet.exe") {
    "$env:USERPROFILE\.dotnet\dotnet.exe"
} else {
    throw ".NET 8 SDK not found. Install from https://dotnet.microsoft.com/download/dotnet/8.0"
}

Write-Host "Starting LeaveEase API on http://localhost:5150 ..." -ForegroundColor Cyan
$apiProc = Start-Process -FilePath $dotnetExe `
    -ArgumentList "run", "--project", "backend/LeaveEase.Api", "--urls", "http://localhost:5150" `
    -PassThru

Write-Host "Starting LeaveEase Angular UI on http://localhost:4200 ..." -ForegroundColor Cyan
try {
    Push-Location "$PSScriptRoot\frontend"
    npm start
}
finally {
    Pop-Location
    if ($apiProc -and -not $apiProc.HasExited) {
        Write-Host "Stopping LeaveEase API..." -ForegroundColor Yellow
        Stop-Process -Id $apiProc.Id -Force
    }
}
