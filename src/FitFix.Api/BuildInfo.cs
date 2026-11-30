using System.Text.RegularExpressions;

namespace FitFix.Api;

/// <summary>
/// Which build is running: the short commit and the day it was built, as the image's build
/// arguments name them (Story 8.1). The one place the pair is read, so the page's footer and
/// <c>/health</c> cannot state two different commits; the page asks <c>/health</c> and holds no
/// copy of its own.
///
/// A local run has neither, and says so with nulls rather than a made-up value.
/// </summary>
public sealed partial class BuildInfo
{
    /// <summary>The short commit, set by the image (<c>ENV</c> from the build argument).</summary>
    public const string VersionKey = "FITFIX_VERSION";

    /// <summary>The build day as <c>yyyy-MM-dd</c>, set the same way.</summary>
    public const string BuiltOnKey = "FITFIX_BUILT_ON";

    /// <summary>Null when the build did not say, which is every build but the deployed image.</summary>
    public string? Version { get; }

    /// <summary>Null when the build did not say.</summary>
    public string? BuiltOn { get; }

    private BuildInfo(string? version, string? builtOn)
    {
        Version = version;
        BuiltOn = builtOn;
    }

    /// <summary>
    /// Reads the pair. A value that is not a plain token (a commit is hex, a day is digits and
    /// dashes) is treated as not said: the footer is shown to everyone, and what it shows is the
    /// operator's argument, not a place to put a sentence.
    /// </summary>
    public static BuildInfo From(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return new BuildInfo(
            Token(configuration[VersionKey]),
            Token(configuration[BuiltOnKey]));
    }

    private static string? Token(string? value)
    {
        var trimmed = value?.Trim();
        return trimmed is { Length: > 0 and <= 40 } && PlainToken().IsMatch(trimmed) ? trimmed : null;
    }

    [GeneratedRegex("^[A-Za-z0-9._-]+$")]
    private static partial Regex PlainToken();
}
