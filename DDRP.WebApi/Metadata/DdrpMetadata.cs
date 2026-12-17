using System.Globalization;
using System.Reflection;
using System.Text.Json.Serialization;
using DDRP.WebApi.Metadata;

namespace DDRP.WebApi.Metadata;

internal sealed class DdrpMetadataOptions
{
    public const string SectionName = "DdrpMetadata";

    public string Component { get; set; } = "DDRP API";

    public string Service { get; set; } = "ddrp-api";

    public string License { get; set; } = "GPL-3.0-only";

    /// <summary>
    /// Release version compiled into the assembly from the <c>Version</c> property of <c>Directory.Build.props</c>,
    /// which is its only source. The source-control suffix that the SDK may append after <c>+</c> is removed.
    /// </summary>
    public static string AssemblyVersion { get; } = ReadAssemblyVersion();

    /// <summary>Running version; the assembly version unless the configuration overrides it.</summary>
    public string Version { get; set; } = AssemblyVersion;

    public string GitCommit { get; set; } = "unknown";

    public string ReleaseTag { get; set; } = "unknown";

    public string BuiltAt { get; set; } = "unknown";

    public string DeployedAt { get; set; } = "unknown";

    public string SourceUrl { get; set; } = "https://github.com/VibertJerome/ddrp-dotnet";

    public string Copyright { get; set; } = "Copyright (c) CTIFL et contributeurs";

    public string Maintainer { get; set; } = "CTIFL";

    public string Scope { get; set; } = "Moteur DDRP exposé en API séparée";

    public string LicenseUrl { get; set; } = "https://www.gnu.org/licenses/gpl-3.0.html";

    public string Contact { get; set; } = "opensource@ctifl.fr";

    public string NetworkUseNote { get; set; } = "This endpoint provides source and version information for transparency.";

    public string SourceOfferIfDistributed { get; set; } =
        "If object code, container images, or packages are conveyed to third parties, the corresponding source is provided at the URLs above.";

    public string? SourceArchiveUrl { get; set; }

    public string? ChangelogUrl { get; set; }

    public string? BuildInstructionsUrl { get; set; }

    public static DdrpMetadataOptions FromConfiguration(IConfigurationSection section)
    {
        var options = new DdrpMetadataOptions();

        options.Component = ValueOrDefault(section[nameof(Component)], options.Component);
        options.Service = ValueOrDefault(section[nameof(Service)], options.Service);
        options.License = ValueOrDefault(section[nameof(License)], options.License);
        options.Version = ValueOrDefault(section[nameof(Version)], options.Version);
        options.GitCommit = ValueOrDefault(section[nameof(GitCommit)], options.GitCommit);
        options.ReleaseTag = ValueOrDefault(section[nameof(ReleaseTag)], options.ReleaseTag);
        options.BuiltAt = ValueOrDefault(section[nameof(BuiltAt)], options.BuiltAt);
        options.DeployedAt = ValueOrDefault(section[nameof(DeployedAt)], options.DeployedAt);
        options.SourceUrl = ValueOrDefault(section[nameof(SourceUrl)], options.SourceUrl);
        options.Copyright = ValueOrDefault(section[nameof(Copyright)], options.Copyright);
        options.Maintainer = ValueOrDefault(section[nameof(Maintainer)], options.Maintainer);
        options.Scope = ValueOrDefault(section[nameof(Scope)], options.Scope);
        options.LicenseUrl = ValueOrDefault(section[nameof(LicenseUrl)], options.LicenseUrl);
        options.Contact = ValueOrDefault(section[nameof(Contact)], options.Contact);
        options.NetworkUseNote = ValueOrDefault(section[nameof(NetworkUseNote)], options.NetworkUseNote);
        options.SourceOfferIfDistributed = ValueOrDefault(section[nameof(SourceOfferIfDistributed)], options.SourceOfferIfDistributed);
        options.SourceArchiveUrl = EmptyToNull(section[nameof(SourceArchiveUrl)]);
        options.ChangelogUrl = EmptyToNull(section[nameof(ChangelogUrl)]);
        options.BuildInstructionsUrl = EmptyToNull(section[nameof(BuildInstructionsUrl)]);

        return options;
    }

    private static string ReadAssemblyVersion()
    {
        var assembly = typeof(DdrpMetadataOptions).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (string.IsNullOrWhiteSpace(informational))
        {
            return assembly.GetName().Version?.ToString(3) ?? "unknown";
        }

        var suffix = informational.IndexOf('+', StringComparison.Ordinal);
        return suffix < 0 ? informational : informational[..suffix];
    }

