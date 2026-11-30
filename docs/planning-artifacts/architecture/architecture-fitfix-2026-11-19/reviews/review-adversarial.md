---
title: Adversarial review of ARCHITECTURE-SPINE
object: ../ARCHITECTURE-SPINE.md
lens: adversarial — pairs of implementers who conscientiously carried out every AD and built incompatible things
created: 2026-11-19
sources:
  - ../ARCHITECTURE-SPINE.md
  - ../../../prds/prd-fitfix-2026-11-19/prd.md
  - ../../../ux-designs/ux-fitfix-2026-11-19/EXPERIENCE.md
  - ../../../ux-designs/ux-fitfix-2026-11-19/DESIGN.md
  - src/FitFix.Core (the spike's actual code)
---

# Adversarial review — ARCHITECTURE-SPINE (written as FitFix, now TrackBack)

## Verdict

**The spine is not fit as a build substrate without more work.** It holds well the *direction of dependencies* and the *prohibitions* (AD-1, AD-3, AD-9, AD-11, AD-12 — real, verifiable, closing real risks). But it hardly holds the **shape of shared data** and hardly anywhere names **the owner of an entity**. The 13 ADs describe what not to do; none describes the structure of the `/api/repair` response, none names the single place where the distance, the time, the average heart rate, the zone boundary, the altitude or the error code is computed.

The consequence: two implementers who literally and conscientiously carried out **every** rule of **every** AD will build an incompatible product — and no code review will be able to say which of them is wrong, because the spine gives no arbiter. Below are 24 such pairs. Four of them are critical: they break not style but the result the user sees.

Additionally: the spine contains **three direct internal contradictions** (A-04, A-12, A-16) and **one lost decision that was made** (A-19: the decision about `local_timestamp` is in `.memlog.md` but did not reach the spine). The last is a systemic symptom: the memlog is richer than the spine, and what the spine lacks the implementer will not read.

### Summary

| ID | Sev. | The hole |
| --- | --- | --- |
| A-01 | critical | The shape of the `/api/repair` response is not defined; `RepairReport` is serialised as it is and drags the pace into the contract (against AD-6) |
| A-02 | critical | `/api/inspect` — two different contracts under one path (a file as the Original vs as the Track) |
| A-03 | critical | Two owners of aggregates: the FIT writer and the Report compute the distance, the time and the average heart rate independently |
| A-04 | critical | AD-8 ("the finish exactly at the track's length") contradicts PRD Open Question 1 and the Non-Goal "we do not improve the result" |
| A-05 | high | The boundary of the Measured zone has three sources (`measuredUntil`, `gpsStallAt`, gaps between Anchors) and a wrong model (a zone is not a prefix) |
| A-06 | high | AD-7 (pauses) is not protected from smoothing; the order of mutations of the distance series is not defined |
| A-07 | high | FR-6 "laps and timer_time" is delegated to a layer that structurally lacks this data |
| A-08 | high | Enums in the contract (`sport`, the track format) with no serialisation rule — numbers vs `"Cycling"` vs `"CYCLING"` |
| A-09 | high | Three independent registries of codes (warnings in Core, errors in the shell, the `uk.ts` keys) with no equality test |
| A-10 | high | HTTP statuses and the classification "file error / server error" are not defined |
| A-11 | high | The severity of warnings does not exist — the download gate from UJ-1 will either not appear or will block a valid UJ-2 |
| A-12 | high | AD-13 requires a content-type check in the shell; PRD §4.1 requires detecting the format by content — mutually exclusive |
| A-13 | high | Multipart with no contract: part names, a per-part limit vs a per-request one; a 413 from Kestrel bypasses AD-4 |
| A-14 | high | AD-5 does not cover client-side thinning — the hover index exists in two spaces |
| A-15 | high | AD-10 violated by its own code: `minSpacingMeters = 0.3` as a default parameter → the CLI and the API give different distances (against FR-12) |
| A-16 | high | AD-4 violated by its own code: Ukrainian strings in the exceptions of `FitFix.Core`; `ProblemDetails.detail` with no rule |
| A-17 | high | AD-5 × SM-3: full series for a 2-hour activity with no budget for the response size |
| A-18 | medium | Altitude: a per-record fallback vs a choice of source; `total_ascent` has no owner |
| A-19 | medium | `utcOffset`/local time: the decision is in the memlog, not in the spine, not in the model; the writer takes it as a parameter |
| A-20 | medium | The file name on download: three implementations (CLI, API, front end) and zero sanitisation rules |
| A-21 | medium | FR-3 checks only the start; the direction of the track and an extra lap have no owner |
| A-22 | medium | "No value" is encoded in two ways (`null` and `0`) in scalars — AD-5 covers only series |
| A-23 | low | `GET /health` has no body contract |
| A-24 | medium | AD-8 is satisfied by a teleport: `distances[^1] = trackLength` against a test of speed continuity |

---

## Critical

### A-01 — The shape of the `/api/repair` response is not defined

**What the spine says.** The "API surface" table: "report, preview series (repaired and original), FIT in base64, warnings as codes". AD-5 fixes the length of the series and `null` in gaps. AD-6 fixes the units. The conventions fix camelCase. **No one fixes the shape.**

**The pair of implementers.** The epic "HTTP shell", the story "`POST /api/repair`" (implementer A) and the epic "Preview", the story "Hero card + chart" (implementer B).

**The divergence.**
- A carries out AD-1/AD-2 literally: the core returns a `RepairResult`, the shell is thin, so the thinnest decision is `return Results.Ok(new { report = result.Report, series = ..., fit = Convert.ToBase64String(...) })`. `System.Text.Json` serialises `RepairReport` as it is: `originalDistanceMeters`, `repairedDistanceMeters`, `trackLengthMeters`, `measuredUntilSeconds`, `anchorCount`, and — **automatically** — the computed properties `measuredFraction`, `originalPaceSecondsPerKm`, `repairedPaceSecondsPerKm`.
- B carries out EXPERIENCE literally: the hero card is deltas, so the DTO has the shape of deltas: `metrics: { distance: {before, after}, time: {...}, pace: {...}, heartRate: {...} }`.

**The result.** `report.metrics is undefined` — the Result state is not rendered at all. And separately: the **pace** now lives in the contract, a direct violation of AD-6 ("the pace appears only in the rendered UI"), done by an implementer who wrote not a single line about pace — it was dragged in by the serialisation of a domain type. Worse: `originalPaceSecondsPerKm` is computed through `ElapsedSeconds`, not moving time, so when pauses appear (AD-7), the contract will start returning a pace that is not equal to the pace the UI would compute itself.

**The rule (AD-14, new).**
> The `/api/*` contract is described by **hand-written DTOs** in `FitFix.Api/Contracts`, and the domain types of `FitFix.Core` are never serialised directly. A DTO contains no value that the UI can compute from other fields of the contract (pace, zone share, deltas — computed in the UI). Every DTO field has its unit in the name (`...Meters`, `...Seconds`, `...MetersPerSecond`). The full shape of both responses (`InspectResponse`, `RepairResponse`) is written in the spine as a typed example and is part of the definition of "done" for any story that touches it; extending a DTO is a change of the spine, not an implementation detail.

---

### A-02 — `/api/inspect` — two contracts under one path

**What the spine says.** "`POST /api/inspect` | one file (multipart) | metadata: format, sport, start, duration, distance, number of points, whether GPS is present".

**The pair of implementers.** The story "Original dropzone" (A) and the story "Reference track dropzone" (B) — one epic, two developers, or one developer in two sprints.

**The divergence.** EXPERIENCE KF-1 shows **two different** hints: «19 лис, 36:02, 3,91 км» for the original and «Трек: 6,54 км, 659 точок» for the track.
- A implements `InspectResponse { startTimeUtc, durationSeconds, distanceMeters, recordCount, hasGps, sport }`.
- B implements `InspectResponse { format, lengthMeters, pointCount }`.

Both carried out the rule literally — the spine listed the fields as a **union** without saying these are two different entities. And a FIT file is valid both as an Original and as a Track (`FFF.fit` in the real case is exactly that), so the server **cannot** derive the role from the content. A third variant: someone will add `?role=original`, and the other Dropzone will not send it.

**A second, quieter layer of the same hole.** "distance" for a track: A computes the sum of geodesic segments over all the GPX points; B calls `ReferenceTrack.FromPoints(...).Length` (with the 0.3 m de-duplication). The numbers differ. The user sees "6.54 km" in the Dropzone and "6.53 km" in the hero card — and loses trust exactly where PRD §2.1 puts the third JTBD ("to see exactly what changed, so that I trust the result"). The same with "the number of points": before or after de-duplication.

**The rule (AD-15, new).**
> `/api/inspect` accepts a **mandatory** field `role` (`ORIGINAL` | `TRACK`) and returns a discriminated union response: `{ role, original?: {...}, track?: {...} }`; the field that does not concern the role is absent, not `null`. Every number in the `inspect` response is computed by **constructing the same core model** that `/api/repair` will use (`OriginalActivity`, `ReferenceTrack` with the same options), and never by separate arithmetic in the shell. `inspect` and `repair` on the same bytes are obliged to give the same shared numbers; this is covered by an integration test.

---

### A-03 — Two owners of aggregates

**What the spine says.** The capability map: "FR-6 Generating the FIT → `Core/Fit/FitActivityWriter`", "FR-7…FR-10 Preview → `web/` + `Core/RepairReport`". Two different rows, two different owners — and **both** need the average heart rate, the distance and the time.

**The pair of implementers.** The epic "FIT generation" (A, works in `FitActivityWriter`) and the epic "Preview" (B, works in `RepairReport` + the API).

**The divergence.** This has already happened in the spike, so it is not a hypothesis:
- `FitActivityWriter.ApplyAverages` computes the average heart rate as `records.Where(r => r.HeartRate is > 0).Average()` — zeros discarded.
- `RepairReport` has **no** average heart rate at all, so B will add it itself. The most natural for B is the average over all non-empty values, or (even more natural for the chart) the average over the Measured zone.
- A computes `elapsed` from `records[0]`/`records[^1]` of the repaired records; `ElapsedSeconds` in the report — from `original.StartTime`/`EndTime`. Equal today; any trimming of the tail in the writer (and FR-6 allows ±1 s) pulls them apart.
- `totalDistance` in the FIT is `records[^1].Distance`; in the report — `RepairedDistanceMeters` (the same) **and** `TrackLengthMeters` (separately). The equality holds only because `EnforceMonotonicity` forcibly assigns the last value. No AD requires this.

**The result.** The user sees "average heart rate 154" in TrackBack, uploads the file to Strava and sees "152". The "Preview" epic is made so that it can be trusted **instead of** Strava — and fails exactly this task. SM-2 does not catch it (the file is valid), SM-1 does not catch it (the pace is fine).

**The rule (AD-16, new).**
> Every number the user can see in two places (distance, elapsed, moving time, average and maximum heart rate, average power, average cadence, average speed — separately for the Original and for the Repaired activity) is computed **exactly once** in the core, in the type `ActivitySummary`, which `RepairResult` carries for both. `FitActivityWriter` and `RepairResponse` only **transcribe** these values; computing an aggregate outside `ActivitySummary` is a defect. A mandatory test: re-read the generated FIT and prove the equality of the `session` values with the fields of the report (this makes SM-2 meaningful, not merely "it parses").

---

### A-04 — AD-8 against PRD Open Question 1

**What the spine says.** AD-8: "the 'time → distance' function … ends **exactly** at the length of the Reference track. … a violation is a defect, not a compromise of accuracy". PRD §8 Open Question 1: "How should it behave if the Reference track is longer or shorter than the real movement (for example, the user drew an extra lap)?" — open. The spine gives no answer and does not mention the question; it raised one of the possible answers to the level of an invariant.

**The pair of implementers.** The epic "Alignment", the story "the final Anchor and interpolation" (A) and the epic "Compatibility check", the story "FR-3 + warnings" (B).

**The divergence.**
- A reads AD-8 literally: `anchors.Add(new Anchor(elapsed, track.Length, 0))`, `distances[^1] = trackLength`. A track with an extra lap (+1.2 km) → an activity of 7.7 km instead of 6.5 km, a pace of 4:40 instead of 5:30. The algorithm **improved the result** — a direct violation of the PRD §5 Non-Goal.
- B reads FR-3 and SM-C1 ("do not cling to garbage", "do not optimise the share of the zone") and does the right product thing: if after the last Anchor the rest of the track does not fit into the remaining time at the sport's maximum speed, the track is longer than the real movement, it must be trimmed at a plausible length and the code `TRACK_LONGER_THAN_MOVEMENT` issued. Then the finish is **not** at the length of the track — and A's test on AD-8 fails.

**The result.** Two stories with tests that mutually exclude each other. Whoever merges second "fixes" the first one's test — and depending on the order of merging the product either inflates the distance or violates the declared invariant. No reviewer has anything to lean on: the spine is on A's side, the PRD on B's.

**The rule (AD-8 strengthened + a new AD-17).**
> Reformulate AD-8: monotonic non-decrease is an invariant **unconditionally**; the match of the finish with the length of the track is an invariant **only with respect to the used length of the track** `UsedTrackLength`, which is determined by one named step of the core. `UsedTrackLength` ≤ `track.Length`, and when it is smaller, the report **must** carry a code with a parameter (`TRACK_LONGER_THAN_MOVEMENT`, `trimmedMeters`). Plausibility is determined by data (the remaining time × the sport's maximum speed from `AlignmentOptions`), not by a constant. The symmetric case (the track is shorter than the real movement: the finish is reached long before the end of the activity) gives the code `TRACK_SHORTER_THAN_MOVEMENT` and it is **not** allowed to "draw in" distance outside the track. No story may be at once the owner of `UsedTrackLength` and the owner of the compatibility check.

---

## High

### A-05 — The boundary of the Measured zone has three sources and a wrong model

**The pair.** The story "Pace chart + Zone bar" (A) and the story "Map: Original/Repaired layers + the end point of the Measured zone" (B).

**The divergence.** The report carries **two** scalars: `MeasuredUntilSeconds` (the time of the last Anchor) and `GpsStallAtSeconds` (the detector's verdict). By the construction of `Aligner` it discards records with `time >= stall`, so `measuredUntil ≤ stall`, usually strictly less. EXPERIENCE gives A the text "a yellow band from 28:24 to the end", and Voice-and-Tone gives B the text "GPS froze at 22:10". A draws the band from `measuredUntilSeconds`; B puts the marker on the map from `gpsStallAtSeconds`, because that is the number in his warning line. The marker "here the Measured zone ended" (FR-8) and the start of the yellow band (FR-9) end up in different places 6 minutes apart, while hover synchronises the map with the chart.

**A deeper layer.** The spine and the code model the zone as a **prefix** ("up to `measuredUntil` measured, then calculated"). This is untrue for the ordinary case: the GPS may vanish in a tunnel at minute 3 and return at minute 7. Then there are several Estimated zones, and `MeasuredFraction = measuredUntil / elapsed` lies — it shows 95 % where really 60 % is measured. A draws one band at the end; B (DESIGN: `estimated` — "a segment on the map") highlights **every** gap between Anchors longer than the threshold. The legend and the band contradict the map, and SM-C1 (the share of the Measured zone) measures a number that corresponds to neither of the two drawings.

**The rule (AD-18, new).**
> The report carries zones as an **explicit list of intervals**: `zones: [{ startSeconds, endSeconds, kind: MEASURED | ESTIMATED }]`, covering `[0, elapsed]` with no gaps and no overlaps. `MeasuredFraction` is computed as the sum of the `MEASURED` intervals divided by `elapsed`. The scalars `measuredUntilSeconds` and `gpsStallAtSeconds` are **removed** from the contract; the time of the GPS freeze is a parameter of the code `GPS_STALL_DETECTED`, diagnostic, and is nowhere drawn as a zone boundary. All three representations (the chart band, the map segments, the badges) read the same list.

---

### A-06 — AD-7 is not protected from smoothing; the order of mutations of the series is not defined

**The pair.** The story "The Original's pauses (FR-5: during pauses the distance does not grow)" (A) and the story "Interpolation quality: smoothing the Estimated zone" (B).

**The divergence.** A carries out AD-7 literally and where AD-7 points a finger: "**Alignment** does not accrue distance within an interval" → A fixes `InterpolateDistances`, adds a test "the distance at the start and at the end of the pause is the same". It passes. B works downstream: `Smooth` is a symmetric moving average ±15/±60 s over the **whole** series, and B widens the window to remove the kinks at the Anchors. A symmetric window at the boundary of a 5-minute pause **smears** movement into the pause: the distance starts to grow 60 s before its end. Monotonicity (AD-8) is not violated, the finish is in place (AD-8), the Alignment did not accrue distance in the pause (AD-7 literally) — and yet in the finished file the athlete runs while the watch is paused.

**The result.** A's test passes (it checks the output of `InterpolateDistances`), FR-5 in the finished file is violated, Strava computes the pace during the pause. The root: the spine nowhere describes the **pipeline of mutations** of the distance series (interpolation → smoothing → monotonisation → assigning the finish) and does not say which invariants are checked at the **output of the pipeline** and which in between.

**The rule (AD-19, new).**
> The pipeline of transformations of the "time → distance" series is fixed and named in the spine: `interpolate → smooth → applyPauses → enforceMonotonicity → closeAtUsedTrackLength`. Every invariant (monotonicity, zero increment in pauses, the finish, the maximum instantaneous speed) is checked **at the output of the pipeline**, and the tests of the invariants live apart from the tests of the steps. Smoothing has no right to cross the boundary of a pause: the window is clipped by the intervals. Adding a step to the pipeline is a change of the spine.

---

### A-07 — Laps and `total_timer_time` are delegated to a layer that has no data

**The pair.** The story "Carrying over the Original's laps" (A, the spine's Deferred says "this is work inside the writer") and the story "Pauses → the core's models" (B, AD-7).

**The divergence.** `OriginalActivity` has neither `Pauses` nor `Laps`; `RepairResult` carries neither; `FitActivityWriter` currently writes `TotalTimerTime = elapsed` — so FR-6 ("total_timer_time takes pauses into account") is already unfulfilled, and fulfilling it "inside the writer" is **structurally impossible**. So:
- A adds `RepairResult.Laps` in the form of forwarded `LapMesg`-like records, because he has to write `lap` messages, and computes the lap's distance himself by sampling the series.
- B adds `OriginalActivity.Pauses` as `(Start, End)` per AD-7, and — by the same logic — `RepairReport.MovingSeconds`, because the pace must be computed over moving time.

Now the moving time exists in two places with different rounding and a different treatment of a pause touching the boundary of a record; `session.total_timer_time` in the file ≠ `movingSeconds` in the report. The pace on the hero card ≠ the pace in Strava. Plus the lap's distance is computed by the writer, not by the core — a second violation of AD-16 (A-03).

**The rule (AD-7 generalised).**
> Extend AD-7 from pauses to **all the interval structures of the Original**: pauses and laps live on `OriginalActivity` as lists of intervals, are read from the `event`/`lap` messages in `FitActivityReader`, and are carried into `RepairResult`. Any aggregate over an interval (a lap's distance, `total_timer_time`, averages within a lap) is computed **in the core** (see AD-16) and only transcribed by the writer. `FitActivityWriter` has no right to compute anything except converting FIT units.

---

### A-08 — Enums in the contract with no serialisation rule

**The pair.** The story "`/api/repair`" (A) and the story "Chart: pace for running, speed for cycling (FR-9)" (B).

**The divergence.** AD-4 sets `SCREAMING_SNAKE` for the **codes of errors and warnings** — and does not mention enums at all. The conventions say "JSON is camelCase (the default of `System.Text.Json`)". "The default of `System.Text.Json`" for an enum is a **number**. A returns `"sport": 1`; B expects `sport === 'CYCLING'` (because AD-4 has trained him to SCREAMING_SNAKE) or `'Cycling'` (because that is how the CLI prints `result.Sport`). The miss throws no error: a `switch` falls into `default` → the chart always shows the pace, and a cyclist sees "0:18 /km". The same hole — `TrackFormat` in the `inspect` response and the future `altitudeSource`, `zone.kind`.

**The rule (AD-4 strengthened).**
> AD-4 extends from codes to **every enumeration that crosses the contract**: enums are serialised as `SCREAMING_SNAKE` strings through one configured `JsonStringEnumConverter` with an explicit naming policy; numeric serialisation of an enum in the contract is forbidden. An enum's value is an `i18n` key just like a code (key = value, one to one). A contract test checks that the serialised response contains no numeric enum.

---

### A-09 — Three registries of codes with no equality test

**The pair.** The story "API error handling (AD-13 → ProblemDetails)" (A) and the story "The dictionary `i18n/uk.ts` + the warnings block" (B).

**The divergence.** The conventions say: "The codes of warnings and errors are `SCREAMING_SNAKE`, declared in **one place** in `RepairWarnings`". But `RepairWarnings` is a type of the core named "Warnings", and `FILE_TOO_LARGE` or `UNSUPPORTED_MEDIA_TYPE` physically cannot live in it: these errors are born in the shell **before** the core (AD-13). So A creates `ApiErrorCodes` — a second registry, entirely legally. B composes `uk.ts` from what he sees in the UI and writes the keys in whatever form is convenient to him: half from `RepairWarnings`, the rest invented (`fileTooBig`, `badFormat`). AD-4 requires the equality of keys and codes one to one, but nobody checks this equality — so the UI shows an empty line or a raw `UNSUPPORTED_MEDIA_TYPE` in the "File error" state that EXPERIENCE promised as "what happened + what to do".

**The rule (AD-20, new).**
> The single registry `FitFix.Core.FitFixCodes` declares **all** the codes — including those born in the shell. Every code declares: `severity` (see A-11), `category` (`FILE` | `SERVER`, see A-10) and the list of names of numeric parameters. `RepairWarnings` becomes a part of it or disappears. A CI test reads `uk.ts` and proves the **equality of the sets** of keys and codes in both directions; a missing translation fails the build, not an empty line. This makes AD-4 verifiable; without the test AD-4 is a wish.

---

### A-10 — HTTP statuses and the classification of errors

**The pair.** The story "Domain exceptions → ProblemDetails" (A) and the story "Dropzone states: file error vs the toast 'Something went wrong'" (B).

**The divergence.** AD-13 says the shell maps domain exceptions into `ProblemDetails` with a `code` field — and does not say **into which status**. A chooses 422 for the core's semantics (technically right). B implements the state table of EXPERIENCE, which distinguishes "File error" (a red border in the Dropzone + "Choose another") from "Server error" (a toast + "Try again"), and distinguishes them in the only way available to him — by the status: `400 → file error, the rest → server error`. A broken FIT arrives as 422 → the user sees the toast "Something went wrong / Try again", presses "Try again", gets the same, and nothing suggests to him to change the file. The most frequent error of the product gets the worst UX, although both implementers did reasonable things.

**The rule (AD-21, new).**
> The statuses are fixed in the spine: `400` — a violation of the shell's boundary (a missing part, an oversized file, the wrong kind of request), `422` — a semantic refusal of the core, `500` — unexpected. The front end **never** branches on the status: it branches on the `category` of the code from the AD-20 registry. All error responses, including those generated by the framework, have a `ProblemDetails` body with a `code` field (see A-13).

---

### A-11 — The severity of warnings does not exist

**The pair.** The story "UJ-1 edge case: do not let it be downloaded without confirmation" (A) and the story "UJ-2: an activity with no GPS → 'calculated 100 %'" (B).

**The divergence.** PRD UJ-1 requires a gate: "if the track clearly does not match the original, TrackBack warns and **does not let it be downloaded without confirmation**". UJ-2 requires that an activity with **no GPS point at all** be a normal successful scenario with the badge "calculated 100 %". Both generate warnings; the spine gives no sign of which of them is blocking.
- A has no criterion and blocks on the presence of **any** warning (the only thing visible in the contract is an array of strings). UJ-2 breaks: Оксана is forced to confirm a "danger" that does not exist.
- Or A blocks on the exact string `TRACK_FAR_FROM_ORIGINAL`, hard-coding the code in a component; then the next blocking code (`TRACK_LONGER_THAN_MOVEMENT` from A-04) will not get the gate, and the hole opens quietly.
- B, for his part, sees `NO_ORIGINAL_GPS` and `FEW_ANCHORS` side by side in one array and draws them the same — a red callout above the map, although the first is informational and the second means "better not trust the result".

**Incidentally.** The threshold `anchors.Count < 4` for `FEW_ANCHORS` is hard-coded in `Aligner` as a literal — a violation of AD-10 (see A-15).

**The rule (AD-22, new).**
> Every code in the AD-20 registry declares a `severity`: `INFO` (a normal course, UJ-2), `WARNING` (the result is valid but worth a look) and `BLOCKING` (the download only after an explicit confirmation). The download gate is implemented **once** in the UI as a function of `severity`, and no code is hard-coded in it. Adding a code without a `severity` is impossible by the construction of the type.

---

### A-12 — AD-13 against "the format by content"

**The pair.** The story "Limits and input validation in the shell" (A) and the story "Accepting GPX/TCX from different exporters" (B).

**The divergence.** AD-13 orders: "the 20 MB per file limit **and the content-type check** is done by the shell before the core is called". PRD §4.1 and FR-1 order the opposite: "The format is detected from the content, not only from the extension", and the code already implements it — `TrackReader.DetectFormat` sniffs the bytes. A carries out AD-13 literally and makes a `Content-Type` allow-list: `application/vnd.ant.fit`, `application/gpx+xml`, `application/vnd.garmin.tcx+xml`. For GPX from Garmin Connect and Komoot, browsers send `application/octet-stream`, `text/xml` or an empty string; for `.fit` — almost always `application/octet-stream`. The files the product promised to accept fly out with 415 **before** the core's sniffer sees the bytes — and they fly out with a code that is not in B's dictionary (A-09). B, who writes the Dropzone, puts `accept=".fit,.gpx,.tcx"`, sure that the server decides the type by content.

**The rule (AD-13 strengthened).**
> The shell checks **only** the size and the presence/number of multipart parts. The content type from the HTTP header and the file extension are **not an input** of any decision — the format is determined exclusively by sniffing in `FitFix.Core`, and `UNRECOGNIZED_FORMAT` is a semantic refusal of the core (422). Remove the words "the content-type check" from AD-13: they contradict FR-1 and directly break real exports.

---

### A-13 — Multipart with no contract; the 413 bypasses AD-4

**The pair.** The story "`POST /api/repair`: limits" (A) and the story "Sending two files from the front end" (B).

**The divergence.** The spine says only "multipart: original, track". Not said: the exact names of the parts, whether the order matters, what to do with a third part or a duplicate, and — above all — **whether the 20 MB limit is per file or per request**.
- A writes `[RequestSizeLimit(20 * 1024 * 1024)]` — the most direct reading of "a 20 MB limit per file", applied to the request. B sends two files of 12 MB each (a watch with a 12-hour ultra FIT is reality). The request flies out.
- And it flies out through **Kestrel**, before A's code: the body of the 413 is not a `ProblemDetails`, it has no `code` field. The whole chain AD-4 → AD-20 → the UI dictionary is unreachable for the most probable error of the product; B shows "Something went wrong".
- Mirror image: A sets the limit per part, forgetting the total, and the default `MultipartBodyLengthLimit` (128 MB) becomes the actual ceiling that nobody decided on.

**The rule (AD-23, new).**
> The multipart contract is fixed completely: the part names are `original` and `track` (the order does not matter), exactly one of each, extra parts are a refusal with a code. A limit of **20 MB per part** and an explicit limit of the total request (45 MB) are written in the spine. The Kestrel and `FormOptions` limits are set **above** the application's own check, so that the refusal is always produced by the application and always as a `ProblemDetails` with a `code`. An integration test: an oversized file gives a `ProblemDetails` with `FILE_TOO_LARGE`, not a bare 413.

---

### A-14 — AD-5 does not cover client-side thinning

**The pair.** The story "Map: two layers + a marker" (A) and the story "Chart + hover synchronisation" (B).

**The divergence.** AD-5 protects against divergence **on the server** ("the server does not thin; thinning for the map is done by the UI") — and leaves the client side with no rule at all, although thinning now lives exactly there.
- A thins 7200 points with the Douglas-Peucker algorithm (Leaflet otherwise lags) — the indexes of the original are destroyed, A keeps his own mapping.
- B thins the chart "every N-th" and emits `onHover(index)`, where `index` is the position in the chart's **thinned** array.

The marker on the map is no longer where the cursor is on the chart — exactly the breakage AD-5 declared prevented. And it is the worse for looking "almost working": at the start of the activity the shift is a few seconds, at the end — minutes.

**The rule (AD-5 strengthened).**
> Any client-side thinning **keeps** on every remaining point its source index `i` of the Original's record. All events between components (hover, the map marker, zone boundaries, hints) carry **only** `i`, never a position in a derived array. Thinning is implemented by one hook and one function; two different thinning strategies in one application are forbidden.

---

### A-15 — AD-10 violated by its own code: the CLI and the API give different distances

**The pair.** The story "`/api/repair`" (A) and the story "CLI `fitfix repair` (FR-12)" (B).

**The divergence.** AD-10 requires: "all thresholds live in `AlignmentOptions`". In the existing code **outside** `AlignmentOptions` live thresholds that directly affect the result:

| Constant | Where | How it affects |
| --- | --- | --- |
| `minSpacingMeters = 0.3` | a **default parameter** of `ReferenceTrack.FromPoints`, `TrackReader.ReadReferenceTrack`, `ReadReferenceTrackFile` | de-duplication → the **track length** → the activity's distance |
| `DeviceDistanceStallWindowSeconds = 10` | `RepairService` | which zeros of power stay in the file (FR-6) |
| `SpeedWindowRecords = 3` | `RepairService` | the speed in every record and `avg_speed` |
| `anchors.Count < 4` | `Aligner` | whether the warning `FEW_ANCHORS` appears |

The worst is the first: it is a **default parameter**, so every call site chooses the value silently. A calls `ReadReferenceTrack(stream)` → 0.3. B, profiling the CLI on a 12-hour file, passes `1.0` and halves the projection time — a local, well-motivated change fully "within his story". Now the same two files give 6.52 km in the CLI and 6.54 km in the UI: FR-12 ("the same result as in the UI") is violated, and nobody looks in the direction of de-duplication, because it is not an "algorithm threshold" but a "file-reading detail".

**The rule (AD-10 strengthened).**
> No numeric literal that affects the output exists outside `AlignmentOptions` — including the track's de-duplication step, the speed windows, the zero-power window and the `FEW_ANCHORS` threshold. **Default values of parameters that affect the output are forbidden**: a call always passes `AlignmentOptions` explicitly. The CLI and the API build the options through one factory. A mandatory equivalence test: on the same pair of files the CLI and the API give a **byte-for-byte identical** FIT and an identical report.

---

### A-16 — AD-4 violated by its own code: Ukrainian strings in the core

**The pair.** The story "Domain exceptions → ProblemDetails" (A) and the story "Dictionary + error texts" (B).

**The divergence.** AD-4: "Human strings exist **only** in `web/src/i18n/uk.ts`". Already today `FitFix.Core` throws Ukrainian human strings: `InvalidFitFileException("Це не схоже на FIT-активність: немає record-повідомлень.")`, `InvalidTrackFileException("Не вдалося розпізнати формат треку: очікується FIT, GPX або TCX.")`, `ArgumentException("Еталонний трек має містити принаймні 2 різні точки.")` — and these are **exactly the same** texts that EXPERIENCE wrote out for the UI. Besides, the CLI has its own set of Ukrainian strings in `Program.cs`.
- A, mapping an exception, does the most natural: `ProblemDetails.detail = exception.Message`. The text is already in Ukrainian and already right — why lose it.
- B writes the same text into `uk.ts` under the code's key.

Now the same string lives in two places and diverges on the first tone fix ("Try exporting the original from Strava" added only in `uk.ts`). The English localisation that AD-4 promised to make "mechanical work" (Deferred) becomes impossible: half the texts come from the server. The variant where A does not forget to clean `detail` does not save it: the spine contains no rule, so a reviewer has no ground to demand cleaning.

**The rule (AD-4 strengthened).**
> The core's domain exceptions carry a `Code` from the AD-20 registry and a dictionary of numeric parameters; the text of the exception is English, for the developer, and **never** crosses the process boundary: `ProblemDetails.detail` is not filled from `exception.Message`, `title` is a constant. Human strings live **one dictionary per shell**: `web/src/i18n/uk.ts` for the SPA and a separate resource file for the CLI; `FitFix.Core` contains no human strings. A test: no literal in `FitFix.Core` contains Cyrillic characters outside XML docs and comments.

---

### A-17 — AD-5 × SM-3: a response with no size budget

**The pair.** The story "Preview series in `/api/repair`" (A) and the story "Performance: SM-3 on a 2-hour activity" (B).

**The divergence.** AD-5 forbids thinning on the server and demands **full** series of length N. AD-11 demands a synchronous response within 3 s. For a 2-hour activity N ≈ 7200, and at least eight series are needed (time, distance, speed/pace repaired and original, heart rate, lat/lon repaired, lat/lon original, altitude). JSON with 14-digit coordinates is tens of megabytes, plus the FIT's base64 (+33 %), plus serialisation and parsing on the browser side. A carries out AD-5 literally and returns everything. B, measuring SM-3, sees that the budget is eaten not by the algorithm (the spike: ~0.1 s) but by serialisation and transfer — and does the only thing lying on the surface: thins "only the map layer, only for large activities". A direct violation of AD-5, done to fulfil SM-3.

**The result.** Two ADs pull in different directions on real data, and the implementer is forced to choose which to violate. The spine contains neither a budget for the response size, nor a permitted way of compression, nor a list of series (the list itself is a separate hole: A and B will compose different sets, and the symmetry "repaired/original" is set nowhere).

**The rule (AD-24, new).**
> The spine lists the **exact** set of series and the type of each, the same for the Original and the Repaired activity where that makes sense, and explicitly asymmetric where it does not. A budget is set: the `/api/repair` response ≤ 8 MB on the compressed wire for a 2-hour activity. If full resolution does not hold the budget, the **only** permitted way is one with no loss of the index: integer quantisation (coordinates 1e-5 degrees, distance in metres, time in seconds from the start) and a mandatory `gzip`/`br`; thinning on the server stays forbidden. A test on a synthetic 2-hour fixture checks both the time (SM-3) and the size.

---

## Medium / Low

### A-18 — Altitude: two owners (medium)

**The pair.** The story "Generating the FIT: altitude from the track with a shift (FR-6)" (A) and the story "The altitude chart / elevation in the report" (B).

**The divergence.** FR-6 formulates the choice **at the level of the activity**: "Altitude comes from the track (if present) … Otherwise it comes from the Original". The code implements it **at the level of a record**: `position.Altitude is {} alt ? alt + offset : source.Altitude`. A GPX with partial `<ele>` (a common thing in route editors) gives a series that jumps between two frames of reference shifted by tens of metres: a sawtooth in the file, a phantom elevation gain in Strava. A keeps the per-record fallback (that is how the code is written); B for the chart implements the choice "all from the track or all from the original" (that is how FR-6 is written). The chart is smooth, the file is a sawtooth, the elevation gain in the UI and in Strava differs. Separately: `total_ascent`/`total_descent` has no owner at all — neither FR-6 nor the spine mentions them, so Strava either computes it itself or shows zero, and nobody decided what is right.

**The rule (AD-25, new).**
> The source of altitude is chosen **once per activity** (`TRACK` | `ORIGINAL` | `NONE`) and put into the report as `altitudeSource`; mixing two sources within one activity is forbidden. A track is considered a source of altitude only if at least 90 % of its points have altitude; otherwise `ORIGINAL`. The shift is computed not from the first point but as the median of the difference over the zone of confident overlap (otherwise one noisy first point shifts the whole profile). `total_ascent`/`total_descent` are computed in the core in `ActivitySummary` (AD-16) and written to `session`.

### A-19 — Local time: the decision is in the memlog, not in the spine (medium)

**The pair.** The story "`/api/repair`" (A) and the story "CLI" (B); plus the story "Hero card: the activity's date".

**The divergence.** `.memlog.md` contains the decision: "The local-time offset for `activity.local_timestamp` is taken from the original's `ActivityMesg`, otherwise 0". The spine does not have it. The model has no field. `FitActivityReader` does **not** read `ActivityMesg`. `FitActivityWriter.Write` takes `utcOffsetSeconds` **as a parameter with the value 0**, and the CLI does not pass it. So: A, finding no source, passes the offset sent by the browser (`Date.getTimezoneOffset()`) — which is wrong for a file recorded in another time zone, and besides makes the core dependent on the client's environment; B leaves 0, and Strava shows the run at 03:00. FR-12 ("the same result") is violated. Mirror image in the preview: AD-6 requires UTC in the contract, and the UI formats "19 Nov" in the **browser's** zone — one more zone, a third.

**The rule (AD-26, new).**
> `OriginalActivity.UtcOffsetSeconds` is part of the core's model, read by `FitActivityReader` from `ActivityMesg` (`local_timestamp - timestamp`), otherwise 0. `FitActivityWriter` takes the offset **from the model**; the writer has no offset parameter. No shell has the right to tell the core a time zone. The contract carries the UTC instant **and** the Original's `utcOffsetSeconds`; the UI renders the date and the time of the activity in its own zone, never in the browser's zone.

### A-20 — The file name: three implementations (medium)

**The pair.** The story "FR-11 download" on the front end (A) and the story "`/api/repair`" (B); the CLI is a third implementation that already exists.

**The divergence.** FR-11 sets the template `<original name>_fixed.fit` and says nothing about who builds it. B, holding `IFormFile.FileName` in his hands, adds `fileName` to the response — natural and convenient, but this is the only place where the server touches the user's file name, which contradicts the spirit of AD-9 (the names of uploaded files are sensitive, they cannot even be logged) and brings along path sanitisation that nobody thought about. A builds the name on the client from `File.name`. The divergence is in the details: `Run.fit` → `Run_fixed.fit` (the extension cut off) or `Run.fit_fixed.fit` (not cut off); what to do with spaces, Cyrillic, `../`. If the server field wins — the Blob on the front end is named `download.fit`.

**The rule (AD-27, new).**
> The name of the output file is built by **the shell that hands the file over**, by a rule written in the spine once: take the Original's base name without the extension, keep `[\p{L}\p{N}_-]`, replace the rest with `_`, trim to 64 characters, add `_fixed.fit`; an empty result → `activity_fixed.fit`. The API **does not return** a file name (AD-9). The rule is implemented as one function and used by both the CLI and the front end; tests on Cyrillic, spaces and a double extension are mandatory.

### A-21 — FR-3: only the start; the direction of the track has no owner (medium)

**The pair.** The story "FR-3 compatibility check" (A) and the story "Anchor search" (B).

**The divergence.** FR-3 describes one check — the distance from the **first valid GPS point** of the Original to the track. The code does exactly that. What nobody checks: a track recorded **in the opposite direction** (the same loop, a different order of points). The start 10 m from the track → the check passes; `Aligner` collects a monotonic chain of Anchors, because monotonicity is measured **along the track**, not geographically, and gets a set of anchors that geometrically crawls against the real movement. We get plausible numbers and wrong geometry — the worst possible result for a product whose promise is "you can be trusted". A does not add a direction check (there is none in FR-3); B does not add it (his story is Anchors, and the Anchors "work").

**The rule (AD-28, new).**
> The compatibility check is one named function of the core with an **enumerated** set of checks, each with its own code: closeness of the start (`TRACK_FAR_FROM_ORIGINAL`), consistency of direction (the correlation of movement along the track with the Original's movement on the first reliable Anchors → `TRACK_REVERSED`), plausibility of the length against `elapsed × maxSpeed` (`TRACK_LONGER_THAN_MOVEMENT` / `TRACK_SHORTER_THAN_MOVEMENT`, see A-04). `Aligner` **consumes** its result and does not pre-compute any of the checks.

### A-22 — "No value" is encoded in two ways (medium)

**The pair.** The story "The report in the contract" (A) and the story "Rendering the metrics" (B).

**The divergence.** AD-5 requires `null` for gaps — **in series**. About scalars nothing is said, and the existing code is already inconsistent: `OriginalPaceSecondsPerKm` at a zero distance → `null`, `RepairedPaceSecondsPerKm` → `0`. Likewise `OriginalDistanceMeters = original.RecordedDistance ?? 0` — "no data" and "zero metres" are glued into one value (and for UJ-2, Оксана with no GPS, that is a normal state). B renders `0` as a valid value: "0:00 /km", "0.00 km → 6.54 km" — instead of "—". The delta card shows a growth of +∞ %.

**The rule (AD-29, new).**
> The absence of a value is encoded **exclusively** by `null` — in series and in scalars alike. `0`, `-1`, `NaN` as a sign of absence are forbidden; `0` always means "measured zero". The UI has one symbol of absence (`—`) and never renders a delta if one of the sides is `null`.

### A-23 — `GET /health` has no contract (low)

**The pair.** The story "the `/health` endpoint" (A) and the story "`compose.yaml` with a healthcheck" (B). A returns `200 text/plain "OK"`; B writes `test: curl -f localhost:8080/health | jq -e .status` or expects `{"status":"ok"}` → the healthcheck kills a container that works.

**The rule.** The body of `/health` is fixed in the spine: `200 application/json {"status":"ok"}`, with no calls to the core or the file system; `compose.yaml` checks only the status code.

### A-24 — AD-8 is satisfied by a teleport (medium)

**The pair.** The story "Alignment invariants: tests of monotonicity and the finish" (A) and the story "Result quality: no jumps of speed" (B).

**The divergence.** `EnforceMonotonicity` assigns `distances[^1] = trackLength` **on top of** the series. If after smoothing the second-to-last value is 40 m short of the track's length, the last second of the activity contains 40 m — 144 km/h. `ComputeSpeeds` smears this over three records, so about 13 m/s for a runner goes into the file. A writes a test "the last value **exactly** equals the track's length" (that is how AD-8 is worded) and fixes the behaviour. B adds a limit of the instantaneous speed by the sport's maximum — and A's test fails. Mirror image: the same `Math.Max(running, ...)` turns a smoothed dip into a **plateau**, that is, a stretch of zero speed that Strava treats as a stop in the middle of a run.

**The rule (AD-8, a third clause).**
> The finish is reached by **distributing the remainder** over the last Estimated interval, not by assigning it to the last sample. The list of invariants checked at the output of the pipeline (AD-19) is extended with the maximum instantaneous speed (the sport's maximum from `AlignmentOptions`) and the absence of a zero-speed plateau outside pause intervals. "Monotonic + exactly at the finish" is not a sufficient condition of correctness and cannot be satisfied by a teleport.

---

## Where the spine says "what" but not "who"

| The entity | How many implementers will make it | The consequence | Closed by |
| --- | --- | --- | --- |
| Distance "before" | 2 (the report from `RecordedDistance`; the chart integrates the original positions) | the hero card ≠ the chart | AD-16 |
| Distance "after" | 3 (`RepairedDistanceMeters`, `TrackLengthMeters`, `records[^1].Distance` in the FIT) | the equality is only accidental | AD-16, AD-17 |
| Moving time / `total_timer_time` | 2 (the writer, the report) — or 0 | the pace in Strava ≠ the pace in the UI | AD-7 generalised, AD-16 |
| Average heart rate | 2 (`ApplyAverages`, the report) | TrackBack and Strava show different values | AD-16 |
| The boundary of the Measured zone | 3 (`measuredUntil`, `gpsStallAt`, gaps between Anchors) | the map ≠ the chart ≠ the badge | AD-18 |
| Altitude | 2 (a per-record fallback; a choice of source) | a sawtooth in the file, smooth in the UI | AD-25 |
| `total_ascent` | **0** | Strava shows zero | AD-25 |
| The direction of the track | **0** | plausible numbers, wrong geometry | AD-28 |
| The length of the track that is used | 1, but with opposite requirements | an inflated distance or a broken invariant | AD-17 |
| The shell's error codes | 2 registries + 1 dictionary | empty messages in the UI | AD-20 |
| The severity of a warning | **0** | the UJ-1 gate is either absent or breaks UJ-2 | AD-22 |
| The file name | 3 (CLI, API, front end) | different names, zero sanitisation | AD-27 |
| The track's de-duplication step | as many as there are call sites | CLI ≠ API (FR-12) | AD-10 strengthened |
| Local time | 0 in the spine, 3 possible in the code | a wrong date of the activity | AD-26 |
| Thinning for the map | 2 strategies in the UI | the hover marker is in the wrong place | AD-5 strengthened |

## What to do with the spine

1. **Immediately (blocks Epics & Stories):** A-01, A-02, A-03, A-04. Until the shape of `RepairResponse`/`InspectResponse` and the owner of the aggregates are written, any split into stories splits **the same** work twice. A-04 also requires a product decision (PRD OQ-1) — it cannot be closed one-sidedly in the architecture.
2. **Before the first preview story:** A-05, A-08, A-09, A-10, A-11, A-14, A-17.
3. **Before the first algorithm story:** A-06, A-07, A-15, A-24.
4. **Before the first shell story:** A-12, A-13, A-16.
5. **Fix the contradictions in the spine's text:** AD-13 ("the content-type check" — remove, A-12), AD-8 (reformulate, A-04 + A-24), AD-4 (extend to enums and to the core, A-08 + A-16), the convention "codes are declared in one place in `RepairWarnings`" (the type's name contradicts its role, A-09).
6. **Systemic:** `.memlog.md` contains at least one decision that did not reach the spine (A-19). Before closing the spine it is worth going through the memlog line by line and checking that every `(decision)` has its reflection in an AD or in Deferred — the implementer reads the spine, not the memlog.

**What is not in this report.** Assessments of the stack, the versions and the split into projects: they withstand an adversarial look. The direction of dependencies (AD-1), stateless (AD-3), one origin (AD-12), the ban on geodata in logs (AD-9) and synchronicity (AD-11) are formulated so that two implementers really will not diverge. The holes are exactly where the spine passes from prohibitions to shared data.
