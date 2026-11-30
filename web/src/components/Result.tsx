import { Info, TriangleAlert } from 'lucide-react';
import { useState } from 'react';

import type { RepairReport, RepairWarning, TrackLengthMode } from '../api/repair';
import type { CoverageAnswer } from '../App';
// The one place a code becomes a sentence (Story 2.7).
import { codeText } from '../errors';
import { measureFor } from '../chart';
import type { Point } from '../drawing';
import { averageSpeed, duration, heartRate, kilometres, pace } from '../format';
import { FarTrackGate, FragmentGate, LongTrackGate, RedrawnStretch } from './Gates';
import { RouteMap, type MapTexts } from './RouteMap';
import { TrustChart, type ChartTexts } from './TrustChart';

/** `uk.result` — every string of this screen. No component here holds a literal (AD-18). */
export interface ResultTexts {
  /** The titles of the numbered sections under the scoreboard (Story 8.8). */
  readonly sections: { readonly route: string; readonly pace: string; readonly speed: string };
  readonly before: string;
  readonly after: string;
  readonly distance: string;
  readonly time: string;
  readonly pace: string;
  readonly speed: string;
  readonly heartRate: string;
  readonly noDistance: string;
  readonly noPace: string;
  readonly warnings: string;
  readonly blocking: string;
  readonly info: string;
  readonly redrawn: string;
  /** The same label when the repair redrew several stretches (Story 7.3). */
  readonly redrawnMany: string;
  readonly keptOwn: string;
  readonly withheld: string;
  readonly confirmFragment: string;
  readonly rejectFragment: string;
  readonly confirming: string;
  readonly confirmFailed: string;
  readonly download: string;
  readonly startAgain: string;
  readonly strava: string;
  readonly longTrack: LongTrackTexts;
  readonly farTrack: FarTrackTexts;
  readonly map: MapTexts;
  readonly chart: ChartTexts;
}

/** `uk.result.longTrack` — the decision about a track longer than the activity could cover. */
export interface LongTrackTexts {
  readonly trackLength: string;
  readonly usedLength: string;
  readonly hint: string;
  readonly withheld: string;
  readonly keepTrimmed: string;
  readonly trustTrack: string;
  readonly choosing: string;
  readonly failed: string;
}

/** `uk.result.farTrack` — the confirmation a track far from the activity's start asks for. */
export interface FarTrackTexts {
  readonly distance: string;
  readonly unknownDistance: string;
  readonly hint: string;
  readonly withheld: string;
  readonly confirm: string;
  readonly confirmed: string;
}

/** `uk.units` — what a distance and a pace are written in. */
export interface UnitTexts {
  readonly kilometres: string;
  readonly perKilometre: string;
  readonly kilometresPerHour: string;
  readonly decimalSeparator: string;
}

export interface ResultProps {
  readonly report: RepairReport;
  /**
   * The Original's own file name, which the saved file is named after: somebody who repaired
   * three runs this evening has to be able to tell the three downloads apart.
   */
  readonly originalName: string;
  readonly texts: ResultTexts;
  readonly units: UnitTexts;
  /** `uk.codes` — a warning's sentence, keyed by the code the service returned (AD-18). */
  readonly codes: Readonly<Record<string, string>>;
  readonly onStartAgain: () => void;
  /**
   * Repeats the repair with the fragment confirmed, and answers whether the repeat arrived
   * (Story 5.2). The page owns the two files and the result, so the new answer replaces this one
   * there; what this component does with a `false` is say so and leave the result standing.
   */
  readonly onConfirmFragment: () => Promise<CoverageAnswer>;
  /** The same question answered the other way: the track is the whole route (Story 5.2). */
  readonly onUseWholeRoute: () => Promise<CoverageAnswer>;
  /**
   * Repeats the repair with the drawn line as the track (Story 5.4). Absent, the map offers no
   * drawing: a screen that cannot act on a drawing has no business inviting one.
   */
  readonly onDrawStretch?: (lines: Point[][]) => Promise<CoverageAnswer>;
  /** Which length the athlete chose for an over-long track, or null while nothing is chosen. */
  readonly lengthDecision: TrackLengthMode | null;
  /** Answers the over-long track warning (Story 3.5); the page repeats the repair if it must. */
  readonly onChooseLength: (mode: TrackLengthMode) => Promise<CoverageAnswer>;
}

