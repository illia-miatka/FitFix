import { uk } from '../i18n/uk';

/** How many times the pieces repeat: enough to cross a 1920 px screen, clipped beyond it. */
const repeats = 4;

/**
 * The ticker band at the top of the page (DESIGN.md, Components): the tagline cut into pieces and
 * repeated across an `accent` band. Static — the dynamism of this design is contrast and slant,
 * never motion. Decorative repetition, so it is hidden from assistive technology; the tagline is
 * said once in the header for it.
 */
export function Ticker() {
  const pieces = Array.from({ length: repeats }, () => uk.brand.ticker).flat();

  return (
    <div
      aria-hidden="true"
      className="type-label overflow-hidden bg-accent px-gutter py-2 whitespace-nowrap text-accent-ink"
    >
      {pieces.map((piece, i) => (
        <span key={i}>
          {piece}
          <span className="mx-3">·</span>
        </span>
      ))}
    </div>
  );
}
