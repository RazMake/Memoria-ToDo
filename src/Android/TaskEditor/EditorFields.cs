using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// Shared Add and Edit fields, without a view: the two fields with their cursors, the tag chips, the message line, and
/// what each toolbar button does. The activity passes taps and text changes in and shows what it holds.
/// See docs/architecture/android/task-editor.md.
/// </summary>
internal abstract class EditorFields
{
    private static readonly string[] PaletteNames = [.. Palette.Colors.Select(color => color.Name)];

    protected readonly ITasks _tasks;
    private readonly TimeProvider _time;
    protected readonly ILogger _logger;
    private readonly TagChips _chips;
    private readonly SlashListState _slash;

    private TaskDraft _draft;
    private TextAndSelection _title = Empty;
    private TextAndSelection _description = Empty;

    protected EditorFields(ITasks tasks, ITagColors tagColors, TimeProvider time, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(tagColors);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _tasks = tasks;
        _time = time;
        _logger = logger;
        _chips = new TagChips(tasks, tagColors, logger);
        _slash = new SlashListState(SnippetChoices, logger);
        _draft = new TaskDraft("", "", "", []);
    }

    private static TextAndSelection Empty { get; } = new("", 0, 0);

    /// <summary>What the "/" list shows, or null when it's closed.</summary>
    public IReadOnlyList<ISnippet>? SlashList => _slash.Shown;

    public TextAndSelection Title => _title;

    public TextAndSelection Description => _description;

    public EditorField FocusedField { get; set; } = EditorField.Title;

    /// <summary>The words on the message line, or "" for none.</summary>
    public string Message { get; protected set; } = "";

    public IReadOnlyList<TagChip> Chips => _chips.Chips();

    public bool CanAddTag => _chips.CanAdd;

    /// <summary>The checked tags in the order they were checked, which is what Save would save.</summary>
    internal IReadOnlyList<string> Tags => _chips.Checked;

    /// <summary>The snippets the "/" button lists: every one except the task reference.</summary>
    public IReadOnlyList<ISnippet> SnippetChoices { get; } = [.. Snippets.All.Where(snippet => snippet != Snippets.TaskReference)];

    /// <summary>The palette's color names, in the order the color list shows them.</summary>
    public IReadOnlyList<string> ColorNames => PaletteNames;

    /// <summary>Restores the focused field and clamps its selections to the text already loaded.</summary>
    /// <param name="kept">Where the user was before Android recreated the editor.</param>
    protected void RestorePlace(EditorPlace? kept)
    {
        if (kept is not null)
        {
            FocusedField = kept.Focused;
            _title = Clamped(_title.Text, kept.TitleStart, kept.TitleLength);
            _description = Clamped(_description.Text, kept.DescriptionStart, kept.DescriptionLength);
        }
    }

    /// <summary>Where the user is now, after the activity has synced the fields.</summary>
    public EditorPlace Place => new(FocusedField, _title.SelectionStart, _title.SelectionLength, _description.SelectionStart, _description.SelectionLength);

    private static TextAndSelection Clamped(string text, int start, int length)
    {
        var clampedStart = Math.Clamp(start, 0, text.Length);
        return new TextAndSelection(text, clampedStart, Math.Clamp(length, 0, text.Length - clampedStart));
    }

    protected bool HasTitle()
    {
        if (string.IsNullOrWhiteSpace(_title.Text))
        {
            FocusedField = EditorField.Title;
            _logger.Debug("Editor refused a blank title");
            return false;
        }

        return true;
    }

    /// <summary>The user changed a field's text or selection. A change to the text clears the message.</summary>
    public void Edit(EditorField field, TextAndSelection value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var before = Get(field);
        if (before.Text != value.Text)
        {
            Message = "";
        }

        if (field == EditorField.Title)
        {
            _title = value;
            return;
        }

        var key = TypedKey(before, value);
        if (key == '\n')
        {
            value = Enter(before, value);
        }

        _description = value;
        if (key == '/')
        {
            _slash.Open(value, before.SelectionStart);
        }
        else
        {
            _slash.Follow(before, value);
        }
    }

    /// <exception cref="ArgumentException">No chip shows the tag.</exception>
    public void ToggleChip(string tag) => _chips.Toggle(tag);

