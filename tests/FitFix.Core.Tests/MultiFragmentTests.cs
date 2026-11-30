using FitFix.Core.Diagnostics;
using FitFix.Core.Tests.Fixtures;

namespace FitFix.Core.Tests;

/// <summary>
/// Story 7.1: a fragment drawn as several stretches. Each part is attached to the activity by its own
/// two ends in the order they are run (AD-27), and what lies outside every span is the watch's own
/// (AD-26). The run is the honest one with its GPS gone twice, so each dropout is a stretch to redraw.
/// </summary>
public class MultiFragmentTests
{
    // 3 m/s: the dropouts are metres 1500-2100 and 3600-4200 of the course.
    private const int FirstDropoutFrom = 500;
    private const int FirstDropoutTo = 700;
    private const int SecondDropoutFrom = 1_200;
    private const int SecondDropoutTo = 1_400;

    private static readonly (double FromMeters, double ToMeters) FirstStretch = (1_500, 2_100);
    private static readonly (double FromMeters, double ToMeters) SecondStretch = (3_600, 4_200);

    private static SyntheticRun TwoDropouts() =>
        SyntheticRun.Create(withGpsFailure: false)
            .WithoutFixesBetween(FirstDropoutFrom, FirstDropoutTo)
            .WithoutFixesBetween(SecondDropoutFrom, SecondDropoutTo);

    private static RepairResult RepairWith(SyntheticRun run, ReferenceTrack track) =>
        RepairService.Repair(run.Original, track);

    // --- The tiling and the spans.

