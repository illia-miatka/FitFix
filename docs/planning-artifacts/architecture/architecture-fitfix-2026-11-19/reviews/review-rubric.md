---
title: Review of the spine against the "good spine" checklist
reviewer: the rubric walker (an independent reviewer)
target: ../ARCHITECTURE-SPINE.md
created: 2026-11-19
verdict: APPROVE WITH CHANGES
sources:
  - ../ARCHITECTURE-SPINE.md
  - ../../../prds/prd-fitfix-2026-11-19/prd.md
  - ../../../ux-designs/ux-fitfix-2026-11-19/EXPERIENCE.md
  - ../../../ux-designs/ux-fitfix-2026-11-19/DESIGN.md
  - ../../../../spikes/spike-dotnet-fit-sdk-2026-11-19.md
  - src/FitFix.Core, src/FitFix.Cli, tests/FitFix.Core.Tests
---

# Review: ARCHITECTURE-SPINE.md (the rubric walker)

**Overall verdict: APPROVE WITH CHANGES.** The spine holds its altitude (feature level), does not slide into class design, has a real paradigm and 13 ADs, each of which looks like a decision and not a wish. The names of projects, types and folders in the document match the code — the ratification is genuine, not invented. Still, before the epics are cut, **5 findings of level high** must be closed: the taxonomy of error codes (the carrier of the code), the structure of the written FIT (SM-2 is in `binds` but has no AD), the local-time offset (the decision was lost from the memlog), the laps model (a Deferred entry with a factual error) and the missing Open Questions section (three questions of PRD §8 simply fell out).

Findings: 5 high, 7 medium, 6 low. The numbering F-01…F-18 is used in all sections. (The review itself later numbers up to F-22.)

---

## 1. Does the spine fix the real points of divergence for the level below?

**Verdict: PARTIAL — most points are taken, eight are missed, four of them high.**

Taken correctly and in substance (these really are the places where two implementers would diverge): the direction of dependencies (AD-1), "source → a core model" instead of a second way of assembling an activity (AD-2), the ban on temporary storage between `/api/inspect` and `/api/repair` (AD-3 — the most obvious "optimisation" someone would make), codes instead of texts (AD-4), shared indexing of the series for hover synchronisation (AD-5 — without it the map and the chart fall out of step, and that is visible only in the UI), SI units (AD-6), pauses as intervals and not a flag (AD-7 — the classic two competing models), monotonicity as an invariant (AD-8), thresholds as data (AD-10), synchronicity (AD-11), one origin (AD-12), the boundary of validation shell/core (AD-13).

Missed points of divergence:

### F-01 `[high]` — there is no taxonomy of error codes and no carrier of the code
**Where:** AD-4, AD-13, Consistency Conventions (the row "Codes and keys").
**Problem:** AD-4 demands "stable `SCREAMING_SNAKE` codes" from the API, AD-13 — "domain exceptions that the shell maps into `ProblemDetails` with a `code` field". But in the code the domain exceptions **carry no code** — only Ukrainian text: `InvalidFitFileException("Це не схоже на FIT-файл.")` (`src/FitFix.Core/Fit/FitDecoder.cs:17`), `InvalidTrackFileException("Не вдалося розпізнати формат треку…")` (`src/FitFix.Core/Tracks/TrackReader.cs:64`), and `ReferenceTrack.FromPoints` throws a non-domain `ArgumentException` altogether (`src/FitFix.Core/ReferenceTrack.cs:53`). `RepairWarnings` (`src/FitFix.Core/Alignment.cs:7`) declares only the **warnings** (four), not the errors. The implementer of the Api epic will have a choice: map codes by exception type, by message text (a horror), or add a `switch` in the shell — three different incompatible decisions. Additionally: AD-4 literally says "human strings exist only in `web/src/i18n/uk.ts`", while the core and the CLI are already full of Ukrainian strings.
**Proposal:** add an AD: a base `FitFixException(string Code)` in the core; all domain exceptions carry a code; the list of error codes lives beside `RepairWarnings` (for example `NOT_A_FIT_ACTIVITY`, `FIT_CORRUPTED`, `TRACK_TOO_SHORT`, `UNKNOWN_TRACK_FORMAT`, `FILE_TOO_LARGE`); the shell maps **only** `exception.Code → ProblemDetails.code`, never the text. Clarify in AD-4: "the core does not form texts for the user; the texts in exceptions are diagnostics for the developer, do not reach the HTTP response; the CLI has its own minimal dictionary".

