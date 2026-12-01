---
title: 'A stretch in the wrong hemisphere is not the route (islands)'
type: 'bugfix'
created: '2026-12-01'
status: 'done'
route: 'oneshot'
---

## Intent

Ілля supplied two real cycling originals (`Afternoon_Ride.fit`, `Morning_Ride.fit`, kept in the private fixtures) whose GPS was carried to Lima for tens of minutes and back. The inspection called those positions trusted: 268 of 1 338 on the afternoon ride were in Lima, and the broken stretch started only where Lima ended.

## Measured

Cleaning (AD-25) judges each position against its neighbours, with a vote that seats a new reference after a run of discards. A spoofed stretch moves like a ride, so every Lima position answers the next one; the vote seated it as the route, and discarded the first positions of the real route on the way back.

## What changed

- `GpsCleaner` runs an island pass before the vote (AD-25, rule of 2026-12-01): split at impossible steps longer than `IslandJumpMeters` (new option, 5 000 m), keep the heaviest chain of reachable stretches, discard stretches strictly between the first and last kept one that hold more than `LeadingAgreementPositions` positions.
- Deliberately not touched: stretches at either end of the series (nothing proves which side is the athlete), bursts of a few positions (the vote's), and any jump under 5 km. The first draft judged every impossible step and moved the validated repair of the real 5 km original from 6 362 m to 6 427 m; the 5 km floor puts it back, and a test (`PrivateFixtureTests`) pins both.
- Tests: four synthetic (an island between two jumps, no return, a far but possible ride, a leading stretch), the option read from `AlignmentOptions`, two real files that keep nothing outside Kyiv. Two mutations (the interior restriction, the distance floor) each fail tests.

## Result on the real files

Afternoon ride: Lima gone, one broken stretch 542–2 294 s. Morning ride: Lima gone, 976–12 361 s and 13 683–13 966 s broken. Repair of these two needs a clean route for the broken stretches (drawn on the map, or a file); the two GPX exports Ілля supplied for them are Strava's export of the same broken activity (they contain the same Lima points), and `Morning_Ride.gpx` is a different day (22 August) from `Morning_Ride.fit` (27 September).

## Not done

The CLI reports a track of 26 000 km and exits 0 when handed such a GPX as the route; a track whose own series jumps across hemispheres is not cleaned (the cleaner reads originals only). Recorded in `deferred-work.md`.
