# Northumbria Healthcare – Website Search Acceptance Tests

Functional acceptance tests for the search feature of https://www.northumbria.nhs.uk/
built with **C# / .NET 8, Microsoft Playwright, Reqnroll (BDD) on NUnit, and Allure reporting**.

## Scenarios (TC1-TC9)

| ID | Feature file | Scenario | Data (Examples) |
|---|---|---|---|
| TC1 | `SearchMyinput.feature` | Entering a patient topic and searching shows "Search Results", page/file counts as links and relevant results | GP Appointment, Prescriptions (0 files), Pharmacy |
| TC2 | `SearchMyinput.feature` | Meaningless word / empty keyword lists no results | zzqxjvbn, empty |
| TC3 | `SearchMyinput.feature` | The first, middle and last result links on the first results page open the pages they name | Prescriptions, GP Appointment |
| TC4 | `SearchMyinput.feature` | The first, middle and last file links on the first file results page open the files | GP Appointment, Pharmacy |
| TC5 | `SearchMyinput.feature` | API layer: the first result link, requested directly through Playwright's API, responds 200 OK | Prescriptions |
| TC6 | `SearchMyinput.feature` | Page results pagination: visible numbers 1 -> middle (e.g. 4) -> last visible (e.g. 7) -> last page (e.g. 50), previous arrow, next arrow, back to 1 | GP Appointment |
| TC7 | `SearchMyinput.feature` | File results pagination: the same route | GP Appointment |
| TC8 | `SearchMyinput.feature` | Previous arrow disabled on page 1, next arrow disabled on the last page - page and file results | GP Appointment |
| TC9 | `SearchMyinput.feature` | Deliberate failure (incorrect XPath) - skipped unless enabled | - |

Tags: `@search` on the feature (every scenario), `@regression` on TC1, TC3 and TC5 (run on every pull request), `@demo` on TC9 (keeps the deliberate failure skipped unless enabled).
No counts are fixed in the data: page and file counts and the number of results pages are read from the page.

Content issue found while building these tests: some file results open a file whose name differs from the link
text (e.g. "TLHCs GP briefing" opens `Lung_cancer_screening_-_GP_briefing.pdf`), and one is a PowerPoint rather
than a PDF - so file tests check the file opens, not its name.

## Framework capabilities at a glance

| Capability | How it is done | Where |
|---|---|---|
| Reusable fixtures + dependency injection | Run-level browser fixture, scenario-level context/page fixture, injected by Reqnroll's container | `Drivers/BrowserProvider.cs`, `Drivers/PlaywrightDriver.cs`, `Hooks/PlaywrightHooks.cs` |
| Centralised configuration | `appsettings.json` → `appsettings.{TEST_ENVIRONMENT}.json` → environment variables | `Configuration/TestSettings.cs`, `appsettings*.json` |
| Multiple environments | Local, CI, Staging (add `appsettings.<Name>.json` + `runsettings/<name>.runsettings` for more) | `runsettings/` |
| Cross-browser | `chromium`, `chrome`, `edge`, `firefox`, `webkit` by setting | `Drivers/BrowserFactory.cs` |
| Parallel execution | Feature files run in parallel; worker count per environment (Local 2, CI 4) | `Support/AssemblyInfo.cs`, `runsettings/*.runsettings` |
| Data-driven testing | Scenario Outlines with Examples tables of keywords | `Features/SearchMyinput.feature` |
| Reporting | TRX (Azure DevOps Tests tab) + Allure HTML report; screenshot and trace attached on failure | `allureConfig.json`, hooks |
| CI/CD | Azure DevOps and GitHub Actions: smoke on PR, regression nightly, results + Allure published | `azure-pipelines.yml`, `.github/workflows/` |
| Coding conventions | `.editorconfig` naming/style rules, enforced at build | `.editorconfig`, `.csproj` |

## Prerequisites

- .NET 8 SDK
- PowerShell 7 (`pwsh`) – used by the Playwright install script
- Google Chrome (local default browser) – or set `TestSettings__Browser=chromium`
- Optional, for Allure locally: Java 8+ and the Allure CLI (`scoop install allure`, or `npm install -g allure-commandline`)

## Run it

```powershell
dotnet build
pwsh .\src\Northumbria.AcceptanceTests\bin\Debug\net8.0\playwright.ps1 install   # one-off

dotnet test                                       # everything, Local environment, 2 workers
dotnet test --filter "Category=smoke"             # fast subset
dotnet test --filter "Category=regression"        # full data sets
dotnet test --settings runsettings/ci.runsettings # CI environment, 4 workers
dotnet test -- NUnit.NumberOfTestWorkers=6        # override worker count for one run
```

Watch it in Chrome (demo mode):

```powershell
$env:TestSettings__Browser="chrome"; $env:TestSettings__Headless="false"; $env:TestSettings__SlowMoMs="400"
dotnet test --filter "Category=smoke" -- NUnit.NumberOfTestWorkers=1
Remove-Item Env:TestSettings__*     # back to defaults
```

