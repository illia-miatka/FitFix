import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import type { CoverageAnswer } from '../App';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import { Result } from './Result';
import type { RepairReport, TrackLengthMode } from '../api/repair';
import type { Point } from '../drawing';
import { aConfirmedFragment, aFarTrack, aFragment, aReport, aRoute } from '../test/fixtures';
import { uk } from '../i18n/uk';

/**
 * Story 2.6: the result screen. The report is the hand-made one from `test/fixtures.ts`
 * throughout — these tests are about what the screen says about an answer, never about the
 * repair, which has its own tests in `tests/FitFix.Core.Tests` and `tests/FitFix.Api.Tests`.
 *
 * Every expected number below is worked out from the base quantities in plain arithmetic rather
 * than by calling `format.ts`: a test that asked the formatter what the formatter should say would
 * agree with any pace at all.
 */

function show(
  report: RepairReport,
  onStartAgain = () => {},
  onConfirmFragment: () => Promise<CoverageAnswer> = async () => ({ ok: true }),
  onUseWholeRoute: () => Promise<CoverageAnswer> = async () => ({ ok: true }),
  onDrawStretch?: (lines: Point[][]) => Promise<CoverageAnswer>,
  lengthDecision: TrackLengthMode | null = null,
  onChooseLength: (mode: TrackLengthMode) => Promise<CoverageAnswer> = async () => ({ ok: true }),
) {
  return render(
    <Result
      report={report}
      originalName="Run_4k_Chabany.fit"
      texts={uk.result}
      units={uk.units}
      codes={uk.codes}
      onStartAgain={onStartAgain}
      onConfirmFragment={onConfirmFragment}
      onUseWholeRoute={onUseWholeRoute}
      onDrawStretch={onDrawStretch}
      lengthDecision={lengthDecision}
      onChooseLength={onChooseLength}
    />,
  );
}

/** The card of one metric: its label, and the two values beside it. */
function metric(label: string): HTMLElement {
  const term = screen.getByText(label);
  expect(term.parentElement).not.toBeNull();
  return term.parentElement!;
}

/** The value DESIGN.md puts in `accent` — the new one, which is the point of the component. */
function newValueOf(card: HTMLElement): string {
  // The new value is the big slanted one (Story 8.8); it is in the accent only where it changed.
  const after = card.querySelector('.slant-number');
  expect(after, 'the new value should be the big slanted one').not.toBeNull();
  return after!.textContent ?? '';
}

/** A blob's bytes. `FileReader`, because jsdom's `Blob` carries no `arrayBuffer`. */
function bytesOf(blob: Blob): Promise<Uint8Array> {
  return new Promise((resolve, reject) => {
    const reader = new FileReader();
    reader.onload = () => resolve(new Uint8Array(reader.result as ArrayBuffer));
    reader.onerror = () => reject(reader.error ?? new Error('The blob could not be read.'));
    reader.readAsArrayBuffer(blob);
  });
}

function paceOf(metres: number, seconds: number): string {
  const perKilometre = Math.round((seconds * 1000) / metres);
  const minutes = Math.floor(perKilometre / 60);
  const rest = String(perKilometre % 60).padStart(2, '0');
  return `${minutes}:${rest} ${uk.units.perKilometre}`;
}

describe('the numbers', () => {
  it('states distance, time and pace as before → after', () => {
    const report = aReport();
    show(report);

    const distance = metric(uk.result.distance);
    expect(distance).toHaveTextContent(`${uk.result.before}: 3,91 ${uk.units.kilometres}`);
    expect(newValueOf(distance)).toContain(`6,54 ${uk.units.kilometres}`);

    // The repair keeps the Original's clock, so the two sides of the time row are equal — which
    // is the claim worth making: the distance changed and the duration did not.
    const time = metric(uk.result.time);
    expect(time).toHaveTextContent('36:02');
    expect(newValueOf(time)).toContain('36:02');

    const pace = metric(uk.result.pace);
    expect(pace).toHaveTextContent(paceOf(3911, 2162));
    expect(newValueOf(pace)).toContain(paceOf(6537.4, 2162));
  });

  it('divides the metres by the moving seconds itself, because the answer carries no pace', () => {
    // AD-14: there is no pace field to read, so this is the one computation the screen owns.
    const report = aReport();
    expect('pace' in report.after).toBe(false);
    show(report);

    expect(paceOf(6537.4, 2162)).toBe(`5:31 ${uk.units.perKilometre}`);
    expect(metric(uk.result.pace)).toHaveTextContent(`5:31 ${uk.units.perKilometre}`);
    expect(metric(uk.result.pace)).toHaveTextContent(`9:13 ${uk.units.perKilometre}`);
  });

  it('uses the moving seconds, not the elapsed span, so distance ÷ time is the pace beside it', () => {
    show(aReport({ after: { ...aReport().after, elapsedSeconds: 2700, pausedSeconds: 538 } }));

    expect(metric(uk.result.time)).toHaveTextContent('36:02');
    expect(metric(uk.result.time)).not.toHaveTextContent('45:00');
    expect(metric(uk.result.pace)).toHaveTextContent(paceOf(6537.4, 2162));
  });

  it('says a watch recorded no distance rather than showing zero or a pace', () => {
    show(aReport({ before: { ...aReport().before, recordedDistanceMeters: null } }));

    const distance = metric(uk.result.distance);
    expect(distance).toHaveTextContent(uk.result.noDistance);
    expect(distance).not.toHaveTextContent(`0,00 ${uk.units.kilometres}`);

    const pace = metric(uk.result.pace);
    expect(pace).toHaveTextContent(uk.result.noPace);
    expect(pace).not.toHaveTextContent(`0:00 ${uk.units.perKilometre}`);
    // The repaired side still has one: the track's distance was never in doubt.
    expect(newValueOf(pace)).toContain(paceOf(6537.4, 2162));
  });

  it('names both sides, so the arrow is not the only thing saying which is which', () => {
    show(aReport());

    const distance = metric(uk.result.distance);
    expect(distance).toHaveTextContent(`${uk.result.before}: 3,91`);
    expect(distance).toHaveTextContent(`${uk.result.after}: 6,54`);
  });
});

