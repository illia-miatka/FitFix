---
title: 'Story 6.3 — Say plainly when there is nothing to draw from'
type: 'feature'
created: '2026-11-29'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** When an original cannot be drawn on, the draw button is simply absent, and an athlete who expects it has no way to know why or what to do instead.

**Approach:** Under the zones, one sentence from the dictionary says why: the file has no GPS position at all, its GPS held throughout so there is no stretch to draw, or it broke before its first trusted position so a line has nowhere to start. Each points to the route file. The service's description decides which; the page only names it. A failed description needs nothing new: the zone already names the failure and stays usable.

</frozen-after-approval>

## Implementation Notes

- `App.tsx`: `whyNothingToDraw` over the original's inspection (`hasPosition`, `brokenStretches`), shown while the original is described, cannot be drawn on, and no track is chosen. Sentences in `uk.entry.nothingToDraw`.
- Three cases plus "says nothing while drawable or before the description" and "goes away with a track" in `App.test.tsx`. Mutations checked: swapped reasons, shown with a track, no-GPS case dropped; each fails a test.
- 349 web tests rise to 354; typecheck passes. Reviewers skipped (standing instruction to spend fewer tokens); not seen in a real browser.
