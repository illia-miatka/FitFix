---
title: Spike — .NET 10 + the official Garmin FIT SDK
created: 2026-11-19
status: done
---

# Spike: does a .NET core hold up for TrackBack

> Written as FitFix on 2026-11-19; the product is TrackBack since 2026-11-30. Code names (`FitFix.*`) are unchanged.

## Questions the spike answered

1. Does the official Garmin FIT SDK read and write everything we need (position, altitude, distance, heart rate, power, cadence, temperature)?
2. Does the algorithm from `prototype/` port to C# without losing the result?
3. Can the prototype's hard-coded hacks (`t > 1720`, the 1300 s threshold) be replaced with data-driven rules?

## Answers

**1. The SDK: yes.** `Garmin.FIT.Sdk` 21.222.0 (NuGet, Garmin's official package, `Dynastream.Fit`).
Reading is `Decode` + `MesgBroadcaster`, writing is `Encode`. Every field we need exists as
`Get*/Set*` on `RecordMesg`, including `EnhancedAltitude` and `EnhancedSpeed`.
The FIT we write reads back and has the structure Strava expects:
`file_id → event(timer start) → record × N → event(timer stop_all) → lap → session → activity`.

**2. The algorithm: yes.** The port gives the same numbers as the Python prototype.
On a synthetic fixture (a run at 3.0 m/s, 36 min, GPS froze at 1300 s):

| Metric | Value |
|---|---|
| Device distance (before) | 3.90 km |
| Recovered distance | 6.50 km (= the track's length) |
| Total time | 36:00 (equals the Original) |
| Pace | 9:13/km → 5:32/km |
| Reliable zone | up to 21:35 (60 % of the activity), 1129 anchors |
| Maximum anchor deviation | 3.00 m |
| Altitude at the start | 182.8 m (the track was shifted by −400.8 m) |

**3. Hacks: two of three removed.**
- `t > 1720` → `GpsStallDetector`: looks for a window in which the position does not leave 15 m
  for ≥ 90 s while cadence is non-zero (so it is a GPS failure, not a pause).
  On the fixture it finds the failure at 1296 s instead of the hard-coded 1720.
- The "1300 s" threshold for zero power → a local rule: zero power is discarded only
  where the device's own distance did not grow over the last 10 s.
- Speed thresholds by sport → `AlignmentOptions.ForSport` (running 7, cycling 25, other 15 m/s).

## What appeared in the repository

- `src/FitFix.Core` — the pure core: `Geo`, `ReferenceTrack`, `Aligner`, `GpsStallDetector`,
  `RepairService`, FIT readers and writer (`Fit/`), GPX and TCX readers (`Tracks/`)
  with the format detected from the file's content.
- `src/FitFix.Cli` — `fitfix repair ORIGINAL TRACK -o RESULT` (PRD FR-12).
- `tests/FitFix.Core.Tests` — 25 tests: a synthetic fixture with broken GPS,
  a FIT round trip, track readers, and a test on a real pair of files
  (it quietly exits if the private fixtures are missing).

## What was left open (for the architecture backlog and the stories)

- **Pauses (timer stop/start).** Not handled: distance must not grow during pauses (FR-5).
  The Original's `event` messages must be read and the pauses excluded from interpolation.
- **Laps.** One lap is written for the whole activity; the Original's laps must be carried over
  by time with recomputed distances (FR-6).
- **Choosing the anchor chain.** Currently a greedy set; the PRD calls for "the longest plausible
  chain" (DP / LIS with a speed limit). The greedy version works on the fixture and on the real
  case, but may go wrong on a loop track with a repeated pass.
- **Freeze detector versus a long pause.** If the Original has no cadence, the detector
  treats standing still as a GPS failure. For cycling (no cadence) this may be wrong.
- **Checking on real files.** `tests/fixtures/private/` is empty —
  `Run_4k_Chabany.fit` and `FFF.fit` must be put there, then `PrivateFixtureTests` comes alive.
- **`.gitignore` fixed:** the rule `!tests/fixtures/**/*.fit` stood after the ban
  and brought private GPS files back into the index. The private folder is now excluded last.

## The stack as fixed

- Backend: .NET 10 (LTS, locally 10.0.302), ASP.NET Core Minimal API (not created yet),
  `Garmin.FIT.Sdk` 21.222.0, GPX/TCX through `System.Xml.Linq`.
- Frontend: React 19 + Vite + Tailwind 4, react-leaflet 5, Recharts 3 (Node was not
  installed locally yet).
- One Docker image: the front end is built, then served as static files by ASP.NET Core.
- Stateless, no accounts, a local `docker compose up` as the target way to run.
