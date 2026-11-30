using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Finds the one key the user typed, as the keyboard reports a field's text.</summary>
internal static class TypedKey
{
    /// <summary>
    /// The character of <paramref name="keys"/> the user typed at the old cursor, replacing any selection, or null for a paste, a
    /// deletion, a cursor move, or a character not in <paramref name="keys"/>.
    /// </summary>
    public static char? Of(TextAndSelection before, TextAndSelection now, ReadOnlySpan<char> keys)
    {
        var start = before.SelectionStart;
        if (now.Text == before.Text || now.SelectionLength != 0 || now.SelectionStart != start + 1 || now.Text.Length != before.Text.Length - before.SelectionLength + 1)
        {
            return null;
        }

        var key = now.Text[start];
        var unchanged = keys.Contains(key)
            && now.Text.AsSpan(0, start).SequenceEqual(before.Text.AsSpan(0, start))
            && now.Text.AsSpan(start + 1).SequenceEqual(before.Text.AsSpan(start + before.SelectionLength));
        return unchanged ? key : null;
    }
}
