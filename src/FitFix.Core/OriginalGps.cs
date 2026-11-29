namespace FitFix.Core;

/// <summary>What kind of stretch the Original's own GPS did not speak for (Story 6.1).</summary>
public enum GpsBreakKind
{
    /// <summary>The position stopped changing while the athlete kept moving (<see cref="GpsStallDetector"/>).</summary>
    Froze,

    /// <summary>The watch wrote no position for longer than <see cref="AlignmentOptions.EstimatedZoneGapSeconds"/>.</summary>
    NoPositions
}

/// <summary>
/// One stretch of the activity that the Original's own positions cannot vouch for, in seconds from
/// its start. <see cref="FromSeconds"/> is the last trusted position before the break — the place a
/// drawn line would start from — or 0 when there is none; <see cref="ToSeconds"/> is the first
/// trusted position after it, or the end of the activity when the GPS never returned.
/// </summary>
public readonly record struct GpsBreak(GpsBreakKind Kind, double FromSeconds, double ToSeconds);

/// <summary>
/// What the core says about the Original's own GPS, once (AD-15, AD-16): the series cleaning
/// produced, the positions of it that can be trusted, and where they stop.
/// </summary>
/// <param name="Cleaned">The Original after cleaning (AD-25), the series the repair would read.</param>
/// <param name="DiscardedPositionCount">How many positions cleaning threw away as impossible.</param>
/// <param name="TrustedPositions">
/// One entry per record, index for index (AD-5): the cleaned position, or null where there is none
/// or where the stall detector condemns it — a frozen watch repeats a place it left long ago, and
/// showing it as held would draw the athlete standing still where they ran.
/// </param>
/// <param name="Breaks">The stretches those positions do not cover, in the order they occur.</param>
public sealed record OriginalGpsReading(
    OriginalActivity Cleaned,
    int DiscardedPositionCount,
    IReadOnlyList<GeoPoint?> TrustedPositions,
    IReadOnlyList<GpsBreak> Breaks);

/// <summary>
/// Reads where an Original's own GPS held and where it broke (Story 6.1). It runs the repair's own
/// sequence — impossible pauses struck out, positions cleaned, the stall found on the series as
/// recorded — so a dropzone and a result screen cannot describe one file two ways (AD-15).
/// </summary>
public static class OriginalGps
{
    public static OriginalGpsReading Read(OriginalActivity original, AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(options);

        var believable = original.WithoutImpossiblePauses();
        var (cleaned, discarded) = GpsCleaner.Clean(believable, options);

        // The detector reads the series as it arrived: blanking a burst first would bridge its
        // window and invent a stall that never happened (AD-25).
        var stallAt = GpsStallDetector.Detect(believable, options);

        // Two kinds of evidence that the measuring broke while the positions still look like a run:
        // the position that stopped changing, and the device's own distance that stopped growing.
        // Both condemn the positions inside them.
        var frozen = new List<(double From, double To)>(DeviceDistanceStall.Runs(believable, options));
        if (stallAt is { } stallStart)
            frozen.Add((stallStart, cleaned.ElapsedSeconds));

        var trusted = new GeoPoint?[cleaned.Records.Count];
        var trustedTimes = new List<double>();
        for (var i = 0; i < trusted.Length; i++)
        {
            var record = cleaned.Records[i];
            if (record.Position is not { } position)
                continue;

            var seconds = cleaned.SecondsFromStart(record);
            // A span that runs to the end of the activity covers the last record too.
            if (frozen.Any(span => seconds >= span.From
                                   && (seconds < span.To || span.To >= cleaned.ElapsedSeconds)))
                continue;

            trusted[i] = position;
            trustedTimes.Add(seconds);
        }

        return new OriginalGpsReading(cleaned, discarded, trusted, FindBreaks(cleaned, trustedTimes, frozen, options));
    }

    /// <summary>
    /// The gaps between trusted positions, measured in moving time so a pause is not one. A gap that
    /// overlaps a frozen span is a <see cref="GpsBreakKind.Froze"/> break and any other a
    /// <see cref="GpsBreakKind.NoPositions"/> one. An activity with no position anywhere has no
    /// break: there was no GPS to break, which is a different thing to say (<c>NO_ORIGINAL_GPS</c>).
    /// </summary>
    private static List<GpsBreak> FindBreaks(
        OriginalActivity cleaned,
        List<double> trustedTimes,
        List<(double From, double To)> frozen,
        AlignmentOptions options)
    {
        var breaks = new List<GpsBreak>();
        if (!cleaned.HasPosition)
            return breaks;

        double MovingGap(double from, double to) =>
            cleaned.MovingSecondsFromStart(to) - cleaned.MovingSecondsFromStart(from);

        void Consider(double from, double to)
        {
            if (MovingGap(from, to) <= options.EstimatedZoneGapSeconds)
                return;

            var kind = frozen.Any(span => span.From <= to && from <= span.To)
                ? GpsBreakKind.Froze
                : GpsBreakKind.NoPositions;
            breaks.Add(new GpsBreak(kind, from, to));
        }

        var previous = 0.0;
        foreach (var time in trustedTimes)
        {
            Consider(previous, time);
            previous = time;
        }

        Consider(previous, cleaned.ElapsedSeconds);
        return breaks;
    }
}
