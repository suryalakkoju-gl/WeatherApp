#!/usr/bin/env python3
"""
Fake Open-Meteo archive server for OFFLINE demos and end-to-end testing.

It answers GET /v1/archive with the same JSON shape as the real API
(https://archive-api.open-meteo.com/v1/archive). The numbers are deterministic
and made up -- they are NOT real weather.

Usage:
    python3 fake_open_meteo.py [--port 5099] [--flaky]

    --flaky   Return HTTP 503 on the first request for each date, then succeed.
              Use it to watch the API's RetryHandler recover.

Point the API at it:
    dotnet run --project src/WeatherApp.Api -- --OpenMeteo:BaseUrl=http://localhost:5099/
"""
import argparse
import datetime as dt
import hashlib
import json
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse

EARLIEST = dt.date(1940, 1, 1)
LAG_DAYS = 5  # the real archive is a few days behind "today"
seen_dates = set()
request_count = 0


def fake_values(day: dt.date):
    """Deterministic, roughly seasonal values for Dallas."""
    seed = int(hashlib.sha256(day.isoformat().encode()).hexdigest(), 16)
    seasonal = [8, 10, 15, 19, 24, 29, 31, 31, 27, 21, 14, 9][day.month - 1]
    t_min = round(seasonal - 6 + (seed % 50) / 10, 1)
    t_max = round(t_min + 8 + (seed // 50 % 60) / 10, 1)
    rain = round((seed // 3000 % 80) / 10, 1) if seed % 3 == 0 else 0.0
    return t_min, t_max, rain


class Handler(BaseHTTPRequestHandler):
    flaky = False

    def _send(self, status, body):
        payload = json.dumps(body).encode()
        self.send_response(status)
        self.send_header("Content-Type", "application/json; charset=utf-8")
        self.send_header("Content-Length", str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)

    def do_GET(self):  # noqa: N802 (http.server naming)
        global request_count
        request_count += 1
        url = urlparse(self.path)
        if url.path == "/stats":
            return self._send(200, {"requests": request_count})
        if url.path != "/v1/archive":
            return self._send(404, {"error": True, "reason": "Not found"})

        q = {k: v[0] for k, v in parse_qs(url.query).items()}
        try:
            start = dt.date.fromisoformat(q["start_date"])
            end = dt.date.fromisoformat(q["end_date"])
            float(q["latitude"]), float(q["longitude"])
        except (KeyError, ValueError):
            return self._send(400, {"error": True, "reason": "Invalid or missing parameters"})

        latest = dt.date.today() - dt.timedelta(days=LAG_DAYS)
        if start < EARLIEST or end > dt.date.today():
            return self._send(400, {
                "error": True,
                "reason": f"Parameter 'start_date' is out of allowed range from {EARLIEST} to {dt.date.today()}",
            })

        if self.flaky and start not in seen_dates:
            seen_dates.add(start)
            return self._send(503, {"error": True, "reason": "Service temporarily unavailable (simulated)"})

        days = [start + dt.timedelta(days=i) for i in range((end - start).days + 1)]
        t_min, t_max, rain = [], [], []
        for d in days:
            if d > latest:  # listed but not filled in yet, like the real archive
                t_min.append(None); t_max.append(None); rain.append(None)
            else:
                lo, hi, r = fake_values(d)
                t_min.append(lo); t_max.append(hi); rain.append(r)

        self._send(200, {
            "latitude": float(q["latitude"]),
            "longitude": float(q["longitude"]),
            "generationtime_ms": 0.1,
            "utc_offset_seconds": -21600,
            "timezone": "America/Chicago",
            "timezone_abbreviation": "CST",
            "elevation": 137.0,
            "daily_units": {
                "time": "iso8601",
                "temperature_2m_max": "°C",
                "temperature_2m_min": "°C",
                "precipitation_sum": "mm",
            },
            "daily": {
                "time": [d.isoformat() for d in days],
                "temperature_2m_max": t_max,
                "temperature_2m_min": t_min,
                "precipitation_sum": rain,
            },
        })

    def log_message(self, fmt, *args):
        print("[fake-open-meteo]", fmt % args, flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--port", type=int, default=5099)
    parser.add_argument("--flaky", action="store_true")
    args = parser.parse_args()
    Handler.flaky = args.flaky
    print(f"Fake Open-Meteo listening on http://localhost:{args.port}/v1/archive (flaky={args.flaky})", flush=True)
    ThreadingHTTPServer(("127.0.0.1", args.port), Handler).serve_forever()
