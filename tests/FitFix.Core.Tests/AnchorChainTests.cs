using FitFix.Core.Tests.Fixtures;

namespace FitFix.Core.Tests;

/// <summary>
/// The anchors are the longest chain the athlete could have run, chosen after every place each
/// position visits on the track has been found — not a greedy pass that follows the last anchor
/// (FR-4). Each test builds the run by hand on a straight track and calls the aligner alone, so the
/// cleaning stage (AD-25) cannot excuse a result: what is asserted is what the chain selection does
/// with the fixes it is given.
/// </summary>
public class AnchorChainTests
{
    /// <summary>The athlete's pace on the straight track, m/s.</summary>
    private const double Pace = 3.0;

    private static readonly AlignmentOptions Options = SyntheticRun.Options;

    // --- A conflict-free run is every fix.

    [Fact]
    public void A_run_with_no_conflicting_fix_anchors_every_fix()
    {
        var track = Straight(3_000);
        var original = Run(600, second => At(Pace * second));

        var alignment = Aligner.Measure(original, original, track, Options);

        // The seed and the 600 fixes after it.
        Assert.Equal(601, alignment.Anchors.Count);
        Assert.Equal(Enumerable.Range(0, 601).Select(second => (double)second), alignment.Anchors.Select(a => a.TimeSeconds));
        Assert.All(alignment.Anchors, anchor => Assert.Equal(Pace * anchor.TimeSeconds, anchor.TrackDistance, 0.5));
    }

    // --- A fix that is possible but wrong does not cost the true fixes behind it.

    [Fact]
    public void A_stray_fix_ahead_of_the_athlete_after_a_dropout_is_not_an_anchor_and_costs_nothing()
    {
        // Forty seconds without a fix, and then one that lies 60 m further along the route than the
        // athlete is: within the speed the sport allows over that gap, and within the stretch of
        // track a greedy search looks at — so a greedy chain takes it, and refuses the true fixes
        // that follow until the athlete has run those 60 m.
        const int dropoutFrom = 100;
        const int stray = 140;
        var track = Straight(3_000);
        var original = Run(600, second => second switch
        {
            > dropoutFrom and < stray => null,
            stray => At(Pace * second + 60),
            _ => At(Pace * second)
        });

        var alignment = Aligner.Measure(original, original, track, Options);
        var times = alignment.Anchors.Select(a => a.TimeSeconds).ToHashSet();

        Assert.DoesNotContain((double)stray, times);
        for (var second = stray + 1; second <= 600; second++)
            Assert.Contains((double)second, times);
    }

    // --- A dropout of any length is recovered from.

    [Fact]
    public void Anchors_resume_after_a_dropout_longer_than_any_search_window_could_reach()
    {
        // 120 s without a fix is 360 m of track, which a window of forty segments of 5 m cannot
        // span. The chain steps across it, and the gap between its two anchors is the one
        // estimated zone.
        var track = Straight(3_000);
        var original = Run(600, second => second is > 100 and < 220 ? null : At(Pace * second));

        var alignment = Aligner.Measure(original, original, track, Options);
        var times = alignment.Anchors.Select(a => a.TimeSeconds).ToHashSet();

        for (var second = 220; second <= 600; second++)
            Assert.Contains((double)second, times);

        var estimated = Assert.Single(alignment.Zones, zone => zone.Kind == ZoneKind.Estimated && zone.FromSeconds >= 100 && zone.ToSeconds < 600);
        Assert.Equal(100, estimated.FromSeconds);
        Assert.Equal(220, estimated.ToSeconds);
    }

    // --- A route that doubles back on itself.

    [Fact]
    public void The_way_back_along_the_same_street_attaches_to_the_way_back()
    {
        // Out a kilometre and back along the very same line: every fix on the return leg is within
        // tolerance of both legs, and only the order tells them apart.
        var track = ReferenceTrack.FromPoints(
            Enumerable.Range(0, 201).Select(i => new TrackPoint(East(i * 5.0), null))
                .Concat(Enumerable.Range(1, 200).Select(i => new TrackPoint(East(1_000 - i * 5.0), null))),
            Options);
        var original = Run(600, second => At(second * Pace <= 1_000 ? second * Pace : 2_000 - second * Pace));

        var alignment = Aligner.Measure(original, original, track, Options);

        var back = alignment.Anchors.Single(anchor => anchor.TimeSeconds == 500);
        Assert.Equal(Pace * 500, back.TrackDistance, 0.5);
    }

    // --- Fits well beats merely many.

    [Fact]
    public void A_few_fixes_on_the_line_win_over_more_fixes_that_barely_stay_inside_the_tolerance()
    {
        // Two sets of fixes that cannot both be anchors, because the second lies behind the first,
        // and a dropout before them so that either can follow the last anchor. Six sit on the
        // route, ten sit 15 m off it: a chain that counts only anchors would take the ten and
        // move the measured zone for nothing the data says. The activity ends with the second set:
        // anything after it would have to follow whichever set was taken, and a jump of several
        // metres a second from the off-route one ends that chain on its own.
        var track = Straight(3_000);
        var original = Run(215, second => second switch
        {
            > 100 and < 200 => null,
            >= 200 and <= 205 => At(600),
            >= 206 and <= 215 => At(580, northMeters: 15),
            _ => At(Pace * second)
        });

        var alignment = Aligner.Measure(original, original, track, Options);
        var times = alignment.Anchors.Select(a => a.TimeSeconds).ToHashSet();

        for (var second = 200; second <= 205; second++)
            Assert.Contains((double)second, times);
        for (var second = 206; second <= 215; second++)
            Assert.DoesNotContain((double)second, times);
    }

