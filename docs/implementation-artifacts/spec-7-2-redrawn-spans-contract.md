---
title: 'Story 7.2 — The service reports every redrawn stretch'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'dispatch'
baseline_commit: '60e7f9de0bee1e0fd7c58f25d62e05dbf474af60'
review_loop_iteration: 0
context: ['{project-root}/docs/planning-artifacts/epics.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The core can repair several drawn stretches (7.1), but no request can ask for it: a GPX is always read as one line, and the answer names one redrawn stretch.

**Approach:** The request gains a field `trackSegments` (`joined`, the default, or `separate`). With `separate` and a GPX of several `<trkseg>`, each segment is one part of the track and the repair is 7.1's. The answer's `redrawn` (one span or null) becomes `redrawnSpans` (a list, empty for a whole track); the core's single `RedrawnSpan` goes, so the list is the one source (AD-16). The web app reads the new shape and shows the first span until 7.3 lists them all.

## Boundaries & Constraints

**Always:** Separate segments are an explicit opt-in. A GPX with several `<trkseg>` is common for a whole route (every pause in a Strava export opens one), so reading them apart by default would turn whole routes into fragments; every existing client keeps today's reading. An unknown `trackSegments` value is refused with a declared code, like the coverage mode (AD-18, with its Ukrainian text). A one-segment GPX, and every non-GPX track, reads as one part whatever the field says. A segment with fewer than 2 positioned points is refused with `TRACK_TOO_FEW_POINTS`. DTOs by hand, no derived value (AD-14); `redrawnSpans` carries seconds and metres per span, in the order they are run. No coordinate in any log (AD-9).

**Never:** No new drawing UI (7.4) and no list UI (7.3). No change to `/api/inspect`. No default parameter on a public core signature (AD-10): the new mode is an explicit overload.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Default | GPX of 2 segments, no field | Read as one line, as today | N/A |
| Separate | Same GPX, `trackSegments=separate` | Two parts; two redrawn spans | N/A |
| One segment | `separate`, one `<trkseg>` | One part, one span, as today | N/A |
| Not GPX | `separate` with FIT or TCX | One part | N/A |
| Thin segment | `separate`, a segment of one point | Refused | `TRACK_TOO_FEW_POINTS` |
| Unknown value | `trackSegments=bogus`, or two values | Refused | `TRACK_SEGMENTS_MODE_INVALID`, 400 |
| Whole track | No fragment | `redrawnSpans` is `[]` | N/A |
| Web | A report with one span | The card shows it as before | N/A |

</frozen-after-approval>

## Code Map

- `src/FitFix.Core/Models.cs` (`TrackSegmentsMode`), `Tracks/GpxTrackReader.cs` (`ReadSegments`), `Tracks/TrackReader.cs` (read with a mode), `RepairPipeline.cs` (explicit overload threaded to `Finish`).
- `src/FitFix.Core/Diagnostics/DiagnosticCodes.cs` -- `TrackSegmentsModeInvalid`; `web/src/i18n/uk.ts` its text; `web/src/api/contract.test.ts` lists the registry.
- `src/FitFix.Core/RepairReport.cs`, `RepairService.cs`, `Cli/Program.cs` -- `RedrawnSpan` removed, `RedrawnSpans` is the one list.
- `src/FitFix.Api/RepairEndpoint.cs`, `Contracts/RepairResponse.cs` -- the field, its constants, `RedrawnSpans` in the answer.
- `web/src/api/repair.ts`, `test/fixtures.ts`, `components/Result.tsx` -- `redrawnSpans`; the card takes the first.
- Tests: core reader and pipeline, API field and contract shape, web.

## Tasks & Acceptance

**Execution:**
- [x] Core: segments mode, GPX segments, reader, pipeline overload, code
- [x] Core and CLI: drop `RedrawnSpan`, use the list
- [x] API: field, validation, `redrawnSpans`, shape test
- [x] Web: type, fixtures, the one-span adaptation, the code's text
- [x] Tests for every matrix row

**Acceptance Criteria:**
- Given a two-segment GPX over the two-dropout run and `trackSegments=separate`, when repaired over HTTP, then `redrawnSpans` has two entries in order and five zones.
- Given the same GPX without the field, when repaired, then the answer is today's.

## Verification

**Commands:**
- `dotnet test` and `npm --prefix web run typecheck && npm --prefix web run test && npm --prefix web run build` -- expected: pass, the private pins unchanged

## Implementation Notes

- Core: `TrackSegmentsMode` (`Joined` is the zero value), `GpxTrackReader.ReadSegments`, `TrackReader.ReadReferenceTrack(stream, options, mode, out format)`, one explicit `RepairPipeline.Repair` overload, `TRACK_SEGMENTS_MODE_INVALID` declared (blocking, 400 by default). `RepairReport.RedrawnSpan` is gone; `RedrawnSpans` is the one list and the CLI prints each.
- API: form field `trackSegments`, constants `TrackSegmentsModes`, logged as `{TrackSegments} segments` (no coordinate); `redrawn` became `redrawnSpans` (a list, `[]` for a whole track).
- Web: `redrawnSpans?` in the type (absent from an older service reads as empty), fixtures and tests follow, `Result` names the first span until 7.3, the new code's text is in `uk.ts`.
- 317 + 6 core tests (`TrackSegmentsTests`), 142 API tests (six new over HTTP: separate, default unchanged, one segment and other formats unchanged, thin segment, unknown and double values), 359 web tests, typecheck and build pass; the private pins unchanged.
- Reviewers: see the Review Triage Log.

## Review Triage Log

Layer run: verification-gap only (retro action item 4).

| Finding | Verdict | Route | Evidence |
|---|---|---|---|
| CLI prints and words `RedrawnSpans` untested (loop replaced with `Take(0)` stayed green) | low | defer | The CLI has no test project at all (already in `deferred-work.md`), and no CLI path can reach more than one span: it has no flag for separate segments. |
| The log line for `separate` unasserted (the argument replaced by a constant stayed green) | low | patch | Real, cheap: a test over HTTP with `trackSegments=separate` asserts `Separate segments` in the log and no coordinate. |
| The `Files` doc comment orphaned by the inserted block | low | patch | Real: moved back onto `Files`. |
| Stale "Null for a whole track" comment in `RepairService` | low | patch | Real: now "Empty". |
| Web never sends `trackSegments`; `/api/inspect` reads joined | low | no change | Intended by the spec: 7.4 sends it, inspect has no mode. |
| `parts.Count > 1` to `> 0` survives | low | no change | Equivalent: one part from `FromParts` is `FromPoints` (7.1 pins it). |
