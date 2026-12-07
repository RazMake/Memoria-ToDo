using ICSharpCode.AvalonEdit.Document;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// Lists the open tasks, newest first, for a snippet that links to one. What the user types after the list opens narrows
/// it by Tasks' search. Choosing a task inserts the snippet in place of the text from where it started.
/// </summary>
internal sealed class TaskReferencePicking
{
    private readonly ITasks _tasks;
    private readonly IContacts _contacts;
    private readonly ChoiceList _list;
    private readonly PopupLists _popups;
    private ITextField? _field;
    private ISnippet? _snippet;
    private TextAnchor? _replaceFrom;
    private TextAnchor? _anchorAt;
    private TextAnchor? _filterFrom;
    private IReadOnlyList<TaskItem> _shown = [];

    public TaskReferencePicking(ITasks tasks, IContacts contacts, ChoiceList list, PopupLists popups)
    {
        _tasks = tasks;
        _contacts = contacts;
        _list = list;
        _popups = popups;
        list.Chosen += Choose;
    }

    /// <summary>Follows the field's edits, so the list narrows as the user types in it, and closes the list when the field loses the keyboard focus.</summary>
    public void Watch(ITextField field)
    {
        field.Changed += () =>
        {
            if (_list.IsOpen && field == _field)
            {
                Update(field);
            }
        };
        field.FocusLost += () =>
        {
            if (_list.IsOpen && field == _field)
            {
                _list.Close();
            }
        };
    }

    /// <summary>Where the popup list opens: where Ctrl+/ opened the snippet list, when the snippet replaces the text typed since, or the cursor when the snippet replaces only the selection; null while the list is closed.</summary>
    public ListAnchor? Anchor =>
        _list.IsOpen && _field is { } target && _anchorAt is { IsDeleted: false } at ? ListAnchor.At(target, at.Offset) : null;

    /// <summary>Opens the list. The snippet replaces the text from the editor offset <paramref name="replaceFrom"/> to the end of the selection.</summary>
    public void Open(ITextField field, ISnippet snippet, int replaceFrom)
    {
        _field = field;
        _snippet = snippet;
        _replaceFrom = field.AnchorAt(replaceFrom, staysBefore: true);

        // Text typed before the selection (since Ctrl+/) is where the list belongs; with none, it is the cursor, at either end of the selection.
        _anchorAt = field.AnchorAt(replaceFrom < field.SelectionStart ? replaceFrom : field.CaretOffset, staysBefore: true);
        _filterFrom = field.AnchorAt(field.SelectionStart + field.SelectionLength, staysBefore: true);
        Update(field);
    }

    // Lists the matching open tasks, or closes the list when there are none or the cursor left what the user typed.
    private void Update(ITextField field)
    {
        if (_filterFrom is not { IsDeleted: false } from || field.CaretOffset < from.Offset)
        {
            _list.Close();
            return;
        }

        var filter = field.SelectionLength > 0 ? "" : field.Document.GetText(from.Offset, field.CaretOffset - from.Offset);
        _shown = [.. _tasks.Search(filter).Where(task => task.Resolved is null)];
        if (_shown.Count == 0)
        {
            _list.Close();
            return;
        }

        _popups.Show(_list, [.. _shown.Select(task => Shown(task.Title))]);
    }


    private void Choose(int position)
    {
        var (field, snippet) = (_field, _snippet);
        if (field is null || snippet is null || _replaceFrom is not { IsDeleted: false } replaceFrom)
        {
            throw new InvalidOperationException("A task was chosen with no task list opened for a snippet.");
        }

        var task = _shown[position];
        var offset = replaceFrom.Offset;
        _list.Close();
        var input = new SnippetInput { Task = new TaskToReference(_tasks.LinkAddress(task.Id), WithoutMentionLinks(task.Title)) };
        SnippetInsertion.Apply(field, snippet, offset, input);
    }

    // The title with each mention as its live (or stored) text's Markdown, without the link around it, since a link can't hold a
    // link; the rest of the title keeps its Markdown and escapes, which Editing's snippet escapes as link text.
    private string WithoutMentionLinks(string title)
    {
        var text = new System.Text.StringBuilder(title);
        foreach (var mention in Mentions.In(title, true).Reverse())
        {
            text.Remove(mention.Start, mention.Length).            Insert(mention.Start, LiveMentions.TextOf(_contacts, mention));
        }

        return text.ToString();
    }

    // The title as a reader sees it, with live mention texts (the stored Markdown when Contacts has none) and without the Markdown marks, for the list.
    private string Shown(string title) =>
                    StyledSpans.PlainText(LiveMentions.Of(_contacts, title, title: true), MarkdownField.Title);
}
