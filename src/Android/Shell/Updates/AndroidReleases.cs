using System.Text.Json;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Reads this repository's GitHub releases, 100 at a time, and finds the highest of the Android app's own: published, not a
/// prerelease, with a tag the shared <see cref="ReleaseRule.Android"/> accepts, and exactly one <c>.apk</c> file.
/// </summary>
internal static class AndroidReleases
{
    private const int PageSize = 100;

    /// <summary>
    /// The highest release, or null when there is none. Throws <see cref="HttpRequestException"/> when GitHub answers with an
    /// error or can't be reached, and <see cref="JsonException"/> when an answer isn't a list of releases.
    /// </summary>
    public static async Task<UpdateOffer?> NewestAsync(HttpClient github, Serilog.ILogger logger)
    {
        var repository = new Uri(ReleaseRule.RepositoryUrl).AbsolutePath;
        UpdateOffer? best = null;
        var read = 0;
        for (var page = 1; ; page++)
        {
            using var response = await github.GetAsync($"https://api.github.com/repos{repository}/releases?per_page={PageSize}&page={page}");
            response.EnsureSuccessStatusCode();
            using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            var releases = json.RootElement;
            if (releases.ValueKind != JsonValueKind.Array) throw new JsonException("GitHub's answer isn't a list of releases.");
            foreach (var release in releases.EnumerateArray())
            {
                read++;
                if (OfferOf(release, logger) is { } offer && (best is null || offer.Version.CompareTo(best.Version) > 0)) best = offer;
            }

            if (releases.GetArrayLength() < PageSize) break;
        }

        logger.Debug("Read {Count} releases; the highest of the Android app's own is {Version}", read, best?.Label ?? "none");
        return best;
    }

    private static UpdateOffer? OfferOf(JsonElement release, Serilog.ILogger logger)
    {
        if (release.ValueKind != JsonValueKind.Object) throw new JsonException("A release isn't an object.");
        var tag = Text(release, "tag_name");
        if (ReleaseRule.Android.VersionOf(tag, Flag(release, "draft"), Flag(release, "prerelease")) is not { } version) return null;

        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            throw new JsonException($"The release {tag} has no list of files.");
        UpdateOffer? found = null;
        var apks = 0;
        foreach (var asset in assets.EnumerateArray())
        {
            var name = Text(asset, "name");
            if (!name.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) continue;
            apks++;
            var digest = asset.TryGetProperty("digest", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            if (!asset.TryGetProperty("size", out var size) || !size.TryGetInt64(out var bytes))
                throw new JsonException($"The file {name} has no size.");
            found = new UpdateOffer(version, name, Text(asset, "browser_download_url"), bytes, digest);
        }

        if (apks == 1) return found;
        logger.Debug("The release {Tag} is skipped: it has {Count} APK files, not one", tag, apks);
        return null;
    }

    private static string Text(JsonElement owner, string name) =>
        owner.ValueKind == JsonValueKind.Object && owner.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()!
            : throw new JsonException($"A \"{name}\" text is missing.");

    private static bool Flag(JsonElement owner, string name) =>
        owner.TryGetProperty(name, out var value) && (value.ValueKind is JsonValueKind.True or JsonValueKind.False)
            ? value.GetBoolean()
            : throw new JsonException($"A \"{name}\" flag is missing.");
}
