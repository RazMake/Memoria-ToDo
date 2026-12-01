using Memoria.ToDo.Shared.Contacts;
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
    private readonly IContacts _contacts;
    private readonly MentionChoices _mentionChoices;
    private readonly MentionListState _mention;

    private TaskDraft _draft;
    private TextAndSelection _title = Empty;
    private TextAndSelection _description = Empty;
    private EditorField _mentionField = EditorField.Description;
    private bool _watching;
    private bool _wasUnwatched;

    protected EditorFields(ITasks tasks, IContacts contacts, ITagColors tagColors, TimeProvider time, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(tagColors);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _tasks = tasks;
        _contacts = contacts;
        _time = time;
        _logger = logger;
        _chips = new TagChips(tasks, tagColors, logger);
        _slash = new SlashListState(SnippetChoices, logger);
        _mentionChoices = new MentionChoices(contacts, logger);
        _mention = new MentionListState(_mentionChoices, logger);
        _draft = new TaskDraft("", "", "", []);
    }

    private static TextAndSelection Empty { get; } = new("", 0, 0);

    /// <summary>What the "/" list shows, or null when it's closed.</summary>
    public IReadOnlyList<ISnippet>? SlashList => _slash.Shown;

    /// <summary>What the "@" list shows, one row per contact, or null when it's closed. It belongs to the field the "@" was typed in.</summary>
    public IReadOnlyList<MentionRow>? MentionRows => _mention.Rows;

    /// <summary>The field the "@" list opened in, which is where the list's dropdown shows. Only while <see cref="MentionRows"/> isn't null.</summary>
    public EditorField MentionField => _mentionField;

    /// <summary>
    /// The first row's contact in the current mention template, for the button at the list's top; null while the list is closed or
    /// there's only one template, since a tap would do nothing.
    /// </summary>
    public string? MentionTemplate => _mention.Rows is not null && _mentionChoices.CanChangeTemplate ? _mentionChoices.HeaderOf(_mention.Contacts[0]) : null;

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

    /// <summary>
    /// The user changed a field's text or selection. A change to the text clears the message. A cursor or selection end inside a
    /// mention moves to its nearer edge, and a deletion that touches a mention removes the whole mention.
    /// </summary>
    public void Edit(EditorField field, TextAndSelection value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var before = Get(field);
        if (before.Text != value.Text)
        {
            Message = "";
        }

        value = AroundMentions(field, before, value);
        if (field == EditorField.Title)
        {
            _title = value;
            MentionEdited(field, before, value);
            return;
        }

        var key = TypedKey.Of(before, value, "/\n");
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

        MentionEdited(field, before, value);
    }

    /// <summary>The mention chips in the field's text, in order, each with the contact's live text.</summary>
    internal IReadOnlyList<MentionChip> MentionChipsOf(EditorField field) =>
        [.. Mentions.Chips(Get(field).Text, field == EditorField.Title).Select(mention => new MentionChip(mention.Start, mention.Length, LiveMentions.TextOf(_contacts, mention)))];

    /// <summary>
    /// Raised when Contacts changes while the editor is watching it, on the thread Contacts used; the screen moves to its own thread
    /// and redraws the chips. It never changes the fields' text or selections.
    /// </summary>
    public event EventHandler? ContactsChanged;

    /// <summary>
    /// Starts telling <see cref="ContactsChanged"/> about changes in Contacts. Starting again after <see cref="UnwatchContacts"/> raises
    /// it once, since Contacts may have changed while the editor was stopped. The first start, and a call while already watching,
    /// raise nothing.
    /// </summary>
    public void WatchContacts()
    {
        if (_watching)
        {
            return;
        }

        _watching = true;
        _contacts.Changed += ContactsChangedHandler;
        _logger.Debug("Editor started watching Contacts");
        if (_wasUnwatched)
        {
            _wasUnwatched = false;
            _logger.Debug("Editor tells the screen to redraw, since Contacts may have changed while it was stopped");
            ContactsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Stops what <see cref="WatchContacts"/> started. Does nothing when the editor wasn't watching.</summary>
    public void UnwatchContacts()
    {
        if (!_watching)
        {
            return;
        }

        _watching = false;
        _wasUnwatched = true;
        _contacts.Changed -= ContactsChangedHandler;
        _logger.Debug("Editor stopped watching Contacts");
    }

    private void ContactsChangedHandler(object? sender, EventArgs e) => ContactsChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Moves the "@" list to the next mention template, back to the first after the last; the rows stay.</summary>
    /// <exception cref="InvalidOperationException">The list isn't open.</exception>
    public void NextMentionTemplate()
    {
        if (_mention.Rows is null)
        {
            throw new InvalidOperationException("The mention list isn't open.");
        }

        _mentionChoices.NextTemplate();
    }

    /// <summary>
    /// Replaces the "@" and the text typed after it, in the field the list opened in, with the mention of the contact in row
    /// <paramref name="position"/> in the current template, and closes the list. Then moves that template first in the templates
    /// file; a move that fails keeps the mention and shows why on the message line.
    /// </summary>
    /// <exception cref="InvalidOperationException">The list isn't open.</exception>
    public void ChooseMention(int position)
    {
        var field = _mentionField;
        var (contact, at) = _mention.Take(position);
        Message = "";
        var inserted = MentionPicker.Insert(Get(field), at, _mentionChoices.MentionOf(contact));
        if (field == EditorField.Title)
        {
            _title = inserted;
        }
        else
        {
            _description = inserted;
        }

        FocusedField = field;
        if (_mentionChoices.MoveUsedTemplateFirst() is { } failure)
        {
            Message = failure;
        }
    }

    /// <summary>Closes the "@" list and keeps the text, which is what Back does while it's open. False when none was open.</summary>
    public bool CloseMentionList()
    {
        if (_mention.Rows is null)
        {
            return false;
        }

        _mention.Close("Back closed it");
        return true;
    }

    /// <summary>The field lost the focus: closes the "@" list when it belongs to that field, and keeps the text.</summary>
    public void FocusLost(EditorField field)
    {
        if (field == _mentionField)
        {
            _mention.Close("its field lost the focus");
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

        Require(ToolbarButton.Image);
        InsertIntoDescription(readPicture);
    }

    /// <summary>
    /// Content Android gave <paramref name="field"/> by paste, drop, or keyboard. An image in the description is kept and inserted as
    /// <see cref="InsertImage"/> does, in place of the selection; only the first image's reader runs, at once, and the other items
    /// are ignored. The title ignores images. Returns true when the editor dealt with the content, even if the image failed, so Android
    /// must not paste it; false when it holds no image or the title got only text, so Android's usual paste runs.
    /// </summary>
    public bool Receive(EditorField field, IReadOnlyList<ReceivedItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var first = items.FirstOrDefault(item => item.ReadImage is not null);
        if (first is null)
        {
            _logger.Debug("Editor left {Count} received items in the {Field} to Android: none is an image", items.Count, field);
            return false;
        }

        if (field == EditorField.Title)
        {
            _logger.Debug("Editor ignored an image received in the title");
            return true;
        }

        _logger.Debug("Editor takes the first image of {Count} received items in the description and ignores {Ignored}", items.Count, items.Count - 1);
        InsertIntoDescription(first.ReadImage);
        return true;
    }

    private void InsertIntoDescription(Func<byte[]>? readPicture)
    {
        string? link = null;
        var done = StoreFailures.Run(
            () => link = _tasks.SaveImage(_draft.TaskId, readPicture!(), ""),
            TaskFailureText.ImageMessageOf,
            message => Message = message,
            _logger);
        if (done)
        {
            Edit(EditorField.Description, Snippets.Image.Insert(_description, new SnippetInput { ImageMarkdown = link }));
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

    // A deletion that touches a mention removes the whole mention; otherwise each selection end inside a mention moves out of it.
    private static TextAndSelection AroundMentions(EditorField field, TextAndSelection before, TextAndSelection now)
    {
        var title = field == EditorField.Title;
        var change = TextChange.Between(before, now);
        if (change.Removed > 0 && change.Inserted == 0)
        {
            var (start, end) = Mentions.Widened(Mentions.Chips(before.Text, title), change.Start, change.Start + change.Removed);
            if (start != change.Start || end != change.Start + change.Removed)
            {
                return new TextAndSelection(before.Text.Remove(start, end - start), start, 0);
            }
        }

        var mentions = Mentions.Chips(now.Text, title);
        var selectionStart = Mentions.Outside(mentions, now.SelectionStart);
        var selectionEnd = Math.Max(selectionStart, Mentions.Outside(mentions, now.SelectionStart + now.SelectionLength));
        return selectionStart == now.SelectionStart && selectionEnd == now.SelectionStart + now.SelectionLength
            ? now
            : new TextAndSelection(now.Text, selectionStart, selectionEnd - selectionStart);
    }

    // Follows the "@" list through the change. An edit in the other field leaves the list alone, unless it types an "@" there.
    private void MentionEdited(EditorField field, TextAndSelection before, TextAndSelection now)
    {
        if (field != _mentionField && _mention.IsActive)
        {
            if (TypedKey.Of(before, now, "@") is null)
            {
                return;
            }

            _mention.Close("an \"@\" was typed in the other field");
        }

        _mentionField = field;
        _mention.Edited(before, now);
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
        _mention.Close("the draft was loaded");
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
