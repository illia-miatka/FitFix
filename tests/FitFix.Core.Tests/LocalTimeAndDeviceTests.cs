using FitFix.Core.Activities;
using FitFix.Core.Fit;
using FitFix.Core.Tests.Fixtures;

namespace FitFix.Core.Tests;

/// <summary>
/// Story 1.10 (AD-19): the repaired file shows the right time of day and the device the activity
/// was recorded on. A Kyiv run written with a zero offset arrives in Strava two or three hours off,
/// and one written with a development identity arrives with no watch at all.
/// </summary>
public class LocalTimeAndDeviceTests
{
    private const int KyivWinter = 2 * 3600;
    private const int KyivSummer = 3 * 3600;

    private static OriginalActivity Recorded(int offset, DeviceIdentity? device = null) =>
        SyntheticRun.Create().Original with { UtcOffsetSeconds = offset, Device = device };

    private static byte[] Repaired(OriginalActivity original) =>
        FitActivityWriter.WriteToArray(RepairService.Repair(original, SyntheticRun.Create().ReferenceTrack));

    [Theory]
    [InlineData(KyivWinter)]
    [InlineData(KyivSummer)]
    [InlineData(-5 * 3600)]
    [InlineData(5 * 3600 + 1800)]
    [InlineData(0)]
    public void The_reader_takes_the_offset_the_originals_activity_message_states(int offset)
    {
        var bytes = SyntheticFitBuilder.WriteActivity(Recorded(offset));

        Assert.Equal(offset, ActivityReader.Read(new MemoryStream(bytes)).UtcOffsetSeconds);
    }

    [Theory]
    [InlineData(KyivWinter)]
    [InlineData(KyivSummer)]
    [InlineData(-8 * 3600)]
    public void The_repaired_file_states_the_same_offset_as_the_original(int offset)
    {
        var original = ActivityReader.Read(new MemoryStream(SyntheticFitBuilder.WriteActivity(Recorded(offset))));

        var identity = FitMessageInspector.InspectIdentity(Repaired(original));

        Assert.Equal(offset, identity.LocalOffsetSeconds);
    }

    [Theory]
    [InlineData(15 * 3600)]
    [InlineData(-13 * 3600)]
    [InlineData(40 * 3600)]
    public void An_offset_no_time_zone_has_is_read_as_not_stated(int offset)
    {
        var bytes = SyntheticFitBuilder.WriteActivity(Recorded(offset));

        Assert.Equal(0, ActivityReader.Read(new MemoryStream(bytes)).UtcOffsetSeconds);
    }

    [Fact]
    public void The_repaired_file_carries_the_originals_device_unchanged()
    {
        var device = new DeviceIdentity(Manufacturer: 1, Product: 3990, SerialNumber: 3_944_123_456u);
        var original = ActivityReader.Read(new MemoryStream(SyntheticFitBuilder.WriteActivity(Recorded(KyivWinter, device))));

        Assert.Equal(device, original.Device);

        var identity = FitMessageInspector.InspectIdentity(Repaired(original));
        Assert.Equal(device.Manufacturer, identity.Manufacturer);
        Assert.Equal(device.Product, identity.Product);
        Assert.Equal(device.SerialNumber, identity.SerialNumber);
    }

    [Fact]
    public void A_value_a_newer_watch_writes_travels_as_it_is()
    {
        // A product number this build has never heard of is not an error and not a zero.
        var device = new DeviceIdentity(Manufacturer: 65_000, Product: 65_001, SerialNumber: uint.MaxValue - 1);
        var original = ActivityReader.Read(new MemoryStream(SyntheticFitBuilder.WriteActivity(Recorded(0, device))));

        var identity = FitMessageInspector.InspectIdentity(Repaired(original));

        Assert.Equal(device.Manufacturer, identity.Manufacturer);
        Assert.Equal(device.Product, identity.Product);
        Assert.Equal(device.SerialNumber, identity.SerialNumber);
    }

    [Fact]
    public void An_original_that_states_no_device_gets_the_development_identity_and_says_so()
    {
        // A GPX has no file_id: the repaired file is generated, and its identity says that.
        var original = SyntheticRun.Create().Original;
        Assert.Null(original.Device);

        var identity = FitMessageInspector.InspectIdentity(Repaired(original));

        Assert.Equal((ushort)Dynastream.Fit.Manufacturer.Development, identity.Manufacturer);
        Assert.Equal(0, identity.LocalOffsetSeconds);
    }

    [Fact]
    public void The_same_inputs_write_the_same_bytes_wherever_they_are_written_from()
    {
        // The CLI writes to a path and the API to an array; neither passes a time zone any more, so
        // one result is one file (FR-12).
        var original = ActivityReader.Read(new MemoryStream(SyntheticFitBuilder.WriteActivity(Recorded(
            KyivSummer, new DeviceIdentity(1, 3990, 77u)))));
        var result = RepairService.Repair(original, SyntheticRun.Create().ReferenceTrack);

        var path = Path.Combine(Path.GetTempPath(), $"trackback-{Guid.NewGuid():N}.fit");
        try
        {
            FitActivityWriter.WriteFile(path, result);

            Assert.Equal(FitActivityWriter.WriteToArray(result), File.ReadAllBytes(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_offset_and_the_device_survive_cleaning_of_the_original()
    {
        // Cleaning copies the Original with `with`, so a member added to the model comes along by
        // itself — until somebody rebuilds the record by hand. This is the test that would notice.
        var original = Recorded(KyivWinter, new DeviceIdentity(1, 3990, 5u));

        var result = RepairService.Repair(original, SyntheticRun.Create().ReferenceTrack);

        Assert.Equal(KyivWinter, result.CleanedOriginal.UtcOffsetSeconds);
        Assert.Equal(original.Device, result.CleanedOriginal.Device);
    }

    [Fact]
    public void Only_the_file_id_of_the_activity_names_the_device()
    {
        // A FIT may carry the file_id of something else beside the activity's own — a course the
        // athlete followed, a workout it came from. That one names another file, not the watch.
        using var buffer = new MemoryStream();
        var encoder = new Dynastream.Fit.Encode(Dynastream.Fit.ProtocolVersion.V20);
        encoder.Open(buffer);

        var course = new Dynastream.Fit.FileIdMesg();
        course.SetType(Dynastream.Fit.File.Course);
        course.SetManufacturer((ushort)32);
        course.SetProduct(11);
        course.SetSerialNumber(11u);
        encoder.Write(course);

        var activity = new Dynastream.Fit.FileIdMesg();
        activity.SetType(Dynastream.Fit.File.Activity);
        activity.SetManufacturer(Dynastream.Fit.Manufacturer.Garmin);
        activity.SetProduct(3990);
        activity.SetSerialNumber(22u);
        encoder.Write(activity);

        var start = SyntheticRun.StartTime;
        for (var second = 0; second < 3; second++)
        {
            var record = new Dynastream.Fit.RecordMesg();
            record.SetTimestamp(new Dynastream.Fit.DateTime(start.AddSeconds(second)));
            record.SetHeartRate(150);
            encoder.Write(record);
        }

        encoder.Close();

        var original = ActivityReader.Read(new MemoryStream(buffer.ToArray()));

        Assert.Equal(new DeviceIdentity((ushort)Dynastream.Fit.Manufacturer.Garmin, 3990, 22u), original.Device);
    }
}
