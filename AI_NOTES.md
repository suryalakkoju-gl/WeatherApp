# AI_NOTES

How this exercise was built with AI.

## 1. AI tools used

- **Claude** (Anthropic), first for the design discussion and then through **Claude Code** in VS Code.

Claude wrote nearly all of the code, tests and documentation. I set the requirements, proposed and questioned designs, chose the approach, and asked for changes after seeing the result.

The work went in this order:

1. **Requirements and design, with no code.** Claude read the exercise and listed possible approaches. I proposed my own design, and we compared the two.
2. **Implementation in layers:** domain, application, infrastructure, API, UI, tests, docs. The commit history follows this order.
3. **Running it.** First against a fake Open-Meteo server (`tools/fake-open-meteo`), then against the live API.
4. **Requirements audit.** Claude checked the finished code against the exercise document, line by line.
5. **Corrections and cleanup** based on that audit and on how the app looked in the browser.

## 2. Prompts that helped the most

1. **Requirements first, no code yet**
   > "Read the requirements in the file, each and every detail, and match the tech expectations given in the document. Give me the approach — which design pattern would be better in .NET and latest Angular. It should be extendable in future with respect to different devices. Give me all the suggestible approaches first; we'll decide on the implementation once the approach is finalized."

   This brought out details that are easy to miss: April 31, checking for a stored file before calling the API, and reporting an error per date instead of dropping the row. It also pointed out that .NET 8 support ended on 10 November 2026, which is why the solution targets .NET 10.

2. **Comparing my own design**
   > "Let me suggest an approach: repository with unit of work, CQRS on top of it, GraphQL as the single endpoint with subscriptions… tell me if this is good or not compared to your approach."

   Claude disagreed, with reasons. Unit of Work has nothing to group when each date is one JSON file, CQRS adds little with a single query, and the exercise suggests `GET /api/weather` rather than GraphQL. We kept those ideas as extension points (README, section 10).

3. **Checking the result against the exercise**
   > "go through this document and let me know that we have completed all the requirements given in the exercise and are we ready to push this code to git"

   The answer was "not yet". The code met the requirements, but this file was still a draft with placeholders. The audit also ran both test suites and built the project from a fresh clone.

## 3. Where the AI was wrong or not ideal

**Main example: table alignment.** Claude right-aligned the temperature and precipitation values but left their headers on the left, so the numbers did not sit under their headings. All the tests passed, because none of them check layout. I noticed it in the browser and asked whether the exercise required right alignment. It did not, so I had the values left-aligned. The fix was removing one CSS line in `weather-table.css`.

Other problems found along the way:

| Problem in the AI's work | How it was found | Fix |
|---|---|---|
| The first build settings treated every analyzer suggestion as an error, so the build failed. A newer SDK could also have broken it on another machine. | `dotnet build` failed | Pinned the analyzer rules to .NET 10. Compiler warnings still fail the build; analyzer findings are only warnings. |
| The stored JSON files contained internal computed properties and wrote `°C` as `\u00B0C`. | Opening a generated file in `weather-data/` | Excluded the computed properties and relaxed the JSON escaping. |
| With the backend stopped, the UI showed "HTTP 502 Bad Gateway", which does not tell the user what to do. | Testing in the browser with the API stopped | The message now says the API is unavailable and to check that the backend is running. A unit test covers it. |

## 4. What I decided myself rather than leaving to AI

I did not hand-write a separate part of the code. My part was direction and decisions:

- **Agreeing the design before any code.** I asked for the options first and put my own design up against Claude's, so the architecture was a choice and not a default.
- **Extensibility.** I asked for a design that could support other devices later. That is why data sources sit behind `IWeatherProvider`.
- **How the UI looks.** Claude can run tests, but whether a table reads well needs a person looking at it. The alignment change came from that.
- **When it is ready to submit.** I asked for a check against the original document before publishing, rather than relying on passing tests.
