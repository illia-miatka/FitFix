---
name: TrackBack
formerly: FitFix
status: final
updated: 2026-11-30
amendedBy: ui-ux-pro-max review (map and chart accessibility, line styles, thinning); 2026-11-30 coaching update with Ілля (Epic 8, stories 8.3–8.4)
agent: UX Designer — bmad-ux
sources:
  - ../../prds/prd-fitfix-2026-11-19/prd.md
  - ../../epics.md
  - ./DESIGN.md
---

# EXPERIENCE — TrackBack

## Foundation

- Form factor: responsive web, desktop first (watch files usually live on a computer), mobile fully supported.
- UI system: own components on Tailwind, tokens from DESIGN.md. Map: Leaflet on OpenStreetMap tiles darkened in CSS.
- Language: Ukrainian. Every string lives in `i18n/uk.ts`.
- Audience (2026-11-30): mostly people who already know what a FIT file and Strava are; the page does not explain the formats from scratch.

## Information Architecture

One page, asking **one thing at a time** (Story 8.4).

1. **First screen.** Top band, header, the poster block, then:
   - **Step 1 · Original** — the only thing asked at first.
   - **Step 2 · Route** — appears only once the original is accepted: a route-file dropzone, and under it the draw link where the original has a stretch to draw. *Reason: Ілля chose one file zone with a secondary link over two equal cards — the file is the usual way, drawing the exception.*
   - **The repair button** — appears only once there is a route (a file accepted, or a drawing confirmed on the entry map).
   - Below: «Як це працює», the privacy note and the solidarity footer, as today.
2. **Entry map (drawing)** — the existing map of Epic 6–7, opened from the draw link.
3. **Processing** — the button turns into its working state.
4. **Result** — poster headline, scoreboard, the actions (download, Strava — soon, start again), then `01 Маршрут` (legend, warnings, map) and `02 Темп і пульс` (chart, zone band), then the privacy note and footer.

## Voice and Tone

- Short, informal «ти». «GPS завис на 28:17 — далі дистанцію розраховано вздовж маршруту».
- The jamming is named plainly in the tag above the headline; the page is for people who train under it. There is no tagline.
- Errors: what happened and what to do. «У цьому файлі точки без часу — це схоже на маршрут, а не на тренування.»

## Component Patterns

- **Step reveal:** a step that cannot be answered yet is not rendered at all — never a disabled box. When step 1 is answered, its zone collapses to a summary row, its number turns `{colors.accent}`, the poster headline shrinks to one line, and step 2 appears below; focus moves to step 2's heading.
- **Dropzone:** click or drag; dragover outlines it in `{colors.accent}`; the file is read by `/api/inspect` straight away and the answer replaces the prompt.
- **Draw link:** a real link-styled button; present only when the inspection reports a stretch that can be drawn; it opens the entry map.
- **Map ↔ chart sync, layer toggles, chart thinning:** unchanged (hover or keyboard on the chart moves a marker on the map by record index; toggles are `aria-pressed` buttons; series thinned to ≤ 1000 points keeping their indices).

## State Patterns

Every state of the first minute (Story 8.3), and what the page says in it. Mockup: [first-screen states](mockups/states-2.html).

