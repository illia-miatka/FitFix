---
title: 'Stories 8.4 and 8.8 — One question at a time, and the result as a poster'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
---

## Intent

Build what the UX update of 2026-11-30 (story 8.3, `DESIGN.md`, `EXPERIENCE.md`, `mockups/`) decided: the first screen asks for the original first and only it, then for the route; the button appears only once there is a route; the page and the result read as a poster (pure black, Unbounded 900 uppercase headline, a static lime ticker, slant on the action and the numbers, never animation).

## What changed

- `theme.css`: `bg-poster` (pure black, now the page's background; the glow is gone), `type-poster` and `type-label` roles, `slant-action` and `slant-number`.
- New `TopBand` (the tagline in words, and a line that runs, crashes and goes on as dots — the one moving thing, gated on `prefers-reduced-motion: no-preference`; the line is `aria-hidden`), `Step` (hairline, «Крок n з 2 · …» heading that takes focus when the step appears, big decorative number that turns `accent` once answered), `PosterLine` (the hero line, `aria-hidden`, md+ only). `HeroRoute` removed.
- `App`: step 1 holds only the original's zone; step 2 appears once the original is accepted, with the route zone and, where the original has a stretch to draw, the link «Немає файлу? Домалюй зламану ділянку на карті · 21:39 → кінець» (or «ділянок: n»); the button appears only with an accepted route, and carries a decorative arrow outside its name. Clearing or replacing the original clears the route too, so nothing stale stays. The headline shrinks to one line once step 1 is answered. `uk.repair.waitingForFiles` is gone with the disabled button it explained.
- `Dropzone`: a zone that holds a file collapses to its «Обрати інший файл» line; what the file is stands in the answer under it.
- `Result`: tag «Готово · <file>», poster headline «Трек повернуто»; the scoreboard (two by two, four across from 768 px) with the before value struck in `original` where it changed and the after value large and slanted, in `accent` for the repaired quantities (distance, pace, speed) even when the watch recorded no distance; the download as the one primary action; then «01 Маршрут» (map) and «02 Темп і пульс» / «Швидкість і пульс» (chart). One reading order on every width — no `order` classes.

## Checked

- 408 web tests, typecheck, build, Prettier. Tests rewritten for the new contract: no route zone or button before an original; none after a refused or still-reading original; the route step and its file go with the original; focus moves to the route heading; the link names its stretch; the result's reading order, scoreboard grid and accent rules.
- Real browser on synthetic GPX files served by the API: 1280 px and 375 px, first screen, step 2 with the draw link, the repair and the result; nothing scrolls sideways (the result's headline and values were shrunk on phones after the first look found 19 px of overflow).
- Text that describes the behaviour: `uk.howItWorks` still true (a file or a drawing for the route), privacy note and footer unchanged, no command or limit changed.
- Not done: the real Chabany pair in the browser (private files are never served); no review layer was run.
