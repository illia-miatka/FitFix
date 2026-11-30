using System.Text;
using FitFix.Core.Activities;
using FitFix.Core.Diagnostics;
using FitFix.Core.Tests.Fixtures;
using FitFix.Core.Tracks;

namespace FitFix.Core.Tests;

/// <summary>
/// Story 8.2: an original may be a FIT, a GPX or a TCX, decided from the bytes (AD-13), and the
/// same run handed over in any of them keeps its time and its sensors.
/// </summary>
public class ActivityFormatTests
{
    private static MemoryStream AsStream(string text) => new(Encoding.UTF8.GetBytes(text));

    private static SyntheticRun Run() => SyntheticRun.Create();

    [Fact]
    public void A_gpx_keeps_the_time_the_position_and_the_sensors_of_every_record()
    {
        var expected = ActivityExport.AsExported(Run().Original, withDistance: false);

        var read = ActivityReader.Read(AsStream(ActivityExport.ToGpx(Run().Original)));

        Assert.Equal(expected.Records.Count, read.Records.Count);
        Assert.Equal(SportKind.Running, read.Sport);
        for (var i = 0; i < expected.Records.Count; i++)
        {
            Assert.Equal(expected.Records[i].Timestamp, read.Records[i].Timestamp);
            Assert.Equal(expected.Records[i].Latitude!.Value, read.Records[i].Latitude!.Value, 1e-6);
            Assert.Equal(expected.Records[i].Longitude!.Value, read.Records[i].Longitude!.Value, 1e-6);
            Assert.Equal(expected.Records[i].HeartRate, read.Records[i].HeartRate);
            Assert.Equal(expected.Records[i].Cadence, read.Records[i].Cadence);
            // A GPX has no device distance, and the series says so rather than inventing one.
            Assert.Null(read.Records[i].Distance);
        }
    }

    [Fact]
    public void A_tcx_keeps_the_device_distance_the_laps_and_the_sensors()
    {
        var run = Run().WithLapsEndingAt(600, 1500);
        var expected = ActivityExport.AsExported(run.Original, withDistance: true);

        var read = ActivityReader.Read(AsStream(ActivityExport.ToTcx(run.Original)));

        Assert.Equal(expected.Records.Count, read.Records.Count);
        for (var i = 0; i < expected.Records.Count; i++)
        {
            Assert.Equal(expected.Records[i].Timestamp, read.Records[i].Timestamp);
            Assert.Equal(expected.Records[i].Distance!.Value, read.Records[i].Distance!.Value, 0.01);
            Assert.Equal(expected.Records[i].HeartRate, read.Records[i].HeartRate);
            Assert.Equal(expected.Records[i].Cadence, read.Records[i].Cadence);
        }

        Assert.Equal(3, read.Laps.Count);
        Assert.Equal(run.Original.StartTime.AddSeconds(600), read.Laps[0].End);
        Assert.Equal(SportKind.Running, read.Sport);
    }

    [Fact]
    public void A_pause_is_where_the_exporter_started_a_new_segment()
    {
        var original = SyntheticRun.CreateWithPause(SyntheticRun.PauseStartSeconds, SyntheticRun.PauseSeconds).Original;
        Assert.NotEmpty(original.Pauses);

        foreach (var text in new[] { ActivityExport.ToGpx(original), ActivityExport.ToTcx(original) })
        {
            var read = ActivityReader.Read(AsStream(text));

            var pause = Assert.Single(read.Pauses);
            // The gap is the pause as far as a file without timer events can say it: from the last
            // record before it to the first after it.
            Assert.InRange((pause.Start - original.Pauses[0].Start).TotalSeconds, -1.5, 0.5);
            Assert.InRange((pause.End - original.Pauses[0].End).TotalSeconds, -0.5, 1.5);
        }
    }

    [Theory]
    [InlineData("Cycling", "cycling", SportKind.Cycling)]
    [InlineData("Biking", "biking", SportKind.Cycling)]
    [InlineData("Other", "hiking", SportKind.Other)]
    public void The_sport_is_the_one_the_file_names(string tcxLabel, string gpxLabel, SportKind expected)
    {
        var original = Run().Original;

        Assert.Equal(expected, ActivityReader.Read(AsStream(ActivityExport.ToTcx(original, tcxLabel))).Sport);
        Assert.Equal(expected, ActivityReader.Read(AsStream(ActivityExport.ToGpx(original, gpxLabel))).Sport);
    }

    [Fact]
    public void The_format_is_decided_from_the_bytes_and_a_fit_is_still_a_fit()
    {
        var run = Run();
        var fit = SyntheticFitBuilder.WriteActivity(run.Original);

        var read = ActivityReader.Read(new MemoryStream(fit));

        Assert.Equal(run.Original.Records.Count, read.Records.Count);
    }

