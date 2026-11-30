using System.Text.Json;

namespace Memoria.ToDo.Shared.Platform;

/// <summary>One app's rule for which of this repository's GitHub releases are its own.</summary>
public sealed class ReleaseRule
{
    /// <summary>This repository's address on GitHub.</summary>
    public const string RepositoryUrl = "https://github.com/RazMake/Memoria-ToDo";

    private static readonly Lazy<(ReleaseRule Desktop, ReleaseRule Android)> Rules = new(Read);

    private readonly string _tagPrefix;

    private ReleaseRule(string tagPrefix, int? maximumReleaseFeeds)
    {
        _tagPrefix = tagPrefix;
        MaximumReleaseFeeds = maximumReleaseFeeds;
    }

    public static ReleaseRule Desktop => Rules.Value.Desktop;

    public static ReleaseRule Android => Rules.Value.Android;

    /// <summary>The most releases the app keeps after paging, or null when it has no limit.</summary>
    public int? MaximumReleaseFeeds { get; }

    /// <summary>
    /// The release's version when its tag is this app's and it's published and not a prerelease; otherwise null.
    /// Throws ArgumentNullException when tag is null.
    /// </summary>
    public ReleaseVersion? VersionOf(string tag, bool draft, bool prerelease)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (draft || prerelease || !tag.StartsWith(_tagPrefix, StringComparison.Ordinal)) return null;
        return ReleaseVersion.Parse(tag[_tagPrefix.Length..]);
    }

    private static (ReleaseRule, ReleaseRule) Read() => (ReadPlatform("desktop"), ReadPlatform("android"));

    private static ReleaseRule ReadPlatform(string name)
    {
        var platform = ReleaseMetadata.Platform(name);
        var prefix = platform.GetProperty("tagPrefix").GetString()
            ?? throw new JsonException($"The {name} tag prefix is missing.");
        int? maximumFeeds = null;
        if (platform.TryGetProperty("maximumReleaseFeeds", out var limit))
        {
            maximumFeeds = limit.GetInt32();
            if (maximumFeeds <= 0) throw new JsonException($"The {name} release-feed limit must be positive.");
        }
        return new ReleaseRule(prefix, maximumFeeds);
    }
}
