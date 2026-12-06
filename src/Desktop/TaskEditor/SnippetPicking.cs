using ICSharpCode.AvalonEdit.Document;
using Memoria.ToDo.Shared.Editing;
using Serilog;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// Typing "/" in a field opens the snippet list of the snippets the field offers. It narrows as the user types, closes when the "/"
/// no longer opens Editing's picker or the field loses the keyboard focus, and choosing a snippet inserts it in place of the "/" and
/// what was typed after it. A list shared by several fields belongs to the field that showed its items last.
/// </summary>
internal sealed class SnippetPicking
{
    private readonly ITextField _field;
    private readonly ChoiceList _list;
    private readonly PopupLists _popups;
    private readonly SnippetInserter _inserter;
    private readonly IReadOnlyList<ISnippet> _offered;
    private readonly bool _isTitle;
    private readonly ILogger _logger;
    private TextAnchor? _slash;
    private IReadOnlyList<ISnippet> _shown = [];
    private IReadOnlyList<string> _items = [];

    /// <param name="isTitle">Whether the field is a Title, which offers only the snippets that work in a Title.</param>
    public SnippetPicking(ITextField field, ChoiceList list, PopupLists popups, SnippetInserter inserter, bool isTitle = false, ILogger? logger = null)
    {
        _field = field;
        _list = list;
        _popups = popups;
        _inserter = inserter;
        _offered = SnippetsOffered.In(isTitle);
        _isTitle = isTitle;
        _logger = logger ?? Serilog.Core.Logger.None;
        var otherListWasOpen = popups.WatchOtherTypedListOpenAtEdits(field, list);
        field.TextEntered += text =>
        {
            if (text == "/" && !otherListWasOpen())
            {
                Open();
            }
        };
        field.Changed += () =>
        {
            if (IsShowing)
            {
                Update();
            }
        };
        field.FocusLost += () =>
        {
            if (IsShowing)
            {
                Dismiss("the field lost the keyboard focus");
            }
        };
        list.Chosen += Choose;
    }

    /// <summary>Whether this field's snippets are the ones the list shows now.</summary>
    public bool IsShowing => _list.IsOpen && ReferenceEquals(_list.Items, _items);

    /// <summary>Where the popup list opens: the typed "/", which follows edits; null while this field's list is closed.</summary>
    public ListAnchor? Anchor => IsShowing && _slash is { IsDeleted: false } slash ? ListAnchor.At(_field, slash.Offset) : null;

    private void Open()
    {
        var slash = _field.CaretOffset - 1;
        if (SnippetPicker.OpensAt(_field.Current().Text, _field.LfOffset(slash)))
        {
            _slash = _field.AnchorAt(slash, staysBefore: false);
            Update();
        }
    }

    // Lists the snippets that match, or closes the list when there are none or the "/" no longer opens the picker.
    private void Update()
    {
        if (_slash is not { IsDeleted: false } slash)
        {
            Dismiss("the \"/\" was erased");
            return;
        }

        var field = _field.Current();
        var slashIndex = _field.LfOffset(slash.Offset);
        var shown = SnippetPicker.ShownAt(field, slashIndex, _offered);
        if (shown is null)
        {
            // What ShownAt saw, not its rules, which are Editing's to state.
            _logger.Debug("The snippet list closed because Editing's picker shows nothing: cursor {Cursor}, \"/\" at {SlashIndex}, title {IsTitle}, {OfferedCount} snippets offered",
                field.SelectionStart, slashIndex, _isTitle, _offered.Count);
            Close();
            return;
        }

        _shown = shown;
        _items = [.. shown.Select(snippet => snippet.Name)];
        _popups.Show(_list, _items);
    }

    private void Dismiss(string reason)
    {
        _logger.Debug("The snippet list closed because {Reason}", reason);
        Close();
    }

    private void Close()
    {
        _slash = null;
        _list.Close();
    }

    private void Choose(int position)
    {
        if (!IsShowing)
        {
            return;
        }

        var snippet = _shown[position];
        var slash = _slash?.Offset ?? throw new InvalidOperationException("A snippet was chosen with no \"/\" typed.");
        _slash = null;
        _list.Close();
        _inserter.Insert(_field, snippet, slash);
    }
}
