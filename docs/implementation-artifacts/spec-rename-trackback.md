---
title: 'Rename: FitFix becomes TrackBack for visitors'
type: 'chore'
created: '2026-11-30'
status: 'done'
---

## Intent

The name a visitor reads is **TrackBack** (chosen 2026-11-30 by Ілля over «РЕБ Фікс», which names the jamming too sharply for a general tool). The jamming is named in the tagline instead: «РЕБ збиває GPS. Ми повертаємо трек.» (`uk.brand.tagline`, in the header beside the logo).

## What changed

- Wordmark `Track` + accent `Back`; `<title>`, favicon label, the GPX `creator` the browser writes, the CLI help and usage (`trackback repair`), README and `docs/PRIVACY.md` heading and text, `CLAUDE.md` heading.
- Not changed on purpose: the repository, the projects and namespaces (`FitFix.*`), the image and compose service (`fitfix`), the Cloud Run service and its URL, the planning artifacts written before today (history), nothing else about the repository name except the two issues links, which now point at `illia-miatka/TrackBack` (the repository was renamed on 2026-11-30).
- `uk.howItWorks`, `uk.privacy` have no brand name in them and are unchanged.

## Order of the real rename (so deploy keeps working)

1. Merge this PR **after** the repository is renamed on GitHub (Settings → General), and after the Workload Identity provider's attribute condition and the service-account binding name the new repository: the condition restricts it to this repository, so the old one stops matching the moment the name changes.
2. Update the SonarCloud project (`illia-miatka_FitFix`) to the new repository.
3. `git remote set-url origin …` locally.