### F-02 `[high]` — the structure of the written FIT is fixed by no AD, although SM-2 is in `binds`
**Where:** the frontmatter `binds: [… SM-2 …]`, the Capability map (the FR-6 row), the Stack.
**Problem:** SM-2 ("100 % of generated files pass a re-parse and contain correct session/lap/activity") is not bound to any AD. The sequence of messages that Strava expects (`file_id → event(start) → record × N → event(stop_all) → lap → session → activity`) is fixed in the **spike** and in the code (`src/FitFix.Core/Fit/FitActivityWriter.cs:31-38`), but the spine does not ratify it. This is exactly the point where the implementer of the "carrying over laps" story could rewrite the order of messages or compute `total_timer_time` differently — and Strava accepts such files "almost right", so the defect will not be seen at once.
**Proposal:** AD-14 "The structure of the written FIT is fixed": the order of messages as above; `total_elapsed_time` = the Original's elapsed time (±1 s), `total_timer_time` = elapsed minus pauses (AD-7), `total_distance` = the length of the track; the session totals = the sum of the laps; enforcement — the existing test `Repaired_file_contains_the_messages_strava_needs` (`tests/FitFix.Core.Tests/FitRoundTripTests.cs`). Prevents: a new story changing the order/totals and breaking the Strava import unnoticed.

### F-03 `[high]` — the local-time offset (`activity.local_timestamp`) was lost during distillation from the memlog
**Where:** AD-6, the Capability map (FR-6), the API surface.
**Problem:** the `.memlog.md` has a direct decision: "The local-time offset for `activity.local_timestamp` of the repaired file is taken from the original's `ActivityMesg` (`local_timestamp - timestamp`), otherwise 0 — so that Strava shows the right time". It is not in the spine, and AD-6 says only "time is UTC ISO-8601". In the code `FitActivityWriter.Write(..., int utcOffsetSeconds = 0)` — the parameter exists, but the CLI does not pass it, so it is always 0 now. Three implementers will do three different things: take it from the Original, take it from the user's browser, leave 0.
**Proposal:** put the memlog decision into the spine — either as a separate AD or as a second Rule in AD-6: "`OriginalActivity` carries `UtcOffsetSeconds`, read from the Original's `ActivityMesg` (`local_timestamp − timestamp`), otherwise 0; the shell and the CLI do not compute it themselves, because then the API and the CLI would give different files (FR-12)". This also needs a field in the model — so it concerns AD-2.

### F-04 `[medium]` — there is no source of truth for the API ↔ TS contract
**Where:** Consistency Conventions (the row "Data and formats"), Structural Seed → the API surface.
**Problem:** AD-5/AD-6 set the *shape* (parallel arrays, SI, `null` in gaps), but it is not said **where the contract lives** and how the TS types stay consistent: a hand-written `web/src/api/types.ts`, OpenAPI generation (`Microsoft.AspNetCore.OpenApi` + `openapi-typescript`), or "whatever comes out". The field names are camelCase by `System.Text.Json`, so the TS side mirrors the C# records by hand. The implementers of the front-end and API stories will diverge on the very first field rename, and it will break at runtime, not at build.
**Proposal:** one line of decision: the DTO records in `src/FitFix.Api/Contracts/`, the TS types hand-written in `web/src/api/types.ts`, and an integration test that compares the set of field names with a fixed snapshot — **or** OpenAPI + generation on `npm run gen`. Either variant, but named.

### F-05 `[medium]` — who owns the name of the output file (FR-11)
**Where:** the Capability map (FR-11), the API surface.
**Problem:** FR-11 requires `<original name>_fixed.fit`. The API returns the FIT in base64 in JSON — so the name must be assembled by the client, because the server should not know the file's name (AD-9 forbids logging it, but not passing it — an ambiguity). The CLI already prints the name itself (`src/FitFix.Cli/Program.cs:54-57`). The implementer of the Api story may add `Content-Disposition` or a `fileName` field in the JSON — and then a second way of naming appears.
**Proposal:** add a line to the "API surface": "the response of `/api/repair` contains no file name; the name is composed by the client from its own `File.name` (FR-11); the CLI — from the argument's path".

