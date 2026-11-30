/**
 * The logo: a mark and the name. The mark is a route whose broken, dotted GPS becomes a solid line
 * that arrives — what the service does — drawn in the design tokens so it follows the theme; the
 * same drawing, with its colours written out, is `public/favicon.svg`. The name is text, not an
 * outline, so it is read as a word and set in the display face like every other heading. The brand
 * name is not a translatable string (it is `<title>` in `index.html` too). The repository and the code keep their `FitFix` names; only what a visitor reads says TrackBack.
 */
export function Logo({ className }: { readonly className?: string }) {
  return (
    <span className={`inline-flex items-center gap-3 md:gap-4 ${className ?? ''}`}>
      <svg
        viewBox="0 0 64 64"
        aria-hidden="true"
        focusable="false"
        className="size-12 shrink-0 md:size-14"
      >
        <rect
          x="1.5"
          y="1.5"
          width="61"
          height="61"
          rx="16"
          className="fill-surface stroke-border"
          strokeWidth="3"
        />
        <path
          d="M11 47 C16 47 17.5 38 23 34.5"
          fill="none"
          className="stroke-original"
          strokeWidth="5"
          strokeLinecap="round"
          strokeDasharray="0.1 8.5"
        />
        <path
          d="M23 34.5 C33 28 35 43 43.5 34 C47.5 29.5 49 24 52 19"
          fill="none"
          className="stroke-accent"
          strokeWidth="5.5"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        <circle cx="52" cy="17" r="5.5" className="fill-bg stroke-accent" strokeWidth="3.5" />
      </svg>
      <span className="type-display text-3xl tracking-tight text-text md:text-4xl">
        Track<span className="text-accent">Back</span>
      </span>
    </span>
  );
}