/** What the saved file is called, as KF-1 names it: `Run_4k_Chabany_fixed.fit`. */
const fixedSuffix = '_fixed.fit';

/**
 * `DiagnosticCodes.TrackIsAFragment` — the first blocking code this screen withholds the file for
 * (AD-22, AD-27). A code and not a sentence, so it is the component's business rather than the
 * dictionary's (AD-18); each blocking code has a gate of its own, because each asks a different
 * question and a code with no question to ask must not hide the file behind a button nobody has.
 */
const fragmentCode = 'TRACK_IS_A_FRAGMENT';

/** `DiagnosticCodes.TrackLongerThanActivity` — the second code with a decision of its own (3.5). */
const longerCode = 'TRACK_LONGER_THAN_ACTIVITY';

/** `DiagnosticCodes.TrackFarFromOriginal` — the third code with a question of its own. */
const farCode = 'TRACK_FAR_FROM_ORIGINAL';

/**
 * The result state of EXPERIENCE.md: the warnings as a callout above the numbers, the three
 * metrics as before → after, the file, and the way back to two empty zones. A repair the service
 * made from a fragment of the route holds the file back until the stretch is confirmed, which is
 * the one question this screen asks (AD-22, AD-27).
 *
 * Every number here is divided or converted in `format.ts` and nowhere else. The contract carries
 * metres and seconds and refuses to carry a pace (AD-14), so the screen computes one; if it did so
 * inline, the pace under the hero card and the pace on Epic 3's chart would be two computations
 * that can disagree about the same run.
 */