    [Fact]
    public void A_gpx_with_no_timestamps_says_it_has_no_time_to_keep()
    {
        const string route = """
            <gpx version="1.1" xmlns="http://www.topografix.com/GPX/1/1"><trk><trkseg>
            <trkpt lat="50.1" lon="30.1"/><trkpt lat="50.2" lon="30.2"/>
            </trkseg></trk></gpx>
            """;

        var exception = Assert.Throws<InvalidActivityFileException>(() => ActivityReader.Read(AsStream(route)));

        Assert.Equal(DiagnosticCodes.ActivityHasNoTime, exception.Code);
    }

    [Fact]
    public void A_route_of_places_with_no_time_is_not_an_activity()
    {
        const string route = """
            <gpx version="1.1" xmlns="http://www.topografix.com/GPX/1/1"><rte>
            <rtept lat="50.1" lon="30.1"/><rtept lat="50.2" lon="30.2"/>
            </rte></gpx>
            """;

        var exception = Assert.Throws<InvalidActivityFileException>(() => ActivityReader.Read(AsStream(route)));

        Assert.Equal(DiagnosticCodes.ActivityHasNoTime, exception.Code);
    }

    [Theory]
    [InlineData("""<gpx version="1.1" xmlns="http://www.topografix.com/GPX/1/1"><trk><trkseg/></trk></gpx>""")]
    [InlineData("""<TrainingCenterDatabase xmlns="http://www.garmin.com/xmlschemas/TrainingCenterDatabase/v2"><Activities/></TrainingCenterDatabase>""")]
    public void A_file_with_no_points_says_so(string text)
    {
        var exception = Assert.Throws<InvalidActivityFileException>(() => ActivityReader.Read(AsStream(text)));

        Assert.Equal(DiagnosticCodes.ActivityHasNoRecords, exception.Code);
    }

    [Theory]
    [InlineData("definitely not an activity")]
    [InlineData("<gpx version=\"1.1\"><trk><trkseg><trkpt lat=\"1\" lon=\"2\">")]
    [InlineData("<TrainingCenterDatabase><Activities>")]
    public void Anything_else_is_an_unknown_format_with_a_declared_code(string text)
    {
        var exception = Assert.Throws<InvalidActivityFileException>(() => ActivityReader.Read(AsStream(text)));

        Assert.Equal(DiagnosticCodes.ActivityFormatUnknown, exception.Code);
        Assert.True(DiagnosticCodes.IsDeclared(exception.Code));
    }

    [Fact]
    public void A_value_a_sensor_cannot_have_is_no_value()
    {
        const string gpx = """
            <gpx version="1.1" xmlns="http://www.topografix.com/GPX/1/1"
                 xmlns:gpxtpx="http://www.garmin.com/xmlschemas/TrackPointExtension/v1"><trk><trkseg>
            <trkpt lat="50.1" lon="30.1"><time>2026-11-19T15:30:00Z</time>
              <extensions><gpxtpx:TrackPointExtension><gpxtpx:hr>900</gpxtpx:hr><gpxtpx:cad>-4</gpxtpx:cad></gpxtpx:TrackPointExtension></extensions></trkpt>
            <trkpt lat="50.1001" lon="30.1"><time>2026-11-19T15:30:01Z</time>
              <extensions><gpxtpx:TrackPointExtension><gpxtpx:hr>151</gpxtpx:hr></gpxtpx:TrackPointExtension></extensions></trkpt>
            </trkseg></trk></gpx>
            """;

        var read = ActivityReader.Read(AsStream(gpx));

        Assert.Null(read.Records[0].HeartRate);
        Assert.Null(read.Records[0].Cadence);
        Assert.Equal((byte)151, read.Records[1].HeartRate);
    }

    /// <summary>
    /// The same run, handed over as a FIT, a GPX and a TCX, repairs to the same distance, the same
    /// elapsed time and the same zones: the format is a way in and changes nothing downstream.
    /// </summary>
    [Fact]
    public void The_same_run_in_three_formats_repairs_the_same()
    {
        var run = Run();
        var track = run.ReferenceTrack;

        var asFit = RepairService.Repair(ActivityExport.AsExported(run.Original, withDistance: true), track);
        var fromGpx = RepairService.Repair(
            ActivityReader.Read(AsStream(ActivityExport.ToGpx(run.Original))), run.ReferenceTrack);
        var fromTcx = RepairService.Repair(
            ActivityReader.Read(AsStream(ActivityExport.ToTcx(run.Original))), run.ReferenceTrack);

        foreach (var other in new[] { fromGpx, fromTcx })
        {
            Assert.Equal(asFit.Report.ElapsedSeconds, other.Report.ElapsedSeconds, 1.0);
            Assert.Equal(asFit.Report.RepairedDistanceMeters, other.Report.RepairedDistanceMeters, 25.0);
            Assert.Equal(asFit.Report.Zones.Count, other.Report.Zones.Count);
        }
    }
}
