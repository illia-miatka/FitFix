---
title: 'Choose the longest plausible chain of anchors'
type: 'refactor'
created: '2026-11-29'
status: 'done'
route: 'dispatch'
baseline_commit: '84b848f4ebcbb4132d464e63c85ec98179211f21'
review_loop_iteration: 0
context: ['{project-root}/docs/planning-artifacts/architecture/architecture-fitfix-2026-11-19/ARCHITECTURE-SPINE.md']
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** `Aligner.Measure` takes anchors greedily: each position is projected inside a window that follows the last accepted anchor. One implausible-but-feasible fix after a dropout (on the track, hundreds of metres ahead) is accepted and then rejects every true fix behind it until the athlete catches up. A dropout longer than the window (`SearchWindowForward` = 40 segments, about 200 m) is never recovered from at all, so everything after it is estimated.

**Approach:** Find every place on the track each position visits within the anchor tolerance, independent of any chain, then choose the chain with the most anchors in which each consecutive pair is plausible (the existing gates: forward in time and distance, speed cap, minimum speed on a long gap). Ties go to the smaller total deviation. The two window options disappear because nothing reads them.

## Boundaries & Constraints

**Always:** Plausibility gates keep their meaning and their thresholds, all in `AlignmentOptions` (AD-10). The chain still starts at the seeded start line (0, 0, 0) and a stalled GPS still yields no anchor at or after the stall (AD-25). `TRACK_FAR_FROM_ORIGINAL` / `TRACK_ATTACHES_NOWHERE` keep their rules (FR-3, AD-27). A run with no conflicting fixes gets the same anchors as before. Reasons live in comments in English.

**Never:** No change to zones, smoothing, interpolation, fragments, contracts or the web app. AD-21's "smoothing stops at anchors" is not done here: between two anchors the interpolation is already linear, so clipping the window at anchors would leave nothing to smooth (reasoned, not measured). It stays in `deferred-work.md` with that reason. No new public parameter with a default (AD-10).

## I/O & Edge-Case Matrix

| Scenario | Input / State | Expected Output / Behavior | Error Handling |
|----------|--------------|---------------------------|----------------|
| Clean run | Every fix near the track, plausible | Same anchors as the greedy chain | N/A |
| Poisoned fix | After a 60 s dropout one fix lies on the track 400 m ahead, true fixes follow | The fix is not an anchor; the true fixes right after the dropout are | N/A |
| Long dropout | 120 s without a fix (more than 40 segments) | Anchors resume after it; the gap is one estimated zone | N/A |
| Out and back | Return leg lies within tolerance of the outbound leg | Return fixes attach to the return leg | N/A |
| Nothing attaches | No chain beyond the start line | One anchor; far-track warning or refusal as before | Same codes |
| Stalled GPS | Fixes frozen from the stall second | No anchor at or after it | N/A |

</frozen-after-approval>

## Code Map

- `src/FitFix.Core/Aligner.cs` -- `Measure` loop (lines 77-111) becomes candidates plus chain selection; `closestApproach` now comes from the candidate scan.
- `src/FitFix.Core/ReferenceTrack.cs` -- add `Visits(point, tolerance)`: one projection per contiguous run of in-tolerance segments, plus the closest approach; keep `Project` for `MinDeviationToWholeTrack`.
- `src/FitFix.Core/AlignmentOptions.cs` -- remove `SearchWindowBackward` and `SearchWindowForward` (only `Aligner` reads them).
- `tests/FitFix.Core.Tests/Fixtures/SyntheticRun.cs` -- the comment at `FirstGpsDropoutSeconds` explains a greedy limit that no longer exists.
- `tests/FitFix.Core.Tests/` -- new `AnchorChainTests.cs`; `GeometryTests.cs` for `Visits`; `PrivateFixtureTests.cs` is the real-pair guard (6320 m).

## Tasks & Acceptance

**Execution:**
- [x] `ReferenceTrack.cs` -- `Visits` with a bounding-box prefilter per segment -- candidates must not depend on a chain
- [x] `Aligner.cs` -- candidate scan, O(n²) dynamic programme on (count, -deviation sum), rebuild the chain from back-pointers -- replaces the greedy loop
- [x] `AlignmentOptions.cs` -- remove the two window options -- dead configuration
- [x] `AnchorChainTests.cs`, `GeometryTests.cs` -- every matrix row; poisoned and long-dropout rows fail on the greedy code -- proof the tests bite
- [x] `SyntheticRun.cs`, existing tests -- fix comment and any pinned anchor count that moves, each with its reason

