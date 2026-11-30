using System.Globalization;
using System.Text;

namespace FitFix.Core.Tests.Fixtures;

/// <summary>
/// Writes an <see cref="OriginalActivity"/> the way the GPX and TCX exporters of watches and
/// platforms write one (Story 8.2): no record inside a pause, a new <c>trkseg</c> or <c>Track</c>
/// after it, and the sensors in the usual extensions. The point of the export is to ask the
/// readers the question the story asks — does the same run, handed over in another format, repair
/// the same way? — so it writes what an exporter writes, not what the reader happens to accept.
/// </summary>
internal static class ActivityExport
{
    /// <summary>The records an exporter would have written: none while the timer was stopped.</summary>
    public static IReadOnlyList<ActivityRecord> Exported(OriginalActivity activity) =>
        [.. activity.Records.Where(record => !activity.Pauses.Any(p => record.Timestamp > p.Start && record.Timestamp < p.End))];

    /// <summary>The same activity as the XML readers will see it: only what an export carries.</summary>
    public static OriginalActivity AsExported(OriginalActivity activity, bool withDistance) =>
        activity with
        {
            Records = [.. Exported(activity).Select(r => withDistance ? r : r with { Distance = null, Speed = null })]
        };

    public static string ToGpx(OriginalActivity activity, string sportLabel = "running")
    {
        var builder = new StringBuilder();
        builder.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        builder.AppendLine(
            """<gpx version="1.1" creator="test" xmlns="http://www.topografix.com/GPX/1/1" xmlns:gpxtpx="http://www.garmin.com/xmlschemas/TrackPointExtension/v1">""");
        builder.AppendLine($"<trk><type>{sportLabel}</type><trkseg>");

        var records = Exported(activity);
        for (var i = 0; i < records.Count; i++)
        {
            if (i > 0 && activity.Pauses.Any(p => p.Start >= records[i - 1].Timestamp && p.End <= records[i].Timestamp))
                builder.AppendLine("</trkseg><trkseg>");

            var record = records[i];
            if (record.Latitude is not { } latitude || record.Longitude is not { } longitude)
                continue;

            builder.Append(Format($"""<trkpt lat="{latitude:F7}" lon="{longitude:F7}">"""));
            if (record.Altitude is { } altitude)
                builder.Append(Format($"<ele>{altitude:F1}</ele>"));
            builder.Append($"<time>{Time(record.Timestamp)}</time>");
            builder.Append("<extensions><gpxtpx:TrackPointExtension>");
            if (record.HeartRate is { } heart)
                builder.Append($"<gpxtpx:hr>{heart}</gpxtpx:hr>");
            if (record.Cadence is { } cadence)
                builder.Append($"<gpxtpx:cad>{cadence}</gpxtpx:cad>");
            if (record.Temperature is { } temperature)
                builder.Append($"<gpxtpx:atemp>{temperature}</gpxtpx:atemp>");
            builder.Append("</gpxtpx:TrackPointExtension></extensions>");
            builder.AppendLine("</trkpt>");
        }

        builder.AppendLine("</trkseg></trk></gpx>");
        return builder.ToString();
    }

    public static string ToTcx(OriginalActivity activity, string sportLabel = "Running")
    {
        var builder = new StringBuilder();
        builder.AppendLine("""<?xml version="1.0" encoding="UTF-8"?>""");
        builder.AppendLine(
            """<TrainingCenterDatabase xmlns="http://www.garmin.com/xmlschemas/TrainingCenterDatabase/v2" xmlns:ns3="http://www.garmin.com/xmlschemas/ActivityExtension/v2">""");
        builder.AppendLine($"""<Activities><Activity Sport="{sportLabel}">""");

        var records = Exported(activity);
        foreach (var (from, to) in LapSpans(activity, records))
        {
            var inLap = records.Where(r => r.Timestamp >= from && r.Timestamp <= to).ToList();
            if (inLap.Count == 0)
                continue;

            builder.AppendLine($"""<Lap StartTime="{Time(from)}"><Track>""");
            for (var i = 0; i < inLap.Count; i++)
            {
                if (i > 0 && activity.Pauses.Any(p => p.Start >= inLap[i - 1].Timestamp && p.End <= inLap[i].Timestamp))
                    builder.AppendLine("</Track><Track>");

                var record = inLap[i];
                builder.Append($"<Trackpoint><Time>{Time(record.Timestamp)}</Time>");
                if (record.Latitude is { } latitude && record.Longitude is { } longitude)
                    builder.Append(Format(
                        $"<Position><LatitudeDegrees>{latitude:F7}</LatitudeDegrees><LongitudeDegrees>{longitude:F7}</LongitudeDegrees></Position>"));
                if (record.Altitude is { } altitude)
                    builder.Append(Format($"<AltitudeMeters>{altitude:F1}</AltitudeMeters>"));
                if (record.Distance is { } distance)
                    builder.Append(Format($"<DistanceMeters>{distance:F2}</DistanceMeters>"));
                if (record.HeartRate is { } heart)
                    builder.Append($"<HeartRateBpm><Value>{heart}</Value></HeartRateBpm>");
                builder.Append("<Extensions><ns3:TPX>");
                if (record.Speed is { } speed)
                    builder.Append(Format($"<ns3:Speed>{speed:F3}</ns3:Speed>"));
                if (record.Cadence is { } cadence)
                    builder.Append($"<ns3:RunCadence>{cadence}</ns3:RunCadence>");
                if (record.Power is { } power)
                    builder.Append($"<ns3:Watts>{power}</ns3:Watts>");
                builder.Append("</ns3:TPX></Extensions></Trackpoint>");
                builder.AppendLine();
            }

            builder.AppendLine("</Track></Lap>");
        }

        builder.AppendLine("</Activity></Activities></TrainingCenterDatabase>");
        return builder.ToString();
    }

    /// <summary>The spans a TCX writes as laps: the original's own, or one lap over everything.</summary>
    private static IEnumerable<(DateTime From, DateTime To)> LapSpans(OriginalActivity activity, IReadOnlyList<ActivityRecord> records)
    {
        if (activity.Laps.Count == 0)
        {
            yield return (records[0].Timestamp, records[^1].Timestamp);
            yield break;
        }

        // A record on a boundary belongs to the lap that ends there, as it does in a FIT.
        DateTime? previousEnd = null;
        foreach (var lap in activity.Laps)
        {
            var from = previousEnd is { } end ? end.AddTicks(1) : lap.Start;
            yield return (from, lap.End);
            previousEnd = lap.End;
        }
    }

    private static string Time(DateTime timestamp) =>
        timestamp.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture);

    private static string Format(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