    [Fact]
    public void Two_parts_redraw_two_dropouts_and_leave_everything_else_to_the_watch()
    {
        var run = TwoDropouts();

        var result = RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, SecondStretch));

        var spans = result.Alignment.Spans;
        Assert.Equal(2, spans.Count);
        Assert.InRange(spans[0].FromSeconds, FirstDropoutFrom - 20, FirstDropoutFrom);
        Assert.InRange(spans[0].ToSeconds, FirstDropoutTo, FirstDropoutTo + 20);
        Assert.InRange(spans[1].FromSeconds, SecondDropoutFrom - 20, SecondDropoutFrom);
        Assert.InRange(spans[1].ToSeconds, SecondDropoutTo, SecondDropoutTo + 20);

        // Measured, estimated, measured, estimated, measured: the shape one span cannot express.
        var zones = result.Report.Zones;
        Assert.Equal(
            [ZoneKind.Measured, ZoneKind.Estimated, ZoneKind.Measured, ZoneKind.Estimated, ZoneKind.Measured],
            zones.Select(zone => zone.Kind));
        Assert.Equal(spans[0].FromSeconds, zones[1].FromSeconds, 0.001);
        Assert.Equal(spans[0].ToSeconds, zones[1].ToSeconds, 0.001);
        Assert.Equal(spans[1].FromSeconds, zones[3].FromSeconds, 0.001);
        Assert.Equal(spans[1].ToSeconds, zones[3].ToSeconds, 0.001);
        Assert.Equal(SyntheticRun.DurationSeconds, zones[^1].ToSeconds, 0.001);

        // The envelope is where the track begins and ends.
        Assert.Equal(spans[0].FromSeconds, result.Alignment.Reach.FromSeconds, 0.001);
        Assert.Equal(spans[1].ToSeconds, result.Alignment.Reach.ToSeconds, 0.001);
    }

    [Fact]
    public void Outside_every_span_the_repair_is_the_watch_s_own_file()
    {
        var run = TwoDropouts();

        var result = RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, SecondStretch));

        var own = 0;
        for (var index = 0; index < result.Records.Count; index++)
        {
            var seconds = (result.Records[index].Timestamp - result.Records[0].Timestamp).TotalSeconds;
            if (result.Alignment.Spans.Any(span => seconds >= span.FromSeconds && seconds <= span.ToSeconds))
                continue;

            if (result.CleanedOriginal.Records[index].Position is not { } position)
                continue;

            Assert.Equal(position.Latitude, result.Records[index].Latitude, 1e-12);
            Assert.Equal(position.Longitude, result.Records[index].Longitude, 1e-12);
            own++;
        }

        Assert.True(own > 1_000, $"only {own} of the watch's own positions were compared");
    }

    [Fact]
    public void The_seams_do_not_jump_and_the_distance_climbs_at_the_athlete_s_own_pace()
    {
        var run = TwoDropouts();

        var result = RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, SecondStretch));

        foreach (var span in result.Alignment.Spans)
        {
            foreach (var boundary in new[] { (int)span.FromSeconds, (int)span.ToSeconds })
            {
                var step = result.Records[boundary + 1].Distance - result.Records[boundary].Distance;
                Assert.Equal(SyntheticRun.SpeedMetersPerSecond, step, SyntheticRun.SpeedMetersPerSecond);
            }
        }

        var ran = SyntheticRun.DurationSeconds * SyntheticRun.SpeedMetersPerSecond;
        Assert.Equal(ran, result.Report.RepairedDistanceMeters, ran * 0.03);
        for (var i = 1; i < result.Records.Count; i++)
            Assert.True(result.Records[i].Distance >= result.Records[i - 1].Distance, $"distance fell at {i}");
    }

    [Fact]
    public void The_report_lists_every_redrawn_span_with_the_metres_each_part_drew()
    {
        var run = TwoDropouts();
        var track = run.ReferenceTrackOfParts(FirstStretch, SecondStretch);

        var report = RepairWith(run, track).Report;

        Assert.Equal(2, report.RedrawnSpans.Count);
        Assert.Equal(track.Parts[0].Length, report.RedrawnSpans[0].DistanceMeters, 0.001);
        Assert.Equal(track.Parts[1].Length, report.RedrawnSpans[1].DistanceMeters, 0.001);
        // The single span the contract still reads is the first of them.
        Assert.Equal(report.RedrawnSpans[0], report.RedrawnSpan);
    }

    // --- Every span draws its own part.

    [Fact]
    public void Each_span_is_drawn_from_its_own_part_of_the_track()
    {
        var run = TwoDropouts();
        var track = run.ReferenceTrackOfParts(FirstStretch, SecondStretch);

        var result = RepairWith(run, track);

        // Halfway through a span is halfway along its part, whatever the attach times were: the
        // second part must not start from the first one's end or from the track's beginning.
        for (var k = 0; k < result.Alignment.Spans.Count; k++)
        {
            var span = result.Alignment.Spans[k];
            var midpoint = (int)((span.FromSeconds + span.ToSeconds) / 2);
            var expected = track.At(track.Parts[k].StartDistance + track.Parts[k].Length / 2).Position;
            var drawn = new GeoPoint(result.Records[midpoint].Latitude, result.Records[midpoint].Longitude);

            Assert.True(Geo.Distance(expected, drawn) < 5.0, $"span {k + 1} is {Geo.Distance(expected, drawn):F0} m from its part's middle");
        }
    }

    [Fact]
    public void Three_parts_are_three_spans_each_judged_by_its_own_length()
    {
        // 1800 m of track in all: more than any one dropout's seconds could cover at the running
        // cap, but every part fits its own span.
        var run = SyntheticRun.Create(withGpsFailure: false)
            .WithoutFixesBetween(500, 700)
            .WithoutFixesBetween(1_200, 1_400)
            .WithoutFixesBetween(1_800, 2_000);

        var result = RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, SecondStretch, (5_400, 6_000)));

        Assert.Equal(3, result.Alignment.Spans.Count);
        Assert.Equal(
            [ZoneKind.Measured, ZoneKind.Estimated, ZoneKind.Measured, ZoneKind.Estimated, ZoneKind.Measured, ZoneKind.Estimated, ZoneKind.Measured],
            result.Report.Zones.Select(zone => zone.Kind));
    }

    [Fact]
    public void A_stretch_with_no_fix_between_two_spans_is_bridged_by_the_watch_s_neighbours()
    {
        var run = TwoDropouts().WithoutFixesBetween(900, 1_000);

        var result = RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, SecondStretch));

        var before = result.CleanedOriginal.Records[899].Position!.Value;
        var after = result.CleanedOriginal.Records[1_001].Position!.Value;
        for (var second = 930; second < 1_000; second += 10)
        {
            var u = (second - 899) / (double)(1_001 - 899);
            var expected = new GeoPoint(
                before.Latitude + u * (after.Latitude - before.Latitude),
                before.Longitude + u * (after.Longitude - before.Longitude));
            var drawn = new GeoPoint(result.Records[second].Latitude, result.Records[second].Longitude);

            Assert.True(Geo.Distance(expected, drawn) < 2.0, $"second {second} is {Geo.Distance(expected, drawn):F1} m off the line between the fixes");
        }

        Assert.True(result.Records[999].Distance > result.Records[930].Distance, "the athlete stood still across the gap");
    }

    // --- What a part may and may not claim.

    [Fact]
    public void Parts_given_out_of_the_order_they_are_run_are_refused_naming_the_part()
    {
        var run = TwoDropouts();

        var refusal = Assert.Throws<MalformedArgumentException>(
            () => RepairWith(run, run.ReferenceTrackOfParts(SecondStretch, FirstStretch)));

        Assert.Equal(DiagnosticCodes.TrackAttachesNowhere, refusal.Code);
        Assert.Contains("Part 2 of 2", refusal.Message);
    }

    [Fact]
    public void A_part_whose_only_place_lies_inside_the_span_before_it_is_refused()
    {
        var run = TwoDropouts();

        var refusal = Assert.Throws<MalformedArgumentException>(
            () => RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, FirstStretch)));

        Assert.Equal(DiagnosticCodes.TrackAttachesNowhere, refusal.Code);
        Assert.Contains("Part 2 of 2", refusal.Message);
    }

    [Fact]
    public void A_part_that_matches_no_place_on_the_activity_is_refused_naming_it()
    {
        var run = TwoDropouts();
        var elsewhere = run.WithTrackShiftedEast(1_300);
        var shifted = elsewhere.ReferenceTrackOfParts(SecondStretch);
        var track = ReferenceTrack.FromParts(
            [
                run.TrackPoints.Where((_, i) => i is >= 300 and <= 420),
                elsewhere.TrackPoints.Where((_, i) => i is >= 720 and <= 840)
            ],
            SyntheticRun.Options);

        Assert.True(shifted.Length > 0);
        var refusal = Assert.Throws<MalformedArgumentException>(() => RepairWith(run, track));
        Assert.Equal(DiagnosticCodes.TrackAttachesNowhere, refusal.Code);
    }

    [Fact]
    public void Several_parts_are_a_fragment_whatever_the_coverage_answer_says()
    {
        var run = TwoDropouts();
        var track = run.ReferenceTrackOfParts(FirstStretch, SecondStretch);

        var result = RepairService.Repair(run.Original, track, TrackLengthMode.Plausible, TrackCoverageMode.WholeRoute);

        Assert.Equal(2, result.Alignment.Spans.Count);
    }

    [Fact]
    public void Parts_that_touch_make_one_estimated_zone_of_two_spans()
    {
        // The second part begins where the first ends: the seconds between them are nobody's.
        var run = TwoDropouts();

        var result = RepairWith(run, run.ReferenceTrackOfParts((1_500, 2_100), (2_100, 2_700)));

        var spans = result.Alignment.Spans;
        Assert.Equal(2, spans.Count);
        Assert.True(spans[1].FromSeconds >= spans[0].ToSeconds);
        Assert.Equal(
            [ZoneKind.Measured, ZoneKind.Estimated, ZoneKind.Measured],
            result.Report.Zones.Select(zone => zone.Kind));
    }

    [Fact]
    public void Several_parts_over_an_activity_with_no_gps_are_refused_rather_than_laid_over_its_time()
    {
        var run = SyntheticRun.Create(withGpsFailure: false, withAnyGps: false);

        var refusal = Assert.Throws<MalformedArgumentException>(
            () => RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, SecondStretch)));

        Assert.Equal(DiagnosticCodes.TrackAttachesNowhere, refusal.Code);
    }

    [Fact]
    public void Several_parts_ask_the_fragment_question_like_one_does_unless_it_is_already_answered()
    {
        var run = TwoDropouts();
        var track = run.ReferenceTrackOfParts(FirstStretch, SecondStretch);

        var asked = RepairService.Repair(run.Original, track, TrackLengthMode.Plausible, TrackCoverageMode.Detect);
        var answered = RepairService.Repair(run.Original, track, TrackLengthMode.Plausible, TrackCoverageMode.Fragment);

        Assert.Contains(DiagnosticCodes.TrackIsAFragment, asked.Report.Warnings);
        Assert.DoesNotContain(DiagnosticCodes.TrackIsAFragment, answered.Report.Warnings);
    }

    [Fact]
    public void A_frozen_gps_is_still_reported_when_the_fragment_has_several_parts()
    {
        var run = SyntheticRun.Create().WithoutFixesBetween(FirstDropoutFrom, FirstDropoutTo);

        var result = RepairWith(run, run.ReferenceTrackOfParts(FirstStretch, (3_900, 6_400)));

        Assert.Contains(DiagnosticCodes.GpsStallDetected, result.Report.Warnings);
        Assert.Equal(SyntheticRun.GpsFailureSeconds, result.Report.GpsStallAtSeconds!.Value, 5.0);
        Assert.Equal(2, result.Alignment.Spans.Count);
        // The failure never ends, so the second stretch runs to the activity's own finish.
        Assert.Equal(run.Original.ElapsedSeconds, result.Alignment.Spans[1].ToSeconds, 1e-9);
    }

    // --- One part is what it was.

    [Fact]
    public void A_track_of_one_part_repairs_exactly_as_the_same_points_always_did()
    {
        var run = SyntheticRun.Create(withGpsFailure: false).WithoutFixesBetween(700, 1_100);
        var points = run.TrackPoints
            .Where((_, index) => index is >= 400 and <= 800)
            .ToArray();

        var before = RepairWith(run, ReferenceTrack.FromPoints(points, SyntheticRun.Options));
        var after = RepairWith(run, ReferenceTrack.FromParts([points], SyntheticRun.Options));

        Assert.Equal(before.Alignment.Anchors, after.Alignment.Anchors);
        Assert.Equal(before.Report.Zones, after.Report.Zones);
        Assert.Equal(before.Report.RepairedDistanceMeters, after.Report.RepairedDistanceMeters);
        Assert.Equal(before.Records.Select(r => r.Distance), after.Records.Select(r => r.Distance));
        Assert.Equal(before.Records.Select(r => r.Latitude), after.Records.Select(r => r.Latitude));
        Assert.Equal(before.Report.RedrawnSpan, after.Report.RedrawnSpan);
        Assert.Single(after.Report.RedrawnSpans);
    }
}

