using FitFix.Core.Diagnostics;

namespace FitFix.Core;

/// <summary>
/// An activity whose impossible positions are gone, together with how many were thrown away.
/// </summary>
public readonly record struct GpsCleaning(OriginalActivity Activity, int DiscardedPositionCount);

/// <summary>
/// Drops physically impossible GPS positions from the Original before anything else reads it
/// (AD-25). A watch that teleports for one second leaves a point thousands of kilometres away:
/// the anchor search already rejects it, but it would still be the Original's first position for
/// the compatibility check (FR-3) and would still reach the preview map and the zones (FR-8, FR-9).
/// </summary>
public static class GpsCleaner
{
    /// <summary>
    /// Returns the activity without its impossible positions. A position is discarded when the
    /// distance from the last valid position is more than
    /// <see cref="AlignmentOptions.MaxSpeedMetersPerSecond"/> could cover in
    /// <c>max(dt, ImpossibleSpeedJudgedOverSeconds)</c>, plus
    /// <see cref="AlignmentOptions.SpeedToleranceMeters"/> for GPS noise. The criterion is
    /// impossibility in time, never distance, so a hundred-kilometre ride across several cities
    /// survives intact (AD-25).
    /// </summary>
    /// <remarks>
    /// Four rules keep the judgement honest, each of them answering a measured failure recorded in
    /// the story's spec. The judging window: a step is weighed over several seconds at least, so
    /// one second of jitter at 1 Hz is never impossible while a sustained impossible speed still
    /// is. The vote: a position with nothing trustworthy behind it is put to the positions that
    /// follow (see <see cref="Vouches"/>). The stale allowance: a reference with unresolved
    /// garbage behind it vouches for at most
    /// <see cref="AlignmentOptions.StaleReferenceVouchesForSeconds"/>, so neither a run of
    /// discards nor a quiet stretch can widen the allowance until a distant fix fits inside it.
    /// And re-seating: when discards run on past <see cref="AlignmentOptions.LeadingAgreementPositions"/>
    /// in a row the reference has been left behind by the activity, so the vote seats a new one and
    /// a burst cannot condemn everything after it.
    /// Discarding a position is not discarding a record: the repaired file must carry every
    /// original timestamp with its sensors (FR-6), so only the coordinates are blanked.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">
    /// A vote with no voters decides nothing and a judging window of zero reverts to the
    /// per-second allowance that was measured to delete real data, so neither is accepted.
    /// </exception>
    public static GpsCleaning Clean(OriginalActivity original, AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.LeadingAgreementPositions, 1);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(options.ImpossibleSpeedJudgedOverSeconds);

        var records = original.Records;
        List<ActivityRecord>? cleaned = null;
        var discarded = 0;

        // Islands go first, judged on the series as the watch wrote it. The vote below judges every
        // position against its neighbours, so a stretch that is a plausible ride in the wrong place
        // answers itself and passes — and, seated as the reference, it would condemn the real
        // positions on its way back. Only the whole series can say which side of a jump is the
        // athlete, and doing it first leaves the vote nothing but real spikes to weigh.
        foreach (var index in IslandIndexes(records, options))
        {
            cleaned ??= [.. records];
            cleaned[index] = cleaned[index] with { Latitude = null, Longitude = null };
            discarded++;
        }

        if (cleaned is not null)
            records = cleaned;

        // The position every next one is judged against, how many positions have been thrown away
        // since it was accepted, and therefore whether it still answers for the series at all.
        var reference = -1;
        var discardsSinceReference = 0;

        // What the votes so far have already proved about one stretch of positions, so that a
        // long run of garbage is walked once rather than once per candidate (SM-3).
        var samePlace = SamePlaceRun.None;

