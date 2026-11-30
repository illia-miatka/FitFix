---
title: 'Story 8.2 — An original in GPX or TCX'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
---

## Intent

A runner whose export is not a FIT can give the service a GPX or a TCX as the original. The inspection describes it like a FIT; the repair keeps its time and sensors and writes a FIT as before. The format is decided from the bytes, once (AD-13).

## What changed

- `FileFormat.Detect` (core): the one detector, shared by the reference track and the original. `ActivityReader` is the one composition that reads an original (FIT → `FitActivityReader`, GPX → `GpxActivityReader`, TCX → `TcxActivityReader`); `RepairPipeline` and `InspectEndpoint` go through it.
- GPX: `trkpt` time, position, `ele`, and the extensions `hr`, `cad`, `atemp`, `power`, `speed`; sport from the track's `type`; a new `trkseg` after a gap is a pause. No device distance.
- TCX: time, position, altitude, `DistanceMeters`, heart rate, cadence / `RunCadence`, `Speed`, `Watts`; sport from `Activity@Sport`; laps from `Lap`; a new `Track` inside one `Lap` is a pause.
- Three new declared codes with Ukrainian text: `ACTIVITY_FORMAT_UNKNOWN`, `ACTIVITY_HAS_NO_TIME` (a GPX or TCX with no timestamps, a route, says it has no time to keep), `ACTIVITY_HAS_NO_RECORDS`. A new `InvalidActivityFileException`. A sensor value out of its range is no value.
- The dropzone's hint and aria label, the README and the CLI usage no longer say FIT only. `uk.howItWorks` names no format and is unchanged; `uk.privacy` and `docs/PRIVACY.md` are unchanged (nothing new is read, written or stored).

## Measured first (acceptance criterion 4)

The real 5 km original written as a GPX and as a TCX the way an exporter writes them (no record inside a pause), repaired with the same route, against the FIT's 6362.12 m and four zones:

| Format | Repaired distance | Zones |
|---|---|---|
| FIT | 6362.12 m | 4 |
| TCX | 6362.13 m | 4 |
| GPX | 6324.24 m (0.6 % under) | 7 |

The GPX differs because it carries no device distance, and on this watch the device distance is what shows where the GPS broke — its positions keep coming after it does (Story 6.1). That is the format's limit, not the reader's. The private-fixture test pins the TCX to 1 m and the same zones, the GPX to a 64 m window with no zone count.

## Checked

- 341 core and 192 API tests, 394 web tests; four mutations of the readers (TCX pause, GPX heart-rate element, GPX routed to the TCX reader, the cycling labels) each fail a test.
- Not done: a GPX or TCX straight from Strava or a Garmin export was not available; the exporter in `ActivityExport` follows their documented shape. Cadence is taken as the file states it (a Garmin run cadence is per leg).
