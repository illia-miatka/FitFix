---
title: 'Show the original''s own position under the chart cursor'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: 'c27ed3db36152c427632fc3bd0e212c5834eb579'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** When the chart is hovered the map shows one ring, where the repaired route says the athlete was. The athlete cannot see where the watch thought they were at that second, which is the whole point of the repair (deferred from Story 3.4).

**Approach:** A second ring, larger, hollow and dashed in the original's line style, at the original's own position for the same record. It shows only while the original's line is toggled on, and not at all for a record the watch wrote no position for. No new data: the contract already carries the original's latitude and longitude by record index.

</frozen-after-approval>

## Implementation Notes

- `RouteMap.tsx`: `originalPositionAt` (pure, exported, tested) and a `CircleMarker` drawn under the route cursor with class `route-cursor-original`, radius 12 against the cursor's 7 so the two stay apart where the watch and the route agree. `interactive={false}`, like the cursor.
- `theme.css`: the class lives beside `.route-cursor`; colour from `--color-original`, dashed and hollow so it differs by shape and not by hue alone.
- Tests in `RouteMap.test.tsx`: the helper (hole, missing index, no index), the ring beside the cursor, none without an active record or at a hole, gone and back with the original toggle, no tab stop. Mutations checked: ignoring the toggle, and substituting zeros for a hole, each fail.
- Reviewers skipped (standing instruction to spend fewer tokens; the change is one component and its tests). 322 web tests, typecheck, build and Prettier pass. Not looked at in a real browser: the private pair cannot be served to it, so how the dashed ring reads on the map is still unseen.
