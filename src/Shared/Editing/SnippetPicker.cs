namespace Memoria.ToDo.Shared.Editing;

/// <summary>
/// The snippet picker's rules: what a typed "/" (<see cref="ShownAt"/>) or a list opened by a key at an index
/// (<see cref="ShownFrom"/>) shows, and what choosing a snippet does.
/// </summary>
public static class SnippetPicker
{
    /// <summary>True when the character at <paramref name="slashIndex"/> is a "/" at a line start or after a space.</summary>
    public static bool OpensAt(string text, int slashIndex)
    {
        ArgumentNullException.ThrowIfNull(text);
        return (uint)slashIndex < (uint)text.Length
            && text[slashIndex] == '/'
            && (slashIndex == 0 || text[slashIndex - 1] is ' ' or '\n');
    }

    /// <summary>The snippets that match the text between the "/" and the cursor.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slashIndex"/> is not a "/" before the cursor.</exception>
    public static IReadOnlyList<ISnippet> Matching(TextAndSelection field, int slashIndex)
    {
        ArgumentNullException.ThrowIfNull(field);
        var typed = Typed(field, slashIndex);
        if (typed.IsEmpty)
        {
            return Snippets.All;
        }

        var matches = new List<ISnippet>();
        foreach (var snippet in Snippets.All)
        {
            if (AnyWordStartsWith(snippet.Name, typed))
            {
                matches.Add(snippet);
            }
        }

        return matches;
    }

    /// <summary>
    /// The snippets the list shows: those in <paramref name="offered"/> that match the text between the "/" and the cursor, in
    /// offered's order. Null when the list must close: the cursor is at or before <paramref name="slashIndex"/>, <see cref="OpensAt"/>
    /// is false there, or nothing in offered matches.
    /// </summary>
    public static IReadOnlyList<ISnippet>? ShownAt(TextAndSelection field, int slashIndex, IReadOnlyList<ISnippet> offered)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(offered);
        if (field.SelectionStart <= slashIndex || !OpensAt(field.Text, slashIndex))
        {
            return null;
        }

        return ShownFrom(field, slashIndex + 1, offered);
    }

    /// <summary>
    /// The snippets a list opened at <paramref name="from"/> with no "/", such as by a key, shows: those in <paramref name="offered"/>
    /// that match the text between from and the cursor, in offered's order, and all of offered while nothing is typed. Null when the
    /// list must close: the cursor is before from, or nothing in offered matches.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="from"/> is outside the text.</exception>
    public static IReadOnlyList<ISnippet>? ShownFrom(TextAndSelection field, int from, IReadOnlyList<ISnippet> offered)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(offered);
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(from, field.Text.Length);
        if (field.SelectionStart < from)
        {
            return null;
        }

        var typed = field.Text.AsSpan(from, field.SelectionStart - from);
        var shown = new List<ISnippet>();
        foreach (var snippet in offered)
        {
            if (typed.IsEmpty || AnyWordStartsWith(snippet.Name, typed))
            {
                shown.Add(snippet);
            }
        }

        return shown.Count == 0 ? null : shown;
    }

    /// <summary>Inserts <paramref name="snippet"/> in place of the "/" and the text typed after it.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="slashIndex"/> is not a "/" before the cursor.</exception>
    public static TextAndSelection Insert(TextAndSelection field, int slashIndex, ISnippet snippet, SnippetInput input)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(snippet);
        Typed(field, slashIndex);

        return snippet.Insert(field.Replacing(slashIndex, ""), input);
    }

    /// <summary>The text between the "/" and the cursor; throws when the index isn't a "/" before the cursor.</summary>
    private static ReadOnlySpan<char> Typed(TextAndSelection field, int slashIndex)
    {
        if (slashIndex < 0 || slashIndex >= field.SelectionStart || field.Text[slashIndex] != '/')
        {
            throw new ArgumentOutOfRangeException(nameof(slashIndex), "The index must be a \"/\" before the cursor.");
        }

        return field.Text.AsSpan(slashIndex + 1, field.SelectionStart - slashIndex - 1);
    }

    private static bool AnyWordStartsWith(string name, ReadOnlySpan<char> typed)
    {
        for (var i = 0; i < name.Length; i++)
        {
            if ((i == 0 || name[i - 1] == ' ')
                && name.AsSpan(i).StartsWith(typed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
