# Starts the API (http://localhost:5080) in a new window and the Angular dev server (http://localhost:4200) here.
# Usage (from the repo root):  ./scripts/run-dev.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

Write-Host "Starting API on http://localhost:5080 ..." -ForegroundColor Cyan
Start-Process -FilePath "dotnet" -ArgumentList @("run", "--project", "$root/src/WeatherApp.Api", "--launch-profile", "http") -WorkingDirectory $root

Set-Location "$root/ui/weather-ui"
if (-not (Test-Path "node_modules")) {
    Write-Host "Installing UI packages (first run only) ..." -ForegroundColor Cyan
    npm ci
}
Write-Host "Starting UI on http://localhost:4200 ..." -ForegroundColor Cyan
npm start
