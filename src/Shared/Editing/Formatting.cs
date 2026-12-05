using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Shared.Editing;

/// <summary>The commands that wrap the selection in Markdown, or remove it again.</summary>
public static class Formatting
{
    private const int MaxHeadingLevel = 3;

    public static TextAndSelection Bold(TextAndSelection field) => Wrapping.Toggle(field, "**", "**");

    public static TextAndSelection Italic(TextAndSelection field) => Wrapping.Toggle(field, "*", "*");

    public static TextAndSelection Strikethrough(TextAndSelection field) => Wrapping.Toggle(field, "~~", "~~");

    public static TextAndSelection InlineCode(TextAndSelection field) => Wrapping.Toggle(field, "`", "`");

    /// <summary>
    /// Wraps the selection in <c>:color(…)</c>, removes its own color in either form, replaces another color (converting
    /// the older bracket form), and escapes unmatched parentheses without splitting an escape at the selection's edges.
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="color"/> is not in <paramref name="paletteNames"/>.</exception>
    public static TextAndSelection Color(TextAndSelection field, string color, IReadOnlyCollection<string> paletteNames)
    {
        ArgumentNullException.ThrowIfNull(color);
        ArgumentNullException.ThrowIfNull(paletteNames);
        if (!Contains(paletteNames, color))
        {
            throw new ArgumentException($"'{color}' is not one of the palette's colors.", nameof(color));
        }

        var open = ColorMarkers.OpenFor(color);
        var (existing, isOld) = OwnColor(field, paletteNames);
        if (existing > 0)
        {
            var existingName = field.Text.AsSpan(field.SelectionStart - existing + 1, existing - 2);
            if (existingName.SequenceEqual(color))
            {
                return Wrapping.Unwrap(field, existing, 1);
            }

            if (!isOld)
            {
                return Wrapping.ReplaceOpen(field, existing, open);
            }

            return ConvertOldColor(field, existing, open);
        }

        return WrapColor(field, open);
    }

    /// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is not 1, 2, or 3.</exception>
    public static TextAndSelection Heading(TextAndSelection field, int level)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(level, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(level, MaxHeadingLevel);

        var (text, start, length) = (field.Text, field.SelectionStart, field.SelectionLength);
        var lineStart = Lines.StartOf(text, start);
        var oldLength = HeadingPrefixLength(text.AsSpan(lineStart), out var oldLevel);
        var newPrefix = oldLevel == level ? string.Empty : string.Concat(new string('#', level), " ");

        var delta = newPrefix.Length - oldLength;
        var newStart = Math.Max(lineStart + newPrefix.Length, start + delta);
        var newEnd = Math.Max(newStart, start + length + delta);
        return new TextAndSelection(
            string.Concat(text.AsSpan(0, lineStart), newPrefix, text.AsSpan(lineStart + oldLength)),
            newStart,
            newEnd - newStart);
    }

    /// <summary>The length of "#… " at the start of the line, and its level; 0 when the line is not a heading.</summary>
    private static int HeadingPrefixLength(ReadOnlySpan<char> line, out int level)
    {
        level = 0;
        while (level < line.Length && line[level] == '#')
        {
            level++;
        }

        if (level == 0 || level > 6 || level >= line.Length || line[level] != ' ')
        {
            level = 0;
            return 0;
        }

        return level + 1;
    }

    private static TextAndSelection ConvertOldColor(TextAndSelection field, int existingOpenLength, string open)
    {
        var text = field.Text;
        var innerStart = field.SelectionStart;
        var innerEnd = innerStart + field.SelectionLength;
        var inner = text.Substring(innerStart, field.SelectionLength);
        if ((TrailingBackslashes(text, innerStart, innerEnd) & 1) == 1)
        {
            inner += "\\";
        }

        var escaped = ColorText.Escaped(inner);
        var openStart = innerStart - existingOpenLength;
        return new TextAndSelection(
            ReplaceSpan(text, openStart, innerEnd + 1, open, escaped),
            openStart + open.Length,
            escaped.Length);
    }

