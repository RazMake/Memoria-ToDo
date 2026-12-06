using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Memoria.ToDo.Desktop.Configure;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// This app's part of repositories.json, the list of clones both apps share, in the format docs/architecture/multi-app-sync.md
/// gives. It reads the file just before each write, keeps everything it doesn't own, and replaces the file whole. A file it
/// can't read or use is left alone and logged as an Error; <see cref="Record"/> doesn't throw for it. It also lists, for
/// Configure, the repositories other apps use that this app isn't in.
/// </summary>
internal sealed class RepositoriesFile(IFileSystem files, string path, ILogger logger) : ISharedRepositories
{
    private const string AppKey = "memoria-todo";
    private const string ObsidianKey = "memoria-obsidian";
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly object _gate = new();

    /// <summary>Records this app's clone under the remote address, and removes this app from every other entry.</summary>
    public void Record(string localPath, string remoteUrl)
    {
        ArgumentNullException.ThrowIfNull(localPath);
        ArgumentNullException.ThrowIfNull(remoteUrl);

        lock (_gate)
        {
            if (!TryLoad(out var root))
            {
                return;
            }

            bool changed;
            try
            {
                changed = Apply(root, localPath, remoteUrl);
            }
            catch (InvalidDataException error)
            {
                logger.Error(error, "Left {Path} unchanged because it isn't a usable repositories file", path);
                return;
            }

            if (!changed)
            {
                logger.Debug("{Path} already records {LocalPath} for {RemoteUrl}", path, localPath, remoteUrl);
                return;
            }

            try
            {
                files.WriteFile(path, JsonSerializer.SerializeToUtf8Bytes(root, WriteOptions));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                logger.Error(error, "Couldn't write {Path}", path);
                return;
            }

            logger.Information("Recorded {LocalPath} for {RemoteUrl} in {Path}", localPath, remoteUrl, path);
        }
    }

    private bool TryLoad(out JsonObject root)
    {
        byte[]? bytes;
        try
        {
            bytes = ReadIfPresent();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Error(error, "Couldn't read {Path}", path);
            root = null!;
            return false;
        }

        if (bytes is null)
        {
            root = new JsonObject { ["version"] = CurrentVersion, ["repositories"] = new JsonArray() };
            return true;
        }

        try
        {
            root = ParseRoot(bytes);
            return true;
        }
        catch (InvalidDataException error)
        {
            logger.Error(error, "Left {Path} unchanged because it isn't a usable repositories file", path);
            root = null!;
            return false;
        }
    }

    /// <summary>
    /// The repositories other Memoria apps use that this app isn't in, in the file's order. Reads only. No file gives an
    /// empty list.
    /// </summary>
    /// <exception cref="InvalidDataException">The file's content isn't usable.</exception>
    /// <exception cref="IOException">The file can't be read.</exception>
    public IReadOnlyList<SharedRepository> ReadUnlinked()
    {
        byte[]? bytes;
        try
        {
            bytes = ReadIfPresent();
        }
        catch (UnauthorizedAccessException error)
        {
            throw new IOException($"Couldn't read {path}: {error.Message}", error);
        }

        if (bytes is null)
        {
            logger.Debug("{Path} doesn't exist, so no repository is shared", path);
            return [];
        }

        var repositories = RepositoryList(ParseRoot(bytes));
        var unlinked = new List<SharedRepository>();
        foreach (var node in repositories)
        {
            var (address, apps) = ReadEntry(node);
            if (!apps.ContainsKey(AppKey))
            {
                unlinked.Add(new SharedRepository(address, [.. apps.Select(app => DisplayName(app.Key))]));
            }
        }

        logger.Debug("{Path} holds {Count} repositories and hides {Hidden} this app is in", path, repositories.Count, repositories.Count - unlinked.Count);
        return unlinked;
    }

    private static string DisplayName(string appKey) => appKey == ObsidianKey ? "Obsidian" : appKey;

    // The shape checks both reading and recording share. Each throws InvalidDataException for content that isn't usable.
    private static JsonObject ParseRoot(byte[] bytes)
    {
        JsonObject root;
        try
        {
            root = JsonNode.Parse(bytes) as JsonObject ?? throw new InvalidDataException("The file isn't a JSON object.");
        }
        catch (Exception error) when (error is JsonException or ArgumentException)
        {
            throw new InvalidDataException("The file isn't valid JSON.", error);
        }

        if (!IsVersionOne(root))
        {
            throw new InvalidDataException("The file's version isn't 1.");
        }

        return root;
    }

    private static JsonArray RepositoryList(JsonObject root) =>
        root["repositories"] as JsonArray ?? throw new InvalidDataException("The file has no repositories list.");

    private static (string Address, JsonObject Apps) ReadEntry(JsonNode? node)
    {
        var entry = node as JsonObject ?? throw new InvalidDataException("A repository entry isn't an object.");
        if (entry["remoteUrl"] is not JsonValue url || !url.TryGetValue<string>(out var address))
        {
            throw new InvalidDataException("A repository entry has no address.");
        }

        return (address, entry["apps"] as JsonObject ?? throw new InvalidDataException("A repository entry has no apps."));
    }

    private byte[]? ReadIfPresent()
    {
        try
        {
            return files.ReadFile(path);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
    }

    private static bool IsVersionOne(JsonObject root) =>
        root["version"] is JsonValue version && version.TryGetValue<int>(out var number) && number == CurrentVersion;

    // Returns whether the file's content changes. Throws InvalidDataException when the content has the wrong shape.
    private static bool Apply(JsonObject root, string localPath, string remoteUrl)
    {
        var repositories = RepositoryList(root);
        var changed = false;
        JsonObject? mine = null;
        for (var index = repositories.Count - 1; index >= 0; index--)
        {
            var (address, apps) = ReadEntry(repositories[index]);
            if (string.Equals(address, remoteUrl, StringComparison.Ordinal))
            {
                mine = (JsonObject)repositories[index]!;
            }
            else if (apps.Remove(AppKey))
            {
                changed = true;
                if (apps.Count == 0)
                {
                    repositories.RemoveAt(index);
                }
            }
        }

        if (mine is null)
        {
            repositories.Add(new JsonObject
            {
                ["remoteUrl"] = remoteUrl,
                ["apps"] = new JsonObject { [AppKey] = new JsonObject { ["localPath"] = localPath } },
            });
            return true;
        }

        var myApps = (JsonObject)mine["apps"]!;
        var app = myApps[AppKey] as JsonObject;
        if (myApps.ContainsKey(AppKey) && app is null)
        {
            throw new InvalidDataException("This app's entry isn't an object.");
        }

        if (app is null)
        {
            myApps[AppKey] = new JsonObject { ["localPath"] = localPath };
            return true;
        }

        if (app["localPath"] is JsonValue current && current.TryGetValue<string>(out var existing) && existing == localPath)
        {
            return changed;
        }

        app["localPath"] = localPath;
        return true;
    }
}
