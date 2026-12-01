---
title: 'Story 1.10 — The repaired file has a stable structure and the right local time'
type: 'feature'
created: '2026-12-01'
status: 'done'
route: 'oneshot'
---

## Intent

Chosen first by Ілля in the 2026-12-01 tails discussion. A repaired file states the offset of local time and the device of the Original it came from, instead of a zero offset and a development identity (AD-19, AD-26 of the adversarial review's A-19).

## What changed

- `OriginalActivity.UtcOffsetSeconds` and `OriginalActivity.Device` (`DeviceIdentity`: raw manufacturer, product, serial number) in the core model. `FitActivityReader` reads them from the Original's `activity` and `file_id` messages (the file_id of the activity file only; an offset outside UTC−12…+14 is read as not stated).
- `FitActivityWriter` has **no** offset parameter any more: it takes both from `result.CleanedOriginal`. The API's and the CLI's own zero constants are gone, so the two write the same bytes from the same inputs (FR-12).
- Tests (`LocalTimeAndDeviceTests`): the reader takes the stated offset (five values, positive and negative, half-hour); the repaired file states the same offset; an impossible offset is not trusted; the device travels unchanged, including values this build has never heard of; an original with no device gets the development identity; one result is one file whether written to a path or to an array; the member survives cleaning; only the activity's `file_id` names the device. Six mutations of the reader and the writer each fail a test. The structure-order test of 1.10's first criterion already existed (`Repaired_file_contains_the_messages_strava_needs`).

## Measured on the real file (acceptance criterion with a real file)

The real 5 km original (an export from "Sauce for Strava") states **neither a device** (its `file_id` is manufacturer 0, product 0, no serial number) **nor an offset of local time** (its `activity` message has no `local_timestamp`). So the story cannot recover either for this athlete's files: the repaired file carries what the original had — nothing. A watch's own FIT does state both, and the synthetic tests cover that. The same holds for every GPX and TCX original (story 8.2), which carry UTC times only.

## Open, and the decision it needs

Whether Strava shows the repaired real file at the right time of day when `local_timestamp` equals the UTC timestamp is **not known**: the claim that a Kyiv run arrives two or three hours off was a hypothesis from the original deferred entry. Two files were exported to `tests/fixtures/private/out/` (never committed): `A_offset_0.fit` (what the service writes now) and `B_offset_plus2h.fit` (the same with a +2 h offset, Kyiv in November). Uploading both to Strava and looking at the start time answers it. If A is wrong and B is right, the next story is to derive the offset where the original states none (a time-zone lookup from the first position, or the athlete's own choice); if both are right, the entry in `deferred-work.md` can be closed.