| State | What is on screen | What it says |
| --- | --- | --- |
| Nothing chosen | Poster block; step 1 only, one dropzone | «Кинь сюди тренування з битим GPS» · «FIT, GPX або TCX з годинника чи зі Strava · звідси беремо час, пульс, каденс» |
| Original reading | Skeleton inside the same zone; no step 2 | «Читаємо файл…» |
| Original refused | Zone edge `{colors.danger}`, the code's sentence under it; no step 2 | e.g. «У цьому файлі точки без часу — це схоже на маршрут, а не на тренування.» · «Обрати інший файл» |
| Original accepted, has a broken stretch | Compact headline; step 1 as a summary row (date · duration · distance · where the GPS broke); step 2 with the route dropzone and the draw link | «Кинь файл маршруту» · «Немає файлу? Домалюй зламану ділянку на карті · 28:17 → кінець» |
| Original accepted, nothing to draw | As above, without the draw link; one sentence why | e.g. «У цьому файлі немає жодної GPS-позиції, тож домалювати нема від чого.» (the Story 6.3 sentences) |
| Route chosen (file) | Both steps as summary rows; the repair button appears | «Виправити трек →» |
| Route drawing | The entry map with its toolbar and stretch chooser (Epic 6–7); confirming repairs from the map | the existing draw strings |
| Original cleared or replaced | Step 2 and the button disappear; nothing stale stays | back to «Nothing chosen» or «Original reading» |
| Processing | The button in its working state | «Вирівнюю…» |
| Result with warnings | Warning callout in `01 Маршрут`, above the map | the code's sentence |
| Server error | Notice under the button with a retry | «Щось пішло не так» · «Спробувати ще» |

## Interaction Primitives

- Drag and drop, click, keyboard (Tab / Enter / Space on a dropzone).
- Hover, tap and keyboard on the chart — three equal ways to move the position.

## Accessibility Floor

- A dropzone is a `button` with an `aria-label`; the answer is a live region.
- A step that appears is announced: focus moves to its heading, so a screen reader hears «Крок 2 з 2 · Маршрут».
- The top band is a wordless line, decorative and `aria-hidden`; the page has no tagline.
- The hero line and step numbers are decorative (`aria-hidden`); the step label carries the order in words.
- Slant never touches text people have to read (DESIGN.md, Shapes); scoreboard values stay legible at −8°.
- Zone colours are doubled by words in a legend; nothing is told by colour alone.
- The one motion on the page is the three-act line in the top band (thin solid → × and dots → a thick solid line and a finish ring); it starts only under `prefers-reduced-motion: no-preference`, and a reader who asked for less gets the finished drawing, standing still. The result screen shows the finished drawing too. A test pins that every animation sits inside that query and that the result's band does not play.
- Map and chart keyboard support as before (arrows pan, zoom buttons, focusable start and finish; the chart has a table view).

## Responsive & Platform

- **Checked at 375 px on 2026-11-30 (stories 8.4, 8.8).** Below 768 px: the poster headline is 48 px over two lines on the first screen and 40 px on the result; the hero line is not drawn (it would sit under the text); a step's number sits above its zone; the scoreboard is two by two with values at 24 px; slants stay on the button and the values; the top band is the same line across the width. Nothing scrolls sideways.

## Key Flows

**KF-1. Ілля, evening after a run under jamming, laptop in the kitchen.**
1. Opens TrackBack: a black poster, «ПОВЕРНИ СВІЙ ТРЕК», one zone.
2. Drops `Run_5k_Chabany.fit` → the zone reads it; step 1 collapses to «19 лис · 34:26 · 4,79 км · GPS зламався на 28:17».
3. Step 2 appears: he has the route as a file, drops `Route_6_32km_Kyiv.gpx`.
4. The lime button appears; «Виправити трек →».
5. **Climax:** «ТРЕК ПОВЕРНУТО», the scoreboard with ~~4,79~~ **6,36 км** and ~~7:11~~ **5:25 /км** leaning in lime, the lime line on the map with the estimated stretch in amber.
6. «Завантажити FIT ↓».

**KF-2 [ASSUMPTION — protagonist not narrated by Ілля]. A club runner with no route file.**
1–2. As above, her original accepted with a broken stretch.
3. Under the route zone: «Немає файлу? Домалюй зламану ділянку на карті · 41:05 → кінець» — they follow it.
4. **Climax:** on the entry map they draw the stretch and confirms; the result screen opens straight away.

## Inspiration & Anti-patterns

- Inspiration: the poster language of 01cycling.club (structure only), race-result screens, sports instruments.
- Anti-patterns: wizard modals for each step, sign-up before value, two empty boxes on arrival, animation as a substitute for hierarchy.
