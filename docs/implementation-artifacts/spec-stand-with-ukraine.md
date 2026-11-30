---
title: 'Say who the service is for: Ukraine'
type: 'feature'
created: '2026-11-30'
status: 'done'
route: 'oneshot'
review_loop_iteration: 0
---

> **Superseded in part (2026-11-30):** the thin blue and yellow strip across the top was removed at Ілля's request (the flag stays beside the footer line), and the footer sentence no longer names РЕБ: it now reads «Зроблено в Україні — для тих, хто тренується попри тривоги й обстріли, через які GPS бреше.» The text below is kept as written.


<frozen-after-approval reason="human-owned intent — do not modify unless human renegotiates">

## Intent

**Problem:** The service exists first of all for Ukrainians who train under alarms, shelling and electronic warfare that makes a GPS lie, and the page does not say so.

**Approach:** A thin blue and yellow strip along the top of the page, and a footer line that says who the service is for ("Зроблено в Україні — для тих, хто тренується попри тривоги, обстріли й РЕБ, через які GPS бреше. Слава Україні!") with a small flag and one link to the state's fundraising platform, United24. Decoration and words only: nothing here sends anything anywhere, and nothing about it changes what the service does.

</frozen-after-approval>

## Implementation Notes

- Two new design tokens, \`ua-blue\` (#0057B7) and \`ua-yellow\` (#FFD700), in \`theme.css\`, pinned by \`theme.test.ts\`, with the exception written into \`DESIGN.md\`: for the strip and the footer flag, never data, never a state, never the chart or the map. The lime accent keeps its single meaning.
- \`SolidarityStrip\` (hidden from assistive technology) and \`SiteFooter\` (the words, the flag, the link: \`target=_blank\`, \`rel="noopener noreferrer"\`) in both states of the page; strings in \`uk.solidarity\`.
- The link goes to the Ukrainian government's own platform, \`https://u24.gov.ua\`, because it is the one I am sure is official; Ілля may prefer a specific fund (Come Back Alive, the Prytula Foundation) or several, which is one constant and one string.
- 393 web tests, typecheck, build and Prettier pass. Looked at in a real browser (strip at the top, footer with flag, line, slogan and link); not looked at on a phone.
