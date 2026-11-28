namespace Memoria.ToDo.Shared.Editing;

/// <summary>The list keys. Each returns null when the cursor is not in a list, so the key keeps its usual meaning.</summary>
public static class Lists
{
    public static TextAndSelection? Enter(TextAndSelection field)
    {
        var (text, start, length) = (field.Text, field.SelectionStart, field.SelectionLength);
        var lineStart = Lines.StartOf(text, start);
        var lineEnd = Lines.EndOf(text, start);
        if (!ListItem.TryParse(text.AsSpan(lineStart, lineEnd - lineStart), out var item))
        {
            return null;
        }

        var contentStart = lineStart + item.Indent + item.MarkerLength;
        if (start < contentStart)
        {
            return null;
        }

        if (length == 0 && text.AsSpan(contentStart, lineEnd - contentStart).IsWhiteSpace())
        {
            return new TextAndSelection(string.Concat(text.AsSpan(0, lineStart), text.AsSpan(lineEnd)), lineStart, 0);
        }

        var next = string.Concat("\n", new string(' ', item.Indent), item.NextMarker());
        return new TextAndSelection(
            string.Concat(text.AsSpan(0, start), next, text.AsSpan(start + length)),
            start + next.Length,
            0);
    }

    /// <summary>Moves the item in by the width of the marker of the item it nests under; unchanged when it has none.</summary>
    public static TextAndSelection? Indent(TextAndSelection field) =>
        Reindent(field, parentMustBeShallower: false, (item, parent) => item.Indent + parent.MarkerLength);

    /// <summary>Moves the item out to the indent of the item it nests under; unchanged at the left edge.</summary>
    public static TextAndSelection? Outdent(TextAndSelection field) =>
        Reindent(field, parentMustBeShallower: true, (_, parent) => parent.Indent);

    /// <summary>
    /// Adds "- " after the indentation of each selected line, or removes the marker when every selected line has a bullet.
    /// A numbered item swaps its number for "- ". Blank lines are left as they are unless the selection sits in one line.
    /// </summary>
    public static TextAndSelection ToggleBullets(TextAndSelection field)
    {
        ArgumentNullException.ThrowIfNull(field);
        var (text, start, length) = (field.Text, field.SelectionStart, field.SelectionLength);
        var end = start + length;
        var single = Lines.StartOf(text, start) == Lines.StartOf(text, end);
        // A selection that ends at the very start of a line leaves that line out.
        var lastIndex = length > 0 && text[end - 1] == '\n' ? end - 1 : end;

        var lines = new List<SelectedLine>();
        var lineStart = Lines.StartOf(text, start);
        while (lineStart <= lastIndex)
        {
            var lineEnd = Lines.EndOf(text, lineStart);
            var line = text.AsSpan(lineStart, lineEnd - lineStart);
            var indent = line.Length - line.TrimStart(" \t").Length;
            var isBlank = line.IsWhiteSpace();
            ListItem? parsed = null;
            if (!isBlank && ListItem.TryParse(line[indent..], out var item))
            {
                parsed = item;
            }

            lines.Add(new SelectedLine(lineStart + indent, isBlank, parsed));
            lineStart = lineEnd + 1;
        }

        var nonBlank = lines.Count(line => !line.IsBlank);
        var remove = nonBlank > 0 && lines.Count(line => line.Item is { Number: < 0 }) == nonBlank;
        var edits = new List<MarkerEdit>();
        foreach (var line in lines)
        {
            var edit = remove ? RemoveEdit(line) : AddEdit(line, single);
            if (edit is { } change)
            {
                edits.Add(change);
            }
        }

        if (edits.Count == 0)
        {
            return field;
        }

        var result = new System.Text.StringBuilder(text.Length + 2 * edits.Count);
        var copied = 0;
        foreach (var edit in edits)
        {
            result.Append(text, copied, edit.Position - copied);
            result.Append(edit.Inserted ? "- " : "");
            copied = edit.Position + edit.Removed;
        }

        result.Append(text, copied, text.Length - copied);
        var newStart = Moved(start, isStart: true);
        var newEnd = length == 0 ? newStart : Moved(end, isStart: false);
        return new TextAndSelection(result.ToString(), newStart, newEnd - newStart);

        // Markers added where the selection starts go before it; markers taken away before a position pull it back.
        int Moved(int position, bool isStart)
        {
            var moved = position;
            foreach (var edit in edits)
            {
                if (edit.Position < position)
                {
                    moved += edit.InsertedLength - Math.Min(edit.Removed, position - edit.Position);
                }
                else if (isStart && edit.Position == position)
                {
                    moved += edit.InsertedLength;
                }
            }

            return moved;
        }
    }