export function Result({
  report,
  originalName,
  texts,
  units,
  codes,
  onStartAgain,
  onConfirmFragment,
  onUseWholeRoute,
  onDrawStretch,
  lengthDecision,
  onChooseLength,
}: ResultProps) {
  const { before, after } = report;
  // The record the chart is on (Story 3.4): the one parent of both views holds it, so the map's
  // marker and the chart's cursor can never name different records.
  const [activeIndex, setActiveIndex] = useState<number | null>(null);

  // The file waits while the fragment warning stands (AD-22): somebody who grabbed the wrong track
  // would otherwise walk away with 320 s of their run replaced by a drawn line and no way to tell.
  // The warning is gone from the confirmed answer, so the gate opens without a flag of its own.
  const blockedBy = (code: string) =>
    report.warnings.some((warning) => warning.code === code && warning.severity === 'blocking');
  const fragmentGated = blockedBy(fragmentCode);

  // Every stretch the card names, in the order they are run. A whole route, and a service a version
  // behind that sends no list at all, have none.
  const redrawn = report.redrawnSpans ?? [];
  // An over-long track keeps its warning after the athlete has chosen — trusting the track does not
  // make it plausible (AD-17) — so this gate reads the recorded answer, not the warning's absence.
  const longTrack = blockedBy(longerCode);
  // The far track's confirmation changes nothing about the file — the very same bytes either way —
  // so it asks the service nothing and lives here, forgotten with the screen when the next repair
  // replaces it (AD-3, AD-22).
  const [farConfirmed, setFarConfirmed] = useState(false);
  const farTrack = blockedBy(farCode);
  const gated =
    fragmentGated || (longTrack && lengthDecision === null) || (farTrack && !farConfirmed);

  // The repair keeps the Original's clock, so these seconds are the "before" ones too — which is
  // why they are also the denominator of both paces, and why the time row states the same value
  // on both sides. `movingSeconds` rather than the elapsed span: it is the `total_timer_time` the
  // written file states, so distance ÷ time on this screen really is the pace beside it.
  const seconds = after.movingSeconds;
  const cycling = measureFor(before.sport) === 'speed';
  const recorded = before.recordedDistanceMeters;

  return (
    <div>
      {report.warnings.length > 0 && (
        // Above the numbers, not beside them (EXPERIENCE.md): the one about an over-long track is
        // the difference between a true pace and a flattering one, so it is read first. Of the
        // blocking ones, every one withholds the file until its own question is answered (AD-22).
        <ul aria-label={texts.warnings} className="flex flex-col gap-2">
          {/* One card per severity, with its sentences listed inside: four "До уваги" cards in a
              row said the same two words four times (2026-11-30). The ones that withhold the file
              come first. */}
          {(['blocking', 'info'] as const).map((severity) => (
            <CalloutGroup
              key={severity}
              severity={severity}
              warnings={report.warnings.filter((warning) => warning.severity === severity)}
              texts={texts}
              codes={codes}
            />
          ))}
        </ul>
      )}

      {/* The question itself, under the warning that raised it: which seconds and which metres
          were redrawn, and the one answer only the athlete has. */}
      {fragmentGated && (
        <FragmentGate
          // `?? null` and not a cast: a service a version ahead of this build may send a warning
          // whose span this contract does not know, and the question still has to be asked.
          spans={redrawn}
          texts={texts}
          units={units}
          onConfirm={onConfirmFragment}
          onUseWholeRoute={onUseWholeRoute}
          codes={codes}
        />
      )}

      {/* The same stretch once the question is answered (Story 5.3): the confirmed answer still
          carries `redrawnSpans`, and the screen that offers the file is the one that has to say which
          seconds of the run are a drawn line. */}
      {!fragmentGated && redrawn.length > 0 && (
        <div className="mt-gutter rounded-md border border-border bg-surface p-gutter">
          <RedrawnStretch spans={redrawn} texts={texts} units={units} />
          <p className="mt-gutter text-sm text-text-muted">{texts.keptOwn}</p>
        </div>
      )}

      {farTrack && (
        <FarTrackGate
          meters={report.startToTrackMeters ?? null}
          confirmed={farConfirmed}
          texts={texts}
          units={units}
          onConfirm={() => setFarConfirmed(true)}
        />
      )}

      {longTrack && (
        <LongTrackGate
          track={report.track}
          decision={lengthDecision}
          texts={texts}
          units={units}
          codes={codes}
          onChoose={onChooseLength}
        />
      )}

      {/* The result as a poster (Story 8.8): the scoreboard of before and after between hairlines,
          the one primary action under it, then the evidence in numbered sections — the route, and
          the pace against the heart rate. The numbers come first on every width, so the order in
          the DOM is the reading order and nothing is moved by `order`. */}
      <div className="mt-section">
        <dl className="hero-card grid min-w-0 grid-cols-2 border-y border-border md:grid-cols-4">
          <Delta
            label={texts.distance}
            texts={texts}
            // A watch that recorded no distance has not recorded zero, and the row says which of
            // the two happened rather than printing a nought the athlete would read as measured.
            before={recorded === null ? texts.noDistance : kilometres(recorded, units)}
            after={kilometres(after.distanceMeters, units)}
            changed={recorded !== null}
            repaired
          />
          <Delta
            label={texts.time}
            texts={texts}
            before={duration(seconds)}
            after={duration(seconds)}
          />
          {cycling ? (
            <Delta
              label={texts.speed}
              texts={texts}
              before={
                (recorded === null ? null : averageSpeed(recorded, seconds, units)) ?? texts.noPace
              }
              after={averageSpeed(after.distanceMeters, seconds, units) ?? texts.noPace}
              changed={recorded !== null}
              repaired
            />
          ) : (
            <Delta
              label={texts.pace}
              texts={texts}
              before={(recorded === null ? null : pace(recorded, seconds, units)) ?? texts.noPace}
              after={pace(after.distanceMeters, seconds, units) ?? texts.noPace}
              changed={recorded !== null}
              repaired
            />
          )}
          {/* No strap, no row: a zero or a dash would read as a measurement. The repair keeps the
              Original's own readings, so the two sides are one number. */}
          {after.averageHeartRate !== null && (
            <Delta
              label={texts.heartRate}
              texts={texts}
              before={heartRate(after.averageHeartRate, texts.chart.heartRateUnit)}
              after={heartRate(after.averageHeartRate, texts.chart.heartRateUnit)}
            />
          )}
        </dl>
      </div>

      <div className="mt-gutter flex flex-col items-start gap-4 md:flex-row md:items-center">
        {/* Withheld rather than disabled: a download button that cannot be pressed invites the
            press, and the thing to press is the confirmation above (AD-22). */}
        {!gated && (
          <Download
            fitBase64={report.fitBase64}
            originalName={originalName}
            label={texts.download}
          />
        )}
        <button
          type="button"
          onClick={onStartAgain}
          className="rounded-pill border border-border bg-surface px-6 py-3 text-text-muted transition-colors hover:text-text"
        >
          {texts.startAgain}
        </button>
        {/* EXPERIENCE.md's Result state: the upload is its own epic, and the row says so in its
            own label rather than in a tooltip a touch screen cannot show. Genuinely `disabled`,
            not merely styled so — a control that looks dead and still fires is worse than both. */}
        <button
          type="button"
          disabled
          className="rounded-pill border border-border bg-surface px-6 py-3 text-text-muted disabled:cursor-not-allowed"
        >
          {texts.strava}
        </button>
      </div>

      <SectionHeading number={1} title={texts.sections.route} />
      <RouteMap
        className="mt-gutter min-w-0"
        series={report.series}
        zones={report.zones}
        texts={texts.map}
        activeIndex={activeIndex}
        onDraw={
          onDrawStretch === undefined
            ? undefined
            : async (lines) => {
                const answered = await onDrawStretch(lines);
                // A refusal in the service's own words, like the fragment question; no code is a
                // request that never arrived, and the map has a sentence of its own for that.
                return answered.ok || answered.code === undefined
                  ? { ok: answered.ok }
                  : { ok: false, message: codeText(codes, answered.code).text };
              }
        }
      />

      <SectionHeading number={2} title={cycling ? texts.sections.speed : texts.sections.pace} />
      <TrustChart
        className="mt-gutter min-w-0"
        series={report.series}
        zones={report.zones}
        sport={before.sport}
        texts={texts.chart}
        units={units}
        onActiveIndex={setActiveIndex}
      />
    </div>
  );
}