describe('the hero card (Story 3.1)', () => {
  /** The old value of a row, which is the first of the two figures after its label. */
  const oldValueOf = (row: HTMLElement) => row.querySelector('dd > span:first-child');
  /** A row of the card by its label: "Пульс" is also a chart label and a table header. */
  const rowOf = (label: string) => {
    const term = [...document.querySelectorAll('dl.hero-card > div > dt')].find(
      (candidate) => candidate.textContent === label,
    );
    expect(term, `a row labelled ${label}`).toBeDefined();
    return term!.parentElement as HTMLElement;
  };
  const rowLabels = () =>
    [...document.querySelectorAll('dl.hero-card > div > dt')].map((term) => term.textContent);

  it('holds one row each for distance, time, pace and heart rate, was → now', () => {
    show(aReport());

    expect(document.querySelectorAll('dl.hero-card')).toHaveLength(1);
    expect(rowLabels()).toEqual([
      uk.result.distance,
      uk.result.time,
      uk.result.pace,
      uk.result.heartRate,
    ]);
    const heart = rowOf(uk.result.heartRate);
    // The repair keeps the Original's own readings, so both sides are the one average.
    expect(heart).toHaveTextContent(`${uk.result.before}: 154 ${uk.result.chart.heartRateUnit}`);
    expect(newValueOf(heart)).toContain(`154 ${uk.result.chart.heartRateUnit}`);
  });

  it('shows no heart-rate row, and no zero or dash in its place, without a strap', () => {
    const base = aReport();
    show({ ...base, after: { ...base.after, averageHeartRate: null } });

    expect(rowLabels()).toEqual([uk.result.distance, uk.result.time, uk.result.pace]);
  });

  it('shows an average speed in place of the pace for a cyclist', () => {
    const base = aReport();
    show({ ...base, before: { ...base.before, sport: 'cycling' } });

    expect(rowLabels()).toEqual([
      uk.result.distance,
      uk.result.time,
      uk.result.speed,
      uk.result.heartRate,
    ]);
    const row = metric(uk.result.speed);
    // 3911 m and 6537.4 m over 2162 s, in km/h.
    expect(row).toHaveTextContent('6,5 км/год');
    expect(newValueOf(row)).toContain('10,9 км/год');
    expect(screen.queryByText(uk.result.pace)).not.toBeInTheDocument();
  });

  it('strikes out an old value the repair changed, and only that one', () => {
    show(aReport());

    expect(oldValueOf(metric(uk.result.distance))).toHaveClass('line-through');
    expect(oldValueOf(metric(uk.result.pace))).toHaveClass('line-through');
    // Unchanged: struck out, it would say the figure had been wrong.
    expect(oldValueOf(metric(uk.result.time))).not.toHaveClass('line-through');
    expect(oldValueOf(rowOf(uk.result.heartRate))).not.toHaveClass('line-through');
  });

  it('does not strike a distance the repair left as it was', () => {
    const base = aReport();
    show({ ...base, before: { ...base.before, recordedDistanceMeters: 6537.4 } });

    expect(oldValueOf(metric(uk.result.distance))).not.toHaveClass('line-through');
  });

  it('strikes out the old speed of a cyclist, the same rule as the pace', () => {
    const base = aReport();
    show({ ...base, before: { ...base.before, sport: 'cycling' } });

    expect(oldValueOf(metric(uk.result.speed))).toHaveClass('line-through');
  });

  it.each(['running', 'cycling'])(
    'does not strike a sentence: no recorded distance is not a value (%s)',
    (sport) => {
      const base = aReport();
      show({ ...base, before: { ...base.before, sport, recordedDistanceMeters: null } });

      const distance = metric(uk.result.distance);
      expect(distance).toHaveTextContent(uk.result.noDistance);
      expect(oldValueOf(distance)).not.toHaveClass('line-through');
      // The third row has no old value either, and says so without striking the sentence.
      const third = metric(sport === 'cycling' ? uk.result.speed : uk.result.pace);
      expect(third).toHaveTextContent(uk.result.noPace);
      expect(oldValueOf(third)).not.toHaveClass('line-through');
    },
  );

  it('sets the new value in the accent with tabular figures', () => {
    show(aReport());
    const now = metric(uk.result.distance).querySelector('dd > span:last-child');
    expect(now).toHaveClass('text-accent', 'tabular-nums');
  });
});