**Acceptance Criteria:**
- Given the real Chabany pair, when repaired, then the distance is still 6320 m and the elapsed time and zone count do not get worse.
- Given the poisoned-fix and long-dropout rows, when `Aligner.Measure` runs, then the anchors are as the matrix says.
- Given a 2-hour activity, when repaired, then the repair still finishes in well under a second more than before.

## Verification

**Commands:**
- `dotnet test` -- expected: all pass
- `dotnet run --project src/FitFix.Cli -c Release -- repair tests/fixtures/private/Run_5k_Chabany.fit tests/fixtures/private/Route_6_32km_Kyiv.gpx -o <scratch>.fit` -- expected: 6.32 km, reliable zone not below 79 %

## Implementation Notes

- `ReferenceTrack.Visits` scans every segment behind a per-segment bounding box and returns the closest projection of each run of in-tolerance segments. `ClosestApproach` replaces the search's running minimum, and is asked only when no anchor attached: it prunes by the best found so far.
- `Aligner.LongestChain`: quadratic walk over candidates in time order; `IsPlausible` carries the three old gates unchanged.
- Release timing on a two-hour run over a 40 km track: scan about 250 ms, chain about 30 ms.
- The seed rule needed `AlignmentOptions.FirstAnchorWithinMeters` (200 m), replacing the two window options.
- `FragmentTests.AssertOutsideTheSpanIsUntouched` now compares distance steps, not running totals: the whole-track repair can place the anchors on both sides of a long dropout, so its total across the gap is the interpolation between them rather than a stretch it never reached.
- Real Chabany pair, before and after: 6.32 km, 34:26, reliable zone 79 %, same four zones; anchors 1559 to 1564.

## Spec Change Log

- 2026-11-29, found while implementing, not by a reviewer. Trigger 1: with "most anchors" as the objective the real pair moved from 6324 m to 6387 m, because in the unreliable tail (positions come and go after 1698 s) the chain traded six fixes 2 m from the track for ten fixes 12 m from it. Amended Approach: an anchor is worth `1 - deviation / tolerance`, so a long chain still wins and a chain that fits the route wins over an equally long one that barely stays inside the tolerance. Trigger 2: the far-track test (`TRACK_FAR_FROM_ORIGINAL`) failed, because a track shifted sideways along its own straight edge now attached mid-route through a long link out of the seeded start line. Amended Approach: the first anchor must lie within `FirstAnchorWithinMeters` of the start line; every later anchor is judged against a real one. The frozen text says the two window options disappear and ties go to the smaller deviation sum; both differ from what shipped. Avoids: a repair whose headline distance moves by 1 % for nothing the data says, and a coincidence of geometry silencing the far-track warning. KEEP: candidates found without a chain, plausibility gates unchanged, one owner for every threshold in `AlignmentOptions`.

## Review Triage Log

Layer run: verification-gap only (standing instruction to spend fewer tokens). The reviewer mutated a copy of the repo and reported which mutants survived.

| Finding | Verdict | Route | Evidence |
|---|---|---|---|
| `FirstAnchorWithinMeters` unpinned: literal 200 or 1000 left the suite green | medium | patch | Real: both mutants survived. Theory test with a boundary pair and two option overrides; all three mutants (200, 1000, option ignored) now fail. |
| `dt <= 0` guard unpinned | medium | patch | Real: `dt < 0` survived; two records in one second gave two anchors of the same second. New test with a twin record; the mutant now fails. |
| Refuse-or-warn reads the closest approach over all positions, unobserved | medium | patch | Real: first-position-only survived. New test where the first positions are 3 km away and later ones pass over the track; the mutant now fails. |
| Bounding-box pruning not checked for existence or cost | low | defer | Correctness is pinned, cost is not. Already in `deferred-work.md` with the measured 250 ms; a growth-ratio test is worth writing once a real activity is slow. |
| Stale doc comments on `MinDeviationToWholeTrack` and `Project` | low | patch | Rewritten in English. |
| First position over 2 km away, later ones near but unattached, now warns instead of refusing | low | no change | Intended: the question is how near the activity ever came, and the new test says so. |
| Fragment test compares steps, not running totals | low | no change | Reasoned in the helper's comment; the absolute offset is covered by the fragment tests' own distance assertions. |
| `SpeedToleranceMeters` untested | low | defer | Moved unchanged from the greedy loop, not introduced here. |
