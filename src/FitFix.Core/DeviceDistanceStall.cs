namespace FitFix.Core;

/// <summary>
/// Finds the stretches where the device's own distance stopped growing although the athlete was
/// not known to have stopped (Story 6.1). A watch whose GPS dies often keeps recording positions
/// that come and go while its distance field stands still, so the distance is the signal that the
/// measuring broke when the positions alone still look like a run — the real 4 km file whose
/// distance stops at 4793.9 m with 6 minutes to go and whose positions go on wandering.
/// <para>
/// Read like <see cref="GpsStallDetector"/>: a run must last <see cref="AlignmentOptions.StallMinimumSeconds"/>,
/// stands for nothing inside a pause (the file says outright the athlete stopped, AD-7), and is not
/// one when a cadence is recorded and none of it is above zero — that is a runner at a light.
/// Growth is judged by <see cref="AlignmentOptions.DeviceDistanceGrowthMeters"/>, the same number
/// the repair uses to decide a zero power was the device's own arithmetic on a dead GPS.
/// </para>
/// </summary>
public static class DeviceDistanceStall
{
    /// <summary>
    /// The runs, in order, as seconds from the start: from the first record at the stuck distance
    /// to the first record that grows again, or to the end of the activity when none does.
    /// </summary>
    public static IReadOnlyList<(double FromSeconds, double ToSeconds)> Runs(
        OriginalActivity original,
        AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(original);
        ArgumentNullException.ThrowIfNull(options);

        // A distance a footpod measured says nothing about the GPS: when it stands still the
        // sensor stopped, and the positions can be pointed at (OriginalActivity.DeclaresSpeedSensor).
        if (original.DeclaresSpeedSensor)
            return [];

        var measured = original.Records
            .Where(record => record.Distance is not null && !original.IsPaused(record.Timestamp))
            .Select(record => (
                Time: original.SecondsFromStart(record),
                Distance: record.Distance!.Value,
                Segment: original.PauseSegment(record.Timestamp),
                record.Cadence))
            .ToArray();

        var runs = new List<(double, double)>();
        var i = 0;
        while (i < measured.Length)
        {
            var j = i;
            var cadencePresent = false;
            var movementEvidence = false;

            while (j + 1 < measured.Length
                   && measured[j + 1].Segment == measured[i].Segment
                   && measured[j + 1].Distance - measured[i].Distance < options.DeviceDistanceGrowthMeters)
            {
                j++;
                if (measured[j].Cadence is { } cadence)
                {
                    cadencePresent = true;
                    if (cadence > 0)
                        movementEvidence = true;
                }
            }

            var span = measured[j].Time - measured[i].Time;
            if (span < options.StallMinimumSeconds || (cadencePresent && !movementEvidence))
            {
                i++;
                continue;
            }

            var reachesTheEnd = j == measured.Length - 1;
            runs.Add((
                measured[i].Time,
                reachesTheEnd ? original.ElapsedSeconds : measured[j + 1].Time));
            i = j + 1;
        }

        return runs;
    }
}
