# Epic 6 Context: Repair without a route file

<!-- Written by hand 2026-11-29 at the end of grooming, from epics.md, the spine and the code. -->

## Goal

An athlete with no route file uploads the original, sees on a map where its own GPS held and where it broke, and draws only the broken stretch. The drawn line is a fragment (AD-27) and the existing repair does the rest.

## Stories

- Story 6.1: The service says where the original's own GPS held and where it broke (core and API)
- Story 6.2: Draw the broken stretch before the first repair (web; depends on 6.1 and 5.4's drawing)
- Story 6.3: Say plainly when there is nothing to draw from (web)

## Requirements & Constraints

- Only the broken stretch is drawn, from the last true position; never the whole route. The map comes right after the original is accepted.
- AD-5: series are as long as the original's record count, index `i` is record `i`, missing values `null`, never thinned by the server.
- AD-9: no coordinates in logs. AD-14: hand-written DTOs, no derived values; AD-16: one owner of every number; AD-18: codes not prose.
- AD-25: positions are judged after cleaning; the stall detector reads the series as recorded. AD-27: a fragment attaches by its own two ends.
- AD-3: the server stores nothing between requests.

## Technical Decisions

- The core owns the question "where did the GPS speak and where not" (`OriginalGps`), so a dropzone and a result screen cannot answer it differently (AD-15).
- `/api/inspect` is extended rather than a second endpoint added (AD-28).
