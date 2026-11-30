using FitFix.Core.Diagnostics;
using FitFix.Core.Fit;

namespace FitFix.Core.Tracks;

/// <summary>Формат Еталонного треку, визначений за вмістом файлу.</summary>
public enum TrackFormat
{
    Fit,
    Gpx,
    Tcx
}

/// <summary>
/// Визначає формат Еталонного треку за вмістом, а не за розширенням (PRD §4.1),
/// і віддає готовий <see cref="ReferenceTrack"/>.
/// </summary>
public static class TrackReader
{
    /// <summary>
    /// Reads the track and normalises it with the de-duplication spacing from
    /// <paramref name="options"/>; no threshold is defaulted here (AD-10).
    /// </summary>
    public static ReferenceTrack ReadReferenceTrack(Stream stream, AlignmentOptions options) =>
        ReadReferenceTrack(stream, options, out _);

    /// <inheritdoc cref="ReadReferenceTrack(Stream, AlignmentOptions)"/>
    /// <param name="format">
    /// The format recognised from the file's own content. The overload exists so that a caller
    /// which has to name the format — the inspect endpoint does — still reads the track through
    /// this one composition: a step added here reaches every caller at once (AD-15).
    /// </param>
    public static ReferenceTrack ReadReferenceTrack(Stream stream, AlignmentOptions options, out TrackFormat format) =>
        ReadReferenceTrack(stream, options, TrackSegmentsMode.Joined, out format);

    /// <summary>
    /// Reads the track, keeping a GPX's segments apart as parts when the caller says so (Story 7.2).
    /// An explicit overload and not an optional argument: the mode decides what a file means, so an
    /// omitted argument must not be able to change it (AD-10).
    /// </summary>
    public static ReferenceTrack ReadReferenceTrack(
        Stream stream,
        AlignmentOptions options,
        TrackSegmentsMode segments,
        out TrackFormat format)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (segments == TrackSegmentsMode.Separate)
        {
            ArgumentNullException.ThrowIfNull(stream);
            var seekable = EnsureSeekable(stream);
            format = DetectFormat(seekable);
            seekable.Position = 0;

            if (format == TrackFormat.Gpx)
            {
                var parts = GpxTrackReader.ReadSegments(seekable);
                if (parts.Count > 1)
                    return ReferenceTrack.FromParts(parts, options);
            }

            seekable.Position = 0;
            return ReferenceTrack.FromPoints(ReadPoints(seekable, out format), options);
        }

        var points = ReadPoints(stream, out format);
        return ReferenceTrack.FromPoints(points, options);
    }

    public static IReadOnlyList<TrackPoint> ReadPoints(Stream stream, out TrackFormat format)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var seekable = EnsureSeekable(stream);
        format = DetectFormat(seekable);
        seekable.Position = 0;

        return format switch
        {
            TrackFormat.Fit => FitTrackReader.Read(seekable),
            TrackFormat.Gpx => GpxTrackReader.Read(seekable),
            TrackFormat.Tcx => TcxTrackReader.Read(seekable),
            _ => throw new InvalidTrackFileException(
                DiagnosticCodes.TrackFormatUnknown, $"Unsupported track format: {format}.")
        };
    }

    /// <inheritdoc cref="ReadReferenceTrack(Stream, AlignmentOptions)"/>
    public static ReferenceTrack ReadReferenceTrackFile(string path, AlignmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        using var stream = System.IO.File.OpenRead(path);
        return ReadReferenceTrack(stream, options);
    }

    private static TrackFormat DetectFormat(Stream stream)
    {
        stream.Position = 0;
        var header = new byte[512];
        var read = stream.Read(header, 0, header.Length);

        // FIT: байти 8..11 заголовка — ".FIT".
        if (read >= 12 && header[8] == '.' && header[9] == 'F' && header[10] == 'I' && header[11] == 'T')
            return TrackFormat.Fit;

        var text = System.Text.Encoding.UTF8.GetString(header, 0, read);
        if (text.Contains("<gpx", StringComparison.OrdinalIgnoreCase))
            return TrackFormat.Gpx;
        if (text.Contains("TrainingCenterDatabase", StringComparison.OrdinalIgnoreCase))
            return TrackFormat.Tcx;

        throw new InvalidTrackFileException(
            DiagnosticCodes.TrackFormatUnknown, "The track format was not recognised; expected FIT, GPX or TCX.");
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
