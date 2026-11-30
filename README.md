# TrackBack

> Formerly FitFix. The repository, the projects and the namespaces in the code keep the `FitFix.*` names; what changed is what a visitor sees.

Repairs workouts whose GPS broke: **time and sensors** from your original activity (FIT, GPX or TCX) plus **geometry** from a correct route (FIT, GPX or TCX), or from a line you draw over the broken stretch on a map. The result is a clean FIT file that Strava accepts as it is.

**Why.** Under shelling, alarms and electronic warfare, GPS in Ukraine often lies: activities come out with a frozen distance and a wrong pace, and the motivation to train goes with them. TrackBack gives the activity its true shape back. It is built first of all for athletes who train in those conditions.

**Status.** The core, the command-line tool, the web API and the page work. The service runs publicly on Google Cloud Run and is deployed automatically after every green CI run on `main`. Nothing a person uploads is stored.

## What it does

1. **Original first.** You give the activity with the broken GPS (FIT, GPX or TCX from a watch or from Strava). The service reads it, says what it understood (date, duration, distance, where the GPS broke) and keeps its time, heart rate, cadence and power.
2. **Then the route.** Either a file with the correct line, or, where the original has a stretch to draw, a line you draw on a map over just the broken stretch. Several broken stretches can be drawn and repaired in one go.
3. **Result.** A scoreboard of before and after (distance, pace, time, heart rate), the route on a map with the estimated stretches marked, a pace and heart-rate chart with a trust band, and a repaired FIT to download.

The algorithm is deliberately cautious: positions that were measured are kept, only what the GPS lost is replaced, and the page says which part of the track was calculated.

## Run it

Everything with one command: one image serves the built front end and `/api/*` from one origin.

```bash
docker compose up        # then http://localhost:8080
```

For development, two processes; Vite proxies `/api` to Kestrel:

```bash
dotnet run --project src/FitFix.Api                    # Kestrel on :5000
npm --prefix web install && npm --prefix web run dev   # the page on http://localhost:5173
```

Tests:

```bash
dotnet test
npm --prefix web run test
```

### Command line

```bash
dotnet run --project src/FitFix.Cli -- repair ORIGINAL.(fit|gpx|tcx) TRACK.(fit|gpx|tcx) -o RESULT.fit
```

Sample output (the tool prints Ukrainian):

```
Вид спорту:        Running
Дистанція:         3,90 км → 6,50 км
Загальний час:     36:00
Темп:              9:13/км → 5:32/км
Надійна зона:      до 21:35 (60 % активності), якорів: 1129
GPS завис на:      21:36
Попередження:      GPS_STALL_DETECTED
```

## Deploy

The public service runs on Cloud Run in `europe-central2`. `.github/workflows/deploy.yml` builds the image and deploys it after every green CI run on `main`, with workload identity federation instead of a key. The footer of the page shows which build is running (the short commit and the day), taken from the image's build arguments and stated by `/health`. Setup, limits and rollback are in [the runbook](docs/implementation-artifacts/cloud-run-runbook.md); what the service does with your files is in [the privacy note](docs/PRIVACY.md).

## Layout

| Path | What it is |
|---|---|
| `src/FitFix.Core` | The core: geometry, alignment, reading and writing FIT, readers of the original and of the route in FIT, GPX and TCX |
| `src/FitFix.Cli` | The `trackback repair` command-line tool |
| `src/FitFix.Api` | Minimal API: `/api/inspect`, `/api/repair`, `/health`, the failure contract, and the built front end from `wwwroot` |
| `web/` | The front end: React 19, Vite, Tailwind 4; every string lives in `src/i18n/uk.ts` |
| `Dockerfile`, `compose.yaml` | One image: the page is built in Node, the API is published in the SDK image, and it runs on `aspnet:10.0-alpine` as a non-root user with a read-only filesystem |
| `tests/FitFix.Core.Tests`, `tests/FitFix.Api.Tests` | xunit tests: a generator of a synthetic run with broken GPS, and the API over real HTTP |
| `prototype/` | The original Python prototype of the algorithm (for reference) |
| `docs/` | BMAD artifacts: brief, PRD, UX, architecture, epics, specs, retrospectives, runbook, privacy note |
| `docs/brand/` | The social preview image of the repository (`social-preview.png`, 1280×640) and its HTML source |

Real files with GPS data live only in `tests/fixtures/private/` and never reach the repository.

More in [CLAUDE.md](CLAUDE.md) (project context for agents) and in [the architecture spine](docs/planning-artifacts/architecture/architecture-fitfix-2026-11-19/ARCHITECTURE-SPINE.md).
