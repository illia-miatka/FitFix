---
name: TrackBack
formerly: FitFix
status: final
updated: 2026-11-30
agent: UX Designer — bmad-ux (2026-11-19 fast path; 2026-11-30 coaching update with Ілля, Epic 8)
colors:
  bg: "#0B0D10"
  bg-poster: "#000000"     # the poster surfaces: first screen and result (2026-11-30)
  surface: "#14171C"
  surface-raised: "#1B1F26"
  border: "#262B33"
  text: "#F2F4F7"
  text-muted: "#8A93A3"
  accent: "#C8F135"        # repaired track, the primary action, positive deltas, the top band
  accent-ink: "#0B0D10"    # text on accent
  original: "#7C8594"      # the original (broken) GPS — always dashed; struck-through "before" values
  estimated: "#F5B83D"     # the estimated zone
  heart: "#FF5C7A"
  danger: "#FF5C5C"
  info: "#5CC8FF"
  ua-blue: "#0057B7"
  ua-yellow: "#FFD700"
typography:
  display:
    fontFamily: "Unbounded"
    fontWeight: 700
    letterSpacing: "-0.02em"
  poster:
    fontFamily: "Unbounded"
    fontWeight: 900
    letterSpacing: "-0.03em"
    lineHeight: 0.92
    textTransform: uppercase
  label:
    fontFamily: "Unbounded"
    fontWeight: 700
    fontSize: 11px
    letterSpacing: "0.12em"
    textTransform: uppercase
  body:
    fontFamily: "Manrope"
    fontWeight: 500
    fontSize: 15px
    lineHeight: 1.5
  metric:
    fontFamily: "Manrope"
    fontWeight: 800
    fontFeature: "tnum"
rounded:
  sm: 8px
  md: 14px
  lg: 22px
  pill: 999px
spacing:
  unit: 4px
  gutter: 24px
  section: 48px
slant:
  action: "-6deg"          # skewX on the primary button
  number: "-8deg"          # skewX on scoreboard values
  card: "-4deg"            # skewX on step cards, content counter-skewed upright
components:
  button-primary:
    background: "{colors.accent}"
    color: "{colors.accent-ink}"
    rounded: "{rounded.pill}"
    transform: "skewX({slant.action})"
  top-band:
    background: "{colors.accent}"
    color: "{colors.accent-ink}"
    typography: "{typography.label}"
  poster-headline:
    typography: "{typography.poster}"
    color: "{colors.text}"
  step:
    divider: "1px solid {colors.border}"
    number: "{typography.poster}"
  dropzone:
    background: "{colors.surface}"
    border: "1.5px dashed {colors.border}"
    rounded: "{rounded.lg}"
  summary-row:
    background: "{colors.surface}"
    border: "1px solid {colors.border}"
    rounded: "{rounded.lg}"
  scoreboard:
    divider: "1px solid {colors.border}"
    before: "{colors.original}"
    after: "{colors.accent}"
  card:
    background: "{colors.surface}"
    border: "1px solid {colors.border}"
    rounded: "{rounded.lg}"
---

## Brand & Style

TrackBack repairs workouts whose GPS was jammed. The page carries no tagline (Ілля, 2026-11-30): the headline «Поверни свій трек» and the tag «Для тих, хто тренується під РЕБ» say it.

**Register (2026-11-30): a poster, not a dashboard.** The first screen and the result read like a sports poster — huge uppercase headlines, a top band, big numbers with tiny labels, hairline dividers, hard black-and-white contrast. The inspiration is the poster language of the Kyiv club site 01cycling.club, taken for its structure only: its colours are not used and nothing is copied. *Reason: Ілля found the earlier page flat — "everything blends, there are no accents" — and wanted dynamism.*

**Dynamism is contrast and slant, with one exception that moves.** Energy comes from scale, black against white, and a few deliberate tilts (see Shapes). The one thing that moves is the line in the top band (see Components) — *Ілля's call, 2026-11-30, after first ruling animation out*. Under `prefers-reduced-motion` it is the finished drawing, standing still: the animation is added only for those who have not asked for less.

**The hero is the line.** There are no photos of people; the picture is the route itself — the dotted grey broken GPS turning into a solid lime line that arrives.

Anti-references: Strava orange (we are not Strava), a dashboard of twenty widgets, skeuomorphic watches, copying 01cycling.club's colours or layout one-to-one.

## Colors

