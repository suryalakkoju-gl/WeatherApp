# WeatherApp: Historical Weather for Dallas, TX

Coding exercise for **Senior Software Engineer (.NET + UI + AI)**.

The backend reads dates from `dates.txt`, parses several date formats into ISO `yyyy-MM-dd`, fetches daily min/max temperature and precipitation from the **Open-Meteo Historical Weather API**, caches each result as JSON in `weather-data/`, and returns everything from `GET /api/v1/weather`. An **Angular 22** UI shows the results in a table with loading and error states, sorting, filtering and a details panel.

| | |
|---|---|
| Backend | **.NET 10 (LTS)**, ASP.NET Core Minimal APIs, C# 14 |
| Frontend | **Angular 22**: standalone components, signals, zoneless, built-in control flow |
| Tests | xUnit (backend, 77 tests), Vitest (UI, 18 tests) |
| External API | [Open-Meteo archive API](https://open-meteo.com/en/docs/historical-weather-api) (no key needed) |
| AI usage | Built with Claude; see [AI_NOTES.md](AI_NOTES.md) |
| NuGet packages in the app | **None.** The API uses only the .NET shared framework (test project packages only) |

![Screenshot](docs/screenshot.png)
<sub>Real data from the live Open-Meteo API.</sub>

---

## Contents

1. [Prerequisites](#1-prerequisites)
2. [Quick start](#2-quick-start)
3. [Running the tests](#3-running-the-tests)
4. [What the app does (requirements checklist)](#4-requirements-checklist)
5. [API reference](#5-api-reference)
6. [Architecture](#6-architecture)
7. [Error handling](#7-error-handling)
8. [Caching and storage](#8-caching-and-storage)
9. [Configuration](#9-configuration)
10. [Extending to new devices and data sources](#10-extending-to-new-devices-and-data-sources)
11. [Offline demo (fake Open-Meteo)](#11-offline-demo-fake-open-meteo)
12. [Assumptions](#12-assumptions)
13. [What I would improve for production](#13-what-i-would-improve-for-production)
14. [Troubleshooting](#14-troubleshooting)

---

## 1. Prerequisites

| Tool | Version | Check |
|---|---|---|
| .NET SDK | **10.0.100 or later** (`global.json` rolls forward to newer 10.0.x) | `dotnet --version` |
| Node.js | **22.22.3+ or 24.15+** (required by Angular 22) | `node -v` |
| npm | comes with Node | `npm -v` |
| IDE (optional) | **Visual Studio 2026** (18.0+) with the *ASP.NET and web development* workload, or VS Code with C# Dev Kit, or Rider | |

> Visual Studio 2022 cannot target `net10.0`. Use Visual Studio 2026, or the `dotnet` CLI commands below, which need no IDE.

Internet access is needed for `dotnet restore` (test packages), `npm ci`, and the live Open-Meteo calls. To demo without internet, see [section 11](#11-offline-demo-fake-open-meteo).

---

## 2. Quick start

All commands run from the repository root unless noted.

### Option A: Visual Studio 2026

1. Open **`WeatherApp.sln`**.
2. Make sure **WeatherApp.Api** is the startup project and the **`http`** launch profile is selected.
3. Press **F5**. The API starts on **http://localhost:5080**.
   - If the UI has already been built (Option C), the browser opens the full app.
   - Otherwise it opens a small page listing the endpoints. Try http://localhost:5080/api/v1/weather.
4. Start the UI in a terminal:
   ```bash
   cd ui/weather-ui
   npm ci
   npm start
   ```
5. Open **http://localhost:4200**. The Angular dev server forwards `/api` calls to the API (`proxy.conf.json`), so no CORS setup is needed.

### Option B: command line, two terminals (development mode)

```bash
# Terminal 1: backend
dotnet run --project src/WeatherApp.Api --launch-profile http
# → http://localhost:5080/api/v1/weather

# Terminal 2: frontend
cd ui/weather-ui
npm ci
npm start
# → http://localhost:4200
```

A script starts both: `./scripts/run-dev.ps1` (Windows PowerShell) or `./scripts/run-dev.sh` (macOS/Linux).

### Option C: one address for everything

Build the UI into the API's `wwwroot`, then the API serves both:

```bash
cd ui/weather-ui && npm ci && npm run build && cd ../..
dotnet run --project src/WeatherApp.Api --launch-profile http
# → UI:  http://localhost:5080
# → API: http://localhost:5080/api/v1/weather
```

Script: `./scripts/run-single.ps1` or `./scripts/run-single.sh`.

### What you should see

With the provided `dates.txt`, the report has 4 rows:

| Input line | Normalized | Status |
|---|---|---|
| `02/27/2021` | `2021-02-27` | `success` (first run), then `cached` |
| `June 2, 2022` | `2022-06-02` | `success`, then `cached` |
| `Jul-13-2020` | `2020-07-13` | `success`, then `cached` |
| `April 31, 2022` | *(none)* | `invalidDate`: April has 30 days |

After the first request, `src/WeatherApp.Api/weather-data/` contains `2021-02-27.json`, `2022-06-02.json` and `2020-07-13.json`. Later requests read these files and make **no HTTP calls**.

---

## 3. Running the tests

### Backend (xUnit)

```bash
dotnet test
```

The test project lives in `tests/WeatherApp.UnitTests`. It uses **hand-written fakes** (`TestDoubles/Fakes.cs`) instead of a mocking library, so the tests read like plain code.

| Test class | What it covers |
|---|---|
| `DateParserTests` | All exercise formats → ISO; April 31 and Feb 29 2021 rejected; leap day accepted; bullets and whitespace trimmed; configured formats; **culture independence** (runs under `de-DE`) |
| `GetWeatherReportQueryHandlerTests` | One entry per line in file order; invalid dates never reach the provider; comments and blank lines skipped; duplicate dates fetched once; one failing date doesn't break the others; missing input file fails the request |
| `CachedWeatherProviderTests` | Cache miss → fetch + save; cache hit → no provider call; errors and "no data" **not** cached; other location → refetch; corrupt cache → treated as miss; failed write → values still returned |
| `OpenMeteoWeatherProviderTests` | Response mapping and units; exact query string; invariant number formatting; null/partial/missing data; 400 → no data; 500, network error, timeout, bad JSON → API error; future and pre-1940 dates answered without an HTTP call |
| `RetryHandlerTests` | Retries 5xx/408/429, network errors and per-attempt timeouts; never retries 4xx; gives up after the configured retry count |
| `FileWeatherStoreTests` | Round trip; `yyyy-MM-dd.json` naming; atomic write leaves no temp files; overwrite; mismatched file ignored; 20 concurrent writes to the same date |
| `FileDateSourceTests` | Reads lines in order; clear error when the file is missing; path resolution |
| `WeatherApiIntegrationTests` | Hosts the **real API in memory** (`WebApplicationFactory`): both routes, JSON shape, camelCase enum values, ProblemDetails for a missing file, `/health` |

### Frontend (Vitest)

```bash
cd ui/weather-ui
npm test
```

| Spec | What it covers |
|---|---|
| `weather-view.spec.ts` | Sorting (missing values always last), date-range and min-temperature filters, hide-problems toggle |
| `api-error.spec.ts` | Network down, ProblemDetails, proxy 502/503/504 and generic error messages |
| `weather-page.spec.ts` | Loading state, rows rendered (including the invalid date), error message + **Try again**, sort by header click, row click opens details |

---

## 4. Requirements checklist

| Requirement from the exercise | Where it is implemented |
|---|---|
| `dates.txt` in the project with the 4 dates | `src/WeatherApp.Api/dates.txt` (copied to the build output too) |
| Read all dates | `FileDateSource`: Infrastructure/DateSources |
| Parse multiple formats into ISO | `DateParser`: `DateOnly.TryParseExact` + `InvariantCulture`, formats in `appsettings.json` |
| April 31 is invalid; no crash; error recorded | `TryParseExact` validates the calendar; the line becomes an `invalidDate` row with a message and is logged |
| Call Open-Meteo for Dallas for each valid date | `OpenMeteoWeatherProvider` (typed `HttpClient`); location from config `Weather:Location` |
| Request min temp, max temp, precipitation | `daily=temperature_2m_max,temperature_2m_min,precipitation_sum` |
| Handle network/API failures | `RetryHandler` (timeouts + retries), then mapped to `apiError` per date |
| Handle empty/missing data and ranges with no data | null arrays/values, missing date, 400 out-of-range, future and pre-1940 dates → `noData` with a reason |
| Store as `weather-data/yyyy-MM-dd.json` | `FileWeatherStore` (atomic writes, per-date lock) |
| Avoid repeat calls (existence check) | `CachedWeatherProvider` decorator: `File.Exists` before any HTTP call |
| `GET /api/weather` returning a list with date, min, max, precipitation, status/error | `GET /api/v1/weather` **and** the alias `GET /api/weather` |
| UI calls the backend and shows a table | Angular `WeatherPage` + `WeatherTable` |
| Loading state | Spinner + "Loading weather data…" (`role="status"`) and a disabled Reload button |
| Clear error message if the API call fails | Red alert with the server's ProblemDetails message, or a "backend not reachable" hint, plus **Try again** |
| At least one interaction | Sort by any column, filter by date range / min temperature / problems, click a row for details (all three) |
| `AI_NOTES.md` | Repository root: tools, prompts, AI mistakes and how they were corrected |
| async/await for HTTP | Async all the way down, `CancellationToken` passed through every layer, no `.Result`/`.Wait()` |
| No hardcoded secrets; clean config | None needed; all settings in `appsettings.json` via the Options pattern, validated at startup |
| Visual Studio compatible solution | `WeatherApp.sln` (VS 2026); UI files visible under the `ui` solution folder |
| README with run steps and assumptions | This file |
| Multiple small commits | See `git log --oneline` |

---

## 5. API reference

### `GET /api/v1/weather` (alias: `GET /api/weather`)

Returns **200** with one item per non-blank line of `dates.txt`, in file order. Problems with a single date are reported **inside** its item, because the request as a whole succeeded.

```json
{
  "location": { "name": "Dallas, TX", "latitude": 32.78, "longitude": -96.8 },
  "generatedAtUtc": "2026-12-19T05:05:59.98+00:00",
  "summary": { "total": 4, "succeeded": 3, "failed": 1 },
  "items": [
    {
      "rawInput": "02/27/2021",
      "date": "2021-02-27",
      "minTemperature": 9.9,
      "maxTemperature": 22.8,
      "precipitation": 30.2,
      "temperatureUnit": "°C",
      "precipitationUnit": "mm",
      "status": "success",
      "message": null
    },
    {
      "rawInput": "April 31, 2022",
      "date": null,
      "minTemperature": null,
      "maxTemperature": null,
      "precipitation": null,
      "temperatureUnit": null,
      "precipitationUnit": null,
      "status": "invalidDate",
      "message": "'April 31, 2022' is not a valid calendar date or is not in a supported format. Supported formats: ..."
    }
  ]
}
```

| `status` | Meaning | Has values? |
|---|---|---|
| `success` | Fetched from Open-Meteo during this request and saved to `weather-data/` | yes |
| `cached` | Read from `weather-data/`; no HTTP call made | yes |
| `invalidDate` | The line is not a real calendar date or not in a supported format | no |
| `noData` | Valid date, but no data exists (future, before 1940, too recent, empty values) | no |
| `apiError` | Open-Meteo unreachable, timed out, or returned an error after retries | no |

A `message` can also appear on `success`/`cached` rows, for example when some values are missing.

**Whole-request failure** (for example `dates.txt` missing) → **500** `application/problem+json`:

```json
{ "type": "...", "title": "The input dates could not be read.", "status": 500,
  "detail": "The input file was not found: ...dates.txt", "traceId": "0HN..." }
```

### Other endpoints

| Endpoint | Purpose |
|---|---|
| `GET /health` | Liveness check → `Healthy` |
| `GET /` | The Angular app if it has been built into `wwwroot`, otherwise a short text page listing the endpoints |

`src/WeatherApp.Api/WeatherApp.Api.http` has ready-made requests for Visual Studio / VS Code.

---

## 6. Architecture

### Style: Clean / Hexagonal ("ports and adapters"), kept light

The core (Domain + Application) defines **ports** (interfaces) and knows nothing about files, HTTP or Open-Meteo. Infrastructure provides **adapters** for them. The API project is the **composition root** that wires everything together.

```
WeatherApp.sln
├── src/
│   ├── WeatherApp.Domain/            Plain records: WeatherReading, WeatherEntry, WeatherReport,
│   │                                 WeatherResult and DateParseResult (Result pattern), WeatherStatus
│   ├── WeatherApp.Application/       Use case + ports, no I/O
│   │   ├── Abstractions/             IDateSource, IDateParser, IWeatherProvider, IWeatherStore, IWeatherProviderFactory
│   │   ├── Parsing/DateParser.cs     Strict multi-format parser
│   │   ├── Caching/CachedWeatherProvider.cs   Decorator: cache-aside over any provider
│   │   ├── Queries/                  GetWeatherReportQuery + handler (the whole flow)
│   │   └── Options/                  WeatherOptions, DateParsingOptions
│   ├── WeatherApp.Infrastructure/    Adapters to the outside world
│   │   ├── DateSources/FileDateSource.cs      reads dates.txt
│   │   ├── OpenMeteo/                         typed HttpClient adapter, URL builder, response DTOs
│   │   ├── Storage/FileWeatherStore.cs        weather-data/yyyy-MM-dd.json
│   │   ├── Http/RetryHandler.cs               timeouts + retries (DelegatingHandler)
│   │   └── Providers/WeatherProviderFactory.cs keyed-DI factory, wraps with the cache decorator
│   └── WeatherApp.Api/               Composition root: Program.cs, endpoint, ProblemDetails, config, dates.txt
├── tests/WeatherApp.UnitTests/       xUnit unit + in-memory integration tests
├── ui/weather-ui/                    Angular 22 app
├── tools/fake-open-meteo/            Offline stand-in for Open-Meteo (demos without internet)
└── scripts/                          run-dev / run-single helpers
```

Dependencies point inward only: `Api → Infrastructure → Application → Domain`.

### Request flow

```mermaid
sequenceDiagram
    participant UI as Angular UI
    participant EP as GET /api/v1/weather
    participant H as GetWeatherReportQueryHandler
    participant DS as FileDateSource
    participant P as DateParser
    participant C as CachedWeatherProvider
    participant S as FileWeatherStore
    participant OM as OpenMeteoWeatherProvider
    UI->>EP: HTTP GET
    EP->>H: HandleAsync(query)
    H->>DS: ReadLinesAsync()
    H->>P: Parse(each line)
    Note over H: invalid lines → invalidDate rows
    loop each distinct valid date (max 4 in parallel)
        H->>C: GetDailyWeatherAsync(date, Dallas)
        C->>S: TryGetAsync(date)
        alt file exists for same location
            S-->>C: reading → status "cached"
        else cache miss
            C->>OM: GetDailyWeatherAsync
            OM->>OM: HTTP GET /v1/archive (RetryHandler)
            OM-->>C: WeatherResult
            C->>S: SaveAsync (success only)
        end
    end
    H-->>EP: WeatherReport (file order)
    EP-->>UI: 200 JSON
```

### Design patterns used, and why

| Pattern | Where | Why |
|---|---|---|
| **Ports & Adapters** | `Abstractions/` ↔ `Infrastructure/` | Core logic is testable without files or network; adapters can be swapped |
| **Strategy** | `IWeatherProvider` | One implementation per data source or device |
| **Adapter** | `OpenMeteoWeatherProvider` | Translates Open-Meteo's parallel arrays into the domain `WeatherReading` |
| **Decorator** | `CachedWeatherProvider` | Adds caching to *any* provider without changing it |
| **Factory** (keyed DI) | `WeatherProviderFactory` | Picks the provider by config key and applies the decorator |
| **Repository** | `IWeatherStore` / `FileWeatherStore` | Storage can move to Blob/Cosmos without touching the core |
| **Result pattern** | `WeatherResult`, `DateParseResult` | Expected failures are values, not exceptions, so one bad date can't break the response |
| **Facade / use case** | `GetWeatherReportQueryHandler` | A single entry point for the whole flow; CQRS-style naming |
| **Builder** | `OpenMeteoUrlBuilder` | Query string built in one place, culture-safe |
| **Options pattern** | `*Options` classes | Typed, validated config (`ValidateOnStart`) |
| **Chain of Responsibility** | `RetryHandler` in the `HttpClient` pipeline | Cross-cutting HTTP resilience kept out of business code |
| **Observer** (UI) | Angular signals + `computed()` | The table recalculates when data, filter or sort change |
| **Container / presentational** (UI) | `WeatherPage` vs `WeatherTable`, `WeatherFilters`, `WeatherDetail` | State and API calls in one place; display components stay simple |

**SOLID in practice:**
- **Single responsibility:** reading, parsing, fetching, caching and storing are separate classes.
- **Open/closed:** a new provider or date format needs no change to existing code.
- **Liskov substitution:** the cached decorator can stand in for any provider.
- **Interface segregation:** five small ports instead of one large interface.
- **Dependency inversion:** the handler depends only on interfaces.

**Deliberately left out (YAGNI)** for this scope:
- Unit of Work (there are no transactions).
- MediatR/CQRS infrastructure (there is one query).
- GraphQL, microservices and an API gateway.
- WebSockets (historical data does not change).

[Section 10](#10-extending-to-new-devices-and-data-sources) shows where each would plug in.

### Frontend structure

```
ui/weather-ui/src/app/
├── app.ts / app.config.ts       Shell; provideHttpClient(withFetch(), withInterceptors([...])); zoneless
├── core/
│   ├── weather.models.ts        TypeScript mirror of the API contract
│   ├── weather-api.service.ts   HttpClient call; API_BASE_URL token (same-origin by default)
│   ├── api-error.interceptor.ts Turns every HTTP failure into a readable ApiError
│   └── api-error.ts
└── features/weather/
    ├── weather-page.*           Container: signals for loading/error/report/filter/sort/selected
    ├── weather-table.ts         Sortable table (aria-sort, keyboard: Enter opens details)
    ├── weather-filters.ts       Date range, min temperature, show/hide problems
    ├── weather-detail.ts        Details panel for the clicked row
    └── weather-view.ts          Pure sort/filter functions (unit tested without TestBed)
```

---

## 7. Error handling

| Situation | Where it is handled | Result |
|---|---|---|
| Unparseable / impossible date | `DateParser` | `invalidDate` row with the reason; logged as a warning |
| Blank line or `# comment` in `dates.txt` | Query handler | Skipped |
| Same date written twice | Query handler | Fetched once, both rows filled |
| Future date / before 1940 | `OpenMeteoWeatherProvider` | `noData`, **no HTTP call** |
| Open-Meteo 5xx / 408 / 429 / network blip / slow response | `RetryHandler` | Up to 3 retries, exponential backoff + jitter, honours `Retry-After`, 10 s per attempt |
| Still failing after retries | `OpenMeteoWeatherProvider` | `apiError` row with the reason |
| Open-Meteo 400 with reason (out of range) | `OpenMeteoWeatherProvider` | `noData` with Open-Meteo's reason |
| Response with null / missing values | `OpenMeteoWeatherProvider` | `noData`, or `success` with "some values missing" |
| Malformed JSON | `OpenMeteoWeatherProvider` | `apiError` |
| Corrupt / unreadable cache file | `CachedWeatherProvider` | Treated as a cache miss, refetched |
| Cache write fails (disk full, permissions) | `CachedWeatherProvider` | Values still returned, with a note |
| Unexpected exception in a provider | Query handler | Only that date becomes `apiError` |
| `dates.txt` missing / unreadable | `GlobalExceptionHandler` | **500** ProblemDetails with `traceId` |
| Any other unhandled exception | `GlobalExceptionHandler` | **500** ProblemDetails (details only in Development) |
| Backend down / proxy error | UI interceptor | "Cannot reach the weather API…" message + Try again |
| Client cancels the request | `CancellationToken` everywhere | Work stops, nothing logged as an error |

---

## 8. Caching and storage

- **Where:** `src/WeatherApp.Api/weather-data/` (configurable via `Storage:FolderPath`). Generated files are git-ignored, so a fresh clone fetches live data on the first request.
- **When written:** only for `success` results. `noData` and `apiError` are **not** cached, so a date that is too recent today is fetched again later, and an outage doesn't get stored as an answer.
- **Format:** the domain `WeatherReading` as indented JSON:
  ```json
  {
    "date": "2021-02-27",
    "location": { "name": "Dallas, TX", "latitude": 32.78, "longitude": -96.8 },
    "minTemperature": 9.9, "maxTemperature": 22.8, "precipitation": 30.2,
    "temperatureUnit": "°C", "precipitationUnit": "mm",
    "source": "open-meteo", "retrievedAtUtc": "2026-12-19T05:05:59.98+00:00"
  }
  ```
- **Safety:**
  - File names come from a parsed `DateOnly`, never raw input, so there is no path traversal.
  - Writes go to a temp file and are then moved into place, so a write is never left half-finished.
  - A per-date `SemaphoreSlim` stops concurrent writes to the same file.
- **Location-aware:** if the location in config changes, existing files for the old location are ignored and refreshed.
- **To force a refetch:** delete the files in `weather-data/`.

---

## 9. Configuration

All settings live in `src/WeatherApp.Api/appsettings.json` and can be overridden with environment variables (`OpenMeteo__BaseUrl=...`) or command-line arguments (`--OpenMeteo:BaseUrl=...`).

| Key | Default | Meaning |
|---|---|---|
| `Weather:Provider` | `open-meteo` | Key of the `IWeatherProvider` to use |
| `Weather:MaxDegreeOfParallelism` | `4` | Dates fetched in parallel |
| `Weather:Location:Name/Latitude/Longitude` | `Dallas, TX` / `32.78` / `-96.8` | Location to query |
| `DateSource:FilePath` | `dates.txt` | Input file (relative to the API project) |
| `DateParsing:AcceptedFormats` | 8 formats | Exact .NET date formats tried in order |
| `Storage:FolderPath` | `weather-data` | Cache folder |
| `OpenMeteo:BaseUrl` | `https://archive-api.open-meteo.com/` | Archive API base address |
| `OpenMeteo:Timezone` | `auto` | Day boundaries in the location's local time |
| `OpenMeteo:TemperatureUnit` | `celsius` | or `fahrenheit` |
| `OpenMeteo:PrecipitationUnit` | `mm` | or `inch` |
| `HttpResilience:AttemptTimeoutSeconds` | `10` | Timeout per attempt |
| `HttpResilience:MaxRetries` | `3` | Retries for transient failures |
| `HttpResilience:BaseDelayMilliseconds` | `300` | First backoff delay (doubles each retry) |
| `Cors:AllowedOrigins` | `http://localhost:4200` | Only needed if the UI calls the API directly |

Invalid settings (for example latitude 200, or temperature unit `kelvin`) stop the app at **startup** with a clear message.

No secrets are needed. If a future provider needs an API key, it belongs in `dotnet user-secrets` locally and Azure Key Vault in production, never in `appsettings.json`.

---

## 10. Extending to new devices and data sources

**A new data source or device** (weather station, IoT sensor, another API):

1. Create a class implementing `IWeatherProvider` that maps the device's data into `WeatherReading`.
2. Register it under a key in `Infrastructure/DependencyInjection.cs`:
   ```csharp
   services.AddKeyedTransient<IWeatherProvider, WeatherStationProvider>("weather-station");
   ```
3. Set `"Weather": { "Provider": "weather-station" }`.

It gets caching, the query handler, the endpoint and the UI for free. No existing class changes.

**Other extension points:**

| Need | Change |
|---|---|
| More locations | Add a `location` query parameter to `GetWeatherReportQuery`; the store already records the location |
| Several API instances | Implement `IWeatherStore` with Azure Blob Storage or Redis (the local folder is per machine) |
| New client types (mobile, desktop, devices) | Same REST contract; add `/api/v2` for breaking changes; add a BFF or a GraphQL endpoint as **another adapter** calling the same handler |
| Devices pushing readings | Add an ingestion command + queue (Service Bus); a worker saves through `IWeatherStore` |
| Real-time updates | SignalR or GraphQL subscriptions once there is live data |
| New input source (DB, upload) | Implement `IDateSource` |

---

## 11. Offline demo (fake Open-Meteo)

`tools/fake-open-meteo/fake_open_meteo.py` (Python 3, standard library only) imitates the archive API's JSON, including 400 errors for out-of-range dates and null values for the last few days. Its numbers are **made up**.

```bash
# Terminal 1
python3 tools/fake-open-meteo/fake_open_meteo.py            # add --flaky to make every first call fail with 503

# Terminal 2: point the API at it
dotnet run --project src/WeatherApp.Api --launch-profile http -- --OpenMeteo:BaseUrl=http://localhost:5099/
```

With `--flaky`, the API log shows `Transient HTTP 503 ... retrying` followed by `Saved weather for ...`, a live demo of the retry handler.

Delete `src/WeatherApp.Api/weather-data/*.json` before switching back to the real API, so cached fake values aren't reused.

---

## 12. Assumptions

- **Location:** Dallas, TX at 32.78, -96.8 (from the exercise), configurable.
- **Units:** Celsius and millimetres (Open-Meteo defaults), configurable. Units are returned with every row.
- **"A day"** means the local Dallas day (`timezone=auto`), not the UTC day.
- **One row per input line**, in file order, including invalid lines, so nothing silently disappears. Blank lines and `#` comments are ignored.
- **Ambiguous numeric dates** are read as US `MM/dd/yyyy`, matching the exercise (`02/27/2021`). The format list is configurable.
- **A date is "in the future"** when it is after today's UTC date; such dates are not sent to the API.
- **Per-date problems return HTTP 200** with a status per item. Only whole-request failures return 5xx.
- **Caching** is keyed by date (as the exercise's file names suggest) and checked against the stored location.
- **The UI is served on :4200 in development** and proxies to the API on :5080. In single-address mode the API serves the built UI.
- **.NET 10** was chosen over .NET 8 because .NET 8 reached end of support on 10 November 2026. The exercise allows ".NET 6 or later".

---

## 13. What I would improve for production

1. **Shared cache:** Blob Storage or Redis implementation of `IWeatherStore` so the API can scale out; add a cache expiry for recent dates.
2. **Resilience library:** replace the hand-written `RetryHandler` with `Microsoft.Extensions.Http.Resilience` (adds circuit breaker, hedging and telemetry).
3. **Batching:** Open-Meteo accepts a date *range*; group nearby dates into one call to cut requests.
4. **Background refresh:** a `BackgroundService` or Azure Function fills the cache, so the API never waits on Open-Meteo.
5. **Observability:** OpenTelemetry traces and metrics (cache hit rate, upstream latency) to Application Insights, plus structured log correlation with `traceId`.
6. **API docs and contracts:** OpenAPI document + Scalar UI; generate the TypeScript client from it so the UI and API can't drift.
7. **Security:** authentication (Entra ID), rate limiting (`AddRateLimiter`), HTTPS only, security headers, output caching.
8. **CI/CD:** GitHub Actions running `dotnet test` + `npm test` + build on every PR; container image; deploy to Azure Container Apps.
9. **UI:** paging or virtual scrolling for large files, a chart of temperatures, persisted filters, e2e tests (Playwright), i18n for dates and units.
10. **Input:** upload a dates file, or post dates in the request body, instead of a fixed file.

---

## 14. Troubleshooting

| Problem | Fix |
|---|---|
| UI shows "Cannot reach the weather API" or "unavailable (HTTP 502/504)" | Start the backend on port 5080 (Option A or B) |
| `Port 5080 is already in use` | Stop the other process, or change `applicationUrl` in `src/WeatherApp.Api/Properties/launchSettings.json` and `target` in `ui/weather-ui/proxy.conf.json` |
| Every row is `apiError` | No internet access to `archive-api.open-meteo.com` (proxy/firewall). Use the fake server (section 11) to demo |
| A recent date shows `noData` | Expected: the archive lags a few days behind today |
| `npm ci` fails with an engine error | Upgrade Node to 22.22.3+ or 24.15+ |
| Visual Studio can't load the projects | Use Visual Studio 2026 (VS 2022 can't target .NET 10), or use the `dotnet` CLI |
| Stale values after changing settings | Delete `src/WeatherApp.Api/weather-data/*.json` |
