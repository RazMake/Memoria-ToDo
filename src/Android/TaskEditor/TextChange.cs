using Memoria.ToDo.Shared.Editing;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>What changed between two texts of a field: from <see cref="Start"/>, <see cref="Removed"/> characters became <see cref="Inserted"/> ones.</summary>
internal readonly record struct TextChange(int Start, int Removed, int Inserted)
{
    /// <summary>
    /// The change from the text before to the text now. A deletion inside a run of equal characters could have removed any of them,
    /// so the cursor it left decides which.
    /// </summary>
    public static TextChange Between(TextAndSelection before, TextAndSelection now)
    {
        var most = Math.Min(before.Text.Length, now.Text.Length);
        var start = 0;
        while (start < most && before.Text[start] == now.Text[start])
        {
            start++;
        }

        var end = 0;
        while (end < most - start && before.Text[before.Text.Length - 1 - end] == now.Text[now.Text.Length - 1 - end])
        {
            end++;
        }

        var removed = before.Text.Length - start - end;
        var inserted = now.Text.Length - start - end;
        var cursor = now.SelectionStart;
        if (inserted == 0 && removed > 0 && now.SelectionLength == 0 && cursor > start && cursor <= start + end
            && before.Text.Remove(cursor, removed) == now.Text)
        {
            start = cursor;
        }

        return new TextChange(start, removed, inserted);
    }

    /// <summary>
    /// Where the text at <paramref name="index"/> is after this change, or null when the change replaced or deleted it. A change
    /// that ends at or before the index moves it; one after it leaves it.
    /// </summary>
    public int? Follow(int index)
    {
        if (Start + Removed <= index)
        {
            return index + Inserted - Removed;
        }

        return Start > index ? index : null;
    }
}
