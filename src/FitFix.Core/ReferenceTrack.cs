using FitFix.Core.Diagnostics;

namespace FitFix.Core;

/// <summary>
/// One part of a reference track built from several (Story 7.1): where its first and last points
/// sit in the track's own point list, and the cumulative distance at each. A track of one part has
/// one of these covering all of it.
/// </summary>
public readonly record struct TrackPart(
    int FirstPointIndex,
    int LastPointIndex,
    double StartDistance,
    double EndDistance)
{
    /// <summary>The part's own length, m.</summary>
    public double Length => EndDistance - StartDistance;
}

/// <summary>Позиція вздовж Еталонного треку на заданій кумулятивній дистанції.</summary>
public readonly record struct TrackPosition(GeoPoint Position, double? Altitude);

/// <summary>
/// Еталонний трек: дедуплікована послідовність точок із кумулятивною дистанцією.
/// Часові мітки джерела ігноруються (PRD FR-2) — трек це суто геометрія.
/// </summary>
public sealed class ReferenceTrack
{
    private readonly GeoPoint[] _points;
    private readonly double?[] _altitudes;
    private readonly double[] _cumulative;
    private readonly TrackPart[] _parts;

    // The box of each segment, so a scan over the whole track can rule a segment out without the
    // trigonometry of projecting on it. A point outside a segment's box is at least as far from the
    // segment as it is from the box.
    private readonly double[] _minLatitude;
    private readonly double[] _maxLatitude;
    private readonly double[] _minLongitude;
    private readonly double[] _maxLongitude;

    private ReferenceTrack(GeoPoint[] points, double?[] altitudes, double[] cumulative, TrackPart[] parts)
    {
        _points = points;
        _altitudes = altitudes;
        _cumulative = cumulative;
        _parts = parts;
        HasAltitude = altitudes.Any(altitude => altitude is not null);

        var segments = points.Length - 1;
        _minLatitude = new double[segments];
        _maxLatitude = new double[segments];
        _minLongitude = new double[segments];
        _maxLongitude = new double[segments];
        for (var k = 0; k < segments; k++)
        {
            _minLatitude[k] = Math.Min(points[k].Latitude, points[k + 1].Latitude);
            _maxLatitude[k] = Math.Max(points[k].Latitude, points[k + 1].Latitude);
            _minLongitude[k] = Math.Min(points[k].Longitude, points[k + 1].Longitude);
            _maxLongitude[k] = Math.Max(points[k].Longitude, points[k + 1].Longitude);
        }
    }

    /// <summary>
    /// Whether the track carries an altitude anywhere along it. A different question from
    /// <see cref="StartAltitude"/>, which is the single value the repair's altitude offset is
    /// computed from: a track whose first point lost its elevation still has a profile to show,
    /// and a shell that read the start alone would hide it.
    /// </summary>
    public bool HasAltitude { get; }

    /// <summary>
    /// The parts the track was built from, in the order they are run. One for every track that is a
    /// single line, which is every track a file holds; several only for a fragment drawn as several
    /// stretches, each attached to the activity by its own two ends (Story 7.1, AD-27).
    /// </summary>
    public IReadOnlyList<TrackPart> Parts => _parts;

    public IReadOnlyList<GeoPoint> Points => _points;
    public IReadOnlyList<double> Cumulative => _cumulative;

    /// <summary>Повна довжина треку в метрах.</summary>
    public double Length => _cumulative[^1];

    public int SegmentCount => _points.Length - 1;

    public double? StartAltitude => _altitudes[0];

    /// <summary>
    /// Builds the track, dropping every point closer to the previous one than
    /// <see cref="AlignmentOptions.TrackMinSpacingMeters"/> (watches and route editors often
    /// repeat a coordinate). The spacing is a tuning threshold, so it arrives in
    /// <paramref name="options"/> rather than as a default on this signature (AD-10).
    /// </summary>
    public static ReferenceTrack FromPoints(IEnumerable<TrackPoint> source, AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(options);

        var (points, altitudes) = Deduplicated(source, options);

        // User data, so it carries a code rather than surfacing as an argument error (AD-18).
        // Its own code: the points existed and collapsed into one place, which is not the
        // same problem as a file that carried fewer than two positioned points.
        if (points.Count < 2)
            throw new MalformedArgumentException(
                DiagnosticCodes.TrackWithoutDistinctPoints,
                $"The reference track holds no 2 points more than {options.TrackMinSpacingMeters} m apart ('{nameof(source)}').");

        var cumulative = new double[points.Count];
        for (var i = 1; i < points.Count; i++)
            cumulative[i] = cumulative[i - 1] + Geo.Distance(points[i - 1], points[i]);

        return new ReferenceTrack(
            [.. points],
            [.. altitudes],
            cumulative,
            [new TrackPart(0, points.Count - 1, 0, cumulative[^1])]);
    }

