import { uk } from '../i18n/uk';

/** How many times the band repeats: enough to cross a 1920 px screen, clipped beyond it. */
const repeats = 4;

/**
 * The band at the top of the page (DESIGN.md, Components): the tagline itself — «РЕБ збиває GPS. Ми
 * повертаємо трек.» — repeated across an `accent` band, so it is the first thing the page says.
 * Static: the dynamism of this design is contrast and slant, never motion.
 *
 * The first copy is real text, the only place the tagline is written, so a screen reader hears it
 * once; the repeats are decoration and are hidden from it.
 */
export function Ticker() {
  const { tagline, tickerPlace } = uk.brand;

  return (
    <p className="type-label m-0 overflow-hidden bg-accent px-gutter py-2 whitespace-nowrap text-accent-ink">
      <span>
        {tagline}
        <span aria-hidden="true" className="mx-3">
          ·
        </span>
      </span>
      <span aria-hidden="true">
        {tickerPlace}
        <span className="mx-3">·</span>
        {Array.from({ length: repeats - 1 }, (_, i) => (
          <span key={i}>
            {tagline}
            <span className="mx-3">·</span>
            {tickerPlace}
            <span className="mx-3">·</span>
          </span>
        ))}
      </span>
    </p>
  );
}