/**
 * The warnings of one severity in one card: the severity in words and an icon once, then every
 * sentence the dictionary has for the codes. A severity with no warning draws nothing. The code
 * itself is never shown; it travels in `data-code` only where the dictionary lacks a sentence, so a
 * report with a code from the future still reaches whoever reads it (Story 2.7).
 */
function CalloutGroup({
  severity,
  warnings,
  texts,
  codes,
}: {
  readonly severity: RepairWarning['severity'];
  readonly warnings: readonly RepairWarning[];
  readonly texts: ResultTexts;
  readonly codes: Readonly<Record<string, string>>;
}) {
  if (warnings.length === 0) return null;

  const blocking = severity === 'blocking';
  const several = warnings.length > 1;
  return (
    <li
      className={`rounded-md border-l-4 bg-surface p-gutter ${
        blocking ? 'border-l-danger' : 'border-l-estimated'
      }`}
    >
      <p
        className={`type-display flex items-center gap-2 text-sm ${
          blocking ? 'text-danger' : 'text-estimated'
        }`}
      >
        {/* Beside the word, never instead of it: the severity is said in words too. */}
        {blocking ? (
          <TriangleAlert aria-hidden="true" size={16} />
        ) : (
          <Info aria-hidden="true" size={16} />
        )}
        {blocking ? texts.blocking : texts.info}
      </p>
      <ul
        className={`mt-2 flex flex-col gap-2 text-sm text-text ${several ? 'list-disc pl-5' : ''}`}
      >
        {warnings.map((warning) => {
          const said = codeText(codes, warning.code);
          return (
            <li key={warning.code} data-code={said.code ?? undefined}>
              {said.text}
            </li>
          );
        })}
      </ul>
    </li>
  );
}

/**
 * A numbered section of the result (Story 8.8): a hairline, the number in the poster face and the
 * title. The number is decoration; the heading's words are what a screen reader needs.
 */