/// <summary>Story 7.1: a reference track built from several parts.</summary>
public class ReferenceTrackPartsTests
{
    private static readonly AlignmentOptions Options = SyntheticRun.Options;

    private static TrackPoint[] Line(double eastFrom, double eastTo, double step = 5)
    {
        var points = new List<TrackPoint>();
        for (var east = eastFrom; east <= eastTo; east += step)
            points.Add(new TrackPoint(SyntheticRun.Offset(east, 0), null));
        return [.. points];
    }

    [Fact]
    public void The_length_is_what_the_parts_hold_and_never_the_gap_between_two_of_them()
    {
        var track = ReferenceTrack.FromParts([Line(0, 500), Line(2_000, 2_300)], Options);

        Assert.Equal(2, track.Parts.Count);
        Assert.Equal(500, track.Parts[0].Length, 1.0);
        Assert.Equal(300, track.Parts[1].Length, 1.0);
        Assert.Equal(800, track.Length, 2.0);
        // The second part starts where the first ended, in the track's own cumulative distance.
        Assert.Equal(track.Parts[0].EndDistance, track.Parts[1].StartDistance, 1e-9);
        Assert.Equal(track.Points[track.Parts[0].LastPointIndex], Line(0, 500)[^1].Position);
        Assert.Equal(track.Points[track.Parts[1].FirstPointIndex], Line(2_000, 2_300)[0].Position);
    }

