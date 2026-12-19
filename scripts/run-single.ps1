# Builds the Angular app into the API's wwwroot and runs the API, so everything is on ONE address:
#   http://localhost:5080        (UI)
#   http://localhost:5080/api/v1/weather   (API)
# Usage (from the repo root):  ./scripts/run-single.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

Push-Location "$root/ui/weather-ui"
if (-not (Test-Path "node_modules")) { npm ci }
npm run build
Pop-Location

dotnet run --project "$root/src/WeatherApp.Api" --launch-profile http
