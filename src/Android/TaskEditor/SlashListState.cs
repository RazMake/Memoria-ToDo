using Memoria.ToDo.Shared.Editing;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// The snippet list of Add's Description: where its "/" is, as the text changes around it, and what it shows. Editing's
/// <see cref="SnippetPicker.ShownAt"/> decides what it shows and when it closes.
/// </summary>
internal sealed class SlashListState(IReadOnlyList<ISnippet> offered, ILogger logger)
{
    private int _slash = -1;

    /// <summary>What the list shows, or null when it's closed.</summary>
    public IReadOnlyList<ISnippet>? Shown { get; private set; }

    /// <summary>The index of the "/" the list belongs to; -1 when it's closed.</summary>
    public int Index => Shown is null ? -1 : _slash;

    /// <summary>Opens the list for the "/" at <paramref name="index"/>, or leaves it closed when Editing's picker wouldn't show it.</summary>
    public void Open(TextAndSelection field, int index)
    {
        _slash = index;
        Shown = SnippetPicker.ShownAt(field, index, offered);
        if (Shown is null)
        {
            _slash = -1;
            logger.Debug("Add didn't open the snippet list for the \"/\" at {Index}: Editing's picker shows nothing there", index);
            return;
        }

        logger.Debug("Add opened the snippet list for the \"/\" at {Index}, showing {Count} snippets", index, Shown.Count);
    }

    /// <summary>Keeps the list with its "/" as the text changes from <paramref name="before"/> to <paramref name="now"/>, and shows what matches now.</summary>
    public void Follow(TextAndSelection before, TextAndSelection now)
    {
        if (Shown is null)
        {
            return;
        }

        if (before.Text != now.Text && !FollowSlash(before.Text, now.Text))
        {
            Close("the \"/\" was edited");
            return;
        }

        Shown = SnippetPicker.ShownAt(now, _slash, offered);
        if (Shown is null)
        {
            Close("the cursor left the typed text, the \"/\" no longer opens it, or nothing matches");
        }
    }

    /// <summary>Closes the list, keeping the text.</summary>
    public void Close(string reason)
    {
        if (Shown is null && _slash < 0)
        {
            return;
        }

        Shown = null;
        _slash = -1;
        logger.Debug("Add closed the snippet list: {Reason}", reason);
    }

    // Moves the "/" with an edit before it. False when the edit replaced or deleted it.
    private bool FollowSlash(string before, string now)
    {
        var start = 0;
        var most = Math.Min(before.Length, now.Length);
        while (start < most && before[start] == now[start])
        {
            start++;
        }

        var end = 0;
        while (end < most - start && before[before.Length - 1 - end] == now[now.Length - 1 - end])
        {
            end++;
        }

        if (before.Length - end <= _slash)
        {
            _slash += now.Length - before.Length;
            return true;
        }

        return start > _slash;
    }
}