    [Fact]
    public void A_track_of_one_part_is_the_track_from_points()
    {
        var points = Line(0, 500);

        var parts = ReferenceTrack.FromParts([points], Options);
        var single = ReferenceTrack.FromPoints(points, Options);

        Assert.Equal(single.Length, parts.Length);
        Assert.Equal(single.Points, parts.Points);
        Assert.Equal(single.Parts, parts.Parts);
        Assert.Equal(new TrackPart(0, single.Points.Count - 1, 0, single.Length), Assert.Single(single.Parts));
    }

    [Fact]
    public void Each_part_is_de_duplicated_on_its_own()
    {
        // The last point of the first part and the first of the second are the same place: the
        // spacing rule must not swallow the second part's start.
        var first = Line(0, 100);
        var second = Line(100, 200);

        var track = ReferenceTrack.FromParts([first, second], Options);

        Assert.Equal(first.Length + second.Length, track.Points.Count);
    }

    [Fact]
    public void A_part_with_fewer_than_two_distinct_points_is_refused_naming_it()
    {
        var refusal = Assert.Throws<MalformedArgumentException>(
            () => ReferenceTrack.FromParts([Line(0, 100), [new TrackPoint(SyntheticRun.Offset(500, 0), null)]], Options));

        Assert.Equal(DiagnosticCodes.TrackWithoutDistinctPoints, refusal.Code);
        Assert.Contains("Part 2", refusal.Message);
    }

    [Fact]
    public void No_parts_at_all_is_refused()
    {
        var refusal = Assert.Throws<MalformedArgumentException>(() => ReferenceTrack.FromParts([], Options));

        Assert.Equal(DiagnosticCodes.TrackWithoutDistinctPoints, refusal.Code);
    }
}
