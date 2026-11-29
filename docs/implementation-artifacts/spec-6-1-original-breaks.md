---
title: "Story 6.1 — The service says where the original's own GPS held and where it broke"
type: 'feature'
created: '2026-11-29'
status: 'done'
route: 'dispatch'
baseline_commit: 'a815474528e8b2a97400181aab6fac61ee1426e3'
review_loop_iteration: 0
context: ['{project-root}/docs/implementation-artifacts/epic-6-context.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** An athlete with no route file cannot be shown where their run went wrong: the service describes an uploaded original with counts and a flag, but not where its positions can be trusted or where they stop.

**Approach:** The core reads the original once (`OriginalGps`): the positions the repair would trust, by record index, and the broken stretches as intervals of seconds with a kind. `/api/inspect` carries both for an original; the next story's map draws from them.

## Boundaries & Constraints

**Always:** One core owner of the answer; the endpoint and the page only transcribe it (AD-15, AD-16). Series are as long as the record count, `null` where there is no trusted position, never thinned (AD-5). A stretch is a gap in trusted positions longer than `EstimatedZoneGapSeconds` of moving time, or the tail the stall detector condemns; no new threshold (AD-10). Pauses are not gaps. No coordinate or file name in any log line (AD-9). Kinds travel as strings (AD-14). The description is judged by the original's own sport, as before.

**Never:** No change to the repair, its zones or its report. No new warning code. No thinning, rounding or derived value (distance, share) in the contract. No second endpoint: the decision is recorded as AD-28 in the spine.

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| GPS held throughout | Positions every second | Positions as cleaned, no stretch | N/A |
| Froze | Position stuck from second S to the end | Positions before S only; one `froze` stretch from the last trusted position to the end | N/A |
| Dropout and return | No position for 60 s mid-run | One `noPositions` stretch from the last position before to the first after | N/A |
| Dropout at the tail | Positions end 120 s before the last record | One `noPositions` stretch from the last position to the end | N/A |
| Pause with no positions | 5 min timer stop, no records | No stretch: moving time did not pass | N/A |
| No position at all | Every record unpositioned | No positions, no stretch, `hasPosition` false | N/A |
| Starts blind | First trusted position at 90 s | One `noPositions` stretch from 0 to it | N/A |
| Cleaned positions | Impossible spikes | Spikes are `null` in the series, counted as before | N/A |

</frozen-after-approval>

## Code Map

- `src/FitFix.Core/OriginalGps.cs` -- new: `GpsBreakKind`, `GpsBreak`, `OriginalGpsReading`, `OriginalGps.Read`; runs the repair's own sequence (`WithoutImpossiblePauses`, `GpsCleaner.Clean`, `GpsStallDetector.Detect`).
- `src/FitFix.Api/InspectEndpoint.cs` -- `Describe` reads through `OriginalGps` instead of cleaning itself; one cleaning, one answer.
- `src/FitFix.Api/Contracts/InspectResponse.cs` -- `OriginalInspectionResponse` gains `Latitude`, `Longitude` (nullable per record) and `BrokenStretches` (`{ kind, fromSeconds, toSeconds }`).
- `web/src/api/inspect.ts` -- the same members in the client's type (optional while older answers exist); fixtures follow.
- `docs/planning-artifacts/architecture/architecture-fitfix-2026-11-19/ARCHITECTURE-SPINE.md` -- AD-28.
- `tests/FitFix.Core.Tests/OriginalGpsTests.cs` (new), `tests/FitFix.Api.Tests` inspect and contract-shape tests.

## Tasks & Acceptance

**Execution:**
- [x] `OriginalGps.cs` + `OriginalGpsTests.cs` -- every matrix row as a core test
- [x] `InspectEndpoint.cs`, `InspectResponse.cs`, API tests -- carry both; shape test; no coordinate in the log
- [x] `web/src/api/inspect.ts`, fixtures -- the client type
- [ ] spine -- AD-28: why `/api/inspect` grew rather than a second endpoint, with the size (about 150 kB for two hours) and the condition to revisit

**Acceptance Criteria:**
- Given an original the stall detector condemns, when it is inspected, then the series hold no position at or after the stall and one `froze` stretch ends at the last record.
- Given the 2-hour synthetic run, when it is inspected, then the series have 7201 entries and the answer stays well under 1 MB.
- Given the real Chabany original, when it is inspected, then its stretches name the break the repair reports as estimated, to within the gap threshold (checked by hand, private fixture).

## Verification

**Commands:**
- `dotnet test` -- expected: all pass
- `npm --prefix web run typecheck && npm --prefix web run test` -- expected: pass

## Implementation Notes

- `OriginalGps.Read`: believable, cleaned, then two kinds of condemned span (the position stall, and runs of `DeviceDistanceStall`); trusted positions are the cleaned ones outside them. Breaks are gaps between trusted positions over `EstimatedZoneGapSeconds` of moving time, `froze` when they overlap a condemned span.
- `DeviceDistanceStall.Runs` mirrors `GpsStallDetector` (minimum `StallMinimumSeconds`, no pauses, cadence all zero is a real stop) and reuses `DeviceDistanceGrowthMeters`; no new option.
- `InspectEndpoint` now reads through `OriginalGps`, so the inspection cleans exactly as the repair does (it used to skip `WithoutImpossiblePauses`).
- Contract: `latitude`, `longitude`, `brokenStretches` on the original's answer; client types and the `anOriginal` fixture follow.
- Real Chabany original: one `froze` stretch from about 1697 s to the end, none of its positions after it trusted. 282 core, 133 API, 330 web tests, typecheck pass. Mutations checked on both new readers.
- Reviewers skipped (standing instruction to spend fewer tokens).

## Spec Change Log

- 2026-11-29, found on the real file, no reviewer. Trigger: the first implementation (position stall and no-positions gaps only) reported no break at all for the real 5 km original, because its positions keep coming after its GPS broke and only its own distance stops (at 4793.9 m, about 1697 s to the end). The third acceptance criterion could not hold. Amended: a position is also not trusted inside a run where the device's own distance stops growing (`DeviceDistanceStall`), and such a break is `froze`. The frozen text names the kinds as froze and no positions; no kind was added, the evidence for `froze` was widened. Avoids: a service that says "nothing broke" about the one file the epic exists for. KEEP: one core owner, no new threshold, positions null by record index.
