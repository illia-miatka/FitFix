/**
 * The first screen's hero (DESIGN.md, Brand & Style): the broken GPS, grey and dotted, turning into
 * the repaired line in `accent` that arrives — the logo's drawing at poster size, laid diagonally
 * behind the headline. Decorative: the headline and the lede say it in words.
 */
export function PosterLine({ className }: { readonly className?: string }) {
  return (
    <svg
      viewBox="0 0 760 520"
      aria-hidden="true"
      focusable="false"
      fill="none"
      strokeLinecap="round"
      className={className}
    >
      <path
        d="M20 500 C120 470 150 380 250 360 C330 344 300 270 380 250"
        className="stroke-original"
        strokeWidth="10"
        strokeDasharray="0.1 22"
      />
      <path
        d="M380 250 C470 225 480 340 580 300 C660 268 640 130 740 70"
        className="stroke-accent"
        strokeWidth="14"
      />
      <circle cx="740" cy="70" r="18" className="fill-bg-poster stroke-accent" strokeWidth="8" />
    </svg>
  );
}