    private static MarkerEdit? RemoveEdit(SelectedLine line) =>
        line.Item is { } item ? new MarkerEdit(line.MarkerStart, item.MarkerLength, Inserted: false) : null;

    private static MarkerEdit? AddEdit(SelectedLine line, bool single) =>
        line.Item switch
        {
            { Number: < 0 } => null,
            { } numbered => new MarkerEdit(line.MarkerStart, numbered.MarkerLength, Inserted: true),
            null when line.IsBlank && !single => null,
            null => new MarkerEdit(line.MarkerStart, 0, Inserted: true),
        };

    /// <summary>A selected line: where its marker is or goes (after the indentation), and the item it holds, if any.</summary>
    private readonly record struct SelectedLine(int MarkerStart, bool IsBlank, ListItem? Item);

    /// <summary>Replaces <paramref name="Removed"/> characters at <paramref name="Position"/> with a "- " marker, or with nothing.</summary>
    private readonly record struct MarkerEdit(int Position, int Removed, bool Inserted)
    {
        public int InsertedLength => Inserted ? 2 : 0;
    }

    private static TextAndSelection? Reindent(
        TextAndSelection field, bool parentMustBeShallower, Func<ListItem, ListItem, int> newIndent)
    {
        var text = field.Text;
        var lineStart = Lines.StartOf(text, field.SelectionStart);
        var lineEnd = Lines.EndOf(text, field.SelectionStart);
        if (!ListItem.TryParse(text.AsSpan(lineStart, lineEnd - lineStart), out var item))
        {
            return null;
        }

        var hasParent = TryFindParent(text, lineStart, item.Indent, parentMustBeShallower, out var parent);
        if (!hasParent && !parentMustBeShallower)
        {
            return field;
        }

        var indent = hasParent ? newIndent(item, parent) : 0;
        if (indent == item.Indent)
        {
            return field;
        }

        var delta = indent - item.Indent;
        var start = Math.Max(lineStart, field.SelectionStart + delta);
        var end = Math.Max(start, field.SelectionStart + field.SelectionLength + delta);
        return new TextAndSelection(
            string.Concat(text.AsSpan(0, lineStart), new string(' ', indent), text.AsSpan(lineStart + item.Indent)),
            start,
            end - start);
    }

    /// <summary>
    /// Looks up from the line for the nearest item at or (when <paramref name="mustBeShallower"/>) before the given indent.
    /// Blank lines and indented lines don't end the search; a line of plain text at the left edge does.
    /// </summary>
    private static bool TryFindParent(string text, int lineStart, int indent, bool mustBeShallower, out ListItem parent)
    {
        parent = default;
        var position = lineStart;
        while (position > 0)
        {
            var previousStart = Lines.StartOf(text, position - 1);
            var previous = text.AsSpan(previousStart, position - 1 - previousStart);
            position = previousStart;

            if (previous.IsWhiteSpace())
            {
                continue;
            }

            if (ListItem.TryParse(previous, out var candidate))
            {
                if (mustBeShallower ? candidate.Indent < indent : candidate.Indent <= indent)
                {
                    parent = candidate;
                    return true;
                }
            }
            else if (previous[0] != ' ')
            {
                return false;
            }
        }

        return false;
    }
}