describe('the warnings', () => {
  it('shows each code above the numbers, in the dictionary words', () => {
    const { container } = show(
      aReport({
        warnings: [
          { code: 'GPS_STALL_DETECTED', severity: 'info' },
          { code: 'TRACK_LONGER_THAN_ACTIVITY', severity: 'blocking' },
        ],
      }),
    );

    const callouts = screen.getByRole('list', { name: uk.result.warnings });
    expect(within(callouts).getByText(uk.codes.GPS_STALL_DETECTED)).toBeInTheDocument();
    expect(within(callouts).getByText(uk.codes.TRACK_LONGER_THAN_ACTIVITY)).toBeInTheDocument();

    // Above the numbers (EXPERIENCE.md): the over-long track is the difference between a true
    // pace and a flattering one, so it is not read after the flattering number.
    const order = [...container.querySelectorAll('*')];
    expect(order.indexOf(callouts)).toBeLessThan(
      order.indexOf(screen.getByText(uk.result.distance)),
    );
  });

  it('distinguishes a blocking warning from an informational one in words, not only in colour', () => {
    show(
      aReport({
        warnings: [
          { code: 'GPS_STALL_DETECTED', severity: 'info' },
          { code: 'TRACK_FAR_FROM_ORIGINAL', severity: 'blocking' },
        ],
      }),
    );

    expect(screen.getByText(uk.result.info)).toBeInTheDocument();
    expect(screen.getByText(uk.result.blocking)).toBeInTheDocument();
  });

  it('reads generically when the dictionary lacks the code, saying the severity all the same', () => {
    const { container } = show(
      aReport({ warnings: [{ code: 'A_CODE_FROM_THE_FUTURE', severity: 'blocking' }] }),
    );

    expect(screen.getByText(uk.errors.unexpected)).toBeInTheDocument();
    expect(screen.queryByText('A_CODE_FROM_THE_FUTURE')).not.toBeInTheDocument();
    // The severity is the answer's, not the dictionary's, so an unknown code does not downgrade
    // it — and the code still reaches whoever gets the report (Story 2.7).
    expect(screen.getByText(uk.result.blocking)).toBeInTheDocument();
    expect(container.querySelector('[data-code="A_CODE_FROM_THE_FUTURE"]')).not.toBeNull();
  });

  it('leaves no code in the DOM for a warning it has the words for', () => {
    const { container } = show(
      aReport({ warnings: [{ code: 'POSITIONS_DISCARDED', severity: 'info' }] }),
    );

    expect(screen.getByText(uk.codes.POSITIONS_DISCARDED)).toBeInTheDocument();
    expect(screen.getByText(uk.result.info)).toBeInTheDocument();
    expect(container.querySelector('[data-code]')).toBeNull();
  });

  it('shows no callout at all when the repair had nothing to warn about', () => {
    show(aReport());

    expect(screen.queryByRole('list', { name: uk.result.warnings })).not.toBeInTheDocument();
  });

  it('does not withhold the file behind a blocking warning that has no screen of its own', () => {
    // AD-22 gates the download on a blocking severity, but only for the questions this screen can
    // ask. A code it has no question for would withhold the file behind a button nobody has.
    show(
      aReport({
        warnings: [{ code: 'A_CODE_FROM_THE_FUTURE', severity: 'blocking' }],
      }),
    );

    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
    expect(
      screen.queryByRole('button', { name: uk.result.confirmFragment }),
    ).not.toBeInTheDocument();
  });

  it('puts an icon and the severity in words on every card, and never the code', () => {
    const { container } = show(
      aReport({
        warnings: [
          { code: 'GPS_STALL_DETECTED', severity: 'info' },
          { code: 'TRACK_FAR_FROM_ORIGINAL', severity: 'blocking' },
        ],
      }),
    );

    const cards = within(screen.getByRole('list', { name: uk.result.warnings })).getAllByRole(
      'listitem',
    );
    // The two cards, and — one sentence in each — their own items.
    const groups = cards.filter((item) => item.querySelector('svg[aria-hidden="true"]'));
    expect(groups).toHaveLength(2);
    // What withholds the file comes first, wherever the report put it.
    expect(groups[0]).toHaveTextContent(uk.result.blocking);
    expect(groups[1]).toHaveTextContent(uk.result.info);
    expect(container).not.toHaveTextContent('GPS_STALL_DETECTED');
    expect(container).not.toHaveTextContent('TRACK_FAR_FROM_ORIGINAL');
  });

  it('groups the warnings of one severity under a single heading', () => {
    show(
      aReport({
        warnings: [
          { code: 'POSITIONS_DISCARDED', severity: 'info' },
          { code: 'GPS_STALL_DETECTED', severity: 'info' },
        ],
      }),
    );

    // One «До уваги», not one per sentence (2026-11-30), and both sentences under it.
    expect(screen.getAllByText(uk.result.info)).toHaveLength(1);
    const card = screen.getByText(uk.result.info).closest('li')!;
    expect(within(card).getByText(uk.codes.POSITIONS_DISCARDED)).toBeInTheDocument();
    expect(within(card).getByText(uk.codes.GPS_STALL_DETECTED)).toBeInTheDocument();
    expect(within(card).getAllByRole('listitem')).toHaveLength(2);
  });

  it('keeps a code from the future in its own item, and does not mix severities', () => {
    const { container } = show(
      aReport({
        warnings: [
          { code: 'POSITIONS_DISCARDED', severity: 'info' },
          { code: 'A_CODE_FROM_THE_FUTURE', severity: 'blocking' },
        ],
      }),
    );

    const blocking = screen.getByText(uk.result.blocking).closest('li')!;
    expect(blocking).toContainElement(
      container.querySelector('[data-code="A_CODE_FROM_THE_FUTURE"]'),
    );
    expect(blocking).not.toHaveTextContent(uk.codes.POSITIONS_DISCARDED);
  });
});

