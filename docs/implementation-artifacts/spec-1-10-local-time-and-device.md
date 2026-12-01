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

## Measured on Strava (2026-12-01): the offset does not change what Strava shows

Both exported files (`A_offset_0.fit`, offset zero, and `B_offset_plus2h.fit`, +2 h) were uploaded to Strava by Ілля. Both show the same start, 11:51 on 21 November 2026, Kyiv time. So for a file with positions, Strava takes the local time from the coordinates, not from `local_timestamp`. The hypothesis that a zero offset puts a Kyiv run two or three hours off is **refuted**; no time-zone lookup is needed, and the entry in `deferred-work.md` is closed. Writing the original's offset and device stays right (it is the honest copy of what the original stated, and other consumers may read `local_timestamp`), but it is not what makes Strava correct.
