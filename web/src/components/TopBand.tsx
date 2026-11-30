/**
 * The lime band at the top of the page (DESIGN.md, Components): a line that tells the product in
 * three acts — a thin solid line (the GPS was there) breaks into dots (it vanished), and a thick
 * solid line sweeps the band and stitches them (we repaired it) — ending in the finish ring. No
 * words. It is the one thing on the page that moves, by Ілля's choice (2026-11-30); everything else
 * gets its energy from contrast and slant.
 *
 * `settled` is the finished drawing standing still, which is what the result screen shows: the
 * story has been told. Under `prefers-reduced-motion` every screen shows it (`theme.css`). The band
 * is decoration only, so it is hidden from assistive technology.
 */
export function TopBand({ settled = false }: { readonly settled?: boolean }) {
  return (
    <div aria-hidden="true" className="bg-accent px-gutter py-2 text-accent-ink">
      <div className={`relative mx-auto h-7 w-full max-w-[1200px] ${settled ? '' : 'band-play'}`}>
        {/* Act one: the GPS was there. */}
        <span className="band-ok absolute top-[12px] left-0 h-[4px] w-[30%] rounded-pill bg-current" />
        {/* Act two: it vanished — a cross where it broke, then dots over the gap. */}
        <span className="band-cross absolute top-0 left-[30%] flex h-7 w-5 items-center justify-center text-xl leading-none font-black">
          ×
        </span>
        <span className="band-gap band-dots absolute top-[11px] left-[33%] h-[6px] w-[32%]" />
        {/* Act three: repaired — one thick line over everything, and the finish. */}
        <span className="band-fix absolute top-[10px] left-0 h-[8px] w-[96%] rounded-pill bg-current" />
        <span className="band-ring absolute top-[5px] right-0 block size-[18px] rounded-pill border-[5px] border-current bg-accent" />
      </div>
    </div>
  );
}
