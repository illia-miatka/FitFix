namespace FitFix.Core.Tracks;

/// <summary>
/// The one place a file's format is decided, from its bytes and never from its name (AD-13,
/// PRD §4.1). The reference track and the original share it, so the two can never disagree about
/// what a GPX or a TCX is (Story 8.2).
/// </summary>
internal static class FileFormat
{
    /// <summary>
    /// FIT, GPX, TCX, or null when the bytes are none of them. Leaves the stream at the start.
    /// </summary>
    public static TrackFormat? Detect(Stream stream)
    {
        stream.Position = 0;
        var header = new byte[512];
        var read = stream.Read(header, 0, header.Length);
        stream.Position = 0;

        // FIT: bytes 8..11 of the header are ".FIT".
        if (read >= 12 && header[8] == '.' && header[9] == 'F' && header[10] == 'I' && header[11] == 'T')
            return TrackFormat.Fit;

        var text = System.Text.Encoding.UTF8.GetString(header, 0, read);
        if (text.Contains("<gpx", StringComparison.OrdinalIgnoreCase))
            return TrackFormat.Gpx;
        if (text.Contains("TrainingCenterDatabase", StringComparison.OrdinalIgnoreCase))
            return TrackFormat.Tcx;

        return null;
    }
}
