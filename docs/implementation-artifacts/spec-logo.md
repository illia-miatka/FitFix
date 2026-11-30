---
title: 'A logo for the site'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
---

<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The deployed page has no logo and no favicon: a bare heading and a default tab icon.

**Approach:** A mark and the name «FitFix». The mark is a route whose dotted, broken GPS (the original's grey) turns into a solid lime line that arrives at a ring (the repaired track), on a dark rounded tile: what the service does, in the colours DESIGN.md already gives each. The name is set in the display face with «Fix» in the accent. The mark is the favicon, with its colours written out.

</frozen-after-approval>

## Implementation Notes

- \`components/Logo.tsx\`: the mark as inline SVG in the design tokens (\`stroke-original\`, \`stroke-accent\`, \`fill-surface\`, \`stroke-border\`) and no colour of its own, beside the name as text; the mark is \`aria-hidden\`, the name says it. Placed at the top of both states of the page.
- \`public/favicon.svg\` and the \`<link rel="icon">\` in \`index.html\`: the same drawing with hex colours, since a favicon has no page to read tokens from. \`favicon.test.ts\` keeps those colours equal to \`theme.css\` and checks the link and the file; \`Logo.test.tsx\` checks the name, the hidden mark and the token-only colours.
- Looked at in a real browser at normal size and enlarged: reads as a route, the two grey dots then the lime line ending in a ring. Not checked as a 16 px tab icon in a browser tab, nor on a phone.
- Epic 8 (the front door) will place and size the logo again; this only gives it a home.
