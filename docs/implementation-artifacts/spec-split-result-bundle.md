---
title: 'Load the result screen apart from the first page'
type: 'chore'
created: '2026-11-29'
status: 'done'
baseline_commit: '74c469f345b4fb6649db3ac7d7ef72659e991345'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** Recharts and Leaflet are most of the 857 kB single bundle, and only the result screen uses them, so the two empty zones wait for code they never run (deferred from Story 3.3, retro action item 4).

**Approach:** `App` loads `Result` lazily behind `Suspense`, and starts the fetch when the first repair begins, so the chunk is usually in before the service answers. No behaviour or text changes beyond a one-line loading status for the moment the chunk is still arriving.

</frozen-after-approval>

## Implementation Notes

- `App.tsx`: `loadResult` (one `import()`), `lazy` over it, `void loadResult()` at the start of `onRepair`, `Suspense` with `uk.result.loading` around `Result`. The page heading stays outside `Suspense`, so it appears with the state change and the screen's own contents a moment after.
- Build: main chunk 857 kB to 252 kB (gzip 255 to 80 kB); `Result` chunk 604 kB (gzip 176 kB), which is what the build still warns about. Splitting Recharts and Leaflet from each other would not help: the screen needs both.
- One test awaited a `Result` label synchronously after the heading; it now `findBy`s it. 330 web tests (App suite run three times), typecheck, build and Prettier pass.
- Not tested: that the fetch starts with the repair rather than with the answer. It is a loading-time property, not a behaviour, and removing it changes nothing a test can see. Not timed in a real browser either.