function SectionHeading({ number, title }: { readonly number: number; readonly title: string }) {
  return (
    <h2 className="mt-section flex items-baseline gap-4 border-t border-border pt-gutter">
      <span aria-hidden="true" className="type-poster text-4xl text-text">
        {String(number).padStart(2, '0')}
      </span>
      <span className="type-poster text-2xl text-text">{title}</span>
    </h2>
  );
}

/**
 * The metric delta of DESIGN.md: «3,91 км → **6,54 км**», the new value in `accent`. Both sides
 * are labelled for a screen reader, because an arrow is a glyph it may or may not read out — and
 * "was 3.91, is 6.54" is the whole sentence this component exists to say.
 */
function Delta({
  label,
  texts,
  before,
  after,
  changed = false,
  repaired = false,
}: {
  readonly label: string;
  readonly texts: ResultTexts;
  readonly before: string;
  readonly after: string;
  /**
   * Whether the repair changed this value, so the old one is struck out. An unchanged figure is
   * not: "was 19:59, now 19:59" with the first struck through would say it had been wrong. Also
   * false where the old side is a sentence ("the watch recorded none"), which is not a value.
   */
  readonly changed?: boolean;
  /**
   * A quantity the repair produces (distance, pace, speed): its new value is the accent, the colour
   * of "repaired", even where the watch recorded nothing to strike through (Story 8.8).
   */
  readonly repaired?: boolean;
}) {
  const struck = changed && before !== after;
  return (
    <div className="border-border p-4 max-md:nth-[n+3]:border-t max-md:even:border-l md:not-first:border-l">
      <dt className="type-label text-text-muted">{label}</dt>
      <dd className="mt-3 flex flex-col items-start gap-1">
        <span
          className={`type-display text-lg tabular-nums ${struck ? 'text-original line-through decoration-2' : 'text-text-muted'}`}
        >
          <span className="sr-only">{`${texts.before}: `}</span>
          {before}
        </span>
        <span
          className={`type-display slant-number inline-block text-2xl whitespace-nowrap tabular-nums sm:text-3xl md:text-5xl ${struck || repaired ? 'text-accent' : 'text-text'}`}
        >
          <span className="sr-only">{`${texts.after}: `}</span>
          {after}
        </span>
      </dd>
    </div>
  );
}

/**
 * The file itself. It is already in memory, base64 beside the report (AD-3), so this decodes it
 * and hands it to the browser — there is nothing server-side to fetch later.
 */
function Download({
  fitBase64,
  originalName,
  label,
}: {
  readonly fitBase64: string;
  readonly originalName: string;
  readonly label: string;
}) {
  function save() {
    const url = URL.createObjectURL(
      new Blob([bytesOf(fitBase64)], { type: 'application/octet-stream' }),
    );
    const link = document.createElement('a');
    link.href = url;
    link.download = fixedNameOf(originalName);
    link.click();

    // Released once the browser has taken the blob, not before: a revoked URL cancels the
    // download in some browsers if it goes while the click is still being handled. Without the
    // revoke the blob would be held until the tab closed.
    setTimeout(() => URL.revokeObjectURL(url), 0);
  }

  return (
    <button
      type="button"
      onClick={save}
      className="type-display slant-action min-h-14 rounded-pill bg-accent px-10 py-4 text-lg text-accent-ink"
    >
      {label}
    </button>
  );
}

/** `Run_4k_Chabany.fit` → `Run_4k_Chabany_fixed.fit`; a name with no extension keeps all of it. */
export function fixedNameOf(originalName: string): string {
  const stem = originalName.replace(/\.[^.\\/]+$/, '');
  return `${stem === '' ? originalName : stem}${fixedSuffix}`;
}

/** The base64 of the contract as the bytes of the file. */
function bytesOf(base64: string): Uint8Array<ArrayBuffer> {
  const binary = atob(base64);
  const bytes = new Uint8Array(binary.length);
  for (let index = 0; index < binary.length; index += 1) bytes[index] = binary.charCodeAt(index);
  return bytes;
}
