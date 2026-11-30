using System.Globalization;
using System.Xml.Linq;
using FitFix.Core.Diagnostics;

namespace FitFix.Core.Activities;

/// <summary>
/// What the GPX and the TCX readers of an activity share: loading with a code on failure, and
/// reading one value out of an element by its local name — exporters add their own namespaces and
/// versions, and the activity is in whichever of them it came from (Story 8.2).
/// </summary>
internal static class ActivityXml
{
    /// <summary>Broken XML is a refusal with a code, not an exception without one (AD-18).</summary>
    public static XDocument Load(Stream stream, string format)
    {
        try
        {
            return XDocument.Load(stream);
        }
        catch (System.Xml.XmlException exception)
        {
            throw new InvalidActivityFileException(
                DiagnosticCodes.ActivityFormatUnknown, $"The {format} file is not well-formed XML.", exception);
        }
    }

    /// <summary>The first descendant with this local name, or null.</summary>
    public static XElement? Descendant(XElement parent, string localName) =>
        parent.Descendants().FirstOrDefault(e => e.Name.LocalName == localName);

    /// <summary>The first direct child with this local name, or null.</summary>
    public static XElement? Child(XElement parent, string localName) =>
        parent.Elements().FirstOrDefault(e => e.Name.LocalName == localName);

    /// <summary>A UTC instant, with or without a designator (one without is read as UTC).</summary>
    public static DateTime? Time(string? raw) =>
        DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? DateTime.SpecifyKind(parsed.UtcDateTime, DateTimeKind.Utc)
            : null;

    public static double? Number(string? raw) =>
        double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
            ? value
            : null;

    /// <summary>A whole number that fits in <typeparamref name="T"/>, or null: a sensor value out of range is no value.</summary>
    public static byte? Byte(string? raw) =>
        Number(raw) is { } value && Math.Round(value) is >= 0 and <= byte.MaxValue ? (byte)Math.Round(value) : null;

    public static ushort? UShort(string? raw) =>
        Number(raw) is { } value && Math.Round(value) is >= 0 and <= ushort.MaxValue ? (ushort)Math.Round(value) : null;

    public static sbyte? SByte(string? raw) =>
        Number(raw) is { } value && Math.Round(value) is >= sbyte.MinValue and <= sbyte.MaxValue ? (sbyte)Math.Round(value) : null;

    /// <summary>The sport named by a free-text label, which is how GPX and TCX name it.</summary>
    public static SportKind Sport(string? label)
    {
        if (label is null)
            return SportKind.Other;

        var lowered = label.Trim().ToLowerInvariant();
        if (lowered.Contains("run") || lowered.Contains("jog"))
            return SportKind.Running;
        if (lowered.Contains("cycl") || lowered.Contains("bik") || lowered.Contains("ride"))
            return SportKind.Cycling;
        return SportKind.Other;
    }
}
