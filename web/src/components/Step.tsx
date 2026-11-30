import { forwardRef, useId, type ReactNode } from 'react';

import { uk } from '../i18n/uk';

export interface StepProps {
  readonly number: number;
  readonly of: number;
  readonly label: string;
  /** Answered: the number turns `accent`, the colour of "repaired". */
  readonly done: boolean;
  readonly children: ReactNode;
}

/**
 * One question of the first screen (Story 8.4, DESIGN.md Components): a hairline above, the words
 * «Крок 1 з 2 · Оригінал» as the heading, the big number beside them, and the question's own
 * content. The number is decoration — the heading already says it — so it is hidden from a screen
 * reader. The heading takes focus programmatically when the step appears, so the new question is
 * announced instead of arriving in silence.
 */
export const Step = forwardRef<HTMLHeadingElement, StepProps>(function Step(
  { number, of, label, done, children },
  heading,
) {
  const headingId = useId();
  const { step, of: ofWord } = uk.steps;

  return (
    <section
      aria-labelledby={headingId}
      className="grid grid-cols-1 gap-4 border-t border-border py-gutter md:grid-cols-[200px_1fr] md:items-start md:gap-gutter"
    >
      <div>
        <h2 id={headingId} ref={heading} tabIndex={-1} className="type-label text-accent">
          {`${step} ${number} ${ofWord} ${of} · ${label}`}
        </h2>
        <span
          aria-hidden="true"
          className={`type-poster mt-2 block text-5xl md:text-6xl ${done ? 'text-accent' : 'text-text'}`}
        >
          {String(number).padStart(2, '0')}
        </span>
      </div>
      <div className="min-w-0">{children}</div>
    </section>
  );
});
