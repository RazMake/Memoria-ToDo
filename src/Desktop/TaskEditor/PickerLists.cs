using System.Windows.Controls;
using System.Windows.Input;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// The lists an editor's text fields pop up: colors, snippets, tasks to link to, and contacts. Each opens in a popup at the cursor,
/// as <see cref="ListPopup"/> says. At most one is open; Down and Enter act on it, and Esc closes it. Fields that share an editor share these.
/// </summary>
internal sealed class PickerLists
{
    private readonly ITheme _theme;
    private readonly ILogger _logger;
    private readonly ChoiceList _colorChoices = new();
    private readonly ChoiceList _snippetChoices = new();
    private readonly ChoiceList _taskChoices = new();
    private readonly ChoiceList _mentionChoices = new();
    private readonly List<SnippetPicking> _snippetPickings = [];
    private readonly List<MentionPicking> _mentionPickings = [];

    public PickerLists(ITasks tasks, IContacts contacts, IReadOnlyList<PaletteColor> palette, ITheme theme, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(theme);
        _theme = theme;
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(palette);
        Contacts = contacts;
        Popups = new PopupLists(_colorChoices, _snippetChoices, _taskChoices, _mentionChoices);
        Colors = new ColorPicking([.. palette.Select(color => color.Name)], _colorChoices, Popups);
        TaskReferences = new TaskReferencePicking(tasks, contacts, _taskChoices, Popups);
        Keys = Popups.AddKeysTo(new KeyMap())
            .Try(ModifierKeys.None, Key.Tab, NextMentionTemplate);
    }

    public IContacts Contacts { get; }

    /// <summary>Makes "@" in the field open the contact list in a popup under it. <paramref name="report"/> gets the message to show when choosing a contact can't move its template first.</summary>
    public void PickMentionsIn(StyledTextEditor field, Action<string> report)
    {
        ArgumentNullException.ThrowIfNull(report);
        _mentionPickings.Add(new MentionPicking(field, _mentionChoices, Popups, Contacts, _logger, report));
    }

    /// <summary>Makes Ctrl+/ in the field, a key of <paramref name="keys"/>, open the snippet list in a popup at the cursor, of the snippets the field offers.</summary>
    public void PickSnippetsIn(StyledTextEditor field, SnippetInserter snippets, bool isTitle, KeyMap keys)
    {
        var picking = new SnippetPicking(field, _snippetChoices, Popups, snippets, isTitle, _logger);
        picking.AddKeysTo(keys);
        _snippetPickings.Add(picking);
    }

    public PopupLists Popups { get; }

    public ColorPicking Colors { get; }

    public TaskReferencePicking TaskReferences { get; }

    /// <summary>The list Ctrl+/ opens.</summary>
    public ChoiceList SnippetChoices => _snippetChoices;

    /// <summary>Down, Up, Enter, and Tab, which act on the open list; to run before a field's own keys.</summary>
    public KeyMap Keys { get; }

    /// <summary>Adds the lists' popups to the panel, which they go with. A list shows only while open, and takes no room in the panel.</summary>
    public void AddTo(Panel panel)
    {
        Add(panel, _colorChoices, new PopupList("ColorList", _colorChoices, PopupList.Row()), () => Colors.Anchor);
        Add(panel, _snippetChoices, new PopupList("SnippetList", _snippetChoices, PopupList.Row()),
            () => _snippetPickings.Select(picking => picking.Anchor).FirstOrDefault(anchor => anchor is not null));
        Add(panel, _taskChoices, new PopupList("TaskReferenceList", _taskChoices, PopupList.Row()), () => TaskReferences.Anchor);
        Add(panel, _mentionChoices, new MentionPopupList(_mentionChoices, ShowingMentions, NextMentionTemplate, _theme), () => ShowingMentions()?.Anchor);
    }

    private void Add(Panel panel, ChoiceList list, System.Windows.UIElement content, Func<ListAnchor?> anchor)
    {
        var popup = new ListPopup(list, content, anchor, _logger);
        panel.Children.Add(popup);
        PopupClosers.Attach(popup, () => list.Close());
    }

    private bool NextMentionTemplate() => _mentionPickings.Any(picking => picking.NextTemplate());

    private MentionPicking? ShowingMentions() => _mentionPickings.FirstOrDefault(picking => picking.IsShowing);
}
