# TrackBack (formerly FitFix) — context for Claude Code

The name of the service for people is **TrackBack** (since 2026-11-30); the repository, the projects, the namespaces and the image in the code stay `FitFix.*` / `fitfix`. There is no tagline on the page (removed 2026-11-30): the jamming is named in the tag above the headline, «Для тих, хто тренується під РЕБ» ("For those who train under electronic warfare").

A service that repairs workouts with broken GPS: it takes the **time and sensors** from the original FIT and the **geometry** from a reference track (FIT/GPX/TCX) — or from a line drawn on a map — and produces a new FIT that imports correctly into Strava.

**Language.** Conversation with the user is in Ukrainian. **Artifacts are in English:** commit messages, documentation, code comments, file names, stories. The user is Ілля (a runner from Kyiv). The product's own UI text is Ukrainian (`web/src/i18n/uk.ts`).

## Where the project comes from

It started from a real case of 2026-11-19:
- `Run_4k_Chabany.fit` — the original (an export from "Sauce for Strava"). The GPS distance "froze" at 3911 m at about 1313 s, although the heart rate of 150–159 held to the end (2162 s). The positions still roughly matched the real route up to about 1700 s, after that garbage/freezing.
- `FFF.fit` — a correct track from an online editor (6537 m), but with **a broken time**: the whole route is squeezed into the first 1311 s, then one jump point of 851 s to the finish. The altitude is shifted by −400.8 m (−218 instead of 182.8). No event/activity messages.
- Both files go into `tests/fixtures/private/` (gitignored — private GPS data lives there).

## The verified algorithm (a prototype in `prototype/`)

`prototype/fix.py` + `prototype/write.py` gave a correct result (6.54 km, 36:02, ~5:30/km in Strava):
1. The track → de-duplication of points (<0.3 m), a cumulative geodesic distance.
2. **Anchors:** every GPS point of the original is projected onto the track's segments in a monotonic window `[k-3, k+40]`; accepted if the distance is < 20 m, the distance does not decrease, the speed between anchors is ≤ 4.5 m/s (+3 m), and at dt ≥ 30 s the speed is ≥ 1.8 m/s (cuts off a frozen GPS).
3. The final anchor = (the end of the activity, the length of the track). Linear interpolation between anchors.
4. Smoothing with a moving average (±15 s in the reliable zone, ±60 s in the noisy one) — monotonicity is kept.
5. The track's altitude + a shift that aligns the start with the original.
6. Zero power after the GPS failure is removed (the device computed it from GPS speed).
7. Writing the FIT through `fit-tool`: file_id, event start/stop_all, a record every second, lap, session, activity.

**State of the port into `src/FitFix.Core` (spike of 2026-11-19):**
- [x] The hard cutoff `t > 1720` → `GpsStallDetector` (standing still ≤ 15 m for ≥ 90 s with a non-zero cadence).
- [x] The "1300 s" threshold for zero power → a local rule: the device's own distance did not grow over the last 10 s.
- [x] Speed thresholds by sport → `AlignmentOptions.ForSport` (running 7, cycling 25, other 15 m/s).
- [x] Choosing the longest plausible chain of anchors — a DP over candidates (`Aligner.LongestChain`), an anchor's weight `1 − deviation/tolerance`. Smoothing at the Anchor boundaries was deliberately not done: between anchors the interpolation is already linear (see `deferred-work.md`).
- [x] Pauses (timer stop/start) of the original — `OriginalActivity.Pauses`, the distance is distributed over moving time (FR-5).
- [x] Laps of the original — `OriginalActivity.Laps` + `LapPartition`, the writer writes a lap for every interval (FR-6).

A lesson (SM-C1 in the PRD): an anchor threshold of 35 m is bad, the algorithm clings to garbage.

## BMAD

BMAD Method v6.12.4 is installed (`_bmad/`, skills in `.claude/skills/bmad-*`). Config: conversation in Ukrainian, `document_output_language` overridden to English in `_bmad/custom/config.toml`; artifacts in `docs/`.

