using Microsoft.Extensions.Configuration;
using DDRP.WebApi.Metadata;

namespace DDRP.UnitTests.WebApi.Metadata;

public sealed class DdrpMetadataOptionsTests
{
    [Test]
    public async Task FromConfiguration_WithNoValues_ReturnsDefaults()
    {
        var configuration = new ConfigurationBuilder().Build();

        var options = DdrpMetadataOptions.FromConfiguration(
            configuration.GetSection(DdrpMetadataOptions.SectionName));

        await Assert.That(options.Component).IsEqualTo("DDRP API");
        await Assert.That(options.Service).IsEqualTo("ddrp-api");
        await Assert.That(options.License).IsEqualTo("GPL-3.0-only");
        await Assert.That(options.Version).IsEqualTo(DdrpMetadataOptions.AssemblyVersion);
        await Assert.That(options.GitCommit).IsEqualTo("unknown");
        await Assert.That(options.ReleaseTag).IsEqualTo("unknown");
        await Assert.That(options.SourceUrl).IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet");
        await Assert.That(options.SourceArchiveUrl).IsNull();
        await Assert.That(options.ChangelogUrl).IsNull();
        await Assert.That(options.BuildInstructionsUrl).IsNull();
    }

    [Test]
    public async Task AssemblyVersion_IsReleaseVersionWithoutSourceControlSuffix()
    {
        var version = DdrpMetadataOptions.AssemblyVersion;

        await Assert.That(Version.TryParse(version, out var parsed)).IsTrue();
        await Assert.That(parsed!.Build).IsGreaterThanOrEqualTo(0);
        await Assert.That(version.Contains('+')).IsFalse();
    }

    [Test]
    public async Task FromConfiguration_WithValues_ReturnsConfiguredMetadata()
    {
        var values = new Dictionary<string, string?>
        {
            ["DdrpMetadata:Component"] = "Custom API",
            ["DdrpMetadata:Service"] = "custom-service",
            ["DdrpMetadata:License"] = "MIT",
            ["DdrpMetadata:Version"] = "1.2.3",
            ["DdrpMetadata:GitCommit"] = "abc1234",
            ["DdrpMetadata:ReleaseTag"] = "v1.2.3",
            ["DdrpMetadata:BuiltAt"] = "2026-11-21T08:00:00Z",
            ["DdrpMetadata:DeployedAt"] = "2026-11-21T09:00:00Z",
            ["DdrpMetadata:SourceUrl"] = "https://example.test/custom",
            ["DdrpMetadata:Copyright"] = "Copyright Custom",
            ["DdrpMetadata:Maintainer"] = "Custom Maintainer",
            ["DdrpMetadata:Scope"] = "Custom scope",
            ["DdrpMetadata:LicenseUrl"] = "https://example.test/license",
            ["DdrpMetadata:Contact"] = "contact@example.test",
            ["DdrpMetadata:NetworkUseNote"] = "Custom network note",
            ["DdrpMetadata:SourceOfferIfDistributed"] = "Custom source offer",
            ["DdrpMetadata:SourceArchiveUrl"] = "https://example.test/archive",
            ["DdrpMetadata:ChangelogUrl"] = "https://example.test/changelog",
            ["DdrpMetadata:BuildInstructionsUrl"] = "https://example.test/build",
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var options = DdrpMetadataOptions.FromConfiguration(
            configuration.GetSection(DdrpMetadataOptions.SectionName));

        await Assert.That(options.Component).IsEqualTo("Custom API");
        await Assert.That(options.Service).IsEqualTo("custom-service");
        await Assert.That(options.License).IsEqualTo("MIT");
        await Assert.That(options.Version).IsEqualTo("1.2.3");
        await Assert.That(options.GitCommit).IsEqualTo("abc1234");
        await Assert.That(options.ReleaseTag).IsEqualTo("v1.2.3");
        await Assert.That(options.BuiltAt).IsEqualTo("2026-11-21T08:00:00Z");
        await Assert.That(options.DeployedAt).IsEqualTo("2026-11-21T09:00:00Z");
        await Assert.That(options.SourceUrl).IsEqualTo("https://example.test/custom");
        await Assert.That(options.Copyright).IsEqualTo("Copyright Custom");
        await Assert.That(options.Maintainer).IsEqualTo("Custom Maintainer");
        await Assert.That(options.Scope).IsEqualTo("Custom scope");
        await Assert.That(options.LicenseUrl).IsEqualTo("https://example.test/license");
        await Assert.That(options.Contact).IsEqualTo("contact@example.test");
        await Assert.That(options.NetworkUseNote).IsEqualTo("Custom network note");
        await Assert.That(options.SourceOfferIfDistributed).IsEqualTo("Custom source offer");
        await Assert.That(options.SourceArchiveUrl).IsEqualTo("https://example.test/archive");
        await Assert.That(options.ChangelogUrl).IsEqualTo("https://example.test/changelog");
        await Assert.That(options.BuildInstructionsUrl).IsEqualTo("https://example.test/build");
    }

    [Test]
    public async Task FromConfiguration_WithBlankValues_UsesDefaults()
    {
        var values = new Dictionary<string, string?>
        {
            ["DdrpMetadata:Component"] = " ",
            ["DdrpMetadata:Version"] = string.Empty,
            ["DdrpMetadata:SourceUrl"] = "\t",
            ["DdrpMetadata:SourceArchiveUrl"] = " ",
        };
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var options = DdrpMetadataOptions.FromConfiguration(
            configuration.GetSection(DdrpMetadataOptions.SectionName));

        await Assert.That(options.Component).IsEqualTo("DDRP API");
        await Assert.That(options.Version).IsEqualTo(DdrpMetadataOptions.AssemblyVersion);
        await Assert.That(options.SourceUrl).IsEqualTo("https://github.com/VibertJerome/ddrp-dotnet");
        await Assert.That(options.SourceArchiveUrl).IsNull();
    }
}
