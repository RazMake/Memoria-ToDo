using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Rendering;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// The "@" list of one text field: where its "@" is as the text changes around it, which contacts it shows, and when it opens and
/// closes. Editing's <see cref="MentionPicker"/> decides where an "@" opens a list and what the typed query is, and
/// <see cref="MentionChoices"/> finds the contacts. The editor's fields and <c>ContactAliasList</c> both use it.
/// </summary>
internal sealed class MentionListState(MentionChoices choices, ILogger logger)
{
    private int _at = -1;
    private IReadOnlyList<Contact> _shown = [];

    /// <summary>What the list shows, one row per contact, or null when it's closed.</summary>
    public IReadOnlyList<MentionRow>? Rows { get; private set; }

    /// <summary>The contacts of <see cref="Rows"/>, in the same order; empty when the list is closed.</summary>
    public IReadOnlyList<Contact> Contacts => _shown;

    /// <summary>
    /// Whether an "@" is being typed: the list is open, or it's closed only because nothing matches, and erasing may bring a match back.
    /// </summary>
    public bool IsActive => _at >= 0;

    /// <summary>
    /// Follows the field from <paramref name="before"/> to <paramref name="now"/>. A typed "@" that Editing's picker accepts opens the
    /// list, as does an erase that leaves the cursor after a partial mention. An open list follows its "@", narrows, widens, or closes.
    /// </summary>
    public void Edited(TextAndSelection before, TextAndSelection now)
    {
        if (TypedKey.Of(before, now, "@") is not null && MentionPicker.OpensAt(now.Text, before.SelectionStart))
        {
            Start(now, before.SelectionStart);
            return;
        }

        var change = TextChange.Between(before, now);
        if (_at >= 0)
        {
            if (change.Removed + change.Inserted > 0)
            {
                if (change.Follow(_at) is not { } moved)
                {
                    Close("the \"@\" was edited");
                    return;
                }

                _at = moved;
            }

            Show(now);
        }
        else if (change.Removed > 0 && change.Inserted == 0)
        {
            OpenAfterErase(now);
        }
    }

    /// <summary>
    /// Closes the list and returns the contact at <paramref name="position"/> with the "@"'s place, for the caller to replace the
    /// "@" and what was typed after it.
    /// </summary>
    /// <exception cref="InvalidOperationException">The list isn't open.</exception>
    /// <exception cref="ArgumentOutOfRangeException">No row is at the position.</exception>
    public (Contact Contact, int At) Take(int position)
    {
        if (Rows is null)
        {
            throw new InvalidOperationException("The contact list isn't open.");
        }

        var contact = _shown[position];
        var at = _at;
        Close($"contact {contact.Alias} was chosen");
        return (contact, at);
    }

    /// <summary>Closes the list, keeping the text.</summary>
    public void Close(string reason)
    {
        if (_at < 0)
        {
            return;
        }

        _at = -1;
        Rows = null;
        _shown = [];
        logger.Debug("Closed the contact list: {Reason}", reason);
    }

    private void Start(TextAndSelection field, int at)
    {
        _at = at;
        choices.Open();
        Show(field);
    }

    // An erase opens the list when it leaves the cursor where a typed query would end, as the desktop does. Not when a mention lies
    // between the "@" and the cursor or holds the "@": a chip ended that query, and a mention isn't a query.
    private void OpenAfterErase(TextAndSelection field)
    {
        if (field.SelectionLength != 0 || MentionPicker.AtBefore(field) is not { } at)
        {
            return;
        }

        var cursor = field.SelectionStart;
        if (Mentions.In(field.Text, true).Any(mention => mention.Start < cursor && mention.Start + mention.Length > at))
        {
            logger.Debug("Erasing left the cursor after an \"@\" at {At}, but a mention lies on it, so the contact list stays closed", at);
            return;
        }

        logger.Debug("Erasing left the cursor at the end of a {Length}-character query after the \"@\" at {At}, so the contact list opens", cursor - at - 1, at);
        Start(field, at);
    }

    // Shows the contacts that match the query now. Nothing matching closes the list but keeps the "@", in case erasing brings a match back.
    private void Show(TextAndSelection field)
    {
        if (MentionPicker.QueryOf(field, _at) is not { } query)
        {
            Close("the cursor left the typed text or the \"@\" no longer opens a list");
            return;
        }

        var wasOpen = Rows is not null;
        var found = choices.Find(query);
        if (found.Count == 0)
        {
            Rows = null;
            _shown = [];
            logger.Debug("The contact list is closed for the \"@\" at {At}: no contact matches", _at);
            return;
        }

        _shown = found;
        Rows = [.. found.Select(MentionRow.Of)];
        if (!wasOpen)
        {
            logger.Debug("Opened the contact list for the \"@\" at {At}, showing {Count} contacts", _at, found.Count);
        }
    }
}
