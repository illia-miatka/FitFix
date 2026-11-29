---
title: 'The repair reads the same frozen spans as the inspection'
type: 'refactor'
created: '2026-11-29'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The Epic 6 retrospective found two accounts of one file. The inspection (`OriginalGps`) condemns every position inside a run where the device's own distance stopped, so the real 5 km original breaks at 1667 s with nothing trusted after it; the whole-track repair reads only the position stall and kept measuring 1903 to 1930 s and 2009 to 2066 s from positions that are not evidence.

**Approach:** Decided by Ілля on 2026-11-29: the repair reads the same spans. `GpsFreezes.Find` unites the position stall and `DeviceDistanceStall`; `OriginalGps`, `Aligner.Measure` and `Aligner.AttachingFragment` all read it, so a position inside a span anchors nothing and the stretch is estimated. A file that declares a speed sensor has no distance spans.

</frozen-after-approval>

## Implementation Notes

- New `GpsFreezes` (`Find`, `Covers`) and `FrozenSpan`; `GpsStallAtSeconds` and `GPS_STALL_DETECTED` now follow the earliest span, whichever kind.
- `DeviceDistanceStall.Runs` returns nothing when `DeclaresSpeedSensor`: the footpod fixture of `TrackLengthTests` (distance stuck, GPS true) showed that a stuck distance is GPS evidence only when the distance is the GPS's.
- Moved on the real pair, on purpose: repaired distance 6324.23 to 6362.12 m, reliable share 79 to 73 percent, zones 5 to 2, and GPS_STALL_DETECTED is now raised. The fragment row that covers the real break now ends at the activity's finish (no true position survives after it, AD-27) instead of 1976 s.
- Tests: `GpsFreezes` and sensor-gate tests, the repair-agrees-with-inspection test (synthetic and, privately, the real pair), the two private pins. Mutations checked: freezes ignoring the distance, no sensor gate. 296 core and 134 API tests pass.
- Reviewers skipped (standing instruction to spend fewer tokens). Web untouched; nothing seen in a browser.
