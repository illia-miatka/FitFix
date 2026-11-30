---
title: TrackBack (written as FitFix)
created: 2026-11-19
updated: 2026-11-30
status: final
agent: PM (John) — bmad-prd, fast path
sources:
  - ../../briefs/brief-fitfix-2026-11-19/product-brief.md
---

# PRD: TrackBack

> The product was called FitFix when this PRD was written (2026-11-19); the name changed to TrackBack on 2026-11-30. The text below uses the new name; the glossary terms keep their original English names. Where the product has since gone beyond this document (several broken stretches, drawing a stretch on a map, an original in GPX or TCX), the epics file and the architecture spine are authoritative.

## 0. Document Purpose

A PRD for the architect, the UX designer and the dev agents. It builds on the Product Brief (see `sources`). Terms follow the Glossary (§3) strictly. FRs are numbered globally. Assumptions are marked `[ASSUMPTION]` and collected in §9. Strava integration is described as a separate feature (§4.5) but is not part of the MVP.

## 1. Vision

TrackBack restores workouts whose GPS was spoiled. It combines the **Original** (correct time and sensors) with the **Reference track** (correct geometry) and builds the **Repaired activity**. Its pace and distance match how the athlete really moved. The user sees the result on a map and on charts before downloading and gets a FIT ready to import into Strava.

## 2. Target User

### 2.1 Jobs To Be Done
- When the GPS on my watch glitches, I want a correct activity within a minute, so that statistics, pace and segments in Strava are true.
- When an online editor gave me a new track, I want to put the real time onto it, not a squeezed one.
- I want to see exactly what changed, so that I can trust the result.

### 2.2 Non-Users (v1)
- People who want to "improve" the result (a faster pace or a longer distance than the real one).
- Professional analysts who need frame-by-frame manual correction.

### 2.3 Key User Journeys

- **UJ-1. Ілля rescues a run with frozen GPS.**
  - **Persona + context:** Ілля ran 6.5 km in Chabany. At minute 22 the watch lost GPS and Strava showed 3.9 km.
  - **Entry state:** no account, opens TrackBack in a desktop browser. Has `Run_4k_Chabany.fit` (the original) and `FFF.fit` (a track from an online editor).
  - **Path:** drags the original into the first zone → the track into the second → presses "Repair" → sees the preview.
  - **Climax:** a "Before → After" card: 3.91 km → 6.54 km, 36:02, pace 9:13 → 5:30/km. The chart shows the GPS was reliable until 28:24 and the distance was spread smoothly after it.
  - **Resolution:** presses "Download FIT", deletes the old activity in Strava and uploads the new one.
  - **Edge case:** if the track clearly does not match the original (another city), TrackBack warns and does not let the file be downloaded without confirmation.
- **UJ-2. Оксана, a cyclist, uses a GPX from Komoot.** Her original has no GPS at all (a workout with the phone in a pocket). She uploads the FIT and the GPX of the planned route and gets an activity with an evenly distributed distance marked "100 % calculated".
- **UJ-3. (Later) Ілля repairs an activity straight from Strava.** Logs in with Strava, picks an activity from the list, adds a track → "Replace in Strava".

## 3. Glossary

- **Original** — the activity FIT file from the device. The source of time, heart rate, power, cadence, temperature, laps and pauses. Exactly one per repair.
- **Reference track** — a FIT/GPX/TCX file from which only the geometry is taken (a sequence of coordinates and, optionally, altitude). Its timestamps are ignored.
- **Anchor** — a pair (time from the Original, position along the Reference track). Obtained when a GPS point of the Original lies close to the Reference track.
- **Measured zone** — a time interval covered by dense Anchors.
- **Estimated zone** — a time interval between Anchors where the position is interpolated.
- **Alignment** — the process of building a "time → distance along the Reference track" function from the Anchors.
- **Repaired activity** — the new FIT: the time grid and sensors from the Original, the coordinates from the Reference track according to the Alignment.
- **Repair report** — JSON with before/after metrics, zones, warnings and the data for the preview.

## 4. Features

### 4.1 File upload
**Description:** The user adds the Original and the Reference track by drag and drop or by choosing a file. The format is detected from the content, not only from the extension. Realizes UJ-1, UJ-2.

#### FR-1: Accepting the Original
The user can upload a FIT activity of up to 20 MB.
**Consequences (testable):**
- A file with no record messages or with an invalid FIT header is rejected with the message «Це не схоже на FIT-активність» ("This does not look like a FIT activity").
- FITs in which some or all records have no coordinates are supported.

#### FR-2: Accepting the Reference track
The user can upload a track in FIT, GPX (track or route) or TCX format.
**Consequences (testable):**
- A track with fewer than 2 points is rejected.
- The track's timestamps do not affect the result.

#### FR-3: Compatibility check
The system checks that the track and the Original are geographically related.
**Consequences (testable):**
- If the start of the Original (its first valid GPS point) is farther than 2 km from every point of the track, the Report contains the warning `TRACK_FAR_FROM_ORIGINAL` [ASSUMPTION: 2 km is the threshold].
- If the Original has no GPS point at all, the Report contains the informational warning `NO_ORIGINAL_GPS`, and the Alignment becomes fully estimated.