    public void AddTag(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);
        _chips.Add(typed);
    }

    /// <summary>Tags in use that contain what's typed in the "+" field, except the checked ones, most-used first.</summary>
    public IReadOnlyList<string> SuggestTags(string typed) => _tasks.SuggestTags(typed, _chips.Checked);

    /// <summary>Whether the button does anything in the focused field: List, Image, and Snippets only in the description.</summary>
    public bool IsEnabled(ToolbarButton button) => button switch
    {
        ToolbarButton.List or ToolbarButton.Image or ToolbarButton.Snippets => FocusedField == EditorField.Description,
        _ => true,
    };

    public void Bold() => Command(ToolbarButton.Bold, Formatting.Bold);

    public void Italic() => Command(ToolbarButton.Italic, Formatting.Italic);

    public void ToggleBullets() => Command(ToolbarButton.List, Lists.ToggleBullets);

    /// <exception cref="ArgumentException">The color isn't in the palette.</exception>
    public void Color(string name) => Command(ToolbarButton.Color, field => Formatting.Color(field, name, PaletteNames));

    /// <summary>
    /// Keeps the picture <paramref name="readPicture"/> reads with the draft and inserts its Markdown at the cursor. Does
    /// nothing when it's null, which is the picker left without a picture. A failure inserts nothing and shows why.
    /// </summary>
    public void InsertImage(Func<byte[]>? readPicture)
    {
        if (readPicture is null)
        {
            return;
        }

        string? link = null;
        Require(ToolbarButton.Image);
        var done = StoreFailures.Run(
            () => link = _tasks.SaveImage(_draft.TaskId, readPicture(), ""),
            TaskFailureText.ImageMessageOf,
            message => Message = message,
            _logger);
        if (done)
        {
            Command(ToolbarButton.Image, field => Snippets.Image.Insert(field, new SnippetInput { ImageMarkdown = link }));
        }
    }

    /// <summary>Closes the snippet list and keeps the text, which is what Back does while it's open.</summary>
    public void CloseSlashList() => _slash.Close("Back closed it");

    /// <summary>
    /// Replaces the "/" and the text typed after it with the snippet, and closes the list. <paramref name="clipboardText"/> is what
    /// the link snippet reads. Returns true for the image snippet: the "/" and the typed text are gone, the cursor is where they
    /// were, and the activity opens the Photo Picker, then calls <see cref="InsertImage"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The list isn't open.</exception>
    public bool ChooseSnippet(ISnippet snippet, string? clipboardText)
    {
        ArgumentNullException.ThrowIfNull(snippet);
        var slash = _slash.Index;
        if (slash < 0)
        {
            throw new InvalidOperationException("The snippet list isn't open.");
        }

        var field = _description;
        _slash.Close($"{snippet.Name} was chosen");
        Message = "";
        var pickPicture = snippet == Snippets.Image;
        if (pickPicture)
        {
            _description = field.Replacing(slash, "");
        }
        else
        {
            var input = new SnippetInput { Now = _time.GetLocalNow(), ClipboardText = clipboardText ?? "" };
            _description = SnippetPicker.Insert(field, slash, snippet, input);
        }

        return pickPicture;
    }

    /// <summary>
    /// The toolbar's "/": types a "/" at the cursor of the description, replacing a selection, after a space when the character
    /// before isn't a space or a line break so the list opens, then opens the list.
    /// </summary>
    public void TypeSlash()
    {
        Require(ToolbarButton.Snippets);
        var field = _description;
        var start = field.SelectionStart;
        var typed = start == 0 || field.Text[start - 1] is ' ' or '\n' ? "/" : " /";
        var cursor = start + typed.Length;
        Message = "";
        _description = field.Replacing(start, typed);
        _slash.Open(_description, cursor - 1);
    }

    /// <summary>Rendering's spans of the field's whole text.</summary>
    public IReadOnlyList<StyledSpan> SpansOf(EditorField field) =>
        StyledSpans.Of(Get(field).Text, field == EditorField.Title ? MarkdownField.Title : MarkdownField.Description);

    // The "/" or "\n" the user typed at the old cursor, replacing any selection, or null for a paste, a deletion, or a cursor move.
    private static char? TypedKey(TextAndSelection before, TextAndSelection now)
    {
        var start = before.SelectionStart;
        if (now.Text == before.Text || now.SelectionLength != 0 || now.SelectionStart != start + 1 || now.Text.Length != before.Text.Length - before.SelectionLength + 1)
        {
            return null;
        }

        var key = now.Text[start];
        var unchanged = key is '/' or '\n'
            && now.Text.AsSpan(0, start).SequenceEqual(before.Text.AsSpan(0, start))
            && now.Text.AsSpan(start + 1).SequenceEqual(before.Text.AsSpan(start + before.SelectionLength));
        return unchanged ? key : null;
    }

    // Typing Enter in a list continues or ends it; outside a list it stays the plain break the keyboard typed.
    private TextAndSelection Enter(TextAndSelection before, TextAndSelection typed)
    {
        var entered = Lists.Enter(before);
        if (entered is null)
        {
            _logger.Debug("Editor left Enter at {Cursor} as a plain line break: not in a list", before.SelectionStart);
            return typed;
        }

        _logger.Debug(
            entered.Text.Length < before.Text.Length ? "Editor ended the list at {Cursor}: the item was empty" : "Editor continued the list at {Cursor}",
            before.SelectionStart);
        return entered;
    }

    protected TaskDraft Current() => _draft with { Title = _title.Text, Description = _description.Text, Tags = [.. _chips.Checked] };

    protected void Load(TaskDraft draft)
    {
        _draft = draft;
        _title = new TextAndSelection(draft.Title, draft.Title.Length, 0);
        _description = new TextAndSelection(draft.Description, draft.Description.Length, 0);
        _chips.Reset(draft.Tags);
        _slash.Close("the draft was loaded");
        FocusedField = EditorField.Title;
    }

    private void Command(ToolbarButton button, Func<TextAndSelection, TextAndSelection> apply)
    {
        Require(button);
        Edit(FocusedField, apply(Get(FocusedField)));
    }

    private void Require(ToolbarButton button)
    {
        if (!IsEnabled(button))
        {
            throw new InvalidOperationException($"{button} is off in the {FocusedField}.");
        }
    }

    private TextAndSelection Get(EditorField field) => field == EditorField.Title ? _title : _description;
}
