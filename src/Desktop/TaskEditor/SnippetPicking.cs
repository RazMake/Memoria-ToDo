using System.Windows.Input;
using ICSharpCode.AvalonEdit.Document;
using Memoria.ToDo.Shared.Editing;
using Serilog;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// Ctrl+/ in a field opens the snippet list of the snippets the field offers, at the cursor. It narrows as the user types, closes when
/// Editing's picker shows nothing, Ctrl+/ is pressed again, or the field loses the keyboard focus, and choosing a snippet inserts it in
/// place of what was typed since Ctrl+/. A list shared by several fields belongs to the field that showed its items last.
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
    private TextAnchor? _opened;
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
        popups.WatchOtherTypedListOpenAtEdits(field, list);
        list.Changed += () =>
        {
            // Closed or taken over from outside (Esc, another list, the window): what this picking held is gone.
            if (_opened is not null && !IsShowing)
            {
                _logger.Debug("The snippet list closed from outside the picker: Esc, another list opening, or the window");
                _opened = null;
            }
        };
        // An anchor follows the text it sits in, so erasing text before it would slide it back instead of leaving the cursor before it.
        field.Document.Changing += (_, e) =>
        {
            if (IsShowing && _opened is { } opened && e.RemovalLength > 0 && e.Offset < opened.Offset)
            {
                Dismiss("text before the position it opened at was erased");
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

    /// <summary>Adds Ctrl+/ and Ctrl+number-pad-/, which open the list at the cursor, or close it when it is open.</summary>
    public void AddKeysTo(KeyMap keys) => keys
        .On(ModifierKeys.Control, Key.Oem2, Toggle)
        .On(ModifierKeys.Control, Key.Divide, Toggle);

    /// <summary>Whether this field's snippets are the ones the list shows now.</summary>
    public bool IsShowing => _list.IsOpen && ReferenceEquals(_list.Items, _items);

    /// <summary>Where the popup list opens: the cursor at Ctrl+/, which follows edits; null while this field's list is closed.</summary>
    public ListAnchor? Anchor => IsShowing && _opened is { IsDeleted: false } opened ? ListAnchor.At(_field, opened.Offset) : null;

    private void Toggle()
    {
        if (IsShowing)
        {
            Dismiss("Ctrl+/ was pressed with it open");
            return;
        }

        _opened = _field.AnchorAt(_field.SelectionStart, staysBefore: true);
        _logger.Debug("The snippet list opened in the {Field} at {Cursor}", _isTitle ? "Title" : "Description", _field.SelectionStart);
        Update();
    }

    // Lists the snippets that match, or closes the list when Editing's picker shows none.
    private void Update()
    {
        if (_opened is not { IsDeleted: false } opened)
        {
            Dismiss("the position it opened at was deleted");
            return;
        }

        var field = _field.Current();
        var openedIndex = _field.LfOffset(opened.Offset);
        var shown = SnippetPicker.ShownFrom(field, openedIndex, _offered);
        if (shown is null)
        {
            // What ShownFrom saw, not its rules, which are Editing's to state.
            _logger.Debug("The snippet list closed because Editing's picker shows nothing: cursor {Cursor}, opened at {OpenedIndex}, title {IsTitle}, {OfferedCount} snippets offered",
                field.SelectionStart, openedIndex, _isTitle, _offered.Count);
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
        _opened = null;
        _list.Close();
    }

    private void Choose(int position)
    {
        if (!IsShowing)
        {
            return;
        }

        var snippet = _shown[position];
        var opened = _opened?.Offset ?? throw new InvalidOperationException("A snippet was chosen with no Ctrl+/ pressed.");
        _logger.Debug("The snippet list closed because {Snippet} was chosen", snippet.Name);
        _opened = null;
        _list.Close();

        // With nothing typed, the snippet works on the selection as its key does; a replacement from here would delete the selection.
        _inserter.Insert(_field, snippet, opened < _field.SelectionStart ? opened : null);
    }
}
