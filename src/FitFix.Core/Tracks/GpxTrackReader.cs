using System.Globalization;
using System.Xml.Linq;
using FitFix.Core.Diagnostics;

namespace FitFix.Core.Tracks;

/// <summary>Читає Еталонний трек із GPX — track (trkpt) або route (rtept) (PRD FR-2).</summary>
public static class GpxTrackReader
{
    public static IReadOnlyList<TrackPoint> Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var document = LoadGpx(stream);

        // Ігноруємо namespace: GPX буває 1.0 і 1.1, а експортери додають свої простори.
        var points = document.Descendants()
            .Where(e => e.Name.LocalName is "trkpt" or "rtept")
            .Select(ToTrackPoint)
            .Where(p => p is not null)
            .Select(p => p!)
            .ToArray();

        if (points.Length < 2)
            throw new InvalidTrackFileException(
                DiagnosticCodes.TrackTooFewPoints, "The GPX file carries fewer than 2 positioned points.");

        return points;
    }

    /// <summary>
    /// The points of each <c>trkseg</c> apart, in the order they are written, for a caller that asked
    /// for the segments to be kept (<see cref="TrackSegmentsMode.Separate"/>). A route (<c>rte</c>) is
    /// one segment. A segment with fewer than two positioned points is refused: a drawn stretch of
    /// one point is no stretch, and quietly dropping it would repair fewer stretches than were drawn.
    /// A file with no segment element at all is one segment of whatever points it carries.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<TrackPoint>> ReadSegments(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        var document = LoadGpx(stream);

        var segments = document.Descendants()
            .Where(e => e.Name.LocalName == "trkseg")
            .Select(segment => (IReadOnlyList<TrackPoint>)segment.Elements()
                .Where(e => e.Name.LocalName == "trkpt")
                .Select(ToTrackPoint)
                .Where(p => p is not null)
                .Select(p => p!)
                .ToArray())
            .ToList();

        if (segments.Count == 0)
            segments.Add(Read(Rewind(stream)));

        if (segments.Any(segment => segment.Count < 2))
            throw new InvalidTrackFileException(
                DiagnosticCodes.TrackTooFewPoints, "A segment of the GPX file carries fewer than 2 positioned points.");

        return segments;
    }

    private static Stream Rewind(Stream stream)
    {
        stream.Position = 0;
        return stream;
    }

    /// <summary>Broken XML is a refusal with a code, not an exception without one (AD-18).</summary>
    private static XDocument LoadGpx(Stream stream)
    {
        try
        {
            return XDocument.Load(stream);
        }
        catch (System.Xml.XmlException exception)
        {
            throw new InvalidTrackFileException(
                DiagnosticCodes.TrackFormatUnknown, "The GPX file is not well-formed XML.", exception);
        }
    }

    private static TrackPoint? ToTrackPoint(XElement element)
    {
        var latitude = ParseAttribute(element, "lat");
        var longitude = ParseAttribute(element, "lon");
        if (latitude is null || longitude is null)
            return null;

        var elevation = element.Elements().FirstOrDefault(e => e.Name.LocalName == "ele")?.Value;
        double? altitude = double.TryParse(elevation, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

        return new TrackPoint(new GeoPoint(latitude.Value, longitude.Value), altitude);
    }

    private static double? ParseAttribute(XElement element, string name)
    {
        var raw = element.Attribute(name)?.Value;
        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
    }
}