### F-06 `[medium]` — the runtime's external dependencies (map tiles, fonts) are not named
**Where:** the Stack, AD-9, Packaging and environments.
**Problem:** DESIGN.md/EXPERIENCE.md require a dark CARTO basemap, CLAUDE.md mentions `@fontsource/unbounded` + `@fontsource/manrope`, but the Stack contains neither a tile provider nor font packages. These have architecture-level consequences, not cosmetic ones: (a) tiles are **outgoing requests carrying the user's coordinates to a third-party CDN**, which directly contradicts the spirit of AD-9 ("users' GPS data in Ukraine is sensitive"); (b) `local-docker` without the internet will not show the map — and that is the only target environment of the MVP; (c) fonts from a CDN versus self-hosting are different Dockerfiles.
**Proposal:** an AD "External runtime dependencies": tiles — only CARTO dark with a fixed URL template, no API keys; fonts — self-hosted through `@fontsource/*` in the image; add a sentence to AD-9: "map tiles inevitably reveal the approximate region of an activity to third-party services — this is a deliberate compromise, collect nothing more"; add "offline tiles / our own tile server" to Deferred.

### F-07 `[medium]` — the logging implementation is not chosen
**Where:** Consistency Conventions (the row "Logs"), AD-9.
**Problem:** "Structured, with no geodata" describes the **content**, but not the carrier: the built-in `Microsoft.Extensions.Logging` + `JsonConsoleFormatter` or Serilog. That is a dependency in the csproj and an output format — exactly the detail through which two implementers produce two different log pipelines.
**Proposal:** name it: "the built-in `ILogger` + `AddJsonConsole()`, no third-party loggers" (enough for one local instance and consistent with the Deferred "observability beyond logs").

---

## 2. Is every rule enforceable and does it really prevent what is claimed?

**Verdict: PARTIAL — 8 of the 13 ADs are fit as they are; AD-4, AD-10, AD-11, AD-12 need fixes, AD-1 a clarification.**