    /// <summary>
    /// A fragment drawn as several stretches (Story 7.1): one part per stretch, in the order they are
    /// run, each de-duplicated on its own. The parts are laid end to end with nothing between them —
    /// the connecting edge is no metres at all — so the track's cumulative distance counts what each
    /// part holds and never the gap between two of them, which belongs to the watch.
    /// </summary>
    /// <exception cref="MalformedArgumentException">
    /// A part holds fewer than two distinct points (<see cref="DiagnosticCodes.TrackWithoutDistinctPoints"/>).
    /// </exception>
    public static ReferenceTrack FromParts(IEnumerable<IEnumerable<TrackPoint>> sources, AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(sources);
        ArgumentNullException.ThrowIfNull(options);

        var points = new List<GeoPoint>();
        var altitudes = new List<double?>();
        var cumulative = new List<double>();
        var parts = new List<TrackPart>();

        foreach (var source in sources)
        {
            var (partPoints, partAltitudes) = Deduplicated(source, options);
            if (partPoints.Count < 2)
                throw new MalformedArgumentException(
                    DiagnosticCodes.TrackWithoutDistinctPoints,
                    $"Part {parts.Count + 1} of the reference track holds no 2 points more than {options.TrackMinSpacingMeters} m apart ('{nameof(sources)}').");

            var first = points.Count;
            var start = cumulative.Count == 0 ? 0 : cumulative[^1];
            for (var i = 0; i < partPoints.Count; i++)
            {
                // The edge into a part's first point is nothing: the parts only touch in the list.
                cumulative.Add(i == 0 ? start : cumulative[^1] + Geo.Distance(partPoints[i - 1], partPoints[i]));
                points.Add(partPoints[i]);
                altitudes.Add(partAltitudes[i]);
            }

            parts.Add(new TrackPart(first, points.Count - 1, start, cumulative[^1]));
        }

        if (parts.Count == 0)
            throw new MalformedArgumentException(
                DiagnosticCodes.TrackWithoutDistinctPoints,
                $"The reference track holds no parts ('{nameof(sources)}').");

        return new ReferenceTrack([.. points], [.. altitudes], [.. cumulative], [.. parts]);
    }

    private static (List<GeoPoint> Points, List<double?> Altitudes) Deduplicated(
        IEnumerable<TrackPoint> source,
        AlignmentOptions options)
    {
        var points = new List<GeoPoint>();
        var altitudes = new List<double?>();

        foreach (var point in source)
        {
            if (points.Count > 0 && Geo.Distance(point.Position, points[^1]) <= options.TrackMinSpacingMeters)
                continue;
            points.Add(point.Position);
            altitudes.Add(point.Altitude);
        }

        return (points, altitudes);
    }

    /// <summary>Позиція на треку за кумулятивною дистанцією (лінійна інтерполяція вздовж сегмента).</summary>
    public TrackPosition At(double distance)
    {
        var clamped = Math.Clamp(distance, 0, Length);
        var segment = FindSegment(clamped);
        var segmentLength = _cumulative[segment + 1] - _cumulative[segment];
        var u = segmentLength > 0 ? (clamped - _cumulative[segment]) / segmentLength : 0;

        var a = _points[segment];
        var b = _points[segment + 1];
        var position = new GeoPoint(
            a.Latitude + u * (b.Latitude - a.Latitude),
            a.Longitude + u * (b.Longitude - a.Longitude));

        double? altitude = _altitudes[segment] is { } altA && _altitudes[segment + 1] is { } altB
            ? altA + u * (altB - altA)
            : _altitudes[segment];

        return new TrackPosition(position, altitude);
    }

    /// <summary>
    /// The closest point of the track to <paramref name="point"/> among the segments
    /// [<paramref name="fromSegment"/>, <paramref name="toSegment"/>]. The anchor search no longer
    /// uses a window (see <see cref="Visits"/>); this is the plain nearest-point query.
    /// </summary>
    public TrackProjection Project(GeoPoint point, int fromSegment, int toSegment)
    {
        var start = Math.Max(0, fromSegment);
        var end = Math.Min(toSegment, SegmentCount - 1);

        var best = new TrackProjection(double.MaxValue, 0, start);
        for (var k = start; k <= end; k++)
        {
            var (deviation, t) = Geo.ProjectOnSegment(point, _points[k], _points[k + 1]);
            if (deviation >= best.Deviation)
                continue;
            var segmentLength = _cumulative[k + 1] - _cumulative[k];
            best = new TrackProjection(deviation, _cumulative[k] + t * segmentLength, k);
        }

        return best;
    }