describe('the fragment gate', () => {
  it('withholds the file and states the stretch that was redrawn', () => {
    show(aReport(aFragment));

    // The words of the warning, the seconds and the metres it is about — and no file.
    expect(screen.getByText(uk.codes.TRACK_IS_A_FRAGMENT)).toBeInTheDocument();
    expect(screen.getByText(uk.result.redrawn)).toBeInTheDocument();
    expect(screen.getByText('26:52–32:56')).toBeInTheDocument();
    expect(screen.getByText(`1,23 ${uk.units.kilometres}`)).toBeInTheDocument();
    expect(screen.getByText(uk.result.withheld)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();

    // The numbers are still shown: the question is which stretch, not whether to look.
    expect(metric(uk.result.distance)).toBeInTheDocument();
  });

  const twoStretches = {
    ...aFragment,
    redrawnSpans: [
      { fromSeconds: 1612, toSeconds: 1976, distanceMeters: 1234 },
      { fromSeconds: 3000, toSeconds: 3300, distanceMeters: 800 },
    ],
  };

  it('lists every redrawn stretch, in order, under the plural label', () => {
    show(aReport(twoStretches));

    expect(screen.getByText(uk.result.redrawnMany)).toBeInTheDocument();
    expect(screen.queryByText(uk.result.redrawn)).not.toBeInTheDocument();
    const ranges = screen.getAllByText(/^\d+:\d\d–\d+:\d\d$/).map((node) => node.textContent);
    expect(ranges).toEqual(['26:52–32:56', '50:00–55:00']);
    expect(screen.getByText(`1,23 ${uk.units.kilometres}`)).toBeInTheDocument();
    expect(screen.getByText(`0,80 ${uk.units.kilometres}`)).toBeInTheDocument();
  });

  it('still withholds the file until the athlete answers, whatever the number of stretches', () => {
    show(aReport(twoStretches));

    expect(screen.getByText(uk.result.withheld)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
  });

  it('lists every stretch of a confirmed repair too, once the file is there', () => {
    show(aReport({ ...aConfirmedFragment, redrawnSpans: twoStretches.redrawnSpans }));

    expect(screen.getByText(uk.result.redrawnMany)).toBeInTheDocument();
    expect(screen.getAllByText(/^\d+:\d\d–\d+:\d\d$/)).toHaveLength(2);
    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
  });

  it('repeats the repair when the stretch is confirmed', async () => {
    const confirm = vi.fn(async () => ({ ok: true }));
    show(aReport(aFragment), () => {}, confirm);

    await userEvent.click(screen.getByRole('button', { name: uk.result.confirmFragment }));

    expect(confirm).toHaveBeenCalledTimes(1);
  });

  it('offers the other answer too, and repeats the repair as a whole route', async () => {
    // A lap run twice looks like a stretch of itself, so the detector can be wrong and the
    // athlete is the one who knows. A question with only a yes is not a question (Story 5.2).
    const whole = vi.fn(async () => ({ ok: true }));
    show(
      aReport(aFragment),
      () => {},
      async () => ({ ok: true }),
      whole,
    );

    await userEvent.click(screen.getByRole('button', { name: uk.result.rejectFragment }));

    expect(whole).toHaveBeenCalledTimes(1);
  });

  it('cannot be answered both ways at once, and says which answer is out', async () => {
    const whole = vi.fn(() => new Promise<CoverageAnswer>(() => {}));
    const confirm = vi.fn(async () => ({ ok: true }));
    show(aReport(aFragment), () => {}, confirm, whole);

    await userEvent.click(screen.getByRole('button', { name: uk.result.rejectFragment }));

    // The busy label belongs to the button that was pressed: a screen saying it is confirming
    // the stretch while the opposite answer is in flight states the opposite of what was asked.
    const working = screen.getByRole('button', { name: uk.result.confirming });
    expect(working).toBeDisabled();
    expect(working).toHaveAttribute('aria-busy', 'true');
    expect(screen.getByRole('button', { name: uk.result.confirmFragment })).toBeDisabled();
    expect(confirm).not.toHaveBeenCalled();
  });

  it('offers the file as soon as the confirmed answer arrives', () => {
    // What the page renders once the repeated request has come back: the same repair without the
    // warning, so the gate is gone with it and the span was never a flag of its own.
    show(aReport(aConfirmedFragment));

    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
    expect(
      screen.queryByRole('button', { name: uk.result.confirmFragment }),
    ).not.toBeInTheDocument();
    expect(screen.queryByText(uk.result.withheld)).not.toBeInTheDocument();
  });

  it('asks once however often the confirmation is pressed', async () => {
    const confirm = vi.fn(() => new Promise<CoverageAnswer>(() => {}));
    show(aReport(aFragment), () => {}, confirm);

    const button = screen.getByRole('button', { name: uk.result.confirmFragment });
    await userEvent.click(button);
    // The button says it is working and cannot be pressed again, which is what makes one press
    // one repair of a two-hour activity.
    const working = screen.getByRole('button', { name: uk.result.confirming });
    expect(working).toBeDisabled();
    expect(working).toHaveAttribute('aria-busy', 'true');

    expect(confirm).toHaveBeenCalledTimes(1);
  });

  it('says a failed confirmation and leaves the result standing', async () => {
    const confirm = vi.fn(async () => ({ ok: false }));
    show(aReport(aFragment), () => {}, confirm);

    await userEvent.click(screen.getByRole('button', { name: uk.result.confirmFragment }));

    expect(await screen.findByText(uk.result.confirmFailed)).toBeInTheDocument();
    // The numbers and the gate are both where they were: nothing was answered, so nothing changed.
    expect(metric(uk.result.distance)).toHaveTextContent(`6,54 ${uk.units.kilometres}`);
    expect(screen.getByRole('button', { name: uk.result.confirmFragment })).toBeEnabled();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
  });

  it("states the service's own sentence when the repeat was refused", async () => {
    // Telling somebody to try again is wrong advice for a 400: the same two files meet the same
    // code. The dictionary's text for it is what the page says instead (Story 2.7).
    const confirm = vi.fn(async () => ({ ok: false, code: 'TRACK_ATTACHES_NOWHERE' }));
    show(aReport(aFragment), () => {}, confirm);

    await userEvent.click(screen.getByRole('button', { name: uk.result.confirmFragment }));

    expect(await screen.findByText(uk.codes.TRACK_ATTACHES_NOWHERE)).toBeInTheDocument();
    expect(screen.queryByText(uk.result.confirmFailed)).not.toBeInTheDocument();
  });

  it('asks the question even when the answer named no stretch', async () => {
    // A warning without a span is not something the core produces, and the gate must not open on
    // one: the file would be handed over because the sentence beside it could not be written.
    show(aReport({ warnings: aFragment.warnings }));

    expect(screen.getByText(uk.codes.TRACK_IS_A_FRAGMENT)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: uk.result.confirmFragment })).toBeEnabled();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
  });
});