        for (var index = 0; index < records.Count; index++)
        {
            var record = records[index];
            if (record.Position is null)
                continue;

            var stale = discardsSinceReference > 0;

            bool keep;
            if (reference >= 0 && Reaches(records[reference], record, stale, options))
            {
                keep = true;
            }
            else if (reference < 0 || OutOfItsDepth(records[reference], record, discardsSinceReference, options))
            {
                // Either no reference has been seated yet, or the standing one has just refused a
                // position it is in no position to judge. The positions that follow decide.
                keep = Vouches(records, index, options, ref samePlace)
                    ?? (reference < 0 && discardsSinceReference <= options.LeadingAgreementPositions);
            }
            else
            {
                keep = false;
            }

            if (keep)
            {
                reference = index;
                discardsSinceReference = 0;
                continue;
            }

            cleaned ??= [.. records];
            cleaned[index] = cleaned[index] with { Latitude = null, Longitude = null };
            discarded++;
            discardsSinceReference++;
        }

        // An activity with nothing impossible in it is handed back untouched, down to the very
        // instance, so no number pinned on a clean file can move because cleaning ran.
        return cleaned is null
            ? new GpsCleaning(original, 0)
            : new GpsCleaning(original with { Records = cleaned }, discarded);
    }

    /// <summary>
    /// The positions that belong to no plausible route: what is left once the series is split at
    /// every step the athlete could not have made and the chain of stretches that carries the most
    /// positions, each reachable from the one before it, is kept. A watch carried to Lima and back
    /// by a spoofer writes a ride that moves perfectly well there, so no neighbour disowns it, but
    /// both of its ends are jumps no speed covers while the stretches either side of it are one
    /// route; dropping the island is the only reading in which the athlete never left (AD-25).
    /// </summary>
    /// <remarks>
    /// The criterion stays impossibility in time, never distance: stretches are separated only by a
    /// step that is impossible in time <em>and</em> longer than
    /// <see cref="AlignmentOptions.IslandJumpMeters"/>, so a ride across several cities is one
    /// stretch and a few hundred metres of urban drift never is. A series that is one stretch — every ordinary file — is returned untouched. Only
    /// a stretch with the route on both sides of it is condemned; at either end of the series no
    /// side of a jump is provably the athlete (the real 5 km original opens with two stretches that
    /// do not join the route, and its validated repair must not move), so the vote decides there.
    /// A stretch of no more positions than <see cref="AlignmentOptions.LeadingAgreementPositions"/>
    /// is a burst the vote judges to the end, and stays with it. Of two chains the one carrying more positioned records wins, the one thing a wrong choice
    /// would lose; a tie goes to the earlier.
    /// </remarks>
    private static IEnumerable<int> IslandIndexes(IReadOnlyList<ActivityRecord> records, AlignmentOptions options)
    {
        var stretches = new List<(int First, int Last, int Count)>();
        var previous = -1;
        for (var index = 0; index < records.Count; index++)
        {
            if (records[index].Position is null)
                continue;

            if (previous >= 0 && Together(records[previous], records[index], options))
            {
                var open = stretches[^1];
                stretches[^1] = (open.First, index, open.Count + 1);
            }
            else
            {
                stretches.Add((index, index, 1));
            }

            previous = index;
        }

        if (stretches.Count < 2)
            yield break;

        // The best chain ending at each stretch, and the stretch before it in that chain.
        var best = new int[stretches.Count];
        var before = new int[stretches.Count];
        for (var j = 0; j < stretches.Count; j++)
        {
            best[j] = stretches[j].Count;
            before[j] = -1;
            for (var i = 0; i < j; i++)
            {
                if (best[i] + stretches[j].Count > best[j]
                    && Together(records[stretches[i].Last], records[stretches[j].First], options))
                {
                    best[j] = best[i] + stretches[j].Count;
                    before[j] = i;
                }
            }
        }

        var end = 0;
        for (var j = 1; j < stretches.Count; j++)
        {
            if (best[j] > best[end])
                end = j;
        }

        var kept = new bool[stretches.Count];
        var firstKept = end;
        for (var j = end; j >= 0; j = before[j])
        {
            kept[j] = true;
            firstKept = j;
        }

        // Only a stretch the athlete provably came back from is an island: one with the route
        // before it and the route after it. A stretch at either end of the series has no such
        // proof, so it is left to the vote, which keeps a cold start's benefit of the doubt.
        for (var j = firstKept + 1; j < end; j++)
        {
            // A burst the vote can see to the end of is the vote's to judge; an island it cannot,
            // because every position in it answers the next, is condemned here.
            if (kept[j] || stretches[j].Count <= options.LeadingAgreementPositions)
                continue;

            for (var index = stretches[j].First; index <= stretches[j].Last; index++)
            {
                if (records[index].Position is not null)
                    yield return index;
            }
        }
    }

    /// <summary>
    /// Whether a reference that has just refused a position is in no position to judge it, so the
    /// vote may seat a new reference instead. Two ways for that to happen, both of them needing
    /// unresolved garbage behind the reference: more of it in a row than the vote even looks at,
    /// or a span that has outrun what a stale reference may vouch for — five minutes of silence
    /// after a single spike, say, where the clamped allowance would condemn a resumption the
    /// athlete reached at walking pace.
    /// </summary>
    private static bool OutOfItsDepth(
        ActivityRecord reference,
        ActivityRecord record,
        int discardsSinceReference,
        AlignmentOptions options) =>
        discardsSinceReference > options.LeadingAgreementPositions
        || (discardsSinceReference > 0
            && (record.Timestamp - reference.Timestamp).TotalSeconds > options.StaleReferenceVouchesForSeconds);

    /// <summary>
    /// Whether the positions that follow <paramref name="candidate"/> vouch for it as the
    /// reference the rest of the activity is judged against: <c>true</c> when one does,
    /// <c>false</c> when every one of them disowns it, and <c>null</c> when there was nobody to
    /// ask. The next <see cref="AlignmentOptions.LeadingAgreementPositions"/> positions that are
    /// somewhere else are asked, each over one single span from the candidate to itself — exactly
    /// as the forward rule would judge that pair.
    /// </summary>
    /// <remarks>
    /// Each part of this earns its place against a measurement in the spec. One span rather than a
    /// sum of per-step allowances, because summing hands out several times the real allowance and
    /// laundered thirty identical fixes a kilometre away into the reference. Anything within
    /// <see cref="AlignmentOptions.StallRadiusMeters"/> of the candidate is the same place and
    /// casts no vote, so a stale fix that repeats — identically or jittering — cannot vouch for
    /// itself at any burst length. An interval speed cannot judge contributes no allowance and no
    /// vote, because one duplicate timestamp inside the window would otherwise make every follower
    /// vote in favour. And one voter in favour suffices rather than a majority: a fast ride judged
    /// with the running profile is disowned by its own body three seconds out, where the honest
    /// span says 15 m/s, while its one-second neighbour vouches for it — demanding a majority there
    /// would delete the ride the matrix requires untouched.
    /// Nobody to ask is not a verdict, so it is answered at the call site: a first position with
    /// an empty activity behind it keeps its benefit of the doubt, because an activity that never
    /// leaves its starting place is not garbage, while a lone survivor at the end of a long run of
    /// discards does not — it would become the Original's first position and raise the false
    /// <c>TRACK_FAR_FROM_ORIGINAL</c> this story exists to remove. Such a series is cleaned to
    /// nothing, and <see cref="DiagnosticCodes.NoOriginalGps"/> then says so beside
    /// <see cref="DiagnosticCodes.PositionsDiscarded"/>.
    /// </remarks>
    private static bool? Vouches(
        IReadOnlyList<ActivityRecord> records,
        int candidate,
        AlignmentOptions options,
        ref SamePlaceRun samePlace)
    {
        var from = records[candidate];
        var position = from.Position!.Value;

        // The stretch an earlier candidate already walked can be stepped over whole when the
        // triangle inequality proves it is one place for this candidate too, which is what keeps
        // a run of garbage linear instead of quadratic (SM-3). It cannot change a verdict: every
        // position stepped over is one the loop below would have passed by as the same place.
        var start = candidate + 1;
        var through = candidate;
        var reach = 0.0;

        if (samePlace.Through > candidate)
        {
            var apart = Geo.Distance(records[samePlace.Anchor].Position!.Value, position);
            if (apart + samePlace.Reach <= options.StallRadiusMeters)
            {
                start = samePlace.Through + 1;
                through = samePlace.Through;
                reach = apart + samePlace.Reach;
            }
        }

        var voters = 0;
        var verdict = (bool?)null;
        var samePlaceStillRunning = true;

        for (var index = start;
             index < records.Count && voters < options.LeadingAgreementPositions;
             index++)
        {
            var voter = records[index];
            if (voter.Position is null)
                continue;

            var away = Geo.Distance(position, voter.Position.Value);
            if (away <= options.StallRadiusMeters)
            {
                // Still the same place, so it casts no vote — and while nothing else has come
                // between, it extends the stretch a later candidate may step over.
                if (samePlaceStillRunning)
                {
                    through = index;
                    reach = Math.Max(reach, away);
                }

                continue;
            }

            // Anything somewhere else ends that stretch, whether or not it goes on to vote.
            samePlaceStillRunning = false;
            if ((voter.Timestamp - from.Timestamp).TotalSeconds <= 0)
                continue;

            voters++;
            if (Reaches(from, voter, stale: false, options))
            {
                verdict = true;
                break;
            }
        }

        if (through > candidate)
            samePlace = new SamePlaceRun(candidate, through, reach);

        return verdict ?? (voters > 0 ? false : null);
    }

    /// <summary>
    /// What a vote has already proved about one stretch of the series: every positioned record in
    /// <c>(Anchor, Through]</c> lies within <see cref="Reach"/> of the position at
    /// <see cref="Anchor"/>. A later candidate no further than
    /// <c>StallRadiusMeters - Reach</c> from that anchor can therefore step over the whole stretch
    /// without measuring it again: by the triangle inequality every one of those positions is
    /// within the radius of the later candidate too.
    /// </summary>
    private readonly record struct SamePlaceRun(int Anchor, int Through, double Reach)
    {
        public static SamePlaceRun None => new(-1, -1, 0);
    }

    /// <summary>
    /// Whether two positions may belong to one route as far as island detection is concerned: the
    /// athlete could have covered the step, or it is too short to be anything but GPS error
    /// (<see cref="AlignmentOptions.IslandJumpMeters"/>).
    /// </summary>
    private static bool Together(ActivityRecord from, ActivityRecord to, AlignmentOptions options) =>
        Reaches(from, to, stale: false, options)
        || Geo.Distance(from.Position!.Value, to.Position!.Value) <= options.IslandJumpMeters;

    private static bool Reaches(ActivityRecord from, ActivityRecord to, bool stale, AlignmentOptions options) =>
        Geo.Distance(from.Position!.Value, to.Position!.Value)
            <= AllowanceMeters(from, to, stale, options);

    /// <summary>How far the athlete could have travelled between two records, m.</summary>
    private static double AllowanceMeters(
        ActivityRecord from,
        ActivityRecord to,
        bool stale,
        AlignmentOptions options)
    {
        var seconds = (to.Timestamp - from.Timestamp).TotalSeconds;

        // Speed cannot judge an interval that does not move forward: two records of the same
        // second, or a timestamp that goes backwards, are never called impossible.
        if (seconds <= 0)
            return double.PositiveInfinity;

        var vouchFor = stale ? Math.Min(seconds, options.StaleReferenceVouchesForSeconds) : seconds;
        return options.MaxSpeedMetersPerSecond * Math.Max(vouchFor, options.ImpossibleSpeedJudgedOverSeconds)
            + options.SpeedToleranceMeters;
    }
}
