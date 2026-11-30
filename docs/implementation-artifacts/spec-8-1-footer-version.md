---
title: 'Story 8.1 — The version, quietly, at the bottom'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
---

## Intent

A bug report can name the build: the footer carries the short commit and the build day, in the muted type. The pair has one source: the image's build arguments (`APP_VERSION`, `BUILD_DATE`) become `FITFIX_VERSION` and `FITFIX_BUILT_ON`; the service reads them once (`BuildInfo`) and states them in `/health` (`version`, `builtOn`); the page asks `/health` and holds no copy. A build with no argument says nothing (nulls) and the footer says "local build" instead of a made-up value.

## What changed

- `Dockerfile`: two `ARG`s to two `ENV`s in the final stage. `deploy.yml` passes `${SHA::7}` and the UTC day; the CI image job passes the same and then asserts that `/health` of the running image states exactly the commit it was built from — the test that the footer's source and the service agree.
- `BuildInfo` (`src/FitFix.Api`): reads the pair, accepts only plain tokens up to 40 characters, so the operator's argument cannot become a sentence on a public page.
- `HealthResponse(Status, Version, BuiltOn)`; `/health` changes from one member to three (AD-14: hand-written, no derived value). The container's `HEALTHCHECK` reads the status code and is unaffected.
- `SiteFooter` + `api/health.ts`: one `GET /health` per page load, failures swallowed (no line at all when the service cannot be asked). `uk.build` holds the two strings.
- Runbook: the manual build command carries the arguments.

## Checked

- 323 core, 197 API (new: `BuildInfoTests`, the health-shape tests), 398 web tests pass; a mutation of the footer's local-build branch fails a test.
- `uk.howItWorks`, `uk.privacy`, `docs/PRIVACY.md`: unchanged on purpose — the page's only new request is to its own origin and carries nothing about the visitor; the service stores nothing new.
- Not exercised here: a real `docker build` with the arguments (CI's image job does it and asserts the commit).