describe('a result made from a fragment', () => {
  it("still names the stretch once the question is answered, and says the rest is the watch's", () => {
    show(aReport(aConfirmedFragment));

    // Once, with its seconds and its metres: the gate that asked is gone, this is the answer.
    expect(screen.getAllByText(uk.result.redrawn)).toHaveLength(1);
    expect(screen.getByText('26:52–32:56')).toBeInTheDocument();
    expect(screen.getByText(`1,23 ${uk.units.kilometres}`)).toBeInTheDocument();
    expect(screen.getByText(uk.result.keptOwn)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
  });

  it('names the stretch once while it is still being asked about', () => {
    show(aReport(aFragment));

    // The gate and the answer share one component; the question must not show the stretch twice,
    // nor claim the rest is the watch's before the athlete has said the stretch is right.
    expect(screen.getAllByText(uk.result.redrawn)).toHaveLength(1);
    expect(screen.queryByText(uk.result.keptOwn)).not.toBeInTheDocument();
  });

  it('says nothing about a stretch for a track that was the whole route', () => {
    show(aReport());

    expect(screen.queryByText(uk.result.redrawn)).not.toBeInTheDocument();
    expect(screen.queryByText(uk.result.keptOwn)).not.toBeInTheDocument();
  });

  it('reads an answer from a service that has no such field as a whole route', () => {
    // A server a version behind sends no `redrawnSpans` at all, which means what an empty list means.
    const older = Object.fromEntries(
      Object.entries(aReport()).filter(([field]) => field !== 'redrawnSpans'),
    );
    show(older as unknown as RepairReport);

    expect(screen.queryByText(uk.result.redrawn)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
  });
});

describe('the download', () => {
  const created = vi.fn<(object: Blob | MediaSource) => string>(() => 'blob:fitfix/1');
  const revoked = vi.fn<(url: string) => void>();
  let clicked: HTMLAnchorElement[] = [];

  // jsdom implements neither of these, so they are installed rather than spied on, and put back
  // afterwards in case a later test ever needs the real pair.
  const realCreate = URL.createObjectURL;
  const realRevoke = URL.revokeObjectURL;

  beforeEach(() => {
    clicked = [];
    URL.createObjectURL = created;
    URL.revokeObjectURL = revoked;
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      clicked.push(this);
    });
  });

  afterEach(() => {
    URL.createObjectURL = realCreate;
    URL.revokeObjectURL = realRevoke;
    created.mockClear();
    revoked.mockClear();
    vi.restoreAllMocks();
  });

  it('saves the original name with _fixed.fit, holding the decoded bytes', async () => {
    show(aReport());

    await userEvent.click(screen.getByRole('button', { name: uk.result.download }));

    expect(clicked).toHaveLength(1);
    expect(clicked[0]!.download).toBe('Run_4k_Chabany_fixed.fit');
    expect(clicked[0]!.href).toContain('blob:fitfix/1');

    const [blob] = created.mock.calls[0] as [Blob];
    const bytes = await bytesOf(blob);
    // `RklUAQID` decoded: the FIT magic and three bytes of nothing in particular.
    expect([...bytes]).toEqual([0x46, 0x49, 0x54, 0x01, 0x02, 0x03]);
  });

  it('releases the object URL it created', async () => {
    show(aReport());

    await userEvent.click(screen.getByRole('button', { name: uk.result.download }));

    // Released after the browser has taken the blob, not inside the click handler.
    await waitFor(() => expect(revoked).toHaveBeenCalledWith('blob:fitfix/1'));
  });
});

