---
title: TrackBack — Product Brief (written as FitFix)
created: 2026-11-19
status: final
agent: Analyst (Mary) — bmad-product-brief, fast path
---

# Product Brief: TrackBack

> The product was called FitFix when this brief was written (2026-11-19); the name changed to TrackBack on 2026-11-30. The text below uses the new name.

## Executive Summary

TrackBack is a service that "heals" workouts with broken GPS. The user uploads the original FIT file from the watch (correct time, heart rate, power, cadence) and a file with the correct route (FIT, GPX or TCX: drawn in an editor, exported from another device or service). TrackBack stitches them together: the route comes from the second file, the time and the sensors from the original. The track is attached to real time point by point. The output is a clean FIT that imports correctly into Strava, Garmin Connect and other platforms.

The problem is real and painful. A watch loses its satellites in the middle of a run and the distance "freezes" at 3.9 km although the person ran 6.5. Existing editors (for example, those that generate FFF files) draw the correct line but lay it over time naively. They squeeze the whole route into the original's "moving time" and put the last point on the finish. Strava then shows a 3:20/km pace and a 14-minute hole instead of the real 5:30/km.

## The Problem

- **Who:** amateur runners and cyclists for whom Strava is a diary, a motivation and a social network.
- **Pain:** broken GPS spoils the distance, pace, splits, segments, achievements and yearly statistics. "My run did not count" is emotionally unpleasant.
- **How they cope now:** they delete the activity, fix the distance by hand (losing the map), or look for online editors. Those often produce a new track with the wrong time, which is exactly the case this project was born from (files `Run_4k_Chabany.fit` + `FFF.fit`, 2026-11-19).
- **Cost of the status quo:** lost records and segments, distorted training statistics (pace, load), hours of manual fiddling.

## The Solution

A web application with three steps: **Upload → Check → Take**.

1. Two drop zones: "Original workout" and "Correct track".
2. A before/after comparison: a map with both tracks, a pace and heart-rate chart over time. It shows where the GPS was reliable and where the distance was distributed by calculation.
3. Download of the repaired FIT. Later, a single "Upload to Strava" button.

The key mechanism is **time alignment**. Where the original GPS still matches the correct track, we take the athlete's real position in time. Where the GPS is broken, we spread the distance smoothly between reliable anchors.

## What Makes This Different

- **Honest time.** Not just "swapping the line" but restoring the real pace using all the reliable data of the original.
- **Nothing is lost.** Heart rate, power, cadence, laps and pauses are carried over from the original.
- **Transparency.** The user sees which part of the track is "measured" and which is "calculated" before downloading.
- To be honest: there is no technological moat. The advantage is focus on one painful case and good UX.

## Who This Serves

- **Primary:** Ілля, an amateur runner from Kyiv who runs 3–4 times a week and logs everything in Strava. He wants a workout with a GPS glitch to look the way he really ran it, within 1 minute and without manual wizardry.
- **Secondary:** cyclists, triathletes, and coaches who clean their athletes' data.

## Success Criteria

- The repaired file imports into Strava without errors, with the right distance and total time (±1 s of the original).
- Pace on segments in the "reliable" zone differs from the original by ≤ 5 %.
- From opening the page to downloading the file takes < 60 s for a new user.
- Ілля uses the service every time the GPS glitches, instead of deleting the activity.

## Scope

**v1 (MVP):** web UI + API, input FIT (original) + FIT/GPX/TCX (track), a before/after preview, FIT download, Docker deployment, a command-line tool for developers.

**Later:** Strava integration (OAuth, importing an activity, uploading the repaired one), drawing a route on a map with snapping to roads, batch processing, accounts.

**Out of scope:** editing sensor data (heart rate, power), "tweaking" results, generating fake activities.

## Vision

In 2–3 years TrackBack is a "repair shop" for sports data: you connect Strava or Garmin, the service notices suspicious activities itself ("GPS froze at minute 22 — fix it?") and offers a fix in one tap.
