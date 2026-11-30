using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace FitFix.Api.Tests;

/// <summary>
/// Story 8.1: the footer's version is the service's own, read once from the image's build
/// arguments and stated by <c>/health</c>. A local run says nothing rather than something made up.
/// </summary>
public class BuildInfoTests
{
    [Fact]
    public void The_commit_and_the_day_are_read_as_the_image_names_them()
    {
        var build = BuildInfo.From(Configuration(
            (BuildInfo.VersionKey, "44e3ef3"),
            (BuildInfo.BuiltOnKey, "2026-11-30")));

        Assert.Equal("44e3ef3", build.Version);
        Assert.Equal("2026-11-30", build.BuiltOn);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a commit with spaces")]
    [InlineData("<script>")]
    [InlineData("0123456789012345678901234567890123456789x")]
    public void Anything_that_is_not_a_plain_token_is_treated_as_not_said(string? configured)
    {
        var build = BuildInfo.From(Configuration(
            (BuildInfo.VersionKey, configured),
            (BuildInfo.BuiltOnKey, configured)));

        Assert.Null(build.Version);
        Assert.Null(build.BuiltOn);
    }

    [Fact]
    public async Task Health_states_the_build_the_image_was_given()
    {
        using var host = new ApiHost(settings: [$"{BuildInfo.VersionKey}=44e3ef3", $"{BuildInfo.BuiltOnKey}=2026-11-30"]);

        using var response = await host.Client.GetAsync("/health");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("44e3ef3", document.RootElement.GetProperty("version").GetString());
        Assert.Equal("2026-11-30", document.RootElement.GetProperty("builtOn").GetString());
    }

    [Fact]
    public async Task Health_of_a_local_run_has_no_build()
    {
        using var host = new ApiHost();

        using var response = await host.Client.GetAsync("/health");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("version").ValueKind);
        Assert.Equal(JsonValueKind.Null, document.RootElement.GetProperty("builtOn").ValueKind);
    }

    private static IConfiguration Configuration(params (string Key, string? Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting => new KeyValuePair<string, string?>(setting.Key, setting.Value)))
            .Build();
}
