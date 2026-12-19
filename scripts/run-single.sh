#!/usr/bin/env bash
# Builds the Angular app into the API's wwwroot and runs the API, so everything is on ONE address:
#   http://localhost:5080  (UI)   and   http://localhost:5080/api/v1/weather  (API)
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
( cd "$ROOT/ui/weather-ui" && { [ -d node_modules ] || npm ci; } && npm run build )
dotnet run --project "$ROOT/src/WeatherApp.Api" --launch-profile http
