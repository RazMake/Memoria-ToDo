namespace Memoria.ToDo.Shared.Editing;

/// <summary>A field's text and its selection: the input and the result of every editing command.</summary>
public sealed record TextAndSelection
{
    /// <exception cref="ArgumentOutOfRangeException">The selection is not inside the text.</exception>
    public TextAndSelection(string text, int selectionStart, int selectionLength)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionStart);
        ArgumentOutOfRangeException.ThrowIfNegative(selectionLength);
        if (selectionStart > text.Length || selectionLength > text.Length - selectionStart)
        {
            throw new ArgumentOutOfRangeException(nameof(selectionLength), "The selection must end inside the text.");
        }

        Text = text;
        SelectionStart = selectionStart;
        SelectionLength = selectionLength;
    }

    public string Text { get; }

    public int SelectionStart { get; }

    public int SelectionLength { get; }

    /// <summary>
    /// The text with what lies from <paramref name="from"/> to the end of the selection replaced by <paramref name="text"/>, and the
    /// cursor right after it, with no selection. <paramref name="from"/> may be inside the selection.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="from"/> is negative or past the end of the selection.</exception>
    public TextAndSelection Replacing(int from, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var end = SelectionStart + SelectionLength;
        ArgumentOutOfRangeException.ThrowIfNegative(from);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(from, end);
        return new TextAndSelection(string.Concat(Text.AsSpan(0, from), text, Text.AsSpan(end)), from + text.Length, 0);
    }
}
