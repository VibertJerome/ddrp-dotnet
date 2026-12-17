using System.Text.Json;
using DDRP.WebApi.Metadata;

namespace DDRP.UnitTests.WebApi.Metadata;

public sealed class DdrpMetadataResponsesTests
{
    [Test]
    public async Task CreateHealth_ReturnsExpectedContract()
    {
        var metadata = new DdrpMetadataOptions
        {
            Version = "2.1.0-ctifl",
        };
        var now = DateTimeOffset.Parse("2026-04-21T10:32:00Z");

        var response = DdrpMetadataResponses.CreateHealth(metadata, now);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(response));
        var root = document.RootElement;

        await Assert.That(root.GetProperty("status").GetString()).IsEqualTo("ok");
        await Assert.That(root.GetProperty("service").GetString()).IsEqualTo("ddrp-api");
        await Assert.That(root.GetProperty("version").GetString()).IsEqualTo("2.1.0-ctifl");
        await Assert.That(root.GetProperty("time").GetString()).IsEqualTo("2026-04-21T10:32:00Z");
    }

    [Test]
    public async Task CreateVersion_ReturnsConfiguredSnakeCaseContract()
    {
        var metadata = CreateConfiguredMetadata();

        var response = DdrpMetadataResponses.CreateVersion(metadata);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(response));
        var root = document.RootElement;

        await Assert.That(root.GetProperty("component").GetString()).IsEqualTo("DDRP API");
        await Assert.That(root.GetProperty("license").GetString()).IsEqualTo("GPL-3.0-only");
        await Assert.That(root.GetProperty("version").GetString()).IsEqualTo("2.1.0-ctifl");
        await Assert.That(root.GetProperty("git_commit").GetString()).IsEqualTo("def5678");
        await Assert.That(root.GetProperty("release_tag").GetString()).IsEqualTo("v2.1.0-ctifl.1");
        await Assert.That(root.GetProperty("built_at").GetString()).IsEqualTo("2026-04-21T09:12:00Z");
        await Assert.That(root.GetProperty("deployed_at").GetString()).IsEqualTo("2026-04-21T10:30:00Z");
        await Assert.That(root.GetProperty("source_url").GetString()).IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet");
    }

    [Test]
    public async Task CreateOpenSource_ReturnsGplAndReleaseDerivedUrls()
    {
        var metadata = CreateConfiguredMetadata();

        var response = DdrpMetadataResponses.CreateOpenSource(metadata);
        using var document = JsonDocument.Parse(JsonSerializer.Serialize(response));
        var root = document.RootElement;

        await Assert.That(root.GetProperty("component").GetString()).IsEqualTo("DDRP API");
        await Assert.That(root.GetProperty("license").GetString()).IsEqualTo("GPL-3.0-only");
        await Assert.That(root.GetProperty("maintainer").GetString()).IsEqualTo("CTIFL");
        await Assert.That(root.GetProperty("running_version").GetString()).IsEqualTo("2.1.0-ctifl");
        await Assert.That(root.GetProperty("git_commit").GetString()).IsEqualTo("def5678");
        await Assert.That(root.GetProperty("release_tag").GetString()).IsEqualTo("v2.1.0-ctifl.1");
        await Assert.That(root.GetProperty("source_url").GetString()).IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet");
        await Assert.That(root.GetProperty("source_archive_url").GetString())
            .IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet/archive/refs/tags/v2.1.0-ctifl.1.tar.gz");
        await Assert.That(root.GetProperty("license_url").GetString()).IsEqualTo("https://www.gnu.org/licenses/gpl-3.0.html");
        await Assert.That(root.GetProperty("changelog_url").GetString())
            .IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet/releases/tag/v2.1.0-ctifl.1");
        await Assert.That(root.GetProperty("build_instructions_url").GetString())
            .IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet/releases/tag/v2.1.0-ctifl.1");
    }

    [Arguments("2026-11-21T12:30:45+02:00", "2026-11-21T10:30:45Z")]
    [Arguments("2026-11-21T12:30:45-05:00", "2026-11-21T17:30:45Z")]
    [Arguments("2026-11-21T12:30:45Z", "2026-11-21T12:30:45Z")]
    [Test]
    public async Task CreateHealth_WithOffset_ReturnsUtcTimestamp(string timestamp, string expected)
    {
        var metadata = new DdrpMetadataOptions();

        var response = DdrpMetadataResponses.CreateHealth(
            metadata,
            DateTimeOffset.Parse(timestamp));

        await Assert.That(response.Time).IsEqualTo(expected);
    }

    [Test]
    public async Task CreateOpenSource_WithUnknownRelease_ReturnsUnknownDerivedUrls()
    {
        var metadata = new DdrpMetadataOptions
        {
            SourceUrl = "https://example.test/project/",
            ReleaseTag = "unknown",
        };

        var response = DdrpMetadataResponses.CreateOpenSource(metadata);

        await Assert.That(response.SourceArchiveUrl).IsEqualTo("unknown");
        await Assert.That(response.ChangelogUrl).IsEqualTo("unknown");
        await Assert.That(response.BuildInstructionsUrl).IsEqualTo("unknown");
    }

    [Test]
    public async Task CreateOpenSource_WithExplicitUrls_PreservesOverrides()
    {
        var metadata = new DdrpMetadataOptions
        {
            ReleaseTag = "v1.0.0",
            SourceArchiveUrl = "https://example.test/archive.zip",
            ChangelogUrl = "https://example.test/changelog.html",
            BuildInstructionsUrl = "https://example.test/build.html",
        };

        var response = DdrpMetadataResponses.CreateOpenSource(metadata);

        await Assert.That(response.SourceArchiveUrl).IsEqualTo("https://example.test/archive.zip");
        await Assert.That(response.ChangelogUrl).IsEqualTo("https://example.test/changelog.html");
        await Assert.That(response.BuildInstructionsUrl).IsEqualTo("https://example.test/build.html");
    }

    [Test]
    public async Task CreateOpenSource_WithTrailingSlash_TrimsSourceUrl()
    {
        var metadata = new DdrpMetadataOptions
        {
            SourceUrl = "https://example.test/project///",
            ReleaseTag = "v1.0.0",
        };

        var response = DdrpMetadataResponses.CreateOpenSource(metadata);

        await Assert.That(response.SourceArchiveUrl)
            .IsEqualTo("https://example.test/project/archive/refs/tags/v1.0.0.tar.gz");
        await Assert.That(response.ChangelogUrl)
            .IsEqualTo("https://example.test/project/releases/tag/v1.0.0");
    }

    private static DdrpMetadataOptions CreateConfiguredMetadata()
    {
        return new DdrpMetadataOptions
        {
            Version = "2.1.0-ctifl",
            GitCommit = "def5678",
            ReleaseTag = "v2.1.0-ctifl.1",
            BuiltAt = "2026-04-21T09:12:00Z",
            DeployedAt = "2026-04-21T10:30:00Z",
        };
    }
}