    // --- The seed is an assumption.

    [Fact]
    public void The_first_fix_has_to_be_near_the_start_line_whatever_the_speed_would_allow()
    {
        // No fix until 1.2 km into the route: the speed from the start line is a perfectly good
        // 3 m/s, and the chain still does not attach the activity to the track there — the start
        // line is an assumption, and a long link out of it would pick up whichever stretch of the
        // track lies under the route.
        var track = Straight(3_000);
        var original = Run(600, second => second < 400 ? null : At(Pace * second));

        var alignment = Aligner.Measure(original, original, track, Options);

        Assert.Single(alignment.Anchors);
    }

    [Theory]
    [InlineData(50, 200, true)]   // first fix 150 m along: inside the default 200 m
    [InlineData(134, 200, false)] // first fix 402 m along: outside it
    [InlineData(134, 500, true)]  // the same fix, once the option allows 500 m
    [InlineData(50, 100, false)]  // 150 m along, once the option allows only 100 m
    public void How_near_the_start_line_the_first_fix_must_be_is_read_from_the_options(
        int firstFixSecond,
        double allowedMeters,
        bool attaches)
    {
        var track = Straight(3_000);
        var original = Run(600, second => second < firstFixSecond ? null : At(Pace * second));
        var options = Options with { FirstAnchorWithinMeters = allowedMeters };

        var alignment = Aligner.Measure(original, original, track, options);

        Assert.Equal(attaches, alignment.Anchors.Count > 1);
    }

    [Fact]
    public void Two_records_in_one_second_never_both_become_anchors()
    {
        // A watch that writes a second record inside a second it has already written: the chain
        // takes at most one of them, or an interval of no duration would reach the zones and the
        // interpolation.
        var track = Straight(3_000);
        var original = Run(300, second => At(Pace * second));
        var twin = original.Records[100] with { Latitude = At(Pace * 100 + 1).Latitude, Longitude = At(Pace * 100 + 1).Longitude };
        original = original with { Records = [.. original.Records.Take(101), twin, .. original.Records.Skip(101)] };

        var alignment = Aligner.Measure(original, original, track, Options);

        var times = alignment.Anchors.Select(a => a.TimeSeconds).ToArray();
        Assert.Equal(times.Length, times.Distinct().Count());
    }

    // --- Nothing attaches.

    [Fact]
    public void How_near_the_activity_ever_came_decides_between_refusing_and_warning_not_where_it_began()
    {
        // The first positions are 3 km from the track, further than the line past which a track is
        // refused; later ones pass right over it, only too far down it to attach. The route is
        // this one, so the repair warns instead of refusing.
        var track = Straight(3_000);
        var original = Run(600, second => second < 50 ? At(0, 3_000) : At(1_200 + Pace * (second - 50)));

        var alignment = Aligner.Measure(original, original, track, Options);

        Assert.Single(alignment.Anchors);
        Assert.Contains(FitFix.Core.Diagnostics.DiagnosticCodes.TrackFarFromOriginal, alignment.Warnings);
    }

    [Fact]
    public void A_track_nowhere_near_the_route_gets_the_start_line_and_a_warning()
    {
        var track = Straight(3_000);
        var original = Run(600, second => At(Pace * second, northMeters: 500));

        var alignment = Aligner.Measure(original, original, track, Options);

        Assert.Single(alignment.Anchors);
        Assert.Contains(FitFix.Core.Diagnostics.DiagnosticCodes.TrackFarFromOriginal, alignment.Warnings);
        Assert.Equal(500, alignment.StartToTrackMeters!.Value, 1.0);
    }

    // --- Helpers.

    private static GeoPoint East(double eastMeters) => SyntheticRun.Offset(eastMeters, 0);

    private static GeoPoint At(double eastMeters, double northMeters = 0) =>
        SyntheticRun.Offset(eastMeters, northMeters);

    /// <summary>A straight track due east of the start, a point every 5 m.</summary>
    private static ReferenceTrack Straight(double lengthMeters) =>
        ReferenceTrack.FromPoints(
            Enumerable.Range(0, (int)(lengthMeters / 5) + 1).Select(i => new TrackPoint(East(i * 5.0), null)),
            Options);

    /// <summary>
    /// A run of <paramref name="seconds"/> records a second apart, each at the position
    /// <paramref name="fix"/> gives for its second — or with no position when it gives none.
    /// </summary>
    private static OriginalActivity Run(int seconds, Func<int, GeoPoint?> fix) =>
        new()
        {
            Sport = SportKind.Running,
            Records =
            [
                .. Enumerable.Range(0, seconds + 1).Select(second => new ActivityRecord
                {
                    Timestamp = SyntheticRun.StartTime.AddSeconds(second),
                    Latitude = fix(second)?.Latitude,
                    Longitude = fix(second)?.Longitude
                })
            ]
        };
}
