using System.Xml.Linq;
using FitFix.Core.Diagnostics;

namespace FitFix.Core.Activities;

/// <summary>
/// Reads an original from a TCX activity (Story 8.2): every <c>Trackpoint</c> with a time, its
/// position, altitude, the device's own distance (<c>DistanceMeters</c>) and the sensors —
/// heart rate, cadence, and the activity extension's speed, run cadence and watts — and the sport
/// from the <c>Activity</c>.
/// <para>
/// A TCX does say where the laps were (<c>Lap</c> with its start; the lap ends at its last point),
/// and a new <c>Track</c> inside one lap is how a watch writes a stopped timer, so the pauses are
/// read from there and from nowhere else. The device distance is kept: it is the number the athlete
/// already saw, and the repair's stall detection reads it as it does a FIT's.
/// </para>
/// </summary>
internal static class TcxActivityReader
{
    public static OriginalActivity Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var document = ActivityXml.Load(stream, "TCX");

        var anyPoint = false;
        var records = new List<ActivityRecord>();
        var laps = new List<LapInterval>();
        var pauses = new List<PauseInterval>();

        foreach (var lap in document.Descendants().Where(e => e.Name.LocalName == "Lap"))
        {
            var lapRecords = new List<ActivityRecord>();
            DateTime? previousTrackEnd = null;

            foreach (var track in lap.Elements().Where(e => e.Name.LocalName == "Track"))
            {
                var trackRecords = new List<ActivityRecord>();
                foreach (var point in track.Elements().Where(e => e.Name.LocalName == "Trackpoint"))
                {
                    anyPoint = true;
                    if (ActivityXml.Time(ActivityXml.Child(point, "Time")?.Value) is { } timestamp)
                        trackRecords.Add(ToRecord(point, timestamp));
                }

                if (trackRecords.Count == 0)
                    continue;

                var trackStart = trackRecords.Min(r => r.Timestamp);
                if (previousTrackEnd is { } stoppedAt)
                    pauses.Add(new PauseInterval(stoppedAt, trackStart));
                previousTrackEnd = trackRecords.Max(r => r.Timestamp);

                lapRecords.AddRange(trackRecords);
            }

            if (lapRecords.Count == 0)
                continue;

            var end = lapRecords.Max(r => r.Timestamp);
            var start = ActivityXml.Time(lap.Attribute("StartTime")?.Value) ?? end;
            laps.Add(new LapInterval(start, end));
            records.AddRange(lapRecords);
        }

        // Courses and exports with no Lap element: the trackpoints anywhere are still the activity.
        if (records.Count == 0 && !anyPoint)
        {
            foreach (var point in document.Descendants().Where(e => e.Name.LocalName == "Trackpoint"))
            {
                anyPoint = true;
                if (ActivityXml.Time(ActivityXml.Child(point, "Time")?.Value) is { } timestamp)
                    records.Add(ToRecord(point, timestamp));
            }
        }

        if (records.Count == 0)
            throw anyPoint
                ? new InvalidActivityFileException(
                    DiagnosticCodes.ActivityHasNoTime, "The TCX file's points carry no timestamps, so there is no time to keep.")
                : new InvalidActivityFileException(
                    DiagnosticCodes.ActivityHasNoRecords, "The TCX file carries no trackpoints.");

        records.Sort((a, b) => a.Timestamp.CompareTo(b.Timestamp));

        var sport = document.Descendants()
            .Where(e => e.Name.LocalName == "Activity")
            .Select(activity => activity.Attribute("Sport")?.Value)
            .FirstOrDefault(label => label is not null);

        return new OriginalActivity
        {
            Records = records,
            Sport = ActivityXml.Sport(sport),
            Pauses = pauses,
            Laps = laps
        };
    }

    private static ActivityRecord ToRecord(XElement point, DateTime timestamp)
    {
        var position = ActivityXml.Child(point, "Position");

        return new ActivityRecord
        {
            Timestamp = timestamp,
            Latitude = position is null ? null : ActivityXml.Number(ActivityXml.Child(position, "LatitudeDegrees")?.Value),
            Longitude = position is null ? null : ActivityXml.Number(ActivityXml.Child(position, "LongitudeDegrees")?.Value),
            Altitude = ActivityXml.Number(ActivityXml.Child(point, "AltitudeMeters")?.Value),
            Distance = ActivityXml.Number(ActivityXml.Child(point, "DistanceMeters")?.Value),
            Speed = ActivityXml.Number(ActivityXml.Descendant(point, "Speed")?.Value),
            HeartRate = ActivityXml.Byte(ActivityXml.Descendant(point, "Value")?.Value),
            Cadence = ActivityXml.Byte(
                (ActivityXml.Descendant(point, "RunCadence") ?? ActivityXml.Child(point, "Cadence"))?.Value),
            Power = ActivityXml.UShort(ActivityXml.Descendant(point, "Watts")?.Value)
        };
    }
}
