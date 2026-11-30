---
title: 'Story 7.1 — The core attaches every segment of a fragment'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'dispatch'
baseline_commit: '99ae75e8c6ad6696c265175fda739a0ad0f7ed33'
review_loop_iteration: 0
context: ['{project-root}/docs/planning-artifacts/epics.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** A fragment is one span in the core (AD-27): `Alignment.Reach`, one pair of attach points, one `RedrawnSpan`. A file whose GPS broke twice can have only one stretch repaired.

**Approach:** A reference track may be built from several parts, one per broken stretch, in the order they are run. The core attaches each part by its own two ends exactly as it attaches one, tiles the zones measured, estimated, measured, estimated, measured, and clips smoothing and blind-second bridging at each span. A track of one part runs the code it runs today and must give today's numbers.

## Boundaries & Constraints

**Always:** Each part is attached by `AttachingFragment`'s own rules (endpoint matches within `TrackEndAttachmentMeters`, reachability, unaccounted-seconds preference), with the parts taken in order and each part's span starting no earlier than the previous one ends. A part that finds no place after the previous span, or parts out of the order they are run in, is a refusal with the existing `TRACK_ATTACHES_NOWHERE`, naming the part. Outside every span the watch's own coordinates, altitude and distance stand (AD-26). Thresholds only in `AlignmentOptions` (AD-10). A multi-part track is always a fragment: coverage `WholeRoute` is ignored for it, and the shorter-than-activity detection is not asked.

**Never:** No reading of multi-segment GPX (Story 7.2) and no contract, API or web change; no new diagnostic code. `RedrawnSpan` stays one span (the first) until 7.2 replaces it. No second repair of a repaired file.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| One part | Track built as before | Identical anchors, zones and numbers to today | N/A |
| Two parts, two dropouts | Each part covers one dropout | Two spans; zones M, E, M, E, M; outside the spans the watch's own | N/A |
| Seams | Distance across each span boundary | Step stays the athlete's own pace; no jump either side | N/A |
| Out of order | Parts given in reverse | Refusal `TRACK_ATTACHES_NOWHERE` naming the part | Code |
| Overlap | Second part's only places lie inside the first span | Same refusal | Code |
| Part attaches nowhere | One part near no position | Same refusal naming the part | Code |
| Whole-route mode | Several parts with `WholeRoute` | Treated as a fragment | N/A |
| Parts touching | Second span begins where the first ends | One estimated zone, two spans | N/A |

</frozen-after-approval>

## Code Map

- `src/FitFix.Core/ReferenceTrack.cs` -- `FromParts` (per-part de-duplication, concatenated, the connecting edge zero-length), `Parts` with each part's first/last point and cumulative distances; a one-part track reports one part.
- `src/FitFix.Core/Alignment.cs` -- `Spans` (list of `TrackReach`, defaults to `[Reach]`); `Reach` stays the envelope.
- `src/FitFix.Core/Aligner.cs` -- `AttachingFragment` generalised over parts (one part: today's path untouched); `Choose` and `Reachable` take the part's length, not the track's.
- `src/FitFix.Core/RepairService.cs` -- `Smooth` and `MeasuredGeometry` read every span; `RedrawnSpans` on the report beside `RedrawnSpan`; `WholeRoute` ignored for several parts.
- `src/FitFix.Core/RepairReport.cs` -- `RedrawnSpans`.
- Tests: `FragmentTests.cs` or a new `MultiFragmentTests.cs`, `GeometryTests`-style track tests, the private pins unchanged.

## Tasks & Acceptance

**Execution:**
- [x] `ReferenceTrack.FromParts` + tests -- distance across parts, zero connecting edge, per-part dedupe, one part equals `FromPoints`
- [x] `Alignment.Spans`, `Aligner.AttachingFragment` over parts -- anchors, zones, refusals
- [x] `RepairService` -- spans in smoothing and geometry, `RedrawnSpans`, `WholeRoute` rule
- [x] Tests -- every matrix row; one-part byte-identity against `FromPoints`; real pair unchanged

**Acceptance Criteria:**
- Given the real Chabany pair and the pinned fragment rows, when repaired, then every number is today's.
- Given the synthetic run with two dropouts and two parts, when repaired, then two spans, five zones, and the outside of both spans is the watch's own.

## Verification

**Commands:**
- `dotnet test` -- expected: all pass, the private pins unchanged

## Implementation Notes

- `ReferenceTrack.FromParts` de-duplicates each part on its own and lays them end to end with a zero-length connecting edge, so the cumulative distance counts what the parts hold. `Parts` always has at least one entry; a track from points has one covering it.
- `Aligner.AttachingFragment` hands a multi-part track to `AttachingParts` (greedy, in order, `notBefore` = where the previous span ended); a single part runs the code it ran, now through the shared `FragmentAlignment` builder. `Choose` and `Reachable` take the part's length. `Alignment.Spans` defaults to `[Reach]`.
- `RepairService`: `Smooth` clips at the span a second lies in (`SpanContaining`), `MeasuredGeometry` bridges outside every span, `WholeRoute` is ignored for several parts, `RedrawnSpans` beside the unchanged `RedrawnSpan` (the first).
- Verified: the whole existing suite, including the private real-pair pins, passes unchanged; a one-part track built by `FromParts` repairs identically to `FromPoints`. 15 new tests. Mutations checked: no `notBefore` filter (two tests), `WholeRoute` not ignored, unclipped smoothing (two tests).
- After the review: refusal for several parts on an activity with no GPS, and six more tests (each span drawn from its own part, three parts, a blind stretch between spans, the fragment question, the freeze). 317 core tests.
- Not pinned, said plainly: the head-only fallback's `notBefore` start (a part whose head finds no place after the previous span) and `MeasuredGeometry` over a later span, which is equivalent to the first-span mutation because those seconds are estimated. Reviewers skipped (standing instruction); no web or API change.

## Review Triage Log

Layer run: verification-gap only (retro action item 4: one layer per story). The reviewer mutated a copy and probed what each survivor changes.

| Finding | Verdict | Route | Evidence |
|---|---|---|---|
| Records inside a later span never compared with that part's geometry | medium | patch | Real: first anchor at distance 0 left 311 tests green and froze the second stretch at one point. Test over each span's midpoint; the mutant now fails. |
| A blind stretch between two spans bridged by the track, not the neighbours | medium | patch | Real: an envelope instead of per-span left everything green and froze the athlete for 100 s. Test with no fix 900-1000 s; the mutant fails. |
| Part length versus track length in the reachability gate | medium | patch | Real: three parts of 1800 m were refused with the track's length. Three-part test; the mutant fails. |
| Freeze handling and `GPS_STALL_DETECTED` untested for several parts | medium | patch | Real: `stallAt = null` survived. Test on the frozen run; the mutant fails. A part attaching to a frozen position is still unpinned: no fixture offers a tail near the frozen place. |
| Several parts over an activity with no GPS fall back to the whole-track mechanism | high | patch | Real: probe laid a 1185 m track over 2160 s with `FEW_ANCHORS`. Now refused with `TRACK_ATTACHES_NOWHERE`; a test. |
| Several parts ask `TRACK_IS_A_FRAGMENT` under detection | low | no change, pinned | Consistent with one fragment: the athlete is asked unless the coverage is stated as a fragment, which the drawing flow does. A test says so. |
| `Reach` flags and `MeasuredUntilSeconds` for several parts asserted nowhere | low | no change | No consumer for a fragment alignment (grep). |
| `SpanContaining` last-span, `MeasuredGeometry` first-span mutants | low | no change | Equivalent: those seconds are estimated and never asked about. |
