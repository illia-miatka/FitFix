---
title: 'Choose which broken stretch to redraw'
type: 'feature'
created: '2026-11-29'
status: 'done'
baseline_commit: 'a1e8e6a50c5928e0fd0c99b811ba7669d1500ad0'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The map offers to redraw only the first estimated stretch that follows a measured one. On the real Chabany pair that is the 21 to 179 s blink at the start, not the break from 1698 s on; nothing lets the athlete pick the one that matters.

**Approach:** List every such stretch, in the order they were run, with when each lasted. The longest is chosen until the athlete picks another, because the break the watch really had is usually the long one. The chosen stretch's two end pins show on the map before drawing begins, so the choice can be seen; drawing then runs as before between that stretch's own ends. Web only: the repair already attaches a drawn fragment by its ends and no contract changes. Choosing a stretch redraws that one, and drawing another afterwards replaces it rather than adding to it; several drawn stretches in one repair is a separate, larger story (a fragment is one span in the core, AD-27).

</frozen-after-approval>

## Implementation Notes

- `drawing.ts`: `stretchEnds` became `drawableStretches` (every stretch, with its seconds and ends) plus `longestStretch`. `RouteMap` keeps the pick in state, falls back to the longest, and shows the chooser (a group of `aria-pressed` buttons) only while not drawing and only when there are two or more.
- Strings in `uk.ts` (`draw.choose`, `draw.stretch`); the times come from `duration` in `format.ts`.
- Tests: `drawing.test.ts` (every stretch listed, order, longest and ties), `StretchDrawing.test.tsx` (no chooser for one stretch, longest pressed by default, the right ends handed over for either choice, pins move, chooser gone while drawing). Mutations checked: default first, choice ignored, chooser kept while drawing; each fails tests. 330 web tests, typecheck, build and Prettier pass.
- Reviewers skipped (standing instruction to spend fewer tokens). Not looked at in a real browser, and the private pair cannot be served to it, so how the buttons and pins sit on the phone layout is unseen.
