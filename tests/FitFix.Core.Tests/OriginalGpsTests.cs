using FitFix.Core.Tests.Fixtures;

namespace FitFix.Core.Tests;

/// <summary>
/// Story 6.1: where the Original's own GPS held and where it broke, said once by the core (AD-15,
/// AD-16). Every case runs the fixture through <see cref="OriginalGps.Read"/> alone, so what is
/// asserted is the answer an endpoint will transcribe and not the endpoint's own arithmetic.
/// </summary>
public class OriginalGpsTests
{
    private static OriginalGpsReading Read(SyntheticRun run) =>
        OriginalGps.Read(run.Original, SyntheticRun.Options);

    private static int Trusted(OriginalGpsReading reading) => reading.TrustedPositions.Count(p => p is not null);

    [Fact]
    public void A_gps_that_held_throughout_has_every_position_and_no_break()
    {
        var run = SyntheticRun.Create(withGpsFailure: false);

        var reading = Read(run);

        Assert.Empty(reading.Breaks);
        Assert.Equal(run.Original.Records.Count, reading.TrustedPositions.Count);
        Assert.All(reading.TrustedPositions, position => Assert.NotNull(position));
    }

    [Fact]
    public void A_frozen_gps_loses_its_positions_from_the_freeze_and_has_one_froze_break_to_the_end()
    {
        var run = SyntheticRun.Create();

        var reading = Read(run);

        var broken = Assert.Single(reading.Breaks);
        Assert.Equal(GpsBreakKind.Froze, broken.Kind);
        Assert.Equal(run.Original.ElapsedSeconds, broken.ToSeconds, 1e-9);

        // The break starts where the last trusted position is, and the series carry nothing from
        // the freeze on: a frozen watch repeats a place it left long ago.
        var lastTrusted = reading.TrustedPositions
            .Select((position, index) => (position, index))
            .Last(entry => entry.position is not null)
            .index;
        Assert.Equal(broken.FromSeconds, run.Original.SecondsFromStart(run.Original.Records[lastTrusted]), 1e-9);
        Assert.InRange(broken.FromSeconds, SyntheticRun.GpsFailureSeconds - 5, SyntheticRun.GpsFailureSeconds);
        for (var i = lastTrusted + 1; i < reading.TrustedPositions.Count; i++)
            Assert.Null(reading.TrustedPositions[i]);
    }

    [Fact]
    public void A_dropout_that_recovers_is_a_no_positions_break_between_its_two_fixes()
    {
        var run = SyntheticRun.CreateWithGpsReturning();

        var reading = Read(run);

        Assert.Equal(2, reading.Breaks.Count);
        Assert.All(reading.Breaks, broken => Assert.Equal(GpsBreakKind.NoPositions, broken.Kind));
        Assert.Equal(SyntheticRun.FirstGpsDropoutSeconds, reading.Breaks[0].FromSeconds, 1.0);
        Assert.Equal(SyntheticRun.FirstGpsDropoutSeconds + SyntheticRun.GpsDropoutSeconds, reading.Breaks[0].ToSeconds, 1.0);
        Assert.Equal(SyntheticRun.SecondGpsDropoutSeconds, reading.Breaks[1].FromSeconds, 1.0);
    }

    [Fact]
    public void Positions_that_end_before_the_activity_does_leave_a_tail_break_to_the_last_record()
    {
        var run = SyntheticRun.Create(withGpsFailure: false)
            .WithoutFixesBetween(2_000, SyntheticRun.DurationSeconds + 1);

        var broken = Assert.Single(Read(run).Breaks);

        Assert.Equal(GpsBreakKind.NoPositions, broken.Kind);
        Assert.Equal(2_000, broken.FromSeconds, 1.0);
        Assert.Equal(run.Original.ElapsedSeconds, broken.ToSeconds, 1e-9);
    }

    [Fact]
    public void A_watch_that_starts_blind_has_a_break_from_the_first_second()
    {
        var run = SyntheticRun.Create(withGpsFailure: false).WithoutFixesBefore(90);

        var broken = Assert.Single(Read(run).Breaks);

        Assert.Equal(GpsBreakKind.NoPositions, broken.Kind);
        Assert.Equal(0, broken.FromSeconds);
        Assert.Equal(90, broken.ToSeconds, 1.0);
    }