| AD | Enforceable | Really prevents? | Comment |
|---|---|---|---|
| AD-1 | yes (a build error) | yes | the wording "Core → nothing" is literally untrue — see F-08 |
| AD-2 | yes (the signature of `RepairService.Repair`) | yes | a strong AD: the future Strava really becomes a mapper |
| AD-3 | yes (review + no I/O in Api) | yes | the most useful AD of the document |
| AD-4 | **no, as written** | partly | there is no carrier of the code — F-01 |
| AD-5 | yes (a test on the series' lengths) | yes | it is worth directly demanding a test "all series have length N" |
| AD-6 | yes | yes | — |
| AD-7 | yes | partly | it does not say what happens to the **position** and the speed within a pause — F-11 |
| AD-8 | yes (the test `Distance_is_monotonically_non_decreasing`) | yes | "ends exactly at the length of the track" conflicts with FR-6 ±0.5 % and with PRD OQ-1 — F-12 |
| AD-9 | yes (review) | yes | tiles are a hole in the same privacy, F-06 |
| AD-10 | **no — already violated by the code** | yes, if it were kept | F-09 |
| AD-11 | partly | yes | the budget is measured only in the core, not over HTTP — F-13 |
| AD-12 | yes, but harmful | yes | the SPA fallback will cover `/api/*` — F-10 |
| AD-13 | yes | yes | depends on F-01 (the code in the exception) |

### F-08 `[medium-high]` — AD-1 and the layers table contradict the code: the core does file I/O
**Where:** the Design Paradigm (the layers table), AD-1.
**Problem:** the table says of the core "no state, no I/O beyond the `Stream` passed in", yet the core has `FitActivityReader.ReadFile(path)` (`src/FitFix.Core/Fit/FitActivityReader.cs:53`), `TrackReader.ReadReferenceTrackFile(path)` (`src/FitFix.Core/Tracks/TrackReader.cs:43`), `FitActivityWriter.WriteFile(path, …)` (`src/FitFix.Core/Fit/FitActivityWriter.cs:42`) — and these are exactly what the CLI calls. Besides, "Core → nothing" is untrue: Core depends on `Garmin.FIT.Sdk` 21.222.0. An implementer reading the spine literally will either start moving these overloads into the CLI (breaking the CLI story) or conclude that the rule is empty.
**Proposal:** reformulate: "Core does not depend on ASP.NET Core or on any project of the repository; dependencies on format packages (`Garmin.FIT.Sdk`) are allowed. The file overloads `*File(path)` are allowed as thin wrappers over the `Stream` variant and contain no other logic". That keeps the rule verifiable and stops it contradicting the code.

### F-09 `[medium-high]` — AD-10 is already violated in the existing code, and the rule is not named as "must be brought into line"
**Where:** AD-10, the Capability map (FR-4, FR-5).
**Problem:** "all thresholds live in `AlignmentOptions`" — yet in the code, outside `AlignmentOptions` lie: `RepairService.DeviceDistanceStallWindowSeconds = 10` and `SpeedWindowRecords = 3` (`src/FitFix.Core/RepairService.cs:11-14`), the literal `0.5` m in `KeepPower`, `minSpacingMeters = 0.3` as a default argument in `ReferenceTrack.FromPoints` and `TrackReader.ReadReferenceTrack`. That is, an AD that exists precisely against the spreading of magic numbers is already violated in three places — and the spine does not record this, so an implementer will think that is how it should be. A second ambiguity: the Conventions say "configuration only through `FITFIX_*`" — does that mean `AlignmentOptions` is overridden from environment variables? One implementer will make `FITFIX_ANCHOR_TOLERANCE`, another will not.
**Proposal:** (a) add an explicit debt to the Rule: "the thresholds of `KeepPower`, the speed-estimation window and `minSpacingMeters` move into `AlignmentOptions` in the first story of the core epic"; (b) add: "`AlignmentOptions` is not configured from outside — neither by env nor by an API parameter; changing a threshold is changing code and a test (SM-C1)".

### F-10 `[medium]` — the SPA fallback in AD-12 breaks the error contract of AD-4
**Where:** AD-12.
**Problem:** "unknown paths return `index.html`". Executed literally, it means that `POST /api/repir` (a typo) or a removed endpoint will return HTML with status 200, and the client will get HTML where it expects `ProblemDetails`. Diagnosing this on the front end is painful.
**Proposal:** add to the Rule: "the fallback does not apply to `/api/*` and `/health` — there an unknown path gives a 404 with `ProblemDetails`".

### F-11 `[medium]` — AD-7 does not carry the pause model through to position and speed
**Where:** AD-7, the Capability map (FR-5).
**Problem:** the Rule forbids accruing distance within an interval, but does not say what happens to the **coordinate** (it stays in place — the only consistent reading, but it is not written), to the `speed` in the records of a pause (0 or a smoothed value) and whether pauses enter `total_timer_time`. An implementer who simply "cuts the pause time out of the interpolation" will get a jump of position on leaving the pause; another will freeze the position. Both pass the monotonicity test.
**Proposal:** add two sentences to the Rule: "within a pause the distance, and hence the position, do not change; `speed` = 0; `total_timer_time` = elapsed minus the sum of the intervals".

### F-12 `[low-medium]` — "exactly the length of the track" (AD-8) against ±0.5 % (FR-6) and against PRD OQ-1
**Where:** AD-8.
**Problem:** AD-8 requires "ends exactly at the length of the Reference track", FR-6 allows ±0.5 %, and PRD §8 OQ-1 asks what to do if the track is longer than the real movement. The code implements "exactly" (`EnforceMonotonicity` sets `distances[^1] = trackLength`). There is no contradiction in the consequences (exactly ⊂ ±0.5 %), but there is in the meaning: "exactly" means that the user's extra drawn lap will become the activity's distance — that is a product decision, and it is implicit now.
**Proposal:** keep the rule but add a sentence: "an excess of the track's length is deliberately carried into the result — TrackBack does not decide for the user that the track is wrong (PRD OQ-1 is open)".

### F-13 `[low]` — the AD-11 budget is not measured at the level the AD speaks about
**Where:** AD-11, Conventions (the row "Tests").
**Problem:** in the core the budget test exists (`Repair_of_a_two_hour_activity_takes_less_than_three_seconds`), but AD-11 speaks about `/api/repair`, where multipart parsing, base64 and the serialisation of ~7200 × N points of series (several MB of JSON) are added to the algorithm. The condition "if the budget ever stops being met" has no observable trigger at the API level, so the rule will not fire — it will simply not be noticed.
**Proposal:** name the enforcement: an integration test of `/api/repair` on a two-hour synthetic fixture within 3 s, and add a line "responses are compressed (`ResponseCompression`, brotli/gzip)", because that is part of the same budget.

---

## 3. Is there anything in Deferred that would let two implementers diverge?

**Verdict: PARTIAL — 6 of 8 rows are deferred cleanly; two allow divergence, one of them on a factual error.**

Deferred cleanly: Strava (AD-2 really makes it a mapper task), public hosting / rate limiting, Playwright E2E, English localisation (AD-4 really makes it mechanical), drawing a route, observability.

### F-14 `[high]` — "Carrying over the laps" is deferred with a wrong rationale, and this allows two models of laps
**Where:** Deferred, the row "Carrying over the Original's laps".
**Problem:** two defects in one row. (a) **A factual error:** "the model can already carry intervals (AD-7)" — AD-7 describes `Pauses`, that is pauses, not laps; in the code there is neither `Laps` nor `Pauses` at all (`src/FitFix.Core/Models.cs`), and the writer writes **one** lap for the whole activity (`BuildLap`, `src/FitFix.Core/Fit/FitActivityWriter.cs:36`). (b) **This is not work "inside the writer":** the laps must be read from the Original → put into the model (`OriginalActivity.Laps`) → their distances recomputed from the Alignment → written, and the session totals must agree with the sum of the laps. So the decision touches AD-2 (the model's surface) and AD-14 from F-02. Two implementers will diverge predictably: one will reuse the `Pauses` interval list for the laps, another will add a separate `Laps`; one will compute a lap's totals from `RepairedRecord`, another from the Alignment. Additionally: FR-6 has laps in the **MVP** scope, and the "why it can wait" column presents this as cosmetics.
**Proposal:** take it out of Deferred and give an AD: "`OriginalActivity.Laps` is a list of `(Start, End)`, separate from `Pauses`; lap distances are recomputed from the "time → distance" function; the session totals = the sum of the laps". If laps are still left for the end of the epic — write in Deferred "an MVP requirement (FR-6), deferred within the core epic; the `Laps` model is added by the same story as the pauses".

### F-15 `[low]` — "Choosing the longest Anchor chain (DP/LIS)" is deferred, but the PRD demands it in the MVP
**Where:** Deferred, the row "Choosing the longest Anchor chain".
**Problem:** PRD §4.2 says directly that the system "chooses the longest plausible chain among them", and the spine defers this, leaving a greedy set (`src/FitFix.Core/Aligner.cs` — a linear pass). The claim "does not change a single AD" is fair, but the delta to the PRD is not recorded; the spike has already named the risk (a loop track with a repeated pass). The risk of divergence is moderate: the implementer of the FR-4 story, reading the PRD, may rewrite `Aligner` into a DP in the middle of the epic while another relies on the behaviour of the greedy variant in the tests.
**Proposal:** add: "the MVP goes on a greedy monotonic set; the FR-4 consequence is narrowed to 'a monotonic chain with a speed limit'. Replacing it with a DP/LIS is a separate story after SM-1 on real files". This is a delta to the PRD — worth mentioning in Open Questions (F-17).

---

## 4. Does the spine ratify the existing codebase?

**Verdict: MOSTLY YES — everything the spine names from what exists exists with the same names; there are four contradictions, all local.**

Checked in fact (matches): the projects `src/FitFix.Core`, `src/FitFix.Cli`, the folder `tests/FitFix.Core.Tests`, the subfolders `Core/Fit`, `Core/Tracks`, `tests/fixtures/private/`; the types `Geo`, `ReferenceTrack`, `Aligner`, `GpsStallDetector`, `RepairService`, `AlignmentOptions` (+ `ForSport` with 7/25/15 m/s), `RepairReport`, `RepairWarnings`, `FitActivityReader`, `FitActivityWriter`, `FitTrackReader`, `GpxTrackReader`, `TcxTrackReader`, `TrackReader`; the CLI line `fitfix repair ORIGINAL TRACK -o OUT` (`AssemblyName=fitfix`); the versions `net10.0`, `Garmin.FIT.Sdk 21.222.0`, `xunit 2.9.3`, `global.json` 10.0.x. Written in the spine but not yet existing (and that is normal for the prescriptive part): `src/FitFix.Api`, `web/`, `tests/FitFix.Api.Tests`, `Dockerfile`, `compose.yaml`, GitHub Actions (`.github/` is absent).

Contradictions of the code: **F-08** (file I/O in the core), **F-09** (thresholds outside `AlignmentOptions`), **F-01** (Ukrainian strings in the core and the CLI against AD-4). Plus:

### F-16 `[medium]` — it is not visible which AD ratifies the code and which requires changing it
**Where:** all of AD-2…AD-13 (only AD-1 has the status `[ADOPTED]`).
**Problem:** AD-1, AD-2, AD-8, AD-10 (partly) describe the existing code; AD-7 (`Pauses`) requires a change of the model; AD-3, AD-4, AD-11, AD-12, AD-13 concern the project `FitFix.Api`, which does not exist yet. For a story's implementer these are different classes of work ("do not break" versus "build"), and the document presents them the same way. The risk: AD-7 will be read as a description of what exists and will not be done.
**Proposal:** mark each AD `[ADOPTED]` / `[PLANNED]`, and for `[ADOPTED]` give one piece of evidence (a file or a test), for example AD-8 → `RepairServiceTests.Distance_is_monotonically_non_decreasing`.

### F-17 `[low]` — the convention "One type — one file" is already violated by the existing code
**Where:** Consistency Conventions, the row "Naming (C#)"; also the row "Tests".
**Problem:** `Models.cs` contains 5 types; `Alignment.cs` — `Anchor`, `RepairWarnings`, `Alignment`; `InvalidFitFileException` lives in `FitDecoder.cs`; `InvalidTrackFileException` — in `GpxTrackReader.cs`; `TrackPosition`/`TrackProjection` — in `ReferenceTrack.cs`. A convention violated on the day of writing turns into noise in review. Separately: the test methods are named `Distance_is_monotonically_non_decreasing` — the convention "members are PascalCase" formally forbids them, although the style is good and established.
**Proposal:** replace with "one **public** type of the core — one file; accompanying `record struct`/`enum` may lie in the owner's file; exceptions — in a separate file `Exceptions.cs`" and add a row "tests: `What_the_system_does_in_this_case`, underscores allowed".

---

## 5. Does the spine cover FR-1…FR-12 and are they in the Capability → Architecture Map?

**Verdict: YES at the FR level — all twelve are in the table; NO at the level of consequences — four testable consequences have no address.**

Coverage: FR-1, FR-2 → `Api` + `Core/Fit`, `Core/Tracks` (AD-2, AD-13); FR-3 → `Core/Aligner` (AD-10); FR-4, FR-5 → `Core/Aligner`, `Core/RepairService` (AD-7, AD-8, AD-10); FR-6 → `Core/Fit/FitActivityWriter`; FR-7…FR-10 → `web/` + `Core/RepairReport` (AD-4, AD-5, AD-6); FR-11 → `Api` → `web/`; FR-12 → `Cli`. Packaging has a row too. The implicit surface `/api/inspect` (a requirement of EXPERIENCE.md, not an FR) lives in the FR-1/FR-2 row — acceptable, but worth mentioning.

Uncovered consequences: the confirmation gate of FR-3 (F-18), the laps of FR-6 (F-14), the local time of FR-6 (F-03), the file name of FR-11 (F-05), the `file_id` of FR-6/OQ-3 (F-19).

### F-18 `[medium-high]` — the gate "does not let it be downloaded without confirmation" (FR-3 / the UJ-1 edge case) has no owner
**Where:** the Capability map, the FR-3 row; AD-4.
**Problem:** PRD UJ-1 edge case: "if the track clearly does not match the original, TrackBack warns **and does not let it be downloaded without confirmation**". In the spine FR-3 lives only in `Core/Aligner`, and in the code it is simply the warning `TRACK_FAR_FROM_ORIGINAL` in the report (`src/FitFix.Core/Aligner.cs:22`). Who puts up the gate is open: the core/API could refuse the repair (422), the UI could show a confirmation dialog. It is the classic divergence "validation versus a UX gate", and done differently it gives either an unnecessary 422 or a garbage file quietly downloaded.
**Proposal:** add a Rule (to AD-4 or as a separate AD): "warnings never block processing — the API always returns a result; blocking the download is exclusively a UI gate on `TRACK_FAR_FROM_ORIGINAL`. The core does not refuse on geography". And in the Capability map the FR-3 row → `Core/Aligner` + `web/`.

### F-19 `[low]` — the fate of the Original's `file_id` (the device in Strava) is not decided
**Where:** the Capability map (FR-6); PRD §8 OQ-3.
**Problem:** the writer hard-codes `Manufacturer.Development`, `Product 0`, `SerialNumber 0x12345678` (`src/FitFix.Core/Fit/FitActivityWriter.cs:56-64`) — so in Strava the activity will lose its device. The PRD puts this as an open question, the spine is silent. The implementer of the writer's story may "guess" and start carrying the maker over from the Original — a change of user-visible behaviour with no decision.
**Proposal:** record it in Open Questions with a proposed default: "we leave `Manufacturer.Development` in the MVP (honestly: the file is generated), carrying the Original's `file_id` over — after a product decision".

---

## 6. Is every dimension of this altitude decided / deferred / marked open?

**Verdict: PARTIAL — the operational envelope is half described; one dimension (Open Questions) is passed over entirely.**

Decided explicitly and at the right altitude: the paradigm and the module boundaries, the direction of dependencies, the contract's data model, units, the error format, state, two environments (dev / local-docker), the multi-stage image and port 8080, `/health` for the healthcheck, configuration only through `FITFIX_*`, the content of logs, the strategy of tests and CI, the full pin of the stack's versions (a rarity — this is a strong side of the document).

Deferred correctly: the public environment, rate limiting, metrics/traces, E2E.

### F-20 `[high]` — the spine has no Open Questions section, and the three open questions of PRD §8 simply vanished
**Where:** the structure of the document (between the Capability map and Deferred).
**Problem:** the checklist requires every dimension to be either decided, or deferred, or marked open. The third category does not exist in the document as a section — so questions that cannot be closed at this altitude are written nowhere. Actually lost: OQ-1 "a track longer/shorter than the real movement" (directly conflicts with AD-8 — F-12), OQ-2 "a mode of trusting the time from the track", OQ-3 "whether to keep `file_id`" (F-19). Plus the delta to the PRD from F-15 (a greedy chain against "the longest"). A dev agent that reads only the spine as a build substrate will not learn of them at all.
**Proposal:** add a section `## Open Questions` with rows: the question / why it is not decided now / what happens when it is decided (which AD will change) / the trigger. At least: OQ-1, OQ-2, OQ-3 of the PRD, the FR-4 delta, the configurability of `AlignmentOptions` (F-09).

### F-21 `[medium]` — the operational envelope: building and releasing the image, the inventory of env variables, the container runtime
**Where:** "Packaging and environments", Consistency Conventions (the rows "Configuration", "Tests").
**Problem:** three gaps in one dimension.
1. **Releasing the image.** CI is described as "`dotnet test` on every push"; who **builds** the image, how it is tagged (`latest`? a version? a SHA?), whether it is built in CI at all — not said. `.github/` does not exist in the repository yet, so this is not a ratification but a gap.
2. **The inventory of `FITFIX_*`.** The prefix is named, the variables — zero. It is unknown whether the 20 MB limit is configurable (AD-13), the tile URL (F-06), the log level. Two implementers will add different keys in different places.
3. **The container runtime.** There are no decisions on a non-root user, `ASPNETCORE_HTTP_PORTS`/`ASPNETCORE_URLS` for port 8080, the healthcheck interval in `compose.yaml`, a memory limit (and processing is synchronous and holds both files and all the series in memory — AD-11 + AD-3).
**Proposal:** add a small "Operational envelope" table: the environment variables with defaults (`FITFIX_MAX_UPLOAD_BYTES=20971520`, `FITFIX_LOG_LEVEL=Information`, `FITFIX_TILE_URL=…`); a row "the image is built locally with `docker compose build`; CI in the MVP only tests — publishing the image is deferred together with public hosting"; a row "the container runs as non-root, listens on 8080 through `ASPNETCORE_HTTP_PORTS`".

### F-22 `[medium]` — untrusted input: there is no decision on XML parsing and memory limits
**Where:** AD-13.
**Problem:** AD-13 covers the size and the content type, but not the **safety of parsing**. GPX/TCX tracks are read with `XDocument.Load(stream)` (`src/FitFix.Core/Tracks/GpxTrackReader.cs:12`) with no explicit `XmlReaderSettings` — the question of DTDs/external entities and entity expansion is left to the runtime's defaults, not to a decision. Additionally `TrackReader.EnsureSeekable` copies the whole stream into a `MemoryStream`, so 20 MB × 2 files × N simultaneous requests — the limit is not named (and AD-11 makes processing synchronous in the request). For a local run this is tolerable, but the Deferred row about public hosting rests on exactly these decisions.
**Proposal:** add a Rule to AD-13: "the track's XML is read through an `XmlReader` with `DtdProcessing.Prohibit` and `XmlResolver = null`; the shell buffers the upload within `FITFIX_MAX_UPLOAD_BYTES` and accepts no more than `FITFIX_MAX_CONCURRENT_REPAIRS` simultaneous repairs". If consciously not now — a line in Deferred together with anti-abuse.

---

## Summary table of findings

| # | Sev. | Where | Essence |
|---|---|---|---|
| F-01 | high | AD-4, AD-13 | no taxonomy of error codes and no carrier of the code in exceptions; Ukrainian texts in the core |
| F-02 | high | binds SM-2, FR-6 | the structure of the written FIT and the rules of totals are fixed by no AD |
| F-03 | high | AD-6 / FR-6 | the decision on `activity.local_timestamp` lost from the memlog; the writer defaults to 0 |
| F-14 | high | Deferred (laps) | the rationale is wrong (AD-7 is about pauses), laps touch the model; two models of laps |
| F-20 | high | structure | no Open Questions section; OQ-1…OQ-3 of the PRD vanished |
| F-08 | med-high | AD-1 / the layers table | the core does file I/O; "Core → nothing" is untrue |
| F-09 | med-high | AD-10 | thresholds already lie outside `AlignmentOptions`; configurability is ambiguous |
| F-18 | med-high | FR-3 | the download confirmation gate has no owner |
| F-04 | medium | Conventions / API | no source of truth for the API ↔ TS contract |
| F-06 | medium | Stack, AD-9 | CARTO tiles and fonts are not named; privacy and offline |
| F-07 | medium | Conventions (logs) | the logging implementation is not chosen |
| F-10 | medium | AD-12 | the SPA fallback will cover `/api/*` and break the error contract |
| F-11 | medium | AD-7 | the pause model is not carried to position, speed, `total_timer_time` |
| F-16 | medium | all ADs | `[ADOPTED]` against `[PLANNED]` is not visible |
| F-21 | medium | Packaging, Conventions | releasing the image, the inventory of `FITFIX_*`, the container runtime |
| F-22 | medium | AD-13 | XML parsing and memory limits are not decided |
| F-05 | low-med | FR-11 | who composes the name of the output file |
| F-12 | low-med | AD-8 | "exactly the track's length" against ±0.5 % and OQ-1 |
| F-13 | low | AD-11 | the SM-3 budget is not measured over HTTP; response compression |
| F-15 | low | Deferred (DP/LIS) | the delta to FR-4 is not recorded |
| F-17 | low | Conventions | "one type — one file" already violated by the code; the style of test names |
| F-19 | low | FR-6 / OQ-3 | the fate of the Original's `file_id` |

## What to do before cutting the epics

1. An AD on error codes with a carrier in the exception (F-01) — without it the Api and web epics will diverge on the first error.
2. An AD on the structure of the written FIT and the totals (F-02) + the laps model (F-14) — both are epic-critical for FR-6/SM-2.
3. Bring in the decision on local time from the memlog (F-03).
4. Add an Open Questions section with OQ-1…OQ-3 and the FR-4 delta (F-20, F-15).
5. Bring AD-1, AD-10, AD-12 into line with the code and with the error contract (F-08, F-09, F-10), mark the statuses of the ADs (F-16).
6. Complete the operational envelope (F-21) and the runtime's external dependencies (F-06).
