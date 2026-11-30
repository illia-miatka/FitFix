import { uk } from '../i18n/uk';

/** The state's own platform for helping Ukraine; the page links it and sends nothing to it. */
const supportUrl = 'https://u24.gov.ua';

/**
 * The foot of the page: who the service is for, in a line, and a way to help. The flag beside it is
 * the same two tokens as the strip above. The link leaves the page, so it opens apart and tells the
 * other site nothing about this one (`noopener noreferrer`, as the map's credit does).
 */
export function SiteFooter() {
  const { line, slogan, support, supportTarget } = uk.solidarity;

  return (
    <footer className="mx-auto w-full max-w-[1200px] px-gutter pb-section text-sm text-text-muted">
      <p className="flex max-w-[70ch] items-start gap-3">
        <span
          aria-hidden="true"
          className="mt-1 inline-flex shrink-0 flex-col overflow-hidden rounded-sm"
        >
          <span className="block h-2 w-5 bg-ua-blue" />
          <span className="block h-2 w-5 bg-ua-yellow" />
        </span>
        <span>
          {line} <strong className="font-semibold text-text">{slogan}</strong>
        </span>
      </p>
      <p className="mt-2">
        <a
          href={supportUrl}
          target="_blank"
          rel="noopener noreferrer"
          className="text-text underline underline-offset-4 hover:text-accent"
        >
          {support} · {supportTarget}
        </a>
      </p>
    </footer>
  );
}
