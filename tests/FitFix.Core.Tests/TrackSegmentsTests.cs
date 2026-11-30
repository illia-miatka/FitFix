using System.Globalization;
using System.Text;
using FitFix.Core.Diagnostics;
using FitFix.Core.Tests.Fixtures;
using FitFix.Core.Tracks;

namespace FitFix.Core.Tests;

/// <summary>
/// Story 7.2: a GPX's segments are kept apart as the stretches of a fragment only when the caller
/// says so, because a whole route exported from a watch has a segment for every pause.
/// </summary>
public class TrackSegmentsTests
{
    private static readonly AlignmentOptions Options = SyntheticRun.Options;

    private static TrackPoint[] Line(double eastFrom, double eastTo) =>
        [.. Enumerable.Range(0, (int)((eastTo - eastFrom) / 5) + 1)
            .Select(i => new TrackPoint(SyntheticRun.Offset(eastFrom + i * 5.0, 0), null))];

    private static Stream Gpx(string body) =>
        new MemoryStream(Encoding.UTF8.GetBytes(
            $"""<?xml version="1.0"?><gpx version="1.1" creator="t" xmlns="http://www.topografix.com/GPX/1/1">{body}</gpx>"""));

    private static string Segment(IEnumerable<TrackPoint> points) =>
        "<trkseg>" + string.Concat(points.Select(p => string.Format(
            CultureInfo.InvariantCulture, """<trkpt lat="{0:F7}" lon="{1:F7}"/>""", p.Position.Latitude, p.Position.Longitude)))
        + "</trkseg>";

    private static Stream TwoSegments() =>
        Gpx("<trk>" + Segment(Line(0, 500)) + Segment(Line(2_000, 2_300)) + "</trk>");

    [Fact]
    public void Each_trkseg_is_a_part_when_the_caller_asks_for_them_apart()
    {
        var track = TrackReader.ReadReferenceTrack(TwoSegments(), Options, TrackSegmentsMode.Separate, out var format);

        Assert.Equal(TrackFormat.Gpx, format);
        Assert.Equal(2, track.Parts.Count);
        Assert.Equal(500, track.Parts[0].Length, 1.0);
        Assert.Equal(300, track.Parts[1].Length, 1.0);
    }

    [Fact]
    public void Joined_is_one_line_whatever_the_segments_the_way_every_track_was_read()
    {
        var joined = TrackReader.ReadReferenceTrack(TwoSegments(), Options, TrackSegmentsMode.Joined, out _);
        var legacy = TrackReader.ReadReferenceTrack(TwoSegments(), Options);

        Assert.Single(joined.Parts);
        Assert.Equal(legacy.Length, joined.Length);
        Assert.Equal(legacy.Points, joined.Points);
    }

    [Fact]
    public void One_segment_and_a_route_are_one_part_even_when_asked_apart()
    {
        var oneSegment = TrackReader.ReadReferenceTrack(
            Gpx("<trk>" + Segment(Line(0, 500)) + "</trk>"), Options, TrackSegmentsMode.Separate, out _);
        var route = TrackReader.ReadReferenceTrack(
            Gpx("<rte>" + string.Concat(Line(0, 500).Select(p => string.Format(
                CultureInfo.InvariantCulture, """<rtept lat="{0:F7}" lon="{1:F7}"/>""", p.Position.Latitude, p.Position.Longitude))) + "</rte>"),
            Options, TrackSegmentsMode.Separate, out _);

        Assert.Single(oneSegment.Parts);
        Assert.Single(route.Parts);
        Assert.Equal(500, route.Length, 1.0);
    }

    [Fact]
    public void A_segment_of_one_point_is_refused_when_they_are_kept_apart()
    {
        var thin = Gpx("<trk>" + Segment(Line(0, 500)) + Segment(Line(2_000, 2_000)) + "</trk>");

        var refusal = Assert.Throws<InvalidTrackFileException>(
            () => TrackReader.ReadReferenceTrack(thin, Options, TrackSegmentsMode.Separate, out _));

        Assert.Equal(DiagnosticCodes.TrackTooFewPoints, refusal.Code);
    }

    [Fact]
    public void A_track_that_is_not_a_gpx_is_one_part_whatever_the_mode()
    {
        var points = Line(0, 500);
        var fit = SyntheticFitBuilder.WriteTrack(points, SyntheticRun.StartTime);

        var track = TrackReader.ReadReferenceTrack(new MemoryStream(fit), Options, TrackSegmentsMode.Separate, out var format);

        Assert.Equal(TrackFormat.Fit, format);
        Assert.Single(track.Parts);
    }

    [Fact]
    public void The_pipeline_repairs_several_stretches_from_one_gpx_when_asked()
    {
        var run = SyntheticRun.Create(withGpsFailure: false).WithoutFixesBetween(500, 700).WithoutFixesBetween(1_200, 1_400);
        var parts = run.TrackPartPoints((1_500, 2_100), (3_600, 4_200));
        var gpx = Gpx("<trk>" + Segment(parts[0]) + Segment(parts[1]) + "</trk>");
        var original = new MemoryStream(SyntheticFitBuilder.WriteActivity(run.Original));

        var result = RepairPipeline.Repair(
            original, gpx, TrackLengthMode.Plausible, TrackCoverageMode.Fragment, TrackSegmentsMode.Separate);

        Assert.Equal(2, result.Report.RedrawnSpans.Count);
        Assert.Equal(5, result.Report.Zones.Count);
    }
}
