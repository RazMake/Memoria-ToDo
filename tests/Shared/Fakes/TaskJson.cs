using System.Text.Json;

namespace Memoria.ToDo.Shared.Fakes;

/// <summary>Builds a task file's text in Tasks' file format, escaping every value, so tests seed task files one way.</summary>
public static class TaskJson
{
    /// <param name="created">A UTC time such as 2026-01-01T00:00:00.000Z.</param>
    /// <param name="updated">A UTC time such as 2026-01-01T00:00:00.000Z.</param>
    public static string Build(
        string id, string title = "Seeded", string rank = "a0", string description = "", string[]? tags = null,
        string? resolved = null, int version = 1, string created = "2026-01-01T00:00:00.000Z",
        string updated = "2026-01-01T00:00:00.000Z")
    {
        var tagList = string.Join(", ", (tags ?? []).Select(Quote));
        var resolvedValue = resolved is null ? "null" : Quote(resolved);
        return
            $$"""
            {
              "id": {{Quote(id)}},
              "title": {{Quote(title)}},
              "description": {{Quote(description)}},
              "rank": {{Quote(rank)}},
              "tags": [{{tagList}}],
              "created": {{Quote(created)}},
              "updated": {{Quote(updated)}},
              "resolved": {{resolvedValue}},
              "version": {{version}}
            }
            """;
    }

    /// <summary>The value as a JSON string literal, escaped.</summary>
    public static string Quote(string value) => JsonSerializer.Serialize(value);
}