Done (fast path, assumptions marked `[ASSUMPTION]`):
- [x] Product Brief — `docs/planning-artifacts/briefs/brief-fitfix-2026-11-19/product-brief.md`
- [x] PRD — `docs/planning-artifacts/prds/prd-fitfix-2026-11-19/prd.md`
- [x] UX — `docs/planning-artifacts/ux-designs/ux-fitfix-2026-11-19/{DESIGN,EXPERIENCE}.md` (updated 2026-11-30: the poster style, one question at a time; the decision log is `.memlog.md`, the mockups are in `mockups/`)
- [x] The .NET + Garmin FIT SDK spike — `docs/spikes/spike-dotnet-fit-sdk-2026-11-19.md`
- [x] Architecture — `docs/planning-artifacts/architecture/architecture-fitfix-2026-11-19/ARCHITECTURE-SPINE.md`
- [x] Epics & Stories — `docs/planning-artifacts/epics.md`
- [x] Sprint Planning — `docs/implementation-artifacts/sprint-status.yaml`
- [x] Epic 1 "A repair that can be trusted" — stories 1.1–1.9 and 1.12; 1.8, 1.10 and 1.11 left in the backlog by Ілля's decision
- [x] Epic 2 "Repair in the browser" — stories 2.1–2.8 closed on 2026-11-23: `docker compose up` brings the service up on `localhost:8080`
- [x] Grooming of the partial fix (2026-11-23) — Epic 5 "Repair only what is broken", stories 5.1–5.4, AD-27
- [x] Grooming of the entry with no track (2026-11-29) — Epic 6 "Repair without a route file", stories 6.1–6.3: only the broken stretch is drawn, the map appears right after the original is chosen
- [x] Epics 3 and 5 built and closed
- [x] Epic 6 closed on 2026-11-29 (AD-28: `OriginalGps`, `/api/inspect` returns trusted positions and broken stretches; `DeviceDistanceStall`); its retrospective is done; the disagreement between inspection and repair is closed (`GpsFreezes`, #58)
- [x] Epic 7 "Several broken stretches in one repair" — stories 7.1–7.4 closed on 2026-11-30 (AD-27 extended: a fragment is one or more spans; `redrawnSpans`, `trackSegments=separate`); the retrospective is done
- [x] Epic 8 "A front door worth walking through" (groomed 2026-11-30): 8.1 the version in the footer, 8.2 an original in GPX/TCX, 8.3 the UX update (done with Ілля), 8.4 one question at a time, 8.5 a design pass, 8.8 the result as a poster — built and deployed. **8.6 and 8.7 (the running totals line) are deferred by Ілля** (they need an AD-3 amendment); the idea of infrastructure as code is recorded in `deferred-work.md`
- [ ] **Next:** Ілля's manual pass of the result and the entry map on the real Chabany pair; from the backlog — outlier removal, snapping to roads, stories 1.10 and 1.11
- [ ] Build per story (`bmad-build`) → Code Review → QA

If you do not know what is next, run the skill `bmad-help`.

## Architecture

`ARCHITECTURE-SPINE.md` is the binding contract: 28 invariants (AD-1…AD-28), each with Binds / Prevents / Rule. Stories must cite the ADs that bind them. Beside it: `.memlog.md` (the chronology of decisions, the authority on resuming), `reviews/` (three reviews) and `architecture-deck.html` (a presentation).

What is easiest to miss:
- AD-10: **every** threshold lives in `AlignmentOptions`, there are no default parameters in the core's public signatures. Closed by story 1.3; a reflection test catches the return of an optional parameter.
- AD-14: the core's domain types are **never** serialised; the DTOs are written by hand in `FitFix.Api/Contracts`, there are no derived values in the contract.
- AD-17: a long track is not trimmed silently — the warning `TRACK_LONGER_THAN_ACTIVITY` and a user choice (`trackLengthMode`).
- AD-18: an exception carries a code, not Ukrainian text. Texts only in `i18n/uk.ts`.
- AD-9: there are never coordinates in logs.

## Agreed decisions (for the architecture)

- Format: a full project in the repo — a front end + a back-end API + Docker. Strava integration is a separate epic **after** the MVP (the Strava API does not return the original FIT → reconstruct from Streams; upload through the Uploads API).
- Reference track: FIT, GPX, TCX. Drawing a route on a map is done for the broken stretches (Epics 5–7); snapping to roads is not.
- Stateless: files are not stored.
- Stack (chosen 2026-11-19, verified by the spike):
  - Backend: **.NET 10** (LTS; locally SDK 10.0.302), ASP.NET Core Minimal API (`src/FitFix.Api`, story 2.1), **`Garmin.FIT.Sdk` 21.222.0** — the official Garmin FIT SDK, reading and writing. GPX/TCX — `System.Xml.Linq`. The format is detected from the content of the file.
  - Projects: `src/FitFix.Core` (the pure core, no web), `src/FitFix.Cli` (`fitfix repair ORIGINAL TRACK -o OUT`), `src/FitFix.Api` (Minimal API: `/health` and the failure contract), `tests/FitFix.Core.Tests` and `tests/FitFix.Api.Tests` (xunit; the API tests go over real HTTP through Kestrel), `web/` (the front end, story 2.4).
  - Frontend: React 19, Vite 7, TypeScript, Tailwind 4 (`@tailwindcss/vite`), fonts `@fontsource/unbounded` + `@fontsource/manrope`; tests — Vitest + Testing Library in jsdom. react-leaflet 5 + Leaflet 1.9 (an OpenStreetMap basemap darkened in CSS; CARTO without a key serves a watermark), Recharts 3, lucide-react. Locally Node 26, npm 11.
  - One Docker image: the front-end build → the static files are served by ASP.NET Core. `docker compose up`. A public deployment exists on Cloud Run (see the runbook).
  - API: `POST /api/inspect` (metadata of one file), `POST /api/repair` (multipart: original, track → a JSON report + the FIT in base64), `GET /health` (also states the build).
- Design: pure black poster surfaces and dark graphite, one lime accent `#C8F135` for the repaired track, a dashed `#7C8594` for the original, `#F5B83D` for the calculated zone; Unbounded 900 uppercase headlines; slant on the primary button and the numbers; the one moving thing is the line in the top band. Do not use Strava's orange branding. See `DESIGN.md`.

## Frontend (`web/`, story 2.4)

```bash
npm --prefix web install      # once
npm --prefix web run dev      # Vite on :5173, /api is proxied to Kestrel :5000
npm --prefix web run typecheck
npm --prefix web run build
npm --prefix web run test     # Vitest
```

- `src/theme.css` is the **only** place where a colour, a radius or a grid step exists at all. The tokens of DESIGN.md live in `@theme` (Tailwind 4 takes its theme from CSS, there is no separate config), the typographic roles are `@utility type-display|type-poster|type-label|type-body|type-metric`. `theme.test.ts` fails on any hex outside this file.
- `src/i18n/uk.ts` is the **only** place with text for a person. `uk.test.ts` keeps the keys of `codes` equal to `DiagnosticCodes.All`: it parses `DiagnosticCodes.cs` itself, not a copy of the list, so a new code in the core fails the test at once until a Ukrainian text is written for it (AD-18).
- `prefers-reduced-motion` switches animations off globally in `theme.css`, not per component; the one animation of the page (the line in the top band) is added only under `no-preference`.

## Conventions

- Tests: `dotnet test` and `npm --prefix web run test`; generate synthetic fixtures by code (`tests/FitFix.Core.Tests/Fixtures/SyntheticRun.cs`), real files only from `tests/fixtures/private/` (a test quietly exits if they are missing).
- Code, XML docs and comments are in English; in comments refer to FR/SM from the PRD.
- Commit messages are in English.
- Planning artifacts are in English. Older ones written in Ukrainian were translated on 2026-11-30; code comments that are still Ukrainian are translated when you touch the file.
- **After a change of user-visible behaviour, update the texts that describe it — in the same change, not "later".** Before committing, go through the list and either fix it or say in the PR description what exactly you checked and did not change:
  - `uk.howItWorks` in `web/src/i18n/uk.ts` — the three "How it works" steps: which files we accept, how we take the route (a file or a drawing), what we show, what we store;
  - the privacy note: `uk.privacy` and `docs/PRIVACY.md`, when what the service reads, writes or stores changes (AD-3, AD-9), or which outside address sees a request;
  - `README.md` and `docs/implementation-artifacts/cloud-run-runbook.md`, when commands, environment variables, limits or the deployment change;
  - the hints in the dropzones and the error texts (`uk.dropzones`, `uk.codes`): formats, sizes, limits;
  - `docs/planning-artifacts/epics.md`, `sprint-status.yaml` and the spine, when a decision (AD) or the status of a story changes.
  A page that describes what it no longer does is the same kind of mistake as a test that does not fail.
- `prototype/` stays reference Python code; run it with `python -I`.
- `.gitignore`: the private folder is excluded by the **last** rule — in .gitignore the last matching rule wins, and the earlier exception `!tests/fixtures/**/*.fit` brought real GPS files back into the index.
