using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Editing;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// The "@" list of a plain text field, which <c>ContactAliasList</c> shows: the same rows and rules as the editor's list, no templates,
/// and a choice leaves Contacts' search word for the contact. The list's rules are <see cref="MentionListState"/>'s.
/// </summary>
internal sealed class AliasListState
{
    private readonly IAliasField _field;
    private readonly MentionListState _list;

    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public AliasListState(IAliasField field, IContacts contacts, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(field);
        _field = field;
        _list = new MentionListState(new MentionChoices(contacts, logger), logger);
    }

    /// <summary>What the list shows, or null when it's closed.</summary>
    public IReadOnlyList<MentionRow>? Rows => _list.Rows;

    /// <summary>The field changed from <paramref name="before"/> to what its <see cref="IAliasField.Current"/> holds now.</summary>
    public void Edited(TextAndSelection before) => _list.Edited(before, _field.Current);

    /// <summary>Replaces the "@" and what was typed after it with the search word of the contact in row <paramref name="position"/>, and closes the list.</summary>
    /// <exception cref="InvalidOperationException">The list isn't open.</exception>
    public void Choose(int position)
    {
        var (contact, at) = _list.Take(position);
        _field.Current = MentionPicker.Insert(_field.Current, at, ContactSearch.WordFor(contact));
    }

    /// <summary>Closes the open list and keeps the text. False when none was open, so the screen takes Back.</summary>
    public bool Back()
    {
        if (_list.Rows is null)
        {
            return false;
        }

        _list.Close("Back closed it");
        return true;
    }

    /// <summary>The field lost the focus: closes the list and keeps the text.</summary>
    public void FocusLost() => _list.Close("the field lost the focus");
}