### 4.2 Alignment and repair
**Description:** The heart of the product. The system builds Anchors, chooses the longest plausible chain among them and builds a monotonic "time → distance" function. From it, it generates the Repaired activity. Realizes UJ-1, UJ-2.

#### FR-4: Finding Anchors
The system projects every GPS point of the Original onto the Reference track and treats a point lying ≤ 20 m from the track as an Anchor [ASSUMPTION].
**Consequences (testable):**
- The search is monotonic: an Anchor cannot roll back along the track (except on a loop track that passes the same point twice, which monotonicity resolves).
- The Anchor chain does not exceed the sport's maximum speed (running 7 m/s, cycling 25 m/s, other 15 m/s) [ASSUMPTION].
- Frozen GPS points (the position does not change while the sensors show movement) do not become Anchors.

#### FR-5: Interpolation and smoothing
Between Anchors and after the last Anchor the distance is distributed in proportion to moving time, taking the Original's pauses into account.
**Consequences (testable):**
- The last point of the Repaired activity = the end of the Reference track; the first = its start.
- The "time → distance" function is monotonically non-decreasing.
- During the Original's pauses (timer stop) the distance does not grow.

#### FR-6: Generating the Repaired activity
The system creates a FIT with the same timestamps as the Original.
**Consequences (testable):**
- All heart_rate, power, cadence and temperature values of the Original are kept at the same timestamps.
- total_elapsed_time equals the Original's (±1 s). total_timer_time takes pauses into account.
- total_distance = the length of the Reference track (±0.5 %).
- The Original's laps are kept in time; their distances are recomputed.
- Zero power that the device derived from broken GPS is not carried into the Estimated zone.
- Altitude comes from the track (if present) with a shift that aligns it with the Original. Otherwise it comes from the Original.

### 4.3 The "Before / After" preview
**Description:** After processing, the user sees a summary, a map and charts. Realizes UJ-1 (climax).

#### FR-7: Metric cards
The UI shows distance, total time, average pace/speed and average heart rate for the Original and the Repaired activity.

#### FR-8: Map
The UI shows the Original GPS track (dashed, muted colour) and the Repaired track (bright), the start/finish and the point where the last Measured zone ends.

#### FR-9: Chart over time
The UI shows the pace (or the speed for cycling) of the Repaired activity and of the Original, the heart rate, and a Measured/Estimated zone band.
**Consequences:** hovering over the chart highlights the position on the map.

#### FR-10: Warnings
The UI shows every warning of the Report in plain language.

### 4.4 Delivering the result
#### FR-11: Downloading the FIT
The user downloads the Repaired activity as `<original name>_fixed.fit`.

#### FR-12: Command line
A developer can run `fitfix repair ORIGINAL TRACK -o OUT` (today the usage text says `trackback repair`) and get the same result as in the UI.

### 4.5 Strava integration *(not in the MVP)*
#### FR-13: Sign-in with Strava (OAuth2)
#### FR-14: Choosing a Strava activity as the Original (through the Streams API)
#### FR-15: Uploading the Repaired activity to Strava (Uploads API) with a hint to delete the old one
**Notes:** The Strava API does not return the original FIT, so the Original will have to be reconstructed from streams (time, latlng, distance, heartrate, watts, cadence, altitude) [ASSUMPTION]. Check the API limits and Strava's rules on duplicates.

## 5. Non-Goals (Explicit)
- We do not change sensor data (heart rate, power) and do not "improve" the result.
- We do not store users' files after processing (stateless).
- No accounts and no processing history in v1.
- We do not build our own route editor in v1.

## 6. MVP Scope
### 6.1 In Scope
- FR-1 … FR-12, the UI localised in Ukrainian (the structure is ready for English).
- A Docker image that brings up the UI and the API with one command.
### 6.2 Out of Scope for MVP
- Strava (FR-13…15) — v1.1. [NOTE FOR PM] This is the main "wow" for the user; keep it first in the backlog.
- Drawing a route on a map with snapping to roads — v1.2.
- Batch processing, a mobile app.

## 7. Success Metrics
**Primary**
- **SM-1:** On the reference pair of files (`Run_4k_Chabany` + `FFF`) the average pace in the Measured zone differs from the Original by ≤ 5 %. Validates FR-4, FR-5.
- **SM-2:** 100 % of generated files pass a re-parse (fitparse) and contain correct session/lap/activity. Validates FR-6.
**Secondary**
- **SM-3:** Processing a 2-hour activity takes < 3 s on the server. Validates FR-4…6.
**Counter-metrics**
- **SM-C1:** The share of the Measured zone is not to be optimised. Widening the Anchor threshold "for nicer numbers" gives false paces (verified: at 35 m the algorithm clung to garbage).

## 8. Open Questions
1. How should it behave if the Reference track is longer or shorter than the real movement (for example, the user drew an extra lap)?
2. Is a "trust the time from the track" mode needed when the track has correct timestamps from another device?
3. Should the original file_id (the watch's maker and model) be kept? Strava shows it as the device.

## 9. Assumptions Index
- §4.1 FR-3 — the "far" threshold = 2 km.
- §4.2 FR-4 — the Anchor threshold is 20 m; maximum speeds by sport.
- §4.5 — the Original from Strava is reconstructed from Streams.
