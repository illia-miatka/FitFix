---
title: 'Story 7.4 — Draw every broken stretch before confirming'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: 'b144f40600a241b81454fb1617c3173a63596e68'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A file whose GPS broke more than once can have only one stretch drawn per repair: switching stretch dropped the points of the one left, and a confirmation sent a single line, so a second drawing replaced the first.

**Approach:** Each stretch keeps its own drawing (points, undo and redo). Switching stretch leaves the points of the one left, the chooser says how many each holds, and the lines of the stretches not on screen stay on the map. Confirming sends one line for each stretch that has points, in the order they are run, as one GPX with a `<trkseg>` each and `trackSegments=separate`; the stretches nobody touched are left to the watch. Both maps (the entry map before any repair and the result map) work this way, and the way the drawn file is read travels with it into every later answer, so a repeat never reads several stretches as one line.

</frozen-after-approval>

## Implementation Notes

- `StretchDrawing.tsx`: `useStretchDrawings` (a history per stretch, `dispatchFor`, `drawn`, `resetAll`), `confirmable` on the toolbar (anything drawn anywhere), `counts` on `StretchChooser`. `EntryMap` and `RouteMap` use them and show the other stretches' drawings as lines without points; the chooser stays on screen while drawing.
- `drawing.ts`: `drawnGpx` and `drawnTrackFile` take several lines. `api/repair.ts`: the `trackSegments` field and `TrackSegmentsMode`. `App.tsx`: `answered.current.segments` is stored with a drawn file, repeated by the coverage and length answers, and cleared with the other answers when a track or original is chosen again.
- Tests: component tests for both maps (switching keeps points, counts, one line per stretch with points, confirm enabled from another stretch, close forgets), App tests (several segments over the entry map, the reading repeated, the reading forgotten for a chosen track), `contract.test.ts` pins the field and both tokens against the server source. 379 web tests, typecheck, build and Prettier pass.
- A single drawn stretch of several is one part for the core (Story 7.1 attaches it by its own ends).

## Review Triage Log

Layer run: verification-gap only (retro action item 4).

| Finding | Verdict | Route | Evidence |
|---|---|---|---|
| `trackSegments` and its tokens unpinned against the server (renaming the server constants left the web suite green) | medium | patch | Real: three assertions added to `contract.test.ts`; the rename now fails. |
| The reading not cleared when a new track is chosen (`forgetAnswers` keeping it stayed green) | medium | patch | Real: a stale `separate` would read a watch's pause segments as stretches. App test draws, starts again, chooses a track, answers the fragment question and asserts no `trackSegments`; the mutant fails. |
| Other stretches' drawn lines unverified (removing them stayed green) | medium | patch | Real: exact `route-drawn` counts on both maps; both mutants fail. |
| Redundant sort in `drawn`; `dispatchFor` recreated each render | low | no change | Harmless: numeric keys enumerate ascending, and the layer re-attaches its listener each render as it did. |
