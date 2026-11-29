using FitFix.Core.Tests.Fixtures;

namespace FitFix.Core.Tests;

/// <summary>
/// Where on the track a position is, without any chain to say which pass it belongs to (FR-4). The
/// scan skips segments by their bounding box, so the properties that matter are that skipping never
/// hides a segment the projection would have found.
/// </summary>
public class TrackVisitsTests
{
    private static readonly AlignmentOptions Options = SyntheticRun.Options;

    [Fact]
    public void A_position_on_a_simple_track_visits_it_once_at_its_own_distance()
    {
        var track = OutAndBack(withReturn: false);

        var visit = Assert.Single(track.Visits(SyntheticRun.Offset(400, 6), Options.AnchorToleranceMeters));

        Assert.Equal(400, visit.TrackDistance, 0.5);
        Assert.Equal(6, visit.Deviation, 0.1);
    }

    [Fact]
    public void A_position_on_a_street_run_both_ways_visits_it_once_per_pass()
    {
        var track = OutAndBack(withReturn: true);

        var visits = track.Visits(SyntheticRun.Offset(400, 0), Options.AnchorToleranceMeters);

        Assert.Equal(2, visits.Count);
        Assert.Equal(400, visits[0].TrackDistance, 0.5);
        Assert.Equal(1_600, visits[1].TrackDistance, 0.5);
    }

    [Fact]
    public void A_position_further_than_the_tolerance_visits_nothing()
    {
        var track = OutAndBack(withReturn: false);

        Assert.Empty(track.Visits(SyntheticRun.Offset(400, 21), Options.AnchorToleranceMeters));
    }

    [Fact]
    public void Skipping_segments_by_their_box_never_changes_the_answer()
    {
        // A closed loop with corners, and positions scattered around it from on the line to well
        // past the tolerance: the pruned scan has to agree with the unpruned projection for each.
        var track = SyntheticRun.Create().ReferenceTrack;
        var random = new Random(7);
        var positions = Enumerable.Range(0, 400)
            .Select(_ => SyntheticRun.Offset(random.NextDouble() * 1_700 - 100, random.NextDouble() * 1_950 - 100))
            .ToArray();

        foreach (var position in positions)
        {
            var closest = track.MinDeviationToWholeTrack(position);
            var visits = track.Visits(position, Options.AnchorToleranceMeters);

            if (closest > Options.AnchorToleranceMeters)
                Assert.Empty(visits);
            else
                Assert.Equal(closest, visits.Min(visit => visit.Deviation), 1e-9);
        }

        Assert.Equal(
            positions.Min(track.MinDeviationToWholeTrack),
            track.ClosestApproach(positions),
            1e-9);
    }

    // --- Helpers.

    /// <summary>
    /// A straight street a kilometre long, due east of the start, a point every 5 m — and, when
    /// asked, the same street run back to where it began.
    /// </summary>
    private static ReferenceTrack OutAndBack(bool withReturn)
    {
        var points = Enumerable.Range(0, 201).Select(i => SyntheticRun.Offset(i * 5.0, 0)).ToList();
        if (withReturn)
            points.AddRange(Enumerable.Range(1, 200).Select(i => SyntheticRun.Offset(1_000 - i * 5.0, 0)));

        return ReferenceTrack.FromPoints(points.Select(point => new TrackPoint(point, null)), Options);
    }
}
