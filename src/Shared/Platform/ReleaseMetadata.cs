using System.Text.Json;

namespace Memoria.ToDo.Shared.Platform;

/// <summary>The shared release metadata, .agents/release-platforms.json, read once from its embedded copy.</summary>
internal static class ReleaseMetadata
{
    // Kept for the process's life so the elements read from it stay valid.
    private static readonly Lazy<JsonElement> Root = new(Read);

    internal static string VersionPattern => Root.Value.GetProperty("versionPattern").GetString()
        ?? throw new JsonException("The release version pattern is missing.");

    internal static JsonElement Platform(string name) => Root.Value.GetProperty("platforms").GetProperty(name);

    private static JsonElement Read()
    {
        using var stream = typeof(ReleaseMetadata).Assembly.GetManifestResourceStream("release-platforms.json")
            ?? throw new InvalidOperationException("The release platform definitions are missing.");
        return JsonDocument.Parse(stream).RootElement;
    }
}