    private static string ValueOrDefault(string? value, string defaultValue)
    {
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value;
    }

    private static string? EmptyToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}

internal static class DdrpMetadataResponses
{
    public static DdrpVersionResponse CreateVersion(DdrpMetadataOptions metadata)
    {
        return new DdrpVersionResponse(
            metadata.Component,
            metadata.License,
            metadata.Version,
            metadata.GitCommit,
            metadata.ReleaseTag,
            metadata.BuiltAt,
            metadata.DeployedAt,
            metadata.SourceUrl);
    }

    public static DdrpHealthResponse CreateHealth(DdrpMetadataOptions metadata, DateTimeOffset? now = null)
    {
        return new DdrpHealthResponse(
            "ok",
            metadata.Service,
            metadata.Version,
            FormatUtc(now ?? DateTimeOffset.UtcNow));
    }

    public static DdrpOpenSourceResponse CreateOpenSource(DdrpMetadataOptions metadata)
    {
        var releaseUrl = CreateReleaseUrl(metadata.SourceUrl, metadata.ReleaseTag);

        return new DdrpOpenSourceResponse(
            metadata.Component,
            metadata.License,
            metadata.Copyright,
            metadata.Maintainer,
            metadata.Version,
            metadata.GitCommit,
            metadata.ReleaseTag,
            metadata.DeployedAt,
            metadata.Scope,
            metadata.SourceUrl,
            metadata.SourceArchiveUrl ?? CreateSourceArchiveUrl(metadata.SourceUrl, metadata.ReleaseTag),
            metadata.LicenseUrl,
            metadata.ChangelogUrl ?? releaseUrl,
            metadata.BuildInstructionsUrl ?? releaseUrl,
            metadata.Contact,
            metadata.NetworkUseNote,
            metadata.SourceOfferIfDistributed);
    }

    private static string FormatUtc(DateTimeOffset value)
    {
        return value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }

    private static string CreateReleaseUrl(string sourceUrl, string releaseTag)
    {
        return IsKnown(releaseTag) ? $"{TrimTrailingSlash(sourceUrl)}/releases/tag/{releaseTag}" : "unknown";
    }

    private static string CreateSourceArchiveUrl(string sourceUrl, string releaseTag)
    {
        return IsKnown(releaseTag) ? $"{TrimTrailingSlash(sourceUrl)}/archive/refs/tags/{releaseTag}.tar.gz" : "unknown";
    }

    private static bool IsKnown(string value)
    {
        return !string.IsNullOrWhiteSpace(value) && !string.Equals(value, "unknown", StringComparison.OrdinalIgnoreCase);
    }

    private static string TrimTrailingSlash(string value)
    {
        return value.TrimEnd('/');
    }
}

internal sealed record DdrpVersionResponse(
    [property: JsonPropertyName("component")] string Component,
    [property: JsonPropertyName("license")] string License,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("git_commit")] string GitCommit,
    [property: JsonPropertyName("release_tag")] string ReleaseTag,
    [property: JsonPropertyName("built_at")] string BuiltAt,
    [property: JsonPropertyName("deployed_at")] string DeployedAt,
    [property: JsonPropertyName("source_url")] string SourceUrl);

internal sealed record DdrpHealthResponse(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("service")] string Service,
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("time")] string Time);

internal sealed record DdrpOpenSourceResponse(
    [property: JsonPropertyName("component")] string Component,
    [property: JsonPropertyName("license")] string License,
    [property: JsonPropertyName("copyright")] string Copyright,
    [property: JsonPropertyName("maintainer")] string Maintainer,
    [property: JsonPropertyName("running_version")] string RunningVersion,
    [property: JsonPropertyName("git_commit")] string GitCommit,
    [property: JsonPropertyName("release_tag")] string ReleaseTag,
    [property: JsonPropertyName("deployed_at")] string DeployedAt,
    [property: JsonPropertyName("scope")] string Scope,
    [property: JsonPropertyName("source_url")] string SourceUrl,
    [property: JsonPropertyName("source_archive_url")] string SourceArchiveUrl,
    [property: JsonPropertyName("license_url")] string LicenseUrl,
    [property: JsonPropertyName("changelog_url")] string ChangelogUrl,
    [property: JsonPropertyName("build_instructions_url")] string BuildInstructionsUrl,
    [property: JsonPropertyName("contact")] string Contact,
    [property: JsonPropertyName("network_use_note")] string NetworkUseNote,
    [property: JsonPropertyName("source_offer_if_distributed")] string SourceOfferIfDistributed);