describe('the Strava row', () => {
  it('names the upload that is coming, and cannot be pressed', () => {
    // EXPERIENCE.md's Result state. The upload is its own epic, and the label is where that is
    // said: a disabled control cannot explain itself in a tooltip.
    show(aReport());

    const strava = screen.getByRole('button', { name: uk.result.strava });
    expect(strava).toBeInTheDocument();
    expect(strava).toBeDisabled();

    // It is not the download under another name: that one still works beside it.
    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
  });
});

describe('starting again', () => {
  it('asks the page to start again rather than reloading it', async () => {
    const again = vi.fn();
    show(aReport(), again);

    await userEvent.click(screen.getByRole('button', { name: uk.result.startAgain }));

    expect(again).toHaveBeenCalledTimes(1);
  });
});

describe('the map', () => {
  it('follows the numbers and the actions, with the repaired line drawn', () => {
    const { container } = show(aReport(aRoute()));

    // The result as a poster (Story 8.8): the file is one press under the numbers, and the map is
    // the evidence after it.
    const map = screen.getByRole('region', { name: uk.result.map.label });
    const download = screen.getByRole('button', { name: uk.result.download });
    expect(download.compareDocumentPosition(map) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
    expect(metric(uk.result.distance)).toBeInTheDocument();
    expect(container.querySelectorAll('path.route-repaired')).toHaveLength(1);
  });
});

describe('the layout of the result (Stories 3.6, 8.8)', () => {
  it('reads numbers, the file, then the route and the pace in numbered sections', () => {
    show(aReport(aRoute()));

    const metrics = screen.getByText(uk.result.distance).closest('dl')!;
    const download = screen.getByRole('button', { name: uk.result.download });
    const route = screen.getByRole('heading', { name: uk.result.sections.route });
    const map = screen.getByRole('region', { name: uk.result.map.label });
    const pace = screen.getByRole('heading', { name: uk.result.sections.pace });
    const chart = screen.getByRole('region', { name: uk.result.chart.title });

    // One reading order on every width, so nothing is moved by `order` and focus follows the eye.
    const inOrder = [metrics, download, route, map, pace, chart];
    for (let i = 1; i < inOrder.length; i++)
      expect(
        inOrder[i - 1]!.compareDocumentPosition(inOrder[i]!) & Node.DOCUMENT_POSITION_FOLLOWING,
      ).toBeTruthy();
    const reordered = [...document.querySelectorAll('*')].filter((element) =>
      [...element.classList].some((name) => /^(\w+:)?order-/.test(name)),
    );
    expect(reordered).toHaveLength(0);
  });

  it('lays the scoreboard two by two below 768 px and four across from it', () => {
    show(aReport());

    expect(screen.getByText(uk.result.distance).closest('dl')).toHaveClass(
      'grid-cols-2',
      'md:grid-cols-4',
    );
  });

  it('puts a repaired quantity in the accent even when the watch recorded none', () => {
    show(aReport({ before: { ...aReport().before, recordedDistanceMeters: null } }));

    expect(metric(uk.result.distance).querySelector('.slant-number')).toHaveClass('text-accent');
    expect(metric(uk.result.pace).querySelector('.slant-number')).toHaveClass('text-accent');
  });

  it('puts a changed value in the accent and leaves an unchanged one plain', () => {
    show(aReport());

    expect(metric(uk.result.distance).querySelector('.slant-number')).toHaveClass('text-accent');
    expect(metric(uk.result.time).querySelector('.slant-number')).not.toHaveClass('text-accent');
  });

  it('names the second section after speed for a ride', () => {
    show(aReport({ before: { ...aReport().before, sport: 'cycling' } }));

    expect(screen.getByRole('heading', { name: uk.result.sections.speed })).toBeInTheDocument();
  });
});

describe('drawing the missing stretch from the result (Story 5.4)', () => {
  const draw = uk.result.map.draw;

  it('offers no drawing when the screen was given nothing to act on one with', () => {
    show(aReport(aRoute()));
    expect(screen.queryByRole('button', { name: draw.begin })).not.toBeInTheDocument();
  });

  it('says it in the map’s own words when the repeat never arrived', async () => {
    show(aReport(aRoute()), undefined, undefined, undefined, async (_lines: Point[][]) => ({
      ok: false,
    }));
    await userEvent.click(screen.getByRole('button', { name: draw.begin }));
    fireEvent.keyDown(screen.getByRole('region', { name: uk.result.map.label }), { key: 'Enter' });

    await userEvent.click(screen.getByRole('button', { name: draw.confirm }));

    expect(await screen.findByText(draw.failed)).toBeInTheDocument();
  });

  it('says it in the service’s sentence when the repeat was refused with a code', async () => {
    show(aReport(aRoute()), undefined, undefined, undefined, async (_lines: Point[][]) => ({
      ok: false,
      code: 'TRACK_TOO_FEW_POINTS',
    }));
    await userEvent.click(screen.getByRole('button', { name: draw.begin }));
    fireEvent.keyDown(screen.getByRole('region', { name: uk.result.map.label }), { key: 'Enter' });

    await userEvent.click(screen.getByRole('button', { name: draw.confirm }));

    expect(await screen.findByText(uk.codes.TRACK_TOO_FEW_POINTS)).toBeInTheDocument();
  });
});

describe('the trust chart on the result (Story 3.3)', () => {
  it('sits on the result, named for assistive technology', () => {
    show(aReport(aRoute()));
    expect(screen.getByRole('img', { name: uk.result.chart.alt })).toBeInTheDocument();
  });

  it('is told the sport of the Original: a cyclist sees a speed', () => {
    const report = aReport(aRoute());
    show({ ...report, before: { ...report.before, sport: 'cycling' } });
    expect(screen.getAllByText(uk.result.chart.speedRepaired).length).toBeGreaterThan(0);
  });
});

describe('the chart and the map together (Story 3.4)', () => {
  it('puts a marker on the map where the keyboard is on the chart, and takes it away on the table', async () => {
    const user = userEvent.setup();
    const { container } = show(aReport(aRoute()));
    expect(container.querySelectorAll('path.route-cursor')).toHaveLength(0);

    container.querySelector<HTMLElement>('.recharts-wrapper [tabindex="0"]')?.focus();
    await user.keyboard('{ArrowRight}');
    expect(container.querySelectorAll('path.route-cursor')).toHaveLength(1);

    await user.click(screen.getByRole('button', { name: uk.result.chart.showTable }));
    expect(container.querySelectorAll('path.route-cursor')).toHaveLength(0);
  });

  it('takes the marker away when the keyboard leaves the chart', async () => {
    const user = userEvent.setup();
    const { container } = show(aReport(aRoute()));
    const surface = container.querySelector<HTMLElement>('.recharts-wrapper [tabindex="0"]');

    surface?.focus();
    await user.keyboard('{ArrowRight}');
    expect(container.querySelectorAll('path.route-cursor')).toHaveLength(1);

    surface?.blur();
    await waitFor(() => expect(container.querySelectorAll('path.route-cursor')).toHaveLength(0));
  });
});

describe('the long-track decision (Story 3.5)', () => {
  const longer = aReport({
    track: { lengthMeters: 7400, usedLengthMeters: 6537.4 },
    warnings: [{ code: 'TRACK_LONGER_THAN_ACTIVITY', severity: 'blocking' }],
  });
  const keep = () => screen.getByRole('button', { name: uk.result.longTrack.keepTrimmed });
  const trust = () => screen.getByRole('button', { name: uk.result.longTrack.trustTrack });

  it('states both lengths and two options, and withholds the file until one is chosen', () => {
    show(longer);

    expect(screen.getByText(uk.codes.TRACK_LONGER_THAN_ACTIVITY)).toBeInTheDocument();
    expect(screen.getByText(uk.result.longTrack.trackLength).parentElement).toHaveTextContent(
      `7,40 ${uk.units.kilometres}`,
    );
    expect(screen.getByText(uk.result.longTrack.usedLength).parentElement).toHaveTextContent(
      `6,54 ${uk.units.kilometres}`,
    );
    expect(keep()).toHaveAttribute('aria-pressed', 'false');
    expect(trust()).toHaveAttribute('aria-pressed', 'false');
    expect(screen.getByText(uk.result.longTrack.withheld)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
  });

  it('asks the page for the chosen length', async () => {
    const chosen: TrackLengthMode[] = [];
    show(longer, undefined, undefined, undefined, undefined, null, async (mode) => {
      chosen.push(mode);
      return { ok: true };
    });

    await userEvent.click(trust());
    await userEvent.click(keep());

    expect(chosen).toEqual(['full', 'plausible']);
  });

  it('offers the file once a length is chosen, and the warning stays where it was', () => {
    for (const decision of ['plausible', 'full'] as const) {
      const { unmount } = show(longer, undefined, undefined, undefined, undefined, decision);

      expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
      expect(screen.getByText(uk.codes.TRACK_LONGER_THAN_ACTIVITY)).toBeInTheDocument();
      expect(screen.queryByText(uk.result.longTrack.withheld)).not.toBeInTheDocument();
      expect(screen.getByRole('button', { name: uk.result.longTrack.keepTrimmed })).toHaveAttribute(
        'aria-pressed',
        String(decision === 'plausible'),
      );
      unmount();
    }
  });

  it('says why when the repeat was refused, in the service’s sentence, and keeps the gate', async () => {
    show(longer, undefined, undefined, undefined, undefined, null, async () => ({
      ok: false,
      code: 'FIT_INTEGRITY_FAILED',
    }));

    await userEvent.click(trust());

    expect(await screen.findByText(uk.codes.FIT_INTEGRITY_FAILED)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
  });

  it('says it in its own words when the repeat never arrived', async () => {
    show(longer, undefined, undefined, undefined, undefined, null, async () => ({ ok: false }));

    await userEvent.click(trust());

    expect(await screen.findByText(uk.result.longTrack.failed)).toBeInTheDocument();
  });

  it('offers nothing about length for a report without the warning', () => {
    show(aReport());
    expect(
      screen.queryByRole('button', { name: uk.result.longTrack.trustTrack }),
    ).not.toBeInTheDocument();
  });
});

describe('the far-track confirmation', () => {
  const confirm = () => screen.getByRole('button', { name: uk.result.farTrack.confirm });

  it('states how far from the start the track passes and withholds the file', () => {
    show(aReport(aFarTrack));

    // 1340 m is 1,34 km, worked out here rather than asked of the formatter.
    expect(screen.getByText(uk.result.farTrack.distance).parentElement).toHaveTextContent(
      `1,34 ${uk.units.kilometres}`,
    );
    expect(screen.getByText(uk.result.farTrack.withheld)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
    expect(confirm()).toHaveAttribute('aria-pressed', 'false');
  });

  it('offers the file after the confirmation, keeps the warning, and says it was confirmed in words', async () => {
    show(aReport(aFarTrack));

    await userEvent.click(confirm());

    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
    expect(screen.queryByText(uk.result.farTrack.withheld)).not.toBeInTheDocument();
    const pressed = screen.getByRole('button', {
      name: uk.result.farTrack.confirmed,
    });
    expect(pressed).toHaveAttribute('aria-pressed', 'true');
    // The callout stays: the caveat does not disappear because it was acknowledged.
    expect(screen.getByText(uk.codes.TRACK_FAR_FROM_ORIGINAL)).toBeInTheDocument();
  });

  it('still asks when the service sent the warning without a distance', () => {
    show(aReport({ ...aFarTrack, startToTrackMeters: null }));

    expect(screen.getByText(uk.result.farTrack.unknownDistance)).toBeInTheDocument();
    expect(confirm()).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();
  });

  it('reads an older service, which sends no field at all, the same way', () => {
    const { startToTrackMeters: _unsent, ...older } = aReport(aFarTrack);

    show(older as RepairReport);

    expect(screen.getByText(uk.result.farTrack.unknownDistance)).toBeInTheDocument();
  });

  it('asks nothing of a repair that attached', () => {
    show(aReport());

    expect(screen.queryByText(uk.result.farTrack.distance)).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
  });

  it('waits for the long-track answer as well when both warnings stand', async () => {
    show(
      aReport({
        startToTrackMeters: 1340,
        warnings: [
          { code: 'TRACK_FAR_FROM_ORIGINAL', severity: 'blocking' },
          { code: 'TRACK_LONGER_THAN_ACTIVITY', severity: 'blocking' },
        ],
      }),
      () => {},
      undefined,
      undefined,
      undefined,
      'plausible',
    );

    expect(screen.queryByRole('button', { name: uk.result.download })).not.toBeInTheDocument();

    await userEvent.click(confirm());

    expect(screen.getByRole('button', { name: uk.result.download })).toBeEnabled();
  });

  it('has a touch target of 44 px', () => {
    show(aReport(aFarTrack));

    expect(confirm().className).toContain('min-h-11');
  });
});
