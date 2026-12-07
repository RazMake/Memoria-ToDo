using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>Which of Editing's snippets a field offers, for its keys and for its Ctrl+/ list alike.</summary>
internal static class SnippetsOffered
{
    private static readonly IReadOnlyList<ISnippet> InTitle = [.. Snippets.All.Where(snippet => snippet.WorksInTitle)];

    /// <summary>Every snippet for the Description; for the Title only those Editing says work in a Title, in the catalog's order.</summary>
    public static IReadOnlyList<ISnippet> In(bool isTitle) => isTitle ? InTitle : Snippets.All;
}
