---
title: 'Design pass — a logo that leads, a first screen with a picture'
type: 'chore'
created: '2026-11-30'
status: 'done'
---

## Problem

The wordmark (`text-2xl`, 40 px mark) was smaller than the lede-sized text below it, so the page opened
with the wrong hierarchy. The first screen was flat: an empty right half beside the hero, plain dashed
dropzones with no cue which file is which, a dim disabled call to action, heavy "how it works" cards.

## Changes (tokens only — no new colour, no new string)

- `Logo`: mark `size-12` → `md:size-14`, name `text-3xl` → `md:text-4xl`; header gets a hairline below it.
- `HeroRoute` (new, decorative, `aria-hidden`): the logo's drawing at poster size, from `md` up.
- Hero: `balance` (`text-wrap: balance`) on headings, lede `text-lg`.
- `theme.css`: one neutral radial glow on `body` from `surface-raised` (never the accent).
- `Dropzone`: lucide `Watch` / `Route` tile and an `Upload` glyph, both `aria-hidden`; title `text-lg`.
- Repair button: `min-h-14`, `text-lg`, hover brightness, bordered disabled state.
- `HowItWorks`: no card border; the step number is a neutral circle instead of the accent (accent means "repaired").
- `App.test.tsx`: the stacking check accepts `md:grid-cols-[…]`.

## Checked

- Vitest 394/394, typecheck, build, Prettier on touched files.
- Real browser at 1280 and 375 px: no horizontal overflow (375 = 375).
- No change to what the service reads, writes or stores, to formats, limits or commands: `uk.howItWorks`,
  `uk.privacy`, `docs/PRIVACY.md`, README and the runbook are unchanged on purpose.
