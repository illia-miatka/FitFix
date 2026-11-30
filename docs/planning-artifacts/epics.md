---
status: final
stepsCompleted: [1, 2, 3, 4]
inputDocuments:
  - prds/prd-fitfix-2026-11-19/prd.md
  - architecture/architecture-fitfix-2026-11-19/ARCHITECTURE-SPINE.md
  - architecture/architecture-fitfix-2026-11-19/.memlog.md
  - ux-designs/ux-fitfix-2026-11-19/DESIGN.md
  - ux-designs/ux-fitfix-2026-11-19/EXPERIENCE.md
  - briefs/brief-fitfix-2026-11-19/product-brief.md
  - ../spikes/spike-dotnet-fit-sdk-2026-11-19.md
  - "code: src/FitFix.Core, src/FitFix.Cli, tests/FitFix.Core.Tests"
---

# TrackBack - Epic Breakdown

> Written as FitFix; the product is TrackBack since 2026-11-30. Code names (`FitFix.*`) are unchanged. Epics 1–3 were written in Ukrainian on 2026-11-19 and translated into English on 2026-11-30; epics 5–8 were written in English.

## Overview

This document breaks the requirements of the PRD, the UX contract and the architecture spine down into implementable stories.

**Important about the state of the project:** the architecture does **not** provide a starter template — the repository already exists. The core (`FitFix.Core`), the CLI (`FitFix.Cli`) and 25 tests are written and green. So Epic 1 Story 1 is not about standing up a project from scratch but about bringing the existing core into line with the spine.

## Requirements Inventory

### Functional Requirements

FR1: The user uploads the Original — a FIT activity of up to 20 MB. A file with no record messages or with an invalid header is rejected; a FIT with partly or entirely missing coordinates is accepted.
FR2: The user uploads the Reference track in FIT, GPX (track or route) or TCX format. A track with fewer than 2 points is rejected. The track's timestamps do not affect the result.
FR3: The system checks the geographic link between the track and the Original: an Original whose start is farther than 2 km from the track gives the warning `TRACK_FAR_FROM_ORIGINAL`; a complete absence of GPS in the Original gives `NO_ORIGINAL_GPS` and a fully Estimated Alignment.
FR4: The system projects the Original's GPS points onto the track and accepts an Anchor at a deviation ≤ 20 m, monotonically along the track, within the sport's maximum speed (running 7, cycling 25, other 15 m/s). Frozen GPS points do not become Anchors.
FR5: Between Anchors and after the last one, the distance is distributed in proportion to moving time, taking the Original's pauses into account. The "time → distance" function is monotonically non-decreasing; during pauses the distance does not grow; the first point is the start of the track, the last is the chosen length of the track.
FR6: The system generates a FIT with the same timestamps as the Original. All heart_rate, power, cadence, temperature are kept at the same timestamps. `total_elapsed_time` equals the Original's (±1 s), `total_timer_time` takes pauses into account, `total_distance` equals the chosen length of the track (±0.5 %). The Original's laps are kept in time with recomputed distances. Zero power derived from broken GPS is not carried over. Altitude comes from the track with a shift to the Original's start.
FR7: The UI shows distance, total time, average pace or speed and average heart rate for the Original and the Repaired activity.
FR8: The UI shows on a map the Original GPS track (dashed, muted) and the Repaired one (bright), the start, the finish and the boundary of the last Measured zone; there are layer toggles.
FR9: The UI shows a chart over time: the pace (the speed for cycling) of the Repaired activity and of the Original, the heart rate, and a Measured/Estimated zone band. Hovering the chart highlights the position on the map.
FR10: The UI shows all warnings of the Report in plain Ukrainian.
FR11: The user downloads the Repaired activity as `<original name>_fixed.fit`.
FR12: A developer runs `fitfix repair ORIGINAL TRACK -o OUT` and gets the same result as in the UI.
FR13: *(outside the MVP)* Sign-in with Strava (OAuth2).
FR14: *(outside the MVP)* Choosing a Strava activity as the Original through the Streams API.
FR15: *(outside the MVP)* Uploading the Repaired activity to Strava through the Uploads API.

### NonFunctional Requirements

NFR1: Processing a two-hour activity takes less than 3 s on the server (SM-3).
NFR2: 100 % of generated files pass a re-parse and contain correct session, lap and activity (SM-2).
NFR3: The average pace in the Measured zone differs from the Original by no more than 5 % (SM-1).
NFR4: The service is stateless: uploaded files are not written to disk and do not live between requests.
NFR5: No accounts, no processing history, no personal data in v1.
NFR6: The interface is in Ukrainian; all strings are in a dictionary, and the structure is ready for English without changing the contract.
NFR7: The application comes up with one command, `docker compose up`, from one image.
NFR8: From opening the page to downloading the file takes less than 60 s for a new user.
NFR9: Optimising the share of the Measured zone by widening thresholds is forbidden (SM-C1).
NFR10: Logs never contain coordinates, file contents or the names of uploaded files.
NFR11: Accessibility: keyboard control, text contrast ≥ 4.5:1 on surfaces, zone colours doubled by text, `prefers-reduced-motion` switches animations off.
NFR12: Responsiveness: desktop first (a 1200 px container), mobile below 768 px — one column, a 320 px map.

### Additional Requirements

