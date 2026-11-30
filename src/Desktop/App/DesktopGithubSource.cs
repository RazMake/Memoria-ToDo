using Memoria.ToDo.Shared.Platform;
using Serilog;
using System.Text.Json;
using System.Text.Json.Serialization;
using Velopack.Sources;

namespace Memoria.ToDo.Desktop.App;

internal sealed class DesktopGithubSource : GithubSource
{
    private static readonly JsonSerializerOptions ReleaseJson = new() { RespectRequiredConstructorParameters = true };
    private readonly ILogger _logger;

    public DesktopGithubSource(string repositoryUrl, ILogger logger, IFileDownloader? downloader = null)
        : base(repositoryUrl, accessToken: null, prerelease: false, downloader)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    protected override async Task<GithubRelease[]> GetReleases(bool includePrereleases)
    {
        _logger.Information("Reading desktop releases from {Repository}", RepoUri.ToString());
        const int pageSize = 100;
        var maximumFeeds = ReleaseRule.Desktop.MaximumReleaseFeeds ?? int.MaxValue;
        var found = new PriorityQueue<GithubRelease, ReleaseVersion>();
        var discarded = 0;
        for (var page = 1; ; page++)
        {
            var uri = new Uri(GetApiBaseUrl(RepoUri), $"repos{RepoUri.AbsolutePath}/releases?per_page={pageSize}&page={page}");
            var response = await Downloader.DownloadString(uri.ToString(), GetRequestHeaders("application/vnd.github.v3+json")).ConfigureAwait(false);
            var releases = JsonSerializer.Deserialize<TaggedRelease[]>(response, ReleaseJson)
                ?? throw new JsonException("GitHub returned a null release list.");
            foreach (var release in releases)
            {
                if (release is null || release.Tag is null || release.Assets is null)
                    throw new JsonException("GitHub returned an incomplete release.");
                if (ReleaseRule.Desktop.VersionOf(release.Tag, release.Draft, release.Prerelease) is { } version)
                {
                    if (found.Count < maximumFeeds) found.Enqueue(release, version);
                    else
                    {
                        found.EnqueueDequeue(release, version);
                        discarded++;
                    }
                }
                else discarded++;
            }
            if (releases.Length < pageSize) break;
        }
        _logger.Debug("Selected up to {Limit} highest desktop versions, excluding drafts and prereleases; discarded {Discarded} from {Repository}",
            maximumFeeds, discarded, RepoUri.ToString());
        _logger.Information("Read {Count} desktop releases from {Repository}", found.Count, RepoUri.ToString());
        return [.. found.UnorderedItems.Select(item => item.Element).OrderByDescending(release => release.PublishedAt)];
    }

    private sealed class TaggedRelease : GithubRelease
    {
        [JsonConstructor]
        public TaggedRelease(string tag, bool draft, bool prerelease)
        {
            Tag = tag ?? throw new JsonException("GitHub returned a null release tag.");
            Draft = draft;
            Prerelease = prerelease;
        }

        [JsonRequired, JsonPropertyName("tag_name")]
        public string? Tag { get; set; }

        [JsonRequired, JsonPropertyName("draft")]
        public bool Draft { get; set; }
    }
}
