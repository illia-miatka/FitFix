import { uk } from '../i18n/uk';

/**
 * The lime band at the top of the page (DESIGN.md, Components): the tagline in words, and beside it
 * a line that runs, crashes and goes on as dots — the product in one gesture: a track that breaks
 * and is picked up again. This is the one thing on the page that moves, by Ілля's choice
 * (2026-11-30); everything else gets its energy from contrast and slant.
 *
 * The tagline is real text and is the only place it is written. The line is decoration, so it is
 * hidden from assistive technology; under `prefers-reduced-motion` it is the finished drawing, not
 * a moving one (`theme.css`).
 */
export function TopBand() {
  return (
    <div className="flex flex-col gap-2 bg-accent px-gutter py-2 text-accent-ink sm:flex-row sm:items-center sm:gap-6">
      <p className="type-label m-0 whitespace-nowrap">{uk.brand.tagline}</p>
      <div aria-hidden="true" className="flex h-5 min-w-0 flex-1 items-center">
        <span className="band-solid block h-[3px] flex-[0_0_58%] rounded-pill bg-current" />
        <svg viewBox="0 0 28 20" className="band-crash h-5 w-7 shrink-0" fill="none">
          <path
            d="M0 10 H6 L9 2 L14 18 L18 5 L22 10 H28"
            stroke="currentColor"
            strokeWidth="3"
            strokeLinejoin="miter"
          />
        </svg>
        <span className="band-dots block h-[6px] min-w-0 flex-1" />
      </div>
    </div>
  );
}
