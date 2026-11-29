namespace FitFix.Core;

/// <summary>A stretch of the activity, in seconds from its start, whose positions cannot be believed.</summary>
public readonly record struct FrozenSpan(double FromSeconds, double ToSeconds);

/// <summary>
/// Where the Original's own measuring froze, said once for everything that reads it (AD-15, AD-28):
/// the repair's anchor search, the fragment's attachment and the inspection's map. Two kinds of
/// evidence count — the position that stopped changing while the athlete moved
/// (<see cref="GpsStallDetector"/>), and the device's own distance that stopped growing
/// (<see cref="DeviceDistanceStall"/>), which is what the real 5 km file shows while its positions
/// go on wandering. A position inside either is not evidence of where the athlete was.
/// </summary>
public static class GpsFreezes
{
    /// <summary>
    /// The frozen spans of <paramref name="asRecorded"/> in order of where they begin, read from the
    /// series as it arrived: blanking a burst first would bridge the window and invent a stall that
    /// never happened (AD-25). The position stall runs to the end of the activity.
    /// </summary>
    public static IReadOnlyList<FrozenSpan> Find(OriginalActivity asRecorded, AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(asRecorded);
        ArgumentNullException.ThrowIfNull(options);

        var spans = DeviceDistanceStall
            .Runs(asRecorded, options)
            .Select(run => new FrozenSpan(run.FromSeconds, run.ToSeconds))
            .ToList();

        if (GpsStallDetector.Detect(asRecorded, options) is { } stall)
            spans.Add(new FrozenSpan(stall, asRecorded.ElapsedSeconds));

        return [.. spans.OrderBy(span => span.FromSeconds)];
    }

    /// <summary>
    /// Whether a record at <paramref name="seconds"/> lies inside one of <paramref name="spans"/>. A
    /// span that runs to the end of the activity covers its last record too.
    /// </summary>
    public static bool Covers(IReadOnlyList<FrozenSpan> spans, double seconds, double elapsedSeconds) =>
        spans.Any(span => seconds >= span.FromSeconds
                          && (seconds < span.ToSeconds || span.ToSeconds >= elapsedSeconds));
}