    private static TextAndSelection WrapColor(TextAndSelection field, string open)
    {
        var text = field.Text;
        var start = field.SelectionStart;
        var end = start + field.SelectionLength;

        var leadingBackslashes = TrailingBackslashes(text, 0, start);
        if ((leadingBackslashes & 1) == 1)
        {
            start -= leadingBackslashes;
        }

        var appendBackslash = false;
        if ((TrailingBackslashes(text, start, end) & 1) == 1)
        {
            if (end < text.Length && IsEscapableEdge(text, end, out var edgeLength))
            {
                end += edgeLength;
            }
            else
            {
                appendBackslash = true;
            }
        }

        var inner = text.Substring(start, end - start);
        if (appendBackslash)
        {
            inner += "\\";
        }

        var escaped = ColorText.Escaped(inner);
        return new TextAndSelection(
            ReplaceSpan(text, start, end, open, escaped),
            start + open.Length,
            escaped.Length);
    }

    private static string ReplaceSpan(string text, int start, int end, string open, string inner)
    {
        var totalLength = start + open.Length + inner.Length + 1 + (text.Length - end);
        return string.Create(totalLength, (text, start, end, open, inner), static (span, state) =>
        {
            var pos = 0;
            state.text.AsSpan(0, state.start).CopyTo(span[pos..]);
            pos += state.start;
            state.open.AsSpan().CopyTo(span[pos..]);
            pos += state.open.Length;
            state.inner.AsSpan().CopyTo(span[pos..]);
            pos += state.inner.Length;
            span[pos++] = ColorMarkers.Close;
            state.text.AsSpan(state.end).CopyTo(span[pos..]);
        });
    }

    private static int TrailingBackslashes(string text, int floor, int end)
    {
        var count = 0;
        for (var i = end - 1; i >= floor && text[i] == '\\'; i--)
        {
            count++;
        }

        return count;
    }

    private static bool IsEscapableEdge(string text, int index, out int length)
    {
        var c = text[index];
        if (c == '\r')
        {
            length = index + 1 < text.Length && text[index + 1] == '\n' ? 2 : 1;
            return true;
        }

        if (c == '\n' || IsAsciiPunctuation(c))
        {
            length = 1;
            return true;
        }

        length = 0;
        return false;
    }

    private static bool IsAsciiPunctuation(char c) =>
        c is (>= '!' and <= '/') or (>= ':' and <= '@') or (>= '[' and <= '`') or (>= '{' and <= '~');

    /// <summary>The length of <c>:name(</c> or <c>:name[</c> right before the selection when its matching close follows it and name is a palette color; otherwise 0.</summary>
    private static (int OpenLength, bool IsOld) OwnColor(TextAndSelection field, IReadOnlyCollection<string> paletteNames)
    {
        var text = field.Text;
        var before = text.AsSpan(0, field.SelectionStart);
        var after = text.AsSpan(field.SelectionStart + field.SelectionLength);
        if (before.Length == 0 || after.Length == 0)
        {
            return (0, false);
        }

        bool isOld;
        if (before[^1] == ColorMarkers.Open && after[0] == ColorMarkers.Close)
        {
            isOld = false;
        }
        else if (before[^1] == ColorMarkers.OldOpen && after[0] == ColorMarkers.OldClose)
        {
            isOld = true;
        }
        else
        {
            return (0, false);
        }

        var colon = before[..^1].LastIndexOf(ColorMarkers.Colon);
        if (colon < 0)
        {
            return (0, false);
        }

        var name = before[(colon + 1)..^1];
        foreach (var palette in paletteNames)
        {
            if (name.SequenceEqual(palette))
            {
                return (before.Length - colon, isOld);
            }
        }

        return (0, false);
    }

    private static bool Contains(IReadOnlyCollection<string> names, string name)
    {
        foreach (var candidate in names)
        {
            if (string.Equals(candidate, name, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