    /// <summary>
    /// Every place on the track within <paramref name="toleranceMeters"/> of
    /// <paramref name="point"/>, one per visit: the closest projection of each run of consecutive
    /// segments that stay inside the tolerance. No window and no order — which of the places the
    /// athlete was at is for the chain to settle, because a route that doubles back or crosses
    /// itself passes the same spot more than once and one position cannot tell the passes apart.
    /// </summary>
    public IReadOnlyList<TrackProjection> Visits(GeoPoint point, double toleranceMeters)
    {
        var visits = new List<TrackProjection>();
        var cosLatitude = Math.Cos(point.Latitude * Math.PI / 180.0);

        TrackProjection? best = null;
        var lastInside = -2;

        for (var k = 0; k < SegmentCount; k++)
        {
            if (BoxDistance(point, cosLatitude, k) > toleranceMeters)
                continue;

            var (deviation, t) = Geo.ProjectOnSegment(point, _points[k], _points[k + 1]);
            if (deviation > toleranceMeters)
                continue;

            // A gap in the segments is a gap in the visit: the run ended and a new one begins.
            if (k != lastInside + 1 && best is { } finished)
            {
                visits.Add(finished);
                best = null;
            }

            lastInside = k;
            if (best is null || deviation < best.Value.Deviation)
                best = new TrackProjection(deviation, _cumulative[k] + t * (_cumulative[k + 1] - _cumulative[k]), k);
        }

        if (best is { } last)
            visits.Add(last);

        return visits;
    }

    /// <summary>
    /// The smallest distance from any of <paramref name="points"/> to the track, m — how near the
    /// activity ever came to the route (FR-3). Asked only when nothing attached, so it is the
    /// refusal and the warning that decide on it. Each point rules out the segments that cannot
    /// beat the best found so far, so a track the activity does come near costs little.
    /// </summary>
    public double ClosestApproach(IEnumerable<GeoPoint> points)
    {
        var best = double.MaxValue;

        foreach (var point in points)
        {
            var cosLatitude = Math.Cos(point.Latitude * Math.PI / 180.0);
            for (var k = 0; k < SegmentCount; k++)
            {
                if (BoxDistance(point, cosLatitude, k) >= best)
                    continue;

                var (deviation, _) = Geo.ProjectOnSegment(point, _points[k], _points[k + 1]);
                best = Math.Min(best, deviation);
            }
        }

        return best;
    }

    /// <summary>
    /// A lower bound on how far <paramref name="point"/> is from segment <paramref name="k"/>, m:
    /// the distance to its box, shaved a little so the planar approximation the projection uses
    /// (the cosine at the segment's own start) can never make the bound exceed the truth.
    /// </summary>
    private double BoxDistance(GeoPoint point, double cosLatitude, int k)
    {
        var north = Math.Max(Math.Max(_minLatitude[k] - point.Latitude, point.Latitude - _maxLatitude[k]), 0.0);
        var east = Math.Max(Math.Max(_minLongitude[k] - point.Longitude, point.Longitude - _maxLongitude[k]), 0.0);

        var dy = north * Geo.MetersPerDegreeLatitude;
        var dx = east * Geo.MetersPerDegreeLatitude * cosLatitude;
        return Math.Sqrt(dx * dx + dy * dy) * 0.99;
    }

    /// <summary>
    /// The smallest distance from a point to the whole track, m — how far off the route a single
    /// position is, with no window and no monotonicity. The anchor search judges compatibility
    /// against the closest it ever came to attaching instead (FR-3, AD-27), by
    /// <see cref="ClosestApproach"/>, and asks this only when it has no position to judge: the
    /// Original's own first position is what can still be measured against a track then.
    /// </summary>
    public double MinDeviationToWholeTrack(GeoPoint point) => Project(point, 0, SegmentCount - 1).Deviation;

    private int FindSegment(double distance)
    {
        var index = Array.BinarySearch(_cumulative, distance);
        if (index < 0)
            index = ~index - 1;
        return Math.Clamp(index, 0, SegmentCount - 1);
    }
}

/// <summary>Результат проєкції: відхилення в метрах, дистанція вздовж треку, індекс сегмента.</summary>
public readonly record struct TrackProjection(double Deviation, double TrackDistance, int SegmentIndex);