    [Fact]
    public void A_pause_with_no_positions_in_it_is_not_a_break()
    {
        // Five minutes of timer stop and no fix inside it: no moving time passed, so the GPS said
        // nothing about nothing (AD-7).
        var run = SyntheticRun.CreateWithPause(SyntheticRun.PauseStartSeconds, SyntheticRun.PauseSeconds);
        var blind = run.WithoutFixesBetween(SyntheticRun.PauseStartSeconds, SyntheticRun.PauseStartSeconds + SyntheticRun.PauseSeconds);

        var reading = Read(blind);

        Assert.DoesNotContain(reading.Breaks, broken => broken.Kind == GpsBreakKind.NoPositions);
    }

    [Fact]
    public void An_activity_with_no_position_at_all_has_no_positions_and_no_break()
    {
        var run = SyntheticRun.Create(withGpsFailure: false, withAnyGps: false);

        var reading = Read(run);

        Assert.Empty(reading.Breaks);
        Assert.Equal(0, Trusted(reading));
        Assert.Equal(run.Original.Records.Count, reading.TrustedPositions.Count);
    }

    [Fact]
    public void An_impossible_spike_is_null_in_the_series_and_counted_as_discarded()
    {
        var run = SyntheticRun.Create(withGpsFailure: false).WithTeleportAt(500, SyntheticRun.FarAway(50, 0));

        var reading = Read(run);

        Assert.Null(reading.TrustedPositions[500]);
        Assert.Equal(1, reading.DiscardedPositionCount);
    }

    [Fact]
    public void A_series_that_froze_from_the_first_position_has_one_froze_break_from_zero()
    {
        // Every position is the same place: nothing before the freeze to trust or to start from.
        var frozen = SyntheticRun.Create(withGpsFailure: false);
        var first = frozen.Original.Records.First(r => r.Position is not null);
        var stuck = frozen.Original with
        {
            Records = [.. frozen.Original.Records.Select(r => r with { Latitude = first.Latitude, Longitude = first.Longitude, Cadence = 85 })]
        };

        var reading = OriginalGps.Read(stuck, SyntheticRun.Options);

        var broken = Assert.Single(reading.Breaks);
        Assert.Equal(GpsBreakKind.Froze, broken.Kind);
        Assert.Equal(0, broken.FromSeconds);
        Assert.Equal(0, Trusted(reading));
    }

    [Fact]
    public void A_pause_list_that_swallows_the_whole_activity_is_struck_out_before_anything_is_read()
    {
        // The repair strikes such a list out before a single moving second is computed (AD-7); the
        // reading has to as well, or every record would be a pause and the stall would never be seen.
        var run = SyntheticRun.Create();
        var original = run.Original with
        {
            Pauses = [new PauseInterval(run.Original.StartTime.AddSeconds(-10), run.Original.EndTime.AddSeconds(10))]
        };

        var broken = Assert.Single(OriginalGps.Read(original, SyntheticRun.Options).Breaks);

        Assert.Equal(GpsBreakKind.Froze, broken.Kind);
    }

    [Fact]
    public void The_stall_is_looked_for_in_the_series_as_recorded_and_not_in_the_cleaned_one()
    {
        // 40 s near one place, 80 s of garbage, 40 s near it again. Cleaning blanks the garbage, and
        // a detector reading the cleaned series would bridge the gap and see 160 s standing still
        // (AD-25): a frozen GPS that never was.
        var run = SyntheticRun.Create(withGpsFailure: false);
        var records = run.Original.Records.ToArray();
        var anchor = records[400].Position!.Value;
        var garbage = SyntheticRun.FarAway(30, 90);
        for (var i = 400; i <= 560; i++)
        {
            var place = i is > 440 and <= 520 ? garbage : anchor;
            records[i] = records[i] with { Latitude = place.Latitude, Longitude = place.Longitude, Cadence = 85 };
        }

        var reading = OriginalGps.Read(run.Original with { Records = records }, SyntheticRun.Options);

        Assert.DoesNotContain(reading.Breaks, broken => broken.Kind == GpsBreakKind.Froze);
    }
}