- **There is no starter template.** The repository and the core already exist; `FitFix.Api` and `web/` are not created yet. The first story of each of those epics creates the project inside the existing solution, not from scratch.
- AD-14: all response bodies are hand-written record DTOs in `FitFix.Api/Contracts`; the core's domain types are never serialised; there are no derived values in the contract; enums are strings.
- AD-15: `/api/inspect` accepts a mandatory `role` (original/track) and returns a discriminated response; all the numbers are computed by the same core models as in `/api/repair`.
- AD-16: all activity totals are computed by the core in `ActivitySummary`; the writer and the DTOs only transcribe.
- AD-17: the core computes both the full length of the track and `UsedTrackLength`; a divergence gives `TRACK_LONGER_THAN_ACTIVITY` of level blocking; the full length is taken only upon confirmation through `trackLengthMode=full`.
- AD-18: one registry of codes with levels in the core; every domain exception inherits `FitFixException` and carries a `Code`; `ArgumentException` for user data is forbidden.
- AD-19: the written FIT has a fixed order of messages; `activity.local_timestamp` is taken from the Original's offset; the CLI and the API pass it the same way.
- AD-20: the Report carries `Zones` — a list of intervals (Start, End, Kind); the "zone = prefix" model is forbidden.
- AD-21: the smoothing window is clipped by the boundaries of pauses; monotonicity is checked after smoothing.
- AD-22: every error is a `ProblemDetails` with a `code` field, including 413 and 500; the download gate fires only on warnings of level blocking.
- AD-23: thinning only in the UI, keeping the original index; the response is compressed.
- AD-24: `OriginalActivity` carries `Laps`; the core recomputes their distances.
- AD-12: one image, a multi-stage build (node → the front end, dotnet publish → the API), ASP.NET serves the static files and `/api/*`, unknown paths → `index.html`, CORS is not configured.
- Operations: the container runs as the user `app`, the file system is read-only, healthcheck `GET /health`, the variables `FITFIX_MAX_UPLOAD_BYTES`, `FITFIX_MAX_RESPONSE_BYTES`, `FITFIX_LOG_LEVEL`, `ASPNETCORE_HTTP_PORTS`.
- CI: GitHub Actions on every push — `dotnet test`, `npm ci`, `tsc --noEmit`, `npm run build`.
- Mandatory contract tests: the shape of a DTO (AD-14), the equality of the code registry and the i18n dictionary (AD-18), the order of messages and the totals of the FIT (AD-19), the match of session values with the report (AD-16).
- **Technical debt from the spike and the reviews:** the thresholds `minSpacingMeters`, `DeviceDistanceStallWindowSeconds`, `SpeedWindowRecords` and `anchors.Count < 4` live outside `AlignmentOptions` — a violation of AD-10; pauses, laps and `ActivitySummary` are absent from the model; exceptions carry Ukrainian texts instead of codes.
- **An open question that blocks the writer's story:** whether to carry the Original's `file_id` (the watch's maker and model) over — `Manufacturer.Development` is hard-coded now, so Strava shows the activity with no device.

### UX Design Requirements

UX-DR1: Implement the design tokens of DESIGN.md as a Tailwind theme: 11 colours (`bg`, `surface`, `surface-raised`, `border`, `text`, `text-muted`, `accent`, `original`, `estimated`, `heart`, `danger`, `info`), 4 radii, a 4 px spacing scale.
UX-DR2: Wire in the fonts `@fontsource/unbounded` (display) and `@fontsource/manrope` (body) with Cyrillic support; metrics with `font-feature: tnum`.
UX-DR3: The **Dropzone** component: an icon, the role's title, a hint of the formats, drag-over highlights the border in `accent`, the "filled" state shows the file name, date, duration, distance and a clear button, the "parsing" state a skeleton, the error state a red border with text and "Choose another" («Обрати інший»).
UX-DR4: The **Metric delta** component: «3,91 км → 6,54 км» with the new value in the `accent` colour.
UX-DR5: The **Zone bar** component: a horizontal bar over the whole duration, `accent` for the Measured zone, `estimated` for the Estimated one.
UX-DR6: The **Warning callout** component: a left stripe in `estimated` or `danger`, an icon, one sentence.
UX-DR7: The **Map** component on react-leaflet with an OpenStreetMap basemap darkened in CSS, two layers (a dashed Original, a bright Repaired one), start and finish markers and layer toggles.
UX-DR8: The **Chart** component on Recharts: pace and heart rate over time, hover synchronisation with the map through a shared record index.
UX-DR9: One page with three states — Upload, Processing, Result — with no router; the CTA is inactive until both files are there; the Processing state lasts 1–3 s.
UX-DR10: The dictionary `i18n/uk.ts` with all strings; the keys equal the codes of warnings and errors; the tone is short, informal «ти», an error = what happened + what to do.
UX-DR11: Accessibility: a Dropzone as a `button` with an `aria-label` and Tab/Enter/Space support; the zone colours doubled by text and a legend; `prefers-reduced-motion` switches animations off.
UX-DR12: A responsive grid: desktop — a 1200 px container, the result in two columns (map 7/12, metrics 5/12), the chart full width; mobile < 768 px — one column, a 320 px map.
UX-DR13: The result's hero card with a soft lime glow (a 6 % radial gradient); `accent` takes no more than 10 % of the screen area and is not used for decoration. (Superseded on 2026-11-30 by the poster style: see `DESIGN.md`.)
UX-DR14: The server error screen is a toast «Щось пішло не так» ("Something went wrong") with the action «Спробувати ще» ("Try again"); the button «Залити у Strava — незабаром» ("Upload to Strava — coming soon") is present but inactive.
UX-DR15: The map is keyboard-controlled: arrows pan, there are zoom buttons, the start and finish markers take focus, Enter opens the label. Dragging is not the only way to move the map (WCAG 2.1.1, 2.5.7).
UX-DR16: The chart is keyboard-controlled: arrows move the position along the points, focus shows the value and highlights the point on the map the same way hover does; there is a "Table" toggle with the same data series.
UX-DR17: The map's layer toggles are buttons with `aria-pressed`, a visible focus and a label that matches the visible text; no action is available through hover alone.
UX-DR18: Series on the chart and on the map differ by line style (repaired solid, original dashed) and by direct labels, not by hue alone.
UX-DR19: The chart thins the series before rendering to ≤ 1000 points, keeping the original record index for every point.

### FR Coverage Map

| FR | Epic | Where it is realised |
| --- | --- | --- |
| FR1 Accepting the Original | Epic 2 | `/api/inspect` + Dropzone, the size limit in the shell |
| FR2 Accepting the Reference track | Epic 2 | `/api/inspect` with the role `track`, detecting the format from the content in the core |
| FR3 Compatibility check | Epic 1 | Spike cleaning (1.4) before the check; `TRACK_FAR_FROM_ORIGINAL` of level blocking, `NO_ORIGINAL_GPS` — info; the download gate — story 3.5 |
| FR4 Finding Anchors | Epic 1 | `Aligner`, thresholds in `AlignmentOptions` |
| FR5 Interpolation and smoothing | Epic 1 | `RepairService`, pauses as intervals, the boundaries of the smoothing window |
| FR6 Generating the Repaired activity | Epic 1 | `FitActivityWriter` + `ActivitySummary`, laps, local_timestamp |
| FR7 Metric cards | Epic 3 | The hero card with deltas |
| FR8 Map | Epic 3 | react-leaflet, two layers, the boundary of the Measured zone |
| FR9 Chart over time | Epic 3 | Recharts + Zone bar, hover synchronisation |
| FR10 Warnings | Epic 3 | Warning callout + the dictionary; the codes come from Epic 1 |
| FR11 Downloading the FIT | Epic 2 | A Blob from base64, the name `<original>_fixed.fit` |
| FR12 CLI | Epic 1 | `fitfix repair`, the same `AlignmentOptions` as the API |
| FR13–FR15 Strava | Epic 4 | Outside the MVP, stories are not cut |

## Epic List

### Epic 1: A repair that can be trusted
Ілля repairs his runs today — through the CLI, with no server and no browser — and the result matches the architectural contract: pauses do not inflate the distance, laps are carried over, one place computes the totals, zones are explicit, exceptions carry codes instead of texts. This also includes closing the technical debt (thresholds in `AlignmentOptions`) and a CI that catches regressions of the algorithm.
**FRs covered:** FR3, FR4, FR5, FR6, FR12
**Also fulfils:** NFR1, NFR2, NFR3, NFR9, AD-7, AD-8, AD-10, AD-16, AD-17, AD-18, AD-19, AD-20, AD-21, AD-24

### Epic 2: Repair in the browser
A person with no terminal opens the page, drags two files in, presses "Repair" and takes a correct FIT. The application comes up with one command. There is no preview yet: the result screen shows the metrics as numbers and a download button.
**FRs covered:** FR1, FR2, FR11
**Also fulfils:** NFR4, NFR6, NFR7, NFR10, AD-3, AD-9, AD-11, AD-12, AD-13, AD-14, AD-15, AD-22

### Epic 3: A preview that can be trusted
The user sees "before → after", a map with the broken and the repaired tracks, a pace and heart-rate chart with a zone band, and warnings in human language — and decides consciously about an over-long track before downloading. This is the climax of UJ-1.
**FRs covered:** FR7, FR8, FR9, FR10
**Also fulfils:** NFR8, NFR11, NFR12, AD-5, AD-6, AD-20, AD-23, UX-DR1…UX-DR14

**On the overlap of Epics 2 and 3.** Both change `web/`. Merging them into one epic was considered and deliberately rejected: Epic 2 builds the skeleton (the three states of the page, the dropzones, the file download), Epic 3 adds new components inside the result state — the map, the chart, the callout. That is accretion, not a rewrite of the same files, and after Epic 2 the product already has a value of its own: a person with no terminal gets a repaired FIT. If Epic 3 reworked the dropzones or the API contract, the epics would have to be merged.

### Epic 4: Strava *(outside the MVP)*
Sign-in with Strava, choosing an activity as the Original from the Streams API, uploading the repaired one back. Architecturally prepared (AD-2); stories are not cut.
**FRs covered:** FR13, FR14, FR15

### Epic 5: Repair only what is broken
The Reference track may cover only the stretch where the GPS lied: 5 broken kilometres out of 50 are repaired with a piece of the route, not by tracing all 50. The service recognises a fragment itself and asks for confirmation before applying it. The last story — drawing the missing stretch right on the map — leans on the Epic 3 map; the rest do not depend on it. Cut on 2026-11-23 after story 1.12, which left the Original's own geometry where the watch wrote the truth.
**FRs covered:** FR4, FR5
**Also fulfils:** AD-17, AD-22, AD-26, AD-27

---

## Epic 1: A repair that can be trusted

Ілля repairs his runs today — through the CLI, with no server and no browser — and the result matches the architectural contract: garbage does not get into the calculation, pauses do not inflate the distance, laps are carried over, one place computes the totals, zones are explicit, exceptions carry codes instead of texts.

**FRs:** FR3, FR4, FR5, FR6, FR12 · **AD:** AD-7, AD-8, AD-10, AD-16, AD-17, AD-18, AD-19, AD-20, AD-21, AD-24

### Story 1.1: Regressions of the algorithm are caught by CI

As a solo developer,
I want every push to be checked automatically,
So that a change in the algorithm does not break a result I have already proven with tests.

**Acceptance Criteria:**

**Given** a repository on GitHub with a `dotnet test` that passes locally
**When** I push a commit to any branch
**Then** GitHub Actions runs `dotnet test` on .NET 10 and marks the commit
**And** a red test makes the check fail, and its result is visible in the list of commits

**Given** the workflow file
**When** it runs
**Then** it contains no steps for the front end, because `web/` does not exist yet — they are added in Epic 2

### Story 1.2: Every refusal of the core has a code

As a developer,
I want every exception of the core to carry a stable code and a level,
So that the shell can translate it and the interface can decide whether to block the download.

**Acceptance Criteria:**

**Given** `FitFix.Core` with exceptions that carry Ukrainian texts
**When** the story is done
**Then** there is one registry of codes, in which every code has a level `blocking` or `info`
**And** every domain exception inherits `FitFixException` and carries a `Code`
**And** no `ArgumentException` thrown because of user data is left in the core

**Given** the registry of codes
**When** a test checks it
**Then** `TRACK_FAR_FROM_ORIGINAL` has the level `blocking` — a track from another city cannot be downloaded without confirmation (UJ-1, the edge case)
**And** `NO_ORIGINAL_GPS` has the level `info`, because it is a normal scenario of UJ-2

**Given** the existing tests
**When** the story is done
**Then** all of them stay green and the expected numbers do not change

### Story 1.3: No threshold outside the options

As a developer,
I want every numeric threshold to live in `AlignmentOptions`,
So that the CLI and the API do not give different distances on the same files.

**Acceptance Criteria:**

**Given** the thresholds `minSpacingMeters`, the window of the device-distance check, the speed-estimation window and the minimum number of Anchors
**When** the story is done
**Then** all of them are read from `AlignmentOptions`
**And** no public method of the core has a numeric parameter with a default

**Given** that `minSpacingMeters` is no longer a default parameter
**When** all the entry points are called
**Then** each passes `AlignmentOptions` explicitly
**And** a test proves that the CLI and a direct call of the core give the same distance on the same files

**Given** the existing tests
**When** the refactoring is finished
**Then** they stay green with no change of the expected numbers, because the default values of the options equal the former constants

### Story 1.4: Garbage gets into neither the calculation nor the map

As a user whose watch "teleported" for a second,
I want impossible points simply to disappear,
So that the map does not draw a jump across an ocean and the distance is not taken from garbage.

**Acceptance Criteria:**

**Given** a series of the Original's GPS points
**When** the core reads it
**Then** a point is discarded if the speed to it from the previous valid one exceeds the sport's maximum from `AlignmentOptions`
**And** the criterion is physical impossibility over time, not distance — a hundred-kilometre ride across several cities stays whole

**Given** an activity with a spike of a thousand kilometres
**When** the repair is done
**Then** the spike is in neither the anchors nor the original series that the preview returns
**And** the Report contains the number of discarded points

**Given** that the Original's first GPS point is itself a spike
**When** the compatibility check with the track (FR3) is performed
**Then** it is computed on the cleaned series, so no false `TRACK_FAR_FROM_ORIGINAL` arises

**Given** an activity with no spike at all
**When** the repair is done
**Then** no point is discarded and the result matches the previous behaviour

### Story 1.5: Pauses do not inflate the distance

As a runner who stopped at a traffic light,
I want standing time not to turn into metres covered,
So that my pace in Strava is a true one.

**Acceptance Criteria:**

**Given** an Original with pairs of `timer stop` / `timer start` events
**When** `FitActivityReader` reads it
**Then** `OriginalActivity.Pauses` contains these intervals in time order

**Given** an activity with a 5-minute pause in the middle of the route
**When** the Alignment is performed
**Then** the distance at the start and at the end of the pause is the same
**And** the `total_timer_time` of the repaired file is less than `total_elapsed_time` by exactly the sum of the pauses

**Given** a smoothing window that overlaps the boundary of a pause
**When** smoothing is applied
**Then** the window is clipped at the boundary of the pause and does not carry movement into it
**And** the monotonicity of the distance is checked after smoothing

### Story 1.6: The Original's laps survive the repair

As a runner who ran intervals,
I want the laps to stay in their places in time with the right distances,
So that the layout of the workout in Strava does not turn into one continuous lap.

**Acceptance Criteria:**

**Given** an Original with several `lap` messages
**When** `FitActivityReader` reads it
**Then** `OriginalActivity.Laps` contains the lap intervals in time

**Given** an activity with three laps
**When** the repair is done
**Then** the repaired file contains exactly three `lap` messages with the same time boundaries
**And** the distance of each lap is recomputed by the Alignment
**And** the sum of the lap distances equals the total distance (±1 m)

**Given** an Original with no `lap` message at all
**When** the repair is done
**Then** the repaired file contains one lap for the whole activity

### Story 1.7: One place computes the totals

As a user comparing TrackBack with Strava,
I want the average heart rate to be the same in both,
So that I trust the preview more than I am used to trusting Strava.

**Acceptance Criteria:**

**Given** a repaired activity with heart rate, power and cadence
**When** the core finishes the repair
**Then** it returns an `ActivitySummary` with the distance, time, averages and maxima of heart rate, power, cadence and speed, and the elevation gain

**Given** `ActivitySummary`
**When** `FitActivityWriter` writes the file
**Then** it only transcribes ready values and contains no arithmetic over the series

**Given** the written file
**When** a test reads its `session` message
**Then** every value matches the corresponding field of `ActivitySummary`

### Story 1.8: An over-long track does not inflate the pace

As a user who drew an extra lap in an editor,
I want TrackBack to notice it and ask me,
So that the service does not credit me with a speed I never had.

**Acceptance Criteria:**

**Given** a track longer than a plausible movement over the Original's time
**When** the Alignment is performed
**Then** the core returns both the full length of the track and `UsedTrackLength`
**And** the Report contains the warning `TRACK_LONGER_THAN_ACTIVITY` of level `blocking` with both numbers

**Given** that a plausible speed has to be estimated
**When** the core chooses the source
**Then** the priority is: the speed of a real sensor, if the Original's `device_info` declares a footpod, a wheel sensor or a power meter; otherwise the sport's maximum from `AlignmentOptions`
**And** a speed the device derived from GPS is not considered a source — in the Chabany case it equals zero after the failure and would have given 3.9 km
**And** the user entering the speed by hand is not provided for in the MVP (see Deferred)

**Given** a divergence smaller than the threshold from `AlignmentOptions`
**When** the Alignment is performed
**Then** no warning appears and `UsedTrackLength` equals the full length

**Given** a call with the mode "trust the track fully"
**When** the Alignment is performed
**Then** the activity ends at the full length of the track and the warning stays in the Report

**Given** either of the two modes
**When** the result is ready
**Then** the "time → distance" function is monotonically non-decreasing and ends exactly at the chosen length

### Story 1.9: Zones become explicit intervals

As a user,
I want to see which stretches are measured and which are calculated,
So that I understand how far to trust each part of the track.

**Acceptance Criteria:**

**Given** an activity in which the GPS vanished, recovered and vanished again (the series already cleaned of spikes by Story 1.4)
**When** the repair is done
**Then** the Report contains `Zones` — a list of intervals `(Start, End, Kind)`, where `Kind` is `measured` or `estimated`
**And** the intervals cover the whole activity with no gaps and no overlaps
**And** there are more than two of them, that is, the "zone = a prefix of the activity" model is not used

**Given** an activity with no GPS point at all
**When** the repair is done
**Then** `Zones` contains one `estimated` interval for the whole duration

### Story 1.10: The repaired file has a stable structure and the right local time

As a user importing the file into Strava,
I want it to be accepted always and to show the right time of day,
So that I do not have to upload the activity twice or fix it by hand.

**Acceptance Criteria:**

**Given** any repaired activity
**When** it is written to FIT
**Then** the order of messages is exactly: `file_id`, `event(timer start)`, `record` × N, `event(timer stop_all)`, `lap` × M, `session`, `activity`
**And** a test checks the order, not just the presence

**Given** an Original recorded by a specific watch
**When** the repaired file is written
**Then** `file_id` carries the Original's `manufacturer`, `product` and `serial_number` unchanged
**And** Strava shows the activity with the same device as the original one

**Given** an Original with a local-time offset
**When** the repaired file is written
**Then** `activity.local_timestamp` is computed from the same offset
**And** the CLI and the future API give a byte-for-byte identical result for identical inputs

**Given** the written file
**When** it is read back
**Then** `total_elapsed_time` matches the Original (±1 s), `total_distance` matches the chosen length of the track (±0.5 %)

### Story 1.11: The CLI shows the full report

As Ілля with a terminal,
I want to see everything the core knows after the repair,
So that I can check the result without opening a browser.

**Acceptance Criteria:**

**Given** the command `fitfix repair ORIGINAL TRACK -o RESULT`
**When** it runs successfully
**Then** the output contains the distance before and after, the time, the pace, the boundaries of the zones, the number of Anchors, the laps, the pauses and all the warnings
**And** the warnings are printed as human text, not as a code

**Given** a warning of level `blocking`
**When** the command runs without explicit confirmation
**Then** the file is still written, but the output contains an explicit caution and an exit code other than zero

**Given** a file that is not a FIT activity
**When** the command runs
**Then** the output contains a clear explanation and the exit code is 2

---

## Epic 2: Repair in the browser

A person with no terminal opens the page, drags two files in, presses «Виправити» ("Repair") and takes a correct FIT. The application comes up with one command.

**FRs:** FR1, FR2, FR11 · **AD:** AD-3, AD-9, AD-11, AD-12, AD-13, AD-14, AD-15, AD-22 · **UX-DR:** 1, 2, 3, 9, 10, 12, 14

### Story 1.12: The original coordinates stay where they are right

As a runner whose GPS broke only in places,
I want the service to touch only what is broken,
So that the real route stays real and is not redrawn from an editor.

**Acceptance Criteria:**

**Given** an activity with Measured and Estimated zones (story 1.9)
**When** the repair is done
**Then** in the Measured zones the coordinates and the altitude of the records equal the Original's own coordinates after cleaning
**And** in the Estimated zones the geometry is taken from the track between the Anchors that bound the zone

**Given** the same activity
**When** the distance is computed
**Then** it is a sum: the Original's own positions in the Measured zones plus the track's increment in the Estimated ones
**And** it no longer equals the length of the track, and the Report shows both numbers
**And** the "time → distance" function stays monotonically non-decreasing

**Given** an activity whose GPS worked all the way
**When** the repair is done
**Then** the geometry of the result matches the Original and the distance matches its own, within the jitter

**Given** an activity with no GPS point at all
**When** the repair is done
**Then** the result is entirely from the track, as before

### Story 2.1: Any error arrives in a form the interface can show

As a user,
I want the service to explain a refusal in an understandable way instead of failing silently,
So that I know what to do next instead of guessing.

**Acceptance Criteria:**

**Given** a new project `FitFix.Api` in the existing solution
**When** it is run
**Then** `GET /health` answers 200
**And** the project references `FitFix.Core` and contains no arithmetic over activities

**Given** a domain exception of the core with a code
**When** it occurs during a request
**Then** the response is a `ProblemDetails` with status 400 and a `code` field from the registry
**And** the `detail` field does not contain the text of the exception

**Given** a file larger than `FITFIX_MAX_UPLOAD_BYTES`
**When** it is sent
**Then** the response is a `ProblemDetails` with status 413 and the code `FILE_TOO_LARGE`
**And** this works even when the limit is cut by Kestrel itself

**Given** an unexpected error
**When** it occurs
**Then** the response is a `ProblemDetails` 500 with the code `INTERNAL_ERROR`
**And** the logs contain no coordinates, no file content and no name of the uploaded file

### Story 2.2: The service tells about the file just chosen

As a user who dragged a file in,
I want to see at once that the service understood it,
So that I do not wait until the end of processing to learn about an error.

**Acceptance Criteria:**

**Given** `POST /api/inspect` with the role `original` and a FIT activity
**When** the request is processed
**Then** the response contains the sport, the start time, the duration, the recorded distance, the number of records and a flag of whether GPS is present

**Given** the same endpoint with the role `track` and a GPX, TCX or FIT file
**When** the request is processed
**Then** the response contains the length of the track, the number of points and a flag of whether altitude is present
**And** the length is computed by the same `ReferenceTrack` that `/api/repair` will use

**Given** a request without the `role` parameter
**When** it arrives
**Then** the response is a validation error, not an attempt to guess the role

**Given** a GPX sent with `Content-Type: application/octet-stream`
**When** the request is processed
**Then** the file is accepted, because the format is decided from the content

### Story 2.3: The service returns the repaired activity

As a user,
I want to get the repaired file and the report in one request,
So that the process is instant and demands nothing extra of me.

**Acceptance Criteria:**

**Given** `POST /api/repair` with an Original and a track
**When** the request is processed
**Then** the response contains the totals before and after, the zones, the preview series, the warnings with codes and levels, and the FIT in base64
**And** the series are returned in full, of equal length, with `null` in gaps, with no thinning on the server

**Given** the response
**When** a contract test checks it
**Then** no domain type of the core is serialised and all the DTOs are declared in `FitFix.Api/Contracts`
**And** there are no derived values such as a pace in the contract
**And** enums are passed as strings

**Given** the optional `trackLengthMode=full`
**When** the request is repeated with the same files
**Then** the result is built on the full length of the track

**Given** a two-hour activity
**When** the request is processed
**Then** the response arrives in less than 3 s and no file is left on the server's disk

### Story 2.4: A page that explains itself in ten seconds

As a new user,
I want to understand at a glance what to do here,
So that I do not look for instructions and do not abandon the service halfway.

*This story is the first to show text, so the dictionary `i18n/uk.ts` is created here — otherwise the following stories would hard-code strings.*

**Acceptance Criteria:**

**Given** a new project `web/` on Vite with React and TypeScript
**When** it is built
**Then** the Tailwind theme contains all the colours, radii and spacings of DESIGN.md
**And** `@fontsource/unbounded` and `@fontsource/manrope` are wired in with Cyrillic, metrics with `tnum`

**Given** the opened page
**When** the user sees it
**Then** there is a heading, two upload zones and a «Як це працює» ("How it works") block of three steps
**And** the button «Виправити трек» ("Repair the track") is inactive until both files are there

**Given** a screen narrower than 768 px
**When** the page is open
**Then** the zones stand one under the other and the layout stays usable

**Given** any visible text of the interface
**When** it is rendered
**Then** it comes from the dictionary `i18n/uk.ts`, not hard-coded in a component
**And** the keys that correspond to the core's codes equal the registry one to one
**And** a test fails if a code appears without a translation or a translation without a code

**Given** `prefers-reduced-motion`
**When** the page is open
**Then** animations are off

### Story 2.5: Two zones that show what exactly I chose

As a user,
I want to see confirmation that I dragged in the right files,
So that I do not accidentally repair yesterday's workout.

**Acceptance Criteria:**

**Given** an empty zone
**When** the user drags in or chooses a file
**Then** the zone shows a skeleton, calls `/api/inspect` with the corresponding role and shows the file's metadata

**Given** a filled zone
**When** the user looks at it
**Then** the file name, the date, the duration and the distance are visible for the Original, and the length and the number of points for the track
**And** there is a way to clear the zone

**Given** a file the service did not accept
**When** the response is received
**Then** the zone shows a red border, an explanation and the action «Обрати інший» ("Choose another")

**Given** a user with a keyboard
**When** they move around the page
**Then** the zone is reachable through Tab, has an `aria-label` and opens the file picker on Enter or Space

### Story 2.6: Take the repaired file

As a runner,
I want to press one button and get a file for Strava,
So that the workout finally looks the way I ran it.

**Acceptance Criteria:**

**Given** both zones filled
**When** the user presses «Виправити трек»
**Then** the button goes into the processing state, and after the response the page shows the result state

**Given** the result state
**When** the user sees it
**Then** there are the distance, the time and the pace in the format "was → now", with the new value in the `accent` colour
**And** the pace and the time are formatted on the client from quantities in metres and seconds

**Given** the button «Завантажити FIT» ("Download FIT")
**When** the user presses it
**Then** the browser saves a file named `<original name>_fixed.fit`

**Given** the result state
**When** the user presses «Почати знову» ("Start again")
**Then** the page returns to the upload state with empty zones

### Story 2.7: Errors speak human language

As a user who got a file wrong,
I want to read what happened and what to do,
So that I fix it myself, with no guessing.

*The dictionary was created in 2.4; this story is responsible for presenting errors to the user.*

**Acceptance Criteria:**

**Given** a response with an error code
**When** the interface shows it
**Then** the user sees a text in two parts: what happened and what to do
**And** the raw code is not shown in the default interface

**Given** an unreachable server
**When** a request fails
**Then** the message «Щось пішло не так» ("Something went wrong") appears with the action «Спробувати ще» ("Try again")

**Given** the result state
**When** the user sees it
**Then** the button «Залити у Strava — незабаром» ("Upload to Strava — coming soon") is present but inactive

### Story 2.8: Everything comes up with one command

As Ілля,
I want to run the service on my laptop with one command,
So that using it is as simple as opening a website.

**Acceptance Criteria:**

**Given** the repository
**When** `docker compose up` is run
**Then** a working application opens on `localhost:8080`
**And** the static files and `/api/*` are served from one origin, so CORS is not configured

**Given** the image
**When** it is built
**Then** the build is multi-stage: the front end is built in `node:26-alpine`, the API is published from `dotnet/sdk:10.0`, the final layer is `aspnet:10.0-alpine`
**And** the container runs as an unprivileged user, the file system is mounted read-only
**And** `GET /health` is used as the healthcheck

**Given** an unknown path such as `/result`
**When** it is opened
**Then** `index.html` is served and the application works

**Given** the CI from Epic 1
**When** the story is done
**Then** `npm ci`, `tsc --noEmit` and `npm run build` are added to it
**And** a type error in the front end makes the check fail

---

## Epic 3: A preview that can be trusted

The user sees "before → after", a map with the broken and the repaired tracks, a pace and heart-rate chart with a zone band, and warnings in human language — and decides consciously about an over-long track before downloading.

**FRs:** FR7, FR8, FR9, FR10 · **AD:** AD-5, AD-6, AD-17, AD-20, AD-22, AD-23 · **UX-DR:** 4, 5, 6, 7, 8, 11, 12, 13, 15, 16, 17, 18, 19

### Story 3.1: See what changed in two seconds

As a runner who has just repaired a run,
I want to see the main numbers before and after at once,
So that I understand the result without going through the charts.

**Acceptance Criteria:**

**Given** the result state
**When** the user sees it
**Then** there are four metrics — distance, total time, average pace and average heart rate — each in the form "was → now"
**And** the new value has the `accent` colour, the old one is muted and struck through
**And** the numbers are set with `tnum`, so they do not jump on update

**Given** the sport "cycling"
**When** the metrics are shown
**Then** the average speed is shown instead of the pace

**Given** an activity with no heart rate
**When** the metrics are shown
**Then** the heart-rate card is absent rather than showing a zero or a dash as a value

**Given** the hero card
**When** it is rendered
**Then** the lime glow is a radial gradient of about 6 % opacity
**And** `accent` takes no more than a tenth of the screen area

*(Superseded on 2026-11-30 by the poster scoreboard of story 8.8; kept as history.)*

### Story 3.2: See the real route on a map

As a user,
I want to compare the broken track with the repaired one on a map,
So that I am convinced it is my route and not someone else's.

**Acceptance Criteria:**

**Given** the result of a repair
**When** the map is opened
**Then** the repaired track is visible as a solid line in the `accent` colour and the original as a dashed line in the `original` colour
**And** the start, the finish and the point where the last Measured zone ends are marked
**And** the basemap is OpenStreetMap, darkened in CSS, with attribution (the dark CARTO tiles serve a watermark without a key)

**Given** an activity with no GPS point in the Original
**When** the map is opened
**Then** the original layer is absent rather than shown empty

**Given** the toggles «Оригінал» ("Original") and «Виправлений» ("Repaired")
**When** the user uses them
**Then** they are buttons with `aria-pressed`, reachable from the keyboard and with a visible focus
**And** the state of a toggle is visible without hovering

**Given** a user with no mouse
**When** they work with the map
**Then** arrows pan, the zoom buttons are reachable from the keyboard, the markers take focus, Enter opens the label
**And** no action requires dragging

### Story 3.3: See where the GPS lied

As a user,
I want to see the pace and the heart rate over time together with a mark of the calculated stretches,
So that I know which part of the track to trust.

**Acceptance Criteria:**

**Given** the result of a repair
**When** the chart is opened
**Then** the pace of the repaired activity, the pace of the Original and the heart rate over time are shown
**And** the repaired series is solid, the original one dashed, each has a direct label — hue is not the only difference

**Given** the zone band under the chart
**When** it is rendered
**Then** every interval of `Zones` is shown in its own colour: `accent` for measured, `estimated` for estimated
**And** there is a legend in words under the band, because colour cannot be the only carrier of meaning
**And** the band correctly shows several alternations of zones, not just one boundary

**Given** a two-hour activity (about 7200 points)
**When** the chart is rendered
**Then** the series are thinned to no more than 1000 points before rendering
**And** every thinned point keeps the original index of its record
**And** scrolling and hovering stay smooth

**Given** the sport "cycling"
**When** the chart is opened
**Then** the speed is shown instead of the pace

### Story 3.4: Find on the map what I see on the chart

As a user who noticed a strange stretch on the chart,
I want to see where exactly it was on the route,
So that I understand what happened to the GPS there.

**Acceptance Criteria:**

**Given** the chart and the map side by side
**When** the user hovers a point of the chart
**Then** a marker appears on the map at the corresponding position
**And** the position is determined by the Original's record index, so thinning does not shift it

**Given** a user with a keyboard
**When** they Tab to the chart and move with the arrows
**Then** the position moves along the points, the values are shown, and the marker on the map moves the same way as on hover

**Given** the "Table" toggle
**When** the user turns it on
**Then** the same data is shown as a table with the time, the distance, the pace and the heart rate
**And** the table is accessible to a screen reader

**Given** `prefers-reduced-motion`
**When** the marker moves
**Then** it is repositioned without animation

### Story 3.5: Understand the warnings and decide about a long track

As a user whom the service suspects of something,
I want to read it in human language and decide myself,
So that I do not download a file that credits me with someone else's speed.

**Acceptance Criteria:**

**Given** a report with warnings
**When** the result is shown
**Then** above the map there is a callout for each warning: a left stripe in `estimated` or `danger`, an icon, one sentence
**And** the text is taken from the dictionary by code, the raw code is not shown

**Given** the warning `TRACK_LONGER_THAN_ACTIVITY`
**When** the user sees it
**Then** both lengths — the full one and the used one — are shown, and two explicit options: keep the trimmed one or trust the track fully
**And** until the choice is made, the download button is blocked

**Given** the choice "trust the track fully"
**When** the user confirms it
**Then** the client repeats the request with `trackLengthMode=full` and updates the whole preview — the metrics, the map and the chart
**And** the warning stays visible after the recomputation

**Given** the warning `TRACK_FAR_FROM_ORIGINAL`
**When** the result is shown
**Then** the download is blocked until the user explicitly confirms that the track is right
**And** the callout explains that the start of the activity is far from the track and shows the distance

**Given** a warning of level `info`, such as `NO_ORIGINAL_GPS`
**When** the result is shown
**Then** it does not block the download

*(Since 2026-11-30 the warnings are grouped, one card per severity: see `DESIGN.md`.)*

### Story 3.6: Look at the result from a phone

As a runner who opened TrackBack right after a run,
I want the result to read well on a phone,
So that I do not have to wait until I am home and switch on a laptop.

**Acceptance Criteria:**

**Given** a screen width of 1200 px and more
**When** the result is shown
**Then** the map takes seven twelfths of the width, the metrics five, and the chart goes full width under them

**Given** a width below 768 px
**When** the result is shown
**Then** everything becomes one column, the map is 320 px tall, there is no horizontal scrolling

**Given** any of the checked widths — 375, 768, 1024 and 1440 px
**When** the result is shown
**Then** the text contrast on surfaces is not below 4.5:1
**And** all interactive elements have a touch area of at least 44×44 px

**Given** `prefers-reduced-motion`
**When** the user moves between the states of the page
**Then** the transitions happen with no animation

---

## Epic 5: Repair only what is broken

The user provides a stretch of the route — only the one where the GPS lied — and not the whole route. Running 50 km and tracing all 50 because the last 5 vanished is not logical; after story 1.12 the core already leaves its own geometry where the watch wrote the truth, so a fragment is a natural input for the same machinery.

**FRs:** FR4, FR5 · **AD:** AD-17, AD-22, AD-26, AD-27 · **UX-DR:** 5, 11, 15

### Story 5.1: A track shorter than the activity repairs its own stretch

As a runner whose GPS vanished for the last 5 km of 50,
I want to give only the piece of the route that is missing,
So that I do not redraw what the watch recorded correctly anyway.

**Acceptance Criteria:**

**Given** a track that matches only part of the activity
**When** the repair is done
**Then** the fragment is attached by Anchors at its ends: the start to the last true point before the failure, the end to the first one after it
**And** outside the span of the fragment the coordinates, the altitude and the distance stay their own (AD-26)

**Given** a fragment with no true points before it (the GPS lied from the very start)
**When** the repair is done
**Then** this end becomes the start of the activity

**Given** a fragment with no true points after it (the GPS died and did not return)
**When** the repair is done
**Then** this end becomes the finish of the activity, and the distance equals the sum of the measured part and the fragment's increment

**Given** a fragment in the middle of an activity, bounded by true points on both sides
**When** the repair is done
**Then** only that stretch is redrawn, and the seam does not jump at either end

**Given** a track that attaches to the activity at neither end
**When** the repair is done
**Then** it is a refusal with a code, not a guess

**Given** an activity and a fragment
**When** the Anchors are built
**Then** `Aligner` no longer starts the chain from the start of the track and does not pin the finish to its end

### Story 5.2: The service asks before treating a track as a fragment

As a user who may have mixed up the files,
I want the service to ask whether this really is a piece of the route,
So that a short track does not quietly turn into a spoiled run.

**Acceptance Criteria:**

**Given** a track whose Anchors collapse into one continuous window and whose length is noticeably smaller than the activity's own distance
**When** the repair is done
**Then** a warning of level `blocking` with a code is returned, saying which stretch exactly was recognised as a fragment

**Given** such a warning
**When** the user has confirmed
**Then** the request is repeated with an explicit coverage mode, and the response uses the fragment as a fragment

**Given** such a warning
**When** the user has not confirmed
**Then** the file is not handed over, as with an over-long track (AD-22)

### Story 5.3: It is visible which stretch was redrawn

As a user,
I want to see what the service took from the fragment and what it left as mine,
So that I trust the result without opening the file.

**Acceptance Criteria:**

**Given** a result assembled from a fragment
**When** it is shown
**Then** the span that was redrawn is named — the time from and to and its distance
**And** the warning about the fragment reads in human language from the dictionary (AD-18)

**Given** a zone with a short track
**When** what the service understood about the file is shown
**Then** "the track is far from the original" does not fire only because the track is short

### Story 5.4: Draw the vanished stretch on the map

As a runner with no ready route file,
I want to draw only the vanished stretch right on the map,
So that I do not look for an online editor for the sake of five kilometres.

*Depends on the Epic 3 map (story 3.2).*

**Acceptance Criteria:**

**Given** a result with a calculated stretch on the map
**When** the user starts drawing
**Then** they place points between the two ends of the broken stretch, and the line is built through them

**Given** a drawn stretch
**When** the user confirms
**Then** it becomes the fragment for a new repair, with no file upload

**Given** drawing
**When** the user works without a mouse
**Then** points are placed and removed from the keyboard, and every action has an inverse

---
## Epic 6: Repair without a route file

*Groomed 2026-11-29 with Ілля. Written in English: new planning artifacts are.*

Not everyone has a route file. An athlete whose GPS froze at kilometre four of six knows where they ran, and finding an online editor for the last two kilometres is the whole obstacle. After Epic 5 the service already repairs from a fragment and the map already lets the athlete draw one; this epic moves that drawing in front of the first repair, so the athlete uploads the original, sees where its own GPS held and where it broke, and draws only the rest.

**Decided in grooming:** the athlete draws **only the broken stretch**, from the last true position, never the whole route. The map appears **right after the original is accepted**, beside the track zone, and the repair runs on that same screen. Drawing the whole route, snapping the line to roads and an activity with no usable positions at all are out of scope.

**FRs:** FR2 (a drawn track is a track), FR3 · **AD:** AD-3, AD-5, AD-9, AD-14, AD-16, AD-18, AD-22, AD-26, AD-27 · **UX-DR:** 5, 11, 15

### Story 6.1: The service says where the original's own GPS held and where it broke

As a runner whose watch froze mid-run,
I want the service to show me the stretch of my run it could trust and the stretch where it could not,
So that I know where to draw before I draw anything.

**Acceptance Criteria:**

**Given** an original that has been accepted
**When** the service describes it
**Then** the description carries the positions the repair would keep (the cleaned series, AD-25), by record index and not thinned by the server (AD-5)
**And** the broken stretches as intervals of seconds, each with its kind (GPS froze, no positions), computed once by the core (AD-16) so the page derives nothing (AD-14)

**Given** an original whose GPS held throughout
**When** the service describes it
**Then** it reports no broken stretch

**Given** an original with no positions at all
**When** the service describes it
**Then** it reports no positions and no stretch, and `hasPosition` stays false

**Given** any description
**When** the service logs it
**Then** no coordinate is logged (AD-9)

*Build decision for this story, written into the spine as the next AD: extend `/api/inspect` or add a second endpoint. The size is a 2-hour run's worth of coordinates, about 100 kB, which stays well under the 20 MB upload limit but is not nothing on a phone.*

### Story 6.2: Draw the broken stretch before the first repair

As a runner with no route file,
I want to draw the broken stretch on a map right after I choose my original,
So that I get a repaired file without leaving the page to find an editor.

*Depends on Story 6.1 and on the drawing of Story 5.4.*

**Acceptance Criteria:**

**Given** an accepted original with at least one broken stretch and no track chosen
**When** the page shows the track zone
**Then** beside it is an action to draw the stretch on a map instead of choosing a file
**And** with a track chosen the action is not offered

**Given** the map opened this way
**When** it appears
**Then** it shows the original's own positions, the two ends of the chosen broken stretch (the finish end only when the GPS returned), and a chooser when there is more than one broken stretch, the longest chosen first

**Given** the athlete places points between the ends
**When** they confirm
**Then** the repair runs with the drawn line as the fragment on the same screen, without a second confirmation: drawing it was the confirmation Story 5.2 asks for

**Given** drawing
**When** the athlete uses only the keyboard
**Then** points are placed and removed from the keyboard and every action has its inverse, exactly as in Story 5.4

**Given** the repair has run
**When** the result is shown
**Then** it is the ordinary result screen, with the redrawn stretch named (Story 5.3) and the map's drawing available again for a correction

### Story 6.3: Say plainly when there is nothing to draw from

As a runner whose file cannot be repaired this way,
I want the page to tell me why and what I can do instead,
So that I do not look for a button that is not there.

**Acceptance Criteria:**

**Given** an original with no positions, or one whose GPS never broke
**When** it has been accepted
**Then** the draw action is not offered, and one sentence from the dictionary says why and points to the route file (AD-18)

**Given** an original in which no position survives cleaning before the break
**When** the service describes it
**Then** there is no start end to draw from, and the page says so the same way

**Given** a failed description
**When** the page cannot show the map
**Then** the track zone stays usable and the failure is named, never swallowed

---

## Epic 7: Several broken stretches in one repair

*Groomed 2026-11-29 from the Epic 5 and 6 retrospectives, without a grooming conversation: the decisions below are proposals for Ілля to overturn, not agreements.*

Today one repair redraws one stretch. The map lets the athlete choose which broken stretch to draw (PR #50) and the entry map draws one before the first repair (Epic 6), but a file whose GPS broke twice, or broke and returned, can have only one stretch repaired: drawing a second one replaces the first, because a fragment is a single span in the core (AD-27) and `redrawn` is a single span in the contract. This epic lets the athlete draw every broken stretch and send them in one repair.

**Proposed decisions:**
- One request, several drawn lines. The track the browser sends is a GPX with one `<trkseg>` per drawn stretch, in the order they are run; the core attaches each segment by its own two ends, exactly as AD-27 attaches one.
- **Rejected:** repairing the repaired file again for the second stretch. It would need no core change, but a repaired file carries no pauses and no per-lap sensors (deferred story 1.10), so each round would lose more of the original.
- The contract's `redrawn` (one span) becomes `redrawnSpans` (a list, possibly of one). The web app and the service ship the change together, so no old reader meets the new shape.
- Out of scope: drawing more than the broken stretches, snapping, overlapping stretches (two segments that claim the same seconds are a refusal with a code).

**FRs:** FR2, FR4, FR5 · **AD:** AD-5, AD-14, AD-16, AD-18, AD-26, AD-27 (extended: a fragment is one or more spans), AD-28 · **UX-DR:** 5, 11, 15

### Story 7.1: The core attaches every segment of a fragment

As a runner whose GPS broke twice,
I want the repair to redraw both broken stretches from the drawn lines,
So that I do not have to repair the file twice.

**Acceptance Criteria:**

**Given** a track of two segments, each covering one broken stretch of the activity
**When** the repair runs
**Then** each segment attaches by its own two ends and the zones are measured, estimated, measured, estimated, measured, in order
**And** everything outside the two spans keeps the watch's own coordinates, altitude and distance (AD-26)

**Given** segments whose spans overlap or arrive out of the order they are run in
**When** the repair runs
**Then** it is a refusal with a declared code, never a guess

**Given** a track of one segment
**When** the repair runs
**Then** the result is byte-identical to today's (the real 5 km pair's pinned numbers do not move)

**Given** the smoothing and the measured-geometry bridging
**When** several spans exist
**Then** each is clipped at its own span, exactly as one is today

### Story 7.2: The service reports every redrawn stretch

As a runner,
I want to be told which seconds of my run are drawn lines,
So that I know how much of the file I am vouching for.

**Acceptance Criteria:**

**Given** a repair with N redrawn spans
**When** the service answers
**Then** `redrawnSpans` lists each with its seconds and the metres drawn there, in order, and no derived total travels (AD-14)

**Given** a repair with no fragment
**When** the service answers
**Then** `redrawnSpans` is empty

**Given** a GPX of several `<trkseg>`
**When** `/api/inspect` and `/api/repair` read it as the track
**Then** the segments are kept apart and a track of one segment reads as before

### Story 7.3: The result names every redrawn stretch

As a runner,
I want to see each stretch that was drawn,
So that none of them passes as the watch's own.

*Depends on Story 7.2.*

**Acceptance Criteria:**

**Given** several redrawn spans
**When** the result is shown
**Then** the redrawn-stretch card lists each with its time range and length, and the download gate of Story 5.2 still holds until the athlete answers

### Story 7.4: Draw every broken stretch before confirming

As a runner whose GPS broke more than once,
I want to draw each broken stretch and repair once,
So that the second drawing does not undo the first.

*Depends on Story 7.1 and Story 7.2; both maps (the entry map and the result map) use it.*

**Acceptance Criteria:**

**Given** two or more broken stretches
**When** the athlete draws
**Then** each stretch holds its own drawing, the chooser shows which have points, and switching stretch keeps the points of the one left (today switching drops them)

**Given** points on some stretches and none on others
**When** the athlete confirms
**Then** one repair is requested, with one segment per stretch that has points, in the order they are run

**Given** keyboard-only drawing
**When** the athlete works
**Then** every action still has its inverse, per stretch, as in Story 5.4

---

## Epic 8: A front door worth walking through

*Groomed 2026-11-30 from five ideas Ілля had while looking at the deployed page, without a grooming conversation. The two questions asked in chat went unanswered, so the decisions below are proposals to overturn, not agreements. Two stories (8.3, 8.4) are deliberately a design step first: Ілля asked for them to be worked through with the UX workflow.*

The service is public now, and the first screen is two equal dropzones and a button. This epic makes the first minute better: more formats in, a front page that asks for one thing at a time, a design with more care in it, a line of honest numbers about what the service has done, and a version in the footer.

**Proposed decisions:**
- **Originals in GPX and TCX** are the first formats added (the exports Strava, Garmin Connect, Coros and Suunto give); the repaired file stays FIT. The track already reads FIT, GPX and TCX, so the pattern exists (AD-13: format from the bytes, never the name).
- **The track zone stays hidden until the original is accepted.** Then the athlete is asked how the route will arrive: a file, or drawn on the map (Epic 6). The first screen therefore has one job.
- **Honest numbers only.** The running line shows totals the service actually counted: files repaired, kilometres repaired, when the last repair was. Nothing invented, nothing seeded. Counting needs somewhere to keep a number between requests, and Cloud Run stops the only instance when idle, so it is a first piece of state and AD-3 ("no sessions, no cache, no queues") has to say what it still forbids. Proposal: aggregates only, never a file, a coordinate, a name or an address; the line is hidden until there is a number to show.
- The version in the footer is the short commit and the build date the deploy already knows.

**FRs:** FR1 (formats), FR9 · **AD:** AD-3 (to be refined by 8.6), AD-9, AD-13, AD-14, AD-18 · **UX-DR:** to be set by 8.3

### Story 8.1: The version, quietly, at the bottom

As someone looking at the page,
I want to see which version I am on,
So that a bug report can name it.

**Acceptance Criteria:**

**Given** a build made by the deploy workflow
**When** the page is shown
**Then** a footer line carries the short commit and the build date, in the muted type, never competing with the content

**Given** a local build with no commit known
**When** the page is shown
**Then** the footer says so plainly rather than showing a made-up value

**Given** the string
**When** it is read from the build
**Then** it comes from one place (a build argument through the image to the page and \`/health\`), and a test pins that the footer and the service state the same commit

### Story 8.2: An original in GPX or TCX

As a runner whose export is not a FIT file,
I want to give the service my GPX or TCX activity,
So that I need not hunt for the FIT.

**Acceptance Criteria:**

**Given** a GPX or TCX activity with times, heart rate and cadence in its usual extensions
**When** it is offered as the original
**Then** the inspection describes it like a FIT (sport, start, duration, distance, record count) and the repair keeps its time and sensors, writing a FIT as before

**Given** a file the core cannot read as an activity
**When** it is offered
**Then** the refusal carries a declared code with its Ukrainian text, and a GPX with no timestamps says it has no time to keep

**Given** the three formats
**When** the format is decided
**Then** it is decided from the bytes, in the core, once (AD-13), and the dropzone's wording no longer says FIT only

**Given** the real Chabany original exported to GPX and to TCX
**When** repaired with the same route
**Then** the repaired distance and zones match the FIT's within the tolerance the story states from a measurement taken first

### Story 8.3: Design the front door (UX workflow, then a spec)

As Ілля,
I want the first screens thought through before they are built,
So that the page asks for one thing at a time and looks cared for.

**Acceptance Criteria:**

**Given** the UX workflow run with Ілля
**When** it finishes
**Then** \`EXPERIENCE.md\` and \`DESIGN.md\` carry the new first-minute flow (original first; then file or drawing for the route) and the visual changes Ілля asks for, each with the reason

**Given** the flow
**When** it is read
**Then** every state a person can be in is named (nothing chosen, original reading, original refused, original accepted with and without a broken stretch, route chosen, route drawing), and what the page says in each

*This story produces documents, not code; 8.4 and 8.5 build from it.*

### Story 8.4: One question at a time

As a first-time visitor,
I want to be asked for my original first and then shown how to give the route,
So that I am never looking at two empty boxes wondering which is which.

*Depends on 8.3 and, for the two ways to give the route, on Epic 6.*

**Acceptance Criteria:**

**Given** nothing chosen
**When** the page loads
**Then** only the original's zone is shown, with the sentence that explains why

**Given** an accepted original
**When** the zone settles
**Then** the route is asked for as a choice of two (a file, or drawn on the map where the original has a stretch to draw), as 8.3 specifies, and the repair button appears only once there is a route

**Given** the original is cleared or replaced
**When** the page responds
**Then** the route step goes away again and nothing stale is left on screen

### Story 8.5: A design pass

As a visitor,
I want the page to feel designed,
So that I trust it with my run.

*Depends on 8.3.* The scope is exactly what 8.3 writes into \`DESIGN.md\`: tokens stay in \`theme.css\` and strings in \`uk.ts\`, and no screen is restyled that the document does not name.

**Acceptance Criteria:**

**Given** the design document
**When** the pass is done
**Then** every item in it is visible on the page, checked in a real browser at phone and desktop widths, and the contrast and touch-target floors of Epic 3 still hold

### Story 8.6: The service remembers its totals

*Deferred by Ілля on 2026-11-30; stays in the backlog, not scheduled. What was on the table when it was set aside: the only decision it needs is an amendment of AD-3 ("no file or data about a person is stored; one aggregate counter is allowed"). Cheapest honest option: a single Firestore document with an atomic `+1` per successful repair — about 5 % of the free daily write quota at 1000 repairs a day, effectively free (Google's own pages, to be confirmed for europe-central2). A logs-based Cloud Monitoring metric was the alternative. If it is picked up again, define the Firestore database and its access in infrastructure code from the start (see the infrastructure-as-code idea below).*

As the person running the service,
I want it to keep a few honest totals between requests,
So that the page can say what it has done.

*Needs Ілля's decision on AD-3 before it starts.*

**Acceptance Criteria:**

**Given** a successful repair
**When** it completes
**Then** exactly three numbers change in one small store: files repaired, kilometres repaired, and the time of the last repair; nothing else is written, and no file, coordinate, name or address ever is (AD-9)

**Given** the store is unavailable
**When** a repair is asked for
**Then** the repair still succeeds and the failure is logged without detail, because a counter must never be what stops a repair

**Given** the spine
**When** this story lands
**Then** AD-3 says what it still forbids (files, sessions, per-person data) and what it now allows (aggregate totals), and a test pins that the endpoint writes nothing but those three numbers

### Story 8.7: The running line of numbers

As a visitor,
I want to see that the service is alive and used,
So that I know it is not abandoned.

*Depends on 8.6.*

**Acceptance Criteria:**

**Given** totals that exist
**When** the page is shown
**Then** a slow line at the top moves through the real numbers (files repaired, kilometres repaired, when the last repair was, and whatever else 8.6 counted honestly), in the dictionary's words

**Given** no total yet, or the service cannot give one
**When** the page is shown
**Then** the line is not there at all: no zero, no placeholder, no invented figure

**Given** \`prefers-reduced-motion\`
**When** the page is shown
**Then** the numbers are a static line, and the line is reachable and readable by a screen reader without waiting for it to scroll

### Story 8.8: The result as a poster

As an athlete whose run was just repaired,
I want the result to read like a race poster,
So that what changed is the first thing I see and the file is one press away.

*Added 2026-11-30 from the UX update with Ілля (8.3): the result screen follows the first screen's poster style. Builds from `DESIGN.md` and `EXPERIENCE.md` and `mockups/result-1.html`.*

**Acceptance Criteria:**

**Given** a repaired activity
**When** the result is shown
**Then** it opens with the tag «ГОТОВО · <file>», the poster headline «Трек повернуто», and a scoreboard of distance, pace, time and heart rate where a changed value shows the old one struck through and the new one large and slanted in the accent, and an unchanged one in plain text

**Given** the result
**When** its actions are read
**Then** the download is the one primary action, Strava (soon) and start-again are secondary, and the map and the chart follow as numbered sections `01 Маршрут` and `02 Темп і пульс`

**Given** the screen at 375 px and with a screen reader
**When** it is used
**Then** nothing overflows, slanted values stay legible, and the numbers are read with their labels

