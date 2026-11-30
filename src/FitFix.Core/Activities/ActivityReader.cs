using FitFix.Core.Diagnostics;
using FitFix.Core.Fit;
using FitFix.Core.Tracks;

namespace FitFix.Core.Activities;

/// <summary>
/// Reads the original — the source of time and sensors — from whichever of the three formats it
/// came in (Story 8.2). The format is decided from the bytes, once, by <see cref="FileFormat"/>
/// (AD-13); every caller (the inspection, the repair, the command line) reads an original through
/// this one composition, so a fourth format added here reaches all of them at once (AD-15).
/// </summary>
public static class ActivityReader
{
    public static OriginalActivity Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var seekable = EnsureSeekable(stream);
        return FileFormat.Detect(seekable) switch
        {
            TrackFormat.Fit => FitActivityReader.Read(seekable),
            TrackFormat.Gpx => GpxActivityReader.Read(seekable),
            TrackFormat.Tcx => TcxActivityReader.Read(seekable),
            _ => throw new InvalidActivityFileException(
                DiagnosticCodes.ActivityFormatUnknown, "The original's format was not recognised; expected FIT, GPX or TCX.")
        };
    }

    public static OriginalActivity ReadFile(string path)
    {
        using var stream = System.IO.File.OpenRead(path);
        return Read(stream);
    }

    private static Stream EnsureSeekable(Stream stream)
    {
        if (stream.CanSeek)
            return stream;

        var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        buffer.Position = 0;
        return buffer;
    }
}