- The palette is unchanged by the 2026-11-30 update. The poster surfaces (first screen, result) sit on pure black `bg-poster` for maximum contrast; everything else keeps `bg`.
- `accent` means **repaired**: the restored track, the primary action, a positive delta, and the top band. Never decoration elsewhere; no more than about a tenth of the screen apart from the ticker.
- `original` is always dashed on the map and the chart, and is the colour of a struck-through "before" value on the scoreboard. A series never differs by hue alone: the repaired line is solid, the original dashed, each with a direct label.
- `estimated` is the estimated zone and only it.
- **Exception (2026-11-30): the flag of Ukraine.** `ua-blue` and `ua-yellow` for the small flag beside the footer line, and nothing else (the thin strip across the top of the page was removed on 2026-11-30, at Ілля's request): never data, never a state, never the chart or the map.
- Text contrast ≥ 4.5:1 on its surface; `original` on `bg-poster` is about 5.3:1.

## Typography

- One display family, Unbounded, in three roles. *Reason: on 2026-11-30 two condensed italic faces (Sofia Sans Extra Condensed, Fira Sans Extra Condensed) were mocked beside it, and Ілля chose Unbounded (variant A1); no new font dependency.*
  - `poster` — Unbounded 900, uppercase, tight leading: the headline of the first screen and the result, the step numbers `01` / `02`, the section numbers on the result.
  - `display` — Unbounded 700: card titles, the wordmark, the scoreboard values.
  - `label` — Unbounded 700, 11 px, wide tracking, uppercase: tags above headings («ДЛЯ ТИХ, ХТО ТРЕНУЄТЬСЯ ПІД РЕБ», «КРОК 1 З 2 · ОРИГІНАЛ»), scoreboard labels, the ticker.
- `body` (Manrope) for everything else, `metric` for figures that change. Both families carry Cyrillic.
- Poster headlines are bounded (about 12–20 ch) and use balanced wrapping; no forced line breaks in the copy.

## Layout & Spacing

- Desktop container 1200 px. First screen: top band, header row (logo, «Як це працює»), poster block (tag, headline, lede, the hero line crossing the block diagonally behind the text), then the steps, each a row under a hairline with its big number on the left and its zone on the right.
- After step 1 is answered the poster headline stays, reduced to one compact line, so the steps rise without the brand leaving the screen.
- Result: tag, poster headline, lede, a four-cell scoreboard between hairlines, the actions row, then numbered sections `01 Маршрут` (legend, warnings, map) and `02 Темп і пульс` (chart and zone band), each under a hairline.
- Below both: the privacy note, «Як це працює» and the solidarity footer as they are today (unchanged in this pass, at Ілля's request).
- Mobile (< 768 px): one column; see EXPERIENCE.md, Responsive.

## Elevation & Depth

No drop shadows. Depth is `surface` → `surface-raised` and a thin `border`; on the poster surfaces, hairline dividers do the work of cards.

## Shapes

- Large radius (`lg`) for cards, dropzones and summary rows; `pill` for buttons and badges.
- **Slant (2026-11-30).** A few elements lean, and only these: the primary button (`slant.action`), the scoreboard values (`slant.number`), and a step card (`slant.card`, its content counter-skewed upright). Body text, labels, form content and the poster headline itself are never slanted — the headline's energy is its scale. The hero line runs on a diagonal.

## Components

- **Top band (2026-11-30, Ілля; the three-act variant B):** a full-width `accent` band at the very top with no words, in `accent-ink`. One line tells the product in three acts: a **thin solid line** draws left to right (the GPS was there), a small **×** appears where it breaks and the rest of the band fills with **dots** (it vanished), and a **thick solid line** sweeps the whole band over the dots and ends in a **finish ring** (we repaired it). A hold, a fade, a loop (9 s). The × stays under the thick line as a scar. On the **result screen** the band is the finished drawing, standing still — the story has been told; under `prefers-reduced-motion` every screen shows it so. Decoration, `aria-hidden`. Mockup: [band variants](mockups/band-variants.html) (A–E; B was chosen, E's idea of the band reflecting the page's state is kept for the result).
- **Poster headline:** «ПОВЕРНИ СВІЙ ТРЕК» with the tag «ДЛЯ ТИХ, ХТО ТРЕНУЄТЬСЯ ПІД РЕБ» above; the result uses «ТРЕК ПОВЕРНУТО» with the tag «ГОТОВО · <file name>».
- **Step:** hairline above, the `label` «КРОК n З 2 · <ROLE>», the number `0n` in `poster` (white while open, `accent` once answered), and the step's content to the right.
- **Dropzone:** icon tile (lucide `Watch` for the original, `FileUp` for the route), title, formats and role in one line, upload glyph. Dragover outlines it in `accent`; a refusal turns the edge `danger` with the sentence under it.
- **Summary row:** what an answered step collapses to — a check in `accent`, file name in `display`, the key facts (date · duration · distance · where the GPS broke), and a clear button.
- **Draw link:** under the route dropzone, an underlined line with an `accent` underline and pencil glyph: «Немає файлу? Домалюй зламану ділянку на карті», followed by the stretch in muted text.
- **Scoreboard:** four cells between hairlines; `label` on top, the before value struck through in `original`, the after value large, slanted, `accent` when it changed and `text` when it did not.
- **Metric delta, zone bar:** as before — the new value in `accent`; a full-width bar with `accent` for measured and `estimated` for estimated.
- **Warning callout (grouped 2026-11-30, Ілля):** one card per severity, never one per warning: a left stripe in `danger` (what withholds the file, «Важливо») or `estimated` («До уваги»), the severity in words with an icon once, then every sentence of that severity as a list (bullets when there are several). The `danger` card comes first.

Mockups (spines win on conflict): [directions](mockups/directions-1.html), [display faces](mockups/directions-2-fonts.html), [first-screen states](mockups/states-2.html), [result](mockups/result-1.html).

## Do's and Don'ts

- Do: show numbers big and explanations small under them.
- Do: always say which part of the track was estimated.
- Do: keep one primary action per screen — the button appears only when it can be pressed.
- Don't: use `accent` for decoration outside the top band.
- Don't: slant text people have to read, or add a second moving thing: the line in the top band is the only motion on the page.
- Don't: show raw JSON or technical codes without the human sentence.
