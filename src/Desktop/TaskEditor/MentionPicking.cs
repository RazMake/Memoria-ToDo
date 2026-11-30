using Memoria.ToDo.Shared.Contacts;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// The "@" list of a field that holds mentions: its header shows the contact moved to in the current mention template, Tab or a
/// click on the header moves to the next template, and choosing a contact inserts its mention in that template, then moves that
/// template first in the templates file. A move that fails keeps the mention, is logged, and is passed to <paramref name="report"/>.
/// </summary>
internal sealed class MentionPicking(ITextField field, ChoiceList list, PopupLists popups, IContacts contacts, Serilog.ILogger? logger = null, Action<string>? report = null)
    : ContactPicking(field, list, popups, contacts, logger)
{
    /// <summary>The contact moved to in the current template, or the first row's contact while none is moved to.</summary>
    public override string Header => IsShowing ? Choices.HeaderOf(Highlighted) : "";

    /// <summary>"Tab or click: next template" while there are two or more templates.</summary>
    public override string TemplateHint => IsShowing && Choices.CanChangeTemplate ? "Tab or click: next template" : "";

    /// <summary>Moves to the next template. Returns true when the list is open, so the key stays in the field.</summary>
    public bool NextTemplate()
    {
        if (!IsShowing)
        {
            return false;
        }

        Choices.NextTemplate();
        List.Refresh();
        return true;
    }

    // The mention is already in; a failed move leaves it there, and the list keeps its order.
    protected override void Chosen(Contact contact)
    {
        if (Choices.MoveUsedTemplateFirst() is { } message)
        {
            report?.Invoke(message);
        }
    }

    protected override string TextFor(Contact contact) => Choices.MentionOf(contact);
}
