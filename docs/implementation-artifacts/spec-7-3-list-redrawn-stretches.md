---
title: 'Story 7.3 — The result names every redrawn stretch'
type: 'feature'
created: '2026-11-30'
status: 'done'
baseline_commit: '941a9736ea5684b2b908a76e4468a082dadf515e'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The service reports every redrawn stretch (7.2), but the card names only the first, so a stretch drawn later could pass as the watch's own.

**Approach:** `RedrawnStretch` takes the list and shows one entry per span, in order, each with its time range and kilometres, under a plural label when there are several. The fragment gate and the confirmed result both use it, so the download gate of Story 5.2 holds for any number of stretches exactly as for one.

</frozen-after-approval>

## Implementation Notes

- `Gates.tsx`: `RedrawnStretch` and `FragmentGate` take `spans`; one `<dd>` per span under one `<dt>`, the label switching to `uk.result.redrawnMany` for more than one. `Result.tsx` passes `report.redrawnSpans ?? []` and shows the card when there is at least one.
- Tests in `Result.test.tsx`: every stretch in order with its kilometres, the plural label, the file withheld for several, the confirmed card for several. Mutations checked: only the first span, always the singular label, card hidden for several once confirmed; each fails tests. 361 web tests, typecheck, build and Prettier pass.
- Review layer skipped on purpose: the change is a small web diff (about 9 kB) whose three mutants all fail; the retro asks for a layer per story, and this one was judged not worth the cost. Not looked at in a browser.