Watch the tests in Chrome and record a video of each scenario (Playwright's built-in recording):

```powershell
$env:TestSettings__Browser="chrome"; $env:TestSettings__Headless="false"; $env:TestSettings__SlowMoMs="400"; $env:TestSettings__RecordVideo="true"
dotnet test -- NUnit.NumberOfTestWorkers=1
```

Videos (`.webm`, named after each scenario) are saved in `bin/Debug/net8.0/TestResults/artifacts/videos`
and attached to the Allure report.

Allure report:

```powershell
allure serve .\src\Northumbria.AcceptanceTests\bin\Debug\net8.0\allure-results
```

Open a Playwright trace from a failed test:

```powershell
pwsh .\src\Northumbria.AcceptanceTests\bin\Debug\net8.0\playwright.ps1 show-trace <path-to>.trace.zip
```

## Failure evidence (and the demo failure)

When a step fails, the framework captures a **full-page screenshot at that step** (`AfterStep` hook) and keeps
the **Playwright trace** for the scenario. Both are attached to the Allure report and the TRX result, and saved in
`bin/<config>/net8.0/TestResults/artifacts`.

TC8 in `Features/SearchMyinput.feature` (`@demo`) fails on purpose: it opens the real "About us" link using a
deliberately incorrect XPath (`HomePage.OpenAboutUsWithIncorrectXPathAsync` - wrong class name). The screenshot shows the link
on the page while the error names the broken locator. It is **skipped** in normal runs and never selected by the pipelines. To run it:

```powershell
$env:TestSettings__RunDemoScenarios="true"; $env:TestSettings__DefaultTimeoutMs="5000"
dotnet test --filter "Category=demo"
allure serve .\src\Northumbria.AcceptanceTests\bin\Debug\net8.0\allure-results
Remove-Item Env:TestSettings__*
```

## Configuration

Layered, last one wins:

1. `appsettings.json` – shared defaults
2. `appsettings.{TEST_ENVIRONMENT}.json` – `Local` (default), `CI`, `Staging`
3. Environment variables – `TestSettings__<Name>`, e.g. `TestSettings__BaseUrl`, `TestSettings__Browser`

`TEST_ENVIRONMENT` and the worker count are set together by the run settings file:

| File | Environment | Workers | Used by |
|---|---|---|---|
| `runsettings/local.runsettings` | Local | 2 | default (`dotnet test`, Test Explorer) |
| `runsettings/ci.runsettings` | CI | 4 | pipelines |
| `runsettings/staging.runsettings` | Staging | 4 | runs against staging |

> `appsettings.Staging.json` holds a **placeholder** staging URL – replace it with the Trust's real test environment.

## Structure

```
src/Northumbria.AcceptanceTests
├── Configuration/     TestSettings – central, layered configuration
├── Drivers/           BrowserFactory, BrowserProvider (run fixture), PlaywrightDriver (scenario fixture)
├── Features/          SearchMyinput.feature - all scenarios (TC1-TC8) in one Gherkin file
├── Hooks/             Reqnroll lifecycle: start/stop sessions, attach evidence to TRX + Allure
├── Pages/             BasePage (shared actions) and HomePage (search, results, pagination)
├── StepDefinitions/   SearchMyInputStep: Gherkin → page object → assertions
├── Support/           Per-scenario state, shared models, parallel settings
├── appsettings*.json  Settings per environment
├── allureConfig.json  Allure output folder and title
└── reqnroll.json
runsettings/           Environment + worker count per execution environment
```

## Conventions

- **C#**: PascalCase types/methods/properties, `_camelCase` private fields, `camelCase` locals/parameters,
  `I` prefix for interfaces, `Async` suffix on async methods, file-scoped namespaces, braces always
  (all in `.editorconfig`, checked at build).
- **Files**: one public type per file, file name = type name; folders = namespaces.
- **Gherkin**: one `When` and one final `Then` per scenario; declarative steps (what, not how);
  no assertions on static page text; tags `@smoke`, `@regression`, `@negative`.
- **Playwright**: user-facing locators (`GetByRole`, `GetByLabel`) over CSS/XPath; web-first assertions
  (`Expect(...)`); no `Thread.Sleep`; locators only in page objects.

## Adding a new area (scalability)

1. `Pages/<Area>Page.cs` – inherits `BasePage`; locators + behaviour
2. `Features/<Area>/<Feature>.feature` – scenarios, tagged
3. `StepDefinitions/<Area>Steps.cs` – inject the page object through the constructor

The fixtures, configuration, reporting and pipeline need no changes.

## Keeping regression time down

- One browser per run, a cheap new context per scenario
- Feature files in parallel, workers tuned per environment
- Smoke subset on every PR, full regression nightly
- Traces and screenshots only kept on failure
- Next step: API-level checks of `/search?query=` for fast feedback, keeping UI tests for journeys

## Known risks / trade-offs

- Live production content changes – assertions check behaviour and relevance, not exact titles or counts.
- Imperva bot protection – heavy CI traffic may be challenged; use an allow-listed agent or staging.
- Scenarios in the same feature file run one after another; split large features to parallelise further.

## Future enhancements

- Accessibility scan with `Deque.AxeCore.Playwright` (WCAG 2.2 AA)
- Mobile viewport scenarios (device emulation)
- External test data (CSV/JSON/Excel) for Examples via the `Reqnroll.ExternalData` plugin
- Visual regression of the results page
