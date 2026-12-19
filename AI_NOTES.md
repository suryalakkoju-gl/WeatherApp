# AI_NOTES

> **Draft for Surya to review before submitting.** It records how AI was used to build this solution, with real examples from the session. Edit it so it matches your own experience, in your own words, especially sections 3 and 4. The reviewers say they are "evaluating how you work with AI".

## 1. AI tools used

- **Claude** (Anthropic): architecture discussion, scaffolding, most of the first-draft code, tests, docs, and an end-to-end test run.
- *(Add GitHub Copilot / ChatGPT here if you use them for later changes.)*

I worked in a loop: **decide the design myself → ask the AI for a focused piece → build and test it → review the diff → correct it.** Nothing was accepted without building it and running it against a fake and a real upstream.

## 2. Prompts that helped the most

1. **Requirements first, no code yet**
   > "Read the requirements in the file, each and every detail, and match the tech expectations given in the document. Give me the approach — which design pattern would be better in .NET and latest Angular. It should be extendable in future with respect to different devices. Give me all the suggestible approaches first; we'll decide on the implementation once the approach is finalized."

   This produced a checklist of the hidden requirements, including several that are easy to miss: April 31, a cache existence check, and "error per date" rather than dropping rows. It also flagged that **.NET 8 reached end of support on 10 Nov 2026**, which is why the solution targets .NET 10.

2. **Challenging my own design**
   > "Let me suggest an approach: repository with unit of work, CQRS on top of it, GraphQL as the single endpoint with subscriptions… tell me if this is good or not compared to your approach."

   The answer was a useful pushback. Unit of Work has nothing to group with one JSON file per date. CQRS inside one process doesn't scale reads and writes separately. GraphQL departs from the `GET /api/weather` the exercise asks for. I kept the ideas as *extension points* (see the README, section 10) instead of building them.

3. **A complete pattern table**
   > "Give me a table: design patterns, UI, backend, microservices, content negotiation, coding strategy — everything good to use in this project, with what to use vs. only mention."

   This became the "patterns used / deliberately left out" section of the README.

## 3. Where the AI was wrong or not ideal, and how I caught it

| What happened | How it was detected | Fix |
|---|---|---|
| The first `Directory.Build.props` used `AnalysisLevel=latest-recommended` with `TreatWarningsAsErrors`. The build **failed** on analyzer rules (CA1716: parameter named `date` clashes with a VB keyword; CA1873). Worse, a newer SDK on a reviewer's machine could add new rules and break the build. | `dotnet build` failed | Pinned `AnalysisLevel` to `10.0-recommended`, kept compiler warnings as errors, and made analyzer findings plain warnings (`CodeAnalysisTreatWarningsAsErrors=false`). Suppressed only rules that don't apply. |
| The JSON cache files included computed properties (`hasNoValues`, `isPartial`) and wrote `°C` as `\u00B0C`. | Opened a generated `weather-data/*.json` file during the end-to-end run | `[JsonIgnore]` on computed properties; relaxed JSON escaping for the files. |
| The Angular table imported `DecimalPipe` it never used in its template. | Angular compiler warning NG8113 | Removed the import. |
| When the backend was down, the UI said "The weather API returned an error (HTTP 502 Bad Gateway)". That's technically true but not helpful: the 502 comes from the Angular dev proxy. | Manual browser test with the API stopped | 502/503/504 without a ProblemDetails body now say "The weather API is unavailable… make sure the backend is running on http://localhost:5080". A unit test was added. |
| The browser test script appeared to show **sorting broken** (ascending instead of descending). | Compared it with the component unit test, which passed | Not an app bug: the script read the DOM before the zoneless re-render. Replaced the immediate read with a waiting assertion. A good reminder to verify an AI's "failure" as carefully as its "success". |

*(Add your own example here if you hit one while reviewing or changing the code.)*

## 4. What I chose to write or decide myself, and why

*(Personalize this section. Suggested points, keep only the ones that are true for you:)*

- **The architecture and its boundaries.** I chose Hexagonal-lite over the GraphQL/CQRS design I first proposed. This is the part I need to defend in the interview, so it had to be my decision, not a default.
- **The date-parsing rules.** These are the core correctness requirement (April 31, culture independence, US-style `MM/dd/yyyy`). I checked each format and wrote the edge-case list (Feb 29 2021 vs 2024, bullets, blank lines, duplicates).
- **The error-handling policy:** what counts as `noData` vs `apiError`, why only successes are cached, and why per-date problems return 200 while a missing `dates.txt` returns 500. These are product decisions, not code.
- **Reviewing the retry/timeout logic line by line.** AI-generated resilience code often retries things it shouldn't (4xx) or swallows the caller's cancellation. Tests cover both cases.
- **Running it.** Build, unit tests, a fake Open-Meteo (including a flaky mode for retries), and a real browser test of loading, error, sort, filter and details states.
