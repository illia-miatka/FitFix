/**
 * The first screen's picture: a route whose dotted, broken GPS is replaced by a solid line that
 * arrives. It is the logo's drawing at poster size, so the page says what the service does before
 * a word of it is read. Decorative — the heading and the lede say it in words — so it is hidden
 * from assistive technology and drawn only in design tokens.
 */
export function HeroRoute({ className }: { readonly className?: string }) {
  return (
    <svg
      viewBox="0 0 320 240"
      aria-hidden="true"
      focusable="false"
      className={className}
      fill="none"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <rect
        x="1.5"
        y="1.5"
        width="317"
        height="237"
        rx="22"
        className="fill-surface stroke-border"
        strokeWidth="3"
      />
      {/* The broken GPS: scattered, dotted, going nowhere. */}
      <path
        d="M34 190 C60 188 70 150 98 140 C118 133 112 100 134 96"
        className="stroke-original"
        strokeWidth="5"
        strokeDasharray="0.1 11"
      />
      {/* The same road, restored: solid, and it reaches the finish. */}
      <path
        d="M134 96 C168 86 176 140 210 124 C240 110 232 66 262 52"
        className="stroke-accent"
        strokeWidth="6"
      />
      <circle cx="34" cy="190" r="8" className="fill-bg stroke-original" strokeWidth="4" />
      <circle cx="262" cy="52" r="9" className="fill-bg stroke-accent" strokeWidth="4.5" />
    </svg>
  );
}
