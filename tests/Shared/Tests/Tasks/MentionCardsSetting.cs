using Xunit;

namespace Memoria.ToDo.Shared.Tasks.Tests;

public static class MentionCardsSetting
{
    public const string Name = "mentionCardsOnHover";
    public const string DefaultTime = "2026-01-01T00:00:00.000Z";
    public const string Default = """{ "value": true, "updated": "2026-01-01T00:00:00.000Z" }""";

    public static string Entry(bool onHover, string time = DefaultTime) =>
        $$"""{ "value": {{(onHover ? "true" : "false")}}, "updated": "{{time}}" }""";

    public static TheoryData<string> EachInvalidValue() => new(
    [
        """{ "value": "true", "updated": "2026-01-01T00:00:00.000Z" }""",
        """{ "value": 1, "updated": "2026-01-01T00:00:00.000Z" }""",
        """{ "value": null, "updated": "2026-01-01T00:00:00.000Z" }""",
        """{ "updated": "2026-01-01T00:00:00.000Z" }""",
        """{ "value": true, "updated": "yesterday" }""",
        """{ "value": true }""",
        """7""",
    ]);
}
