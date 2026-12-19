#!/usr/bin/env bash
# Starts the API (http://localhost:5080) in the background and the Angular dev server (http://localhost:4200).
# Usage (from the repo root):  ./scripts/run-dev.sh      Stop with Ctrl+C (stops both).
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"

echo "Starting API on http://localhost:5080 ..."
dotnet run --project "$ROOT/src/WeatherApp.Api" --launch-profile http &
API_PID=$!
trap 'kill $API_PID 2>/dev/null || true' EXIT

cd "$ROOT/ui/weather-ui"
[ -d node_modules ] || { echo "Installing UI packages (first run only) ..."; npm ci; }
echo "Starting UI on http://localhost:4200 ..."
npm start
