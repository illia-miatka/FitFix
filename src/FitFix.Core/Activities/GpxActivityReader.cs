using System.Xml.Linq;
using FitFix.Core.Diagnostics;

namespace FitFix.Core.Activities;

/// <summary>
/// Reads an original from a GPX activity (Story 8.2): every <c>trkpt</c> with a time, its position,
/// elevation and the sensors the usual extensions carry — heart rate (<c>hr</c>), cadence
/// (<c>cad</c>), temperature (<c>atemp</c>), power (<c>power</c>) and speed (<c>speed</c>) — and the
/// sport from the track's <c>type</c>.
/// <para>
/// A GPX has no timer events and no laps, so what a FIT says there is read from the only thing a
/// GPX has: a new <c>trkseg</c> after a gap is where the timer was stopped. It carries no device
/// distance, so the series has none; the repair then takes every metre from the route (FR-5).
/// </para>
/// </summary>
internal static class GpxActivityReader
{
    public static OriginalActivity Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var document = ActivityXml.Load(stream, "GPX");

        var positioned = 0;
        var segments = new List<List<ActivityRecord>>();
        foreach (var segment in document.Descendants().Where(e => e.Name.LocalName == "trkseg"))
        {
            var segmentRecords = new List<ActivityRecord>();
            foreach (var point in segment.Elements().Where(e => e.Name.LocalName == "trkpt"))
            {
                var latitude = ActivityXml.Number(point.Attribute("lat")?.Value);
                var longitude = ActivityXml.Number(point.Attribute("lon")?.Value);
                if (latitude is null || longitude is null)
                    continue;

                positioned++;
                if (ActivityXml.Time(ActivityXml.Child(point, "time")?.Value) is { } timestamp)
                    segmentRecords.Add(ToRecord(point, timestamp, latitude.Value, longitude.Value));
            }

            if (segmentRecords.Count > 0)
                segments.Add(segmentRecords);
        }

        // A route (rte) is a list of places with no time on them: not an activity, and said so.
        positioned += document.Descendants().Count(e => e.Name.LocalName == "rtept");

        if (segments.Count == 0)
            throw positioned == 0
                ? new InvalidActivityFileException(
                    DiagnosticCodes.ActivityHasNoRecords, "The GPX file carries no track points.")
                : new InvalidActivityFileException(
                    DiagnosticCodes.ActivityHasNoTime, "The GPX file's points carry no timestamps, so there is no time to keep.");

        var records = segments.SelectMany(segment => segment).OrderBy(record => record.Timestamp).ToList();

        var pauses = new List<PauseInterval>();
        for (var i = 1; i < segments.Count; i++)
            pauses.Add(new PauseInterval(segments[i - 1].Max(r => r.Timestamp), segments[i].Min(r => r.Timestamp)));

        var trackType = document.Descendants()
            .Where(e => e.Name.LocalName == "trk")
            .Select(track => ActivityXml.Child(track, "type")?.Value)
            .FirstOrDefault(label => label is not null);

        return new OriginalActivity
        {
            Records = records,
            Sport = ActivityXml.Sport(trackType),
            Pauses = pauses
        };
    }

    private static ActivityRecord ToRecord(XElement point, DateTime timestamp, double latitude, double longitude) => new()
    {
        Timestamp = timestamp,
        Latitude = latitude,
        Longitude = longitude,
        Altitude = ActivityXml.Number(ActivityXml.Child(point, "ele")?.Value),
        Speed = ActivityXml.Number(ActivityXml.Descendant(point, "speed")?.Value),
        HeartRate = ActivityXml.Byte(ActivityXml.Descendant(point, "hr")?.Value),
        Cadence = ActivityXml.Byte(ActivityXml.Descendant(point, "cad")?.Value),
        Power = ActivityXml.UShort(ActivityXml.Descendant(point, "power")?.Value),
        Temperature = ActivityXml.SByte(ActivityXml.Descendant(point, "atemp")?.Value)
    };
}
