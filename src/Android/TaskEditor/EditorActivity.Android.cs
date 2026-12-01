using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Content.Res;
using Android.Graphics;
using Android.OS;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using AndroidX.Activity.Result;
using AndroidX.Activity.Result.Contract;
using AndroidX.AppCompat.App;
using AndroidX.Core.View;
using Google.Android.Material.AppBar;
using Google.Android.Material.Chip;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Rendering;
using AlertDialog = AndroidX.AppCompat.App.AlertDialog;
using AndroidResource = Android.Resource;
using AndroidUri = Android.Net.Uri;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// The Add screen. It only passes taps and text changes to <see cref="AddEditor"/> and shows what the editor holds:
/// the fields, their styling, the message line, the tag chips, and the toolbar. The keyboard is up with the cursor in the title.
/// </summary>
internal abstract class EditorActivity : AppCompatActivity, IActivityResultCallback
{
    private const string FocusedKey = "memoria.add.focused";
    private const string SelectionsKey = "memoria.add.selections";

    private readonly FieldStyler _titleStyler = new();
    private readonly FieldStyler _descriptionStyler = new();

    private AddDependencies _services = null!;
    private EditorFields _editor = null!;
    private EditText _title = null!;
    private EditText _description = null!;
    private TextView _message = null!;
    private ITagChipRow _tagRow = null!;
    private Chip _addTag = null!;
    private (View View, ToolbarButton Button)[] _buttons = [];
    private ActivityResultLauncher _picker = null!;
    private TextDropdown _slashList = null!;
    private TextDropdown _mentionList = null!;
    private Button _templateButton = null!;
    private BackCallback _backCallback = null!;
    private Color _textColor;
    private bool _rendering;

    protected EditorFields Editor => _editor;

    /// <summary>The "@" list's dropdown, under the field being typed in.</summary>
    internal ListPopupWindow MentionPopup => _mentionList.Popup;
    protected abstract AddDependencies Dependencies { get; }
    protected abstract EditorFields OpenEditor(Bundle? saved, EditorPlace? place);
    protected abstract bool SaveChanges();
    protected abstract void Stopped();
    protected virtual Action? ClearCommand => null;
    protected virtual void SaveEditorState(Bundle state) { }
    protected virtual void LeaveScreen() => Finish();

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var createdAt = SystemClock.ElapsedRealtime();
        _services = Dependencies;
        _editor = OpenEditor(savedInstanceState, PlaceIn(savedInstanceState));
        _editor.ContactsChanged += (_, _) =>
        {
            _services.Logger.Debug("Editor redraws its chips because Contacts changed");
            RunOnUiThread(Render);
        };
        SetContentView(Resource.Layout.taskeditor_add);

        _title = Find<EditText>(Resource.Id.taskeditor_title);
        _description = Find<EditText>(Resource.Id.taskeditor_description);
        _message = Find<TextView>(Resource.Id.taskeditor_message);
        _tagRow = TagChipRow.Create(this);
        Find<FrameLayout>(Resource.Id.taskeditor_tag_chips).AddView(_tagRow.View);
        _tagRow.Tapped += (_, tag) => Command(() => _editor.ToggleChip(tag));
        _addTag = Find<Chip>(Resource.Id.taskeditor_add_tag);
        _textColor = new Color(_description.CurrentTextColor);
        _picker = RegisterForActivityResult(new ActivityResultContracts.PickVisualMedia(), this);
        ConnectSlashList();
        ConnectMentionList();
        ConnectMenu();
        ConnectToolbar();
        ConnectFields();
        _addTag.Click += (_, _) => AddTagDialog.Show(this, _editor, typed => Command(() => _editor.AddTag(typed)));
        LogWhenKeyboardIsUp(createdAt);

        Render();
    }

    protected override void OnStart()
    {
        base.OnStart();
        _editor.WatchContacts();
    }

    protected override void OnStop()
    {
        base.OnStop();
        _editor.UnwatchContacts();
        Sync();
        Stopped();
    }

    // Since API 28 this runs after OnStop, which has synced the fields into the editor.
    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        Sync();
        var place = _editor.Place;
        outState.PutInt(FocusedKey, (int)place.Focused);
        outState.PutIntArray(SelectionsKey, [place.TitleStart, place.TitleLength, place.DescriptionStart, place.DescriptionLength]);
        SaveEditorState(outState);
    }

    private static EditorPlace? PlaceIn(Bundle? saved)
    {
        var selections = saved?.GetIntArray(SelectionsKey);
        return selections is [var titleStart, var titleLength, var descriptionStart, var descriptionLength]
            ? new EditorPlace((EditorField)saved!.GetInt(FocusedKey), titleStart, titleLength, descriptionStart, descriptionLength)
            : null;
    }

    // The snippet list: a popup under the description that doesn't take focus, so the keyboard stays up. Back closes it.
    private void ConnectSlashList()
    {
        _slashList = new TextDropdown(this, _description);
        _slashList.Chosen += (_, position) => ChooseSnippet(_editor.SlashList![position]);
        _slashList.Dismissed += (_, _) =>
        {
            _editor.CloseSlashList();
            RenderSlashList();
        };
        _backCallback = new BackCallback(() =>
        {
            if (_editor.SlashList is not null)
            {
                _editor.CloseSlashList();
                RenderSlashList();
            }
            else if (_editor.CloseMentionList())
            {
                RenderMentionList();
            }
            else
            {
                Sync();
                LeaveScreen();
                Render();
            }
        });
        OnBackPressedDispatcher.AddCallback(this, _backCallback);
        foreach (var (field, view) in new[] { (EditorField.Title, _title), (EditorField.Description, _description) })
        {
            ((SelectionEditText)view).SelectionMoved += (_, _) => SelectionMoved(field, view);
        }
    }

    // The "@" list: a dropdown under the field being typed in that doesn't take focus, so the keyboard stays up. A button at its
    // top moves to the next mention template while there is more than one.
    private void ConnectMentionList()
    {
        _mentionList = new TextDropdown(this);
        _templateButton = new Button(this, null, AndroidResource.Attribute.BorderlessButtonStyle);
        _templateButton.Click += (_, _) =>
        {
            Sync();
            _editor.NextMentionTemplate();
            RenderMentionList();
        };
        _mentionList.Chosen += (_, position) =>
        {
            Sync();
            _editor.ChooseMention(position);
            Render();
        };
        _mentionList.Dismissed += (_, _) =>
        {
            _editor.CloseMentionList();
            RenderMentionList();
        };
    }

    private sealed class BackCallback(Action closed) : OnBackPressedCallback(true)
    {
        public override void HandleOnBackPressed() => closed();
    }

    // The Photo Picker's answer: the picture's address, or null when the user left without one.
    public void OnActivityResult(Java.Lang.Object? result)
    {
        var uri = result as AndroidUri;
        Sync();
        _editor.InsertImage(uri is null ? null : () => PictureReader.Read(ContentResolver!, uri));
        Render();
    }

    // Pasted, dropped, or keyboard-sent content: true when the editor dealt with it, so Android must not paste it.
    private bool Receive(EditorField field, string source, IReadOnlyList<ReceivedItem> items)
    {
        _services.Logger.Debug("Editor received {Count} items in the {Field} from {Source}", items.Count, field, source);
        Sync();
        var handled = _editor.Receive(field, items);
        if (handled)
        {
            Render();
        }

        return handled;
    }

    private T Find<T>(int id) where T : View => (T)FindViewById(id)!;

    private void ConnectMenu()
    {
        var actions = new Dictionary<int, Action>
        {
            [Resource.Id.taskeditor_save] = Save,
        };
        var toolbar = Find<MaterialToolbar>(Resource.Id.taskeditor_toolbar);
        toolbar.InflateMenu(Resource.Menu.taskeditor_add);
        if (ClearCommand is { } clear)
        {
            actions[Resource.Id.taskeditor_clear] = () => Command(clear);
        }
        else
        {
            toolbar.Menu!.RemoveItem(Resource.Id.taskeditor_clear);
            toolbar.Title = GetString(Resource.String.taskeditor_edit_title);
        }
        toolbar.MenuItemClick += (_, e) => actions[e.Item!.ItemId]();
    }

    private void ConnectToolbar()
    {
        var actions = new (int Id, ToolbarButton Button, Action Tapped)[]
        {
            (Resource.Id.taskeditor_bold, ToolbarButton.Bold, () => Command(_editor.Bold)),
            (Resource.Id.taskeditor_italic, ToolbarButton.Italic, () => Command(_editor.Italic)),
            (Resource.Id.taskeditor_list, ToolbarButton.List, () => Command(_editor.ToggleBullets)),
            (Resource.Id.taskeditor_color, ToolbarButton.Color, PickColor),
            (Resource.Id.taskeditor_image, ToolbarButton.Image, PickPicture),
            (Resource.Id.taskeditor_snippets, ToolbarButton.Snippets, PickSnippet),
        };
        _buttons = [.. actions.Select(action => (Find<View>(action.Id), action.Button))];
        foreach (var (id, _, tapped) in actions)
        {
            Find<View>(id).Click += (_, _) => tapped();
        }
    }

    private void ConnectFields()
    {
        var fields = new[] { (EditorField.Title, _title), (EditorField.Description, _description) };
        foreach (var (field, view) in fields)
        {
            var types = field == EditorField.Description ? ReceivedContentListener.ImageTypes : ReceivedContentListener.TextTypes;
            ViewCompat.SetOnReceiveContentListener(view, types, new ReceivedContentListener(ContentResolver!, (source, items) => Receive(field, source, items)));
            view.AfterTextChanged += (_, _) => Typed(field, view);
            view.FocusChange += (_, e) =>
            {
                if (e.HasFocus)
                {
                    _editor.FocusedField = field;
                    RenderToolbar();
                }
                else
                {
                    _editor.FocusLost(field);
                    RenderMentionList();
                }
            };
        }
    }

    private void Save()
    {
        Sync();
        var close = SaveChanges();
        Render();
        if (!close)
        {
            return;
        }

        if (_editor.Message == "")
        {
            Finish();
            return;
        }

        // The task was saved but a notice failed: tell the user, then close.
        var dialog = new AlertDialog.Builder(this).SetMessage(_editor.Message)!.SetPositiveButton(Resource.String.taskeditor_ok, (_, _) => { })!.Create()!;
        dialog.DismissEvent += (_, _) => Finish();
        dialog.Show();
    }

    private void PickColor()
    {
        var names = _editor.ColorNames.ToArray();
        new AlertDialog.Builder(this).SetItems(names, (_, e) => Command(() => _editor.Color(names[e.Which])))!.Show();
    }

    private void PickPicture()
    {
        Sync();
        _picker.Launch(new PickVisualMediaRequest.Builder()
            .SetMediaType(ActivityResultContracts.PickVisualMedia.ImageOnly.Instance)!
            .Build());
    }

    private void PickSnippet()
    {
        Sync();
        _editor.TypeSlash();
        Render();
    }

    private void ChooseSnippet(ISnippet snippet)
    {
        Sync();
        var clipboardText = snippet.Needs == SnippetNeeds.ClipboardText ? ClipboardText() : null;
        var pickPicture = _editor.ChooseSnippet(snippet, clipboardText);
        Render();
        if (pickPicture)
        {
            PickPicture();
        }
    }

    private string? ClipboardText()
    {
        var clipboard = (ClipboardManager)GetSystemService(ClipboardService)!;
        var clip = clipboard.PrimaryClip;
        return clip is { ItemCount: > 0 } ? clip.GetItemAt(0)?.CoerceToText(this)?.ToString() : null;
    }

    // Runs a change to the editor with the fields as the user left them, then shows the result.
    private void Command(Action change)
    {
        Sync();
        change();
        Render();
    }

    // Tells the editor what the fields hold now: their text and cursors.
    private void Sync()
    {
        _editor.Edit(EditorField.Title, Snapshot(_title));
        _editor.Edit(EditorField.Description, Snapshot(_description));
    }

    private static TextAndSelection Snapshot(EditText view) => EditTextSnapshot.Of(view);

    private void Typed(EditorField field, EditText view)
    {
        if (_rendering)
        {
            return;
        }

        _editor.Edit(field, Snapshot(view));
        Refresh(field, view);
    }

    // Shows the editor's answer to a change: its corrected text (a list continued on Enter), styles, message, and snippet list.
    private void Refresh(EditorField field, EditText view)
    {
        _rendering = true;
        try
        {
            Show(field, view);
        }
        finally
        {
            _rendering = false;
        }

        RenderMessage();
        RenderSlashList();
        RenderMentionList();
    }

    // The cursor moved. Text changes are handled when their text arrives, so only a move in the text the editor already holds counts.
    private void SelectionMoved(EditorField field, EditText view)
    {
        var snapshot = Snapshot(view);
        var model = field == EditorField.Title ? _editor.Title : _editor.Description;
        if (_rendering || snapshot.Text != model.Text || snapshot == model)
        {
            return;
        }

        _editor.Edit(field, snapshot);
        Refresh(field, view);
    }

    private void RenderMentionList()
    {
        var rows = _editor.MentionRows;
        if (rows is null)
        {
            _mentionList.Hide();
            return;
        }

        var template = _editor.MentionTemplate;
        if (template is not null)
        {
            _templateButton.Text = template;
        }

        _mentionList.Show(
            [.. rows.Select(row => row.Text)],
            _editor.MentionField == EditorField.Title ? _title : _description,
            template is null ? null : _templateButton);
    }

    private void RenderSlashList()
    {
        var snippets = _editor.SlashList;
        if (snippets is null)
        {
            _slashList.Hide();
            return;
        }

        _slashList.Show([.. snippets.Select(snippet => snippet.Name)]);
    }

    private void Render()
    {
        _rendering = true;
        try
        {
            Show(EditorField.Title, _title);
            Show(EditorField.Description, _description);
            RenderMessage();
            RenderChips();
            RenderToolbar();
            (_editor.FocusedField == EditorField.Title ? _title : _description).RequestFocus();
        }
        finally
        {
            _rendering = false;
        }

        RenderSlashList();
        RenderMentionList();
    }

    private void Show(EditorField field, EditText view)
    {
        var model = field == EditorField.Title ? _editor.Title : _editor.Description;
        if (view.Text != model.Text)
        {
            view.Text = model.Text;
        }

        if (Snapshot(view) != model)
        {
            view.SetSelection(model.SelectionStart, model.SelectionStart + model.SelectionLength);
        }

        RenderStyles(field, view);
    }

    private void RenderStyles(EditorField field, EditText view) =>
        (field == EditorField.Title ? _titleStyler : _descriptionStyler)
            .Apply(view.EditableText!, _editor.SpansOf(field), _editor.MentionChipsOf(field), TextLooks.Of(IsDark()), _textColor, Resources!.DisplayMetrics!.Density);

    private void RenderMessage()
    {
        _message.Text = _editor.Message;
        _message.Visibility = _editor.Message == "" ? ViewStates.Gone : ViewStates.Visible;
    }

    private void RenderToolbar()
    {
        foreach (var (view, button) in _buttons)
        {
            view.Enabled = _editor.IsEnabled(button);
        }
    }

    private void RenderChips()
    {
        _addTag.Enabled = _editor.CanAddTag;
        _tagRow.Show(_editor.Chips);
    }

    private bool IsDark() => (Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes;

    // Logs at Debug how long Add took, from its start and from the app process's start, until the keyboard showed.
    private void LogWhenKeyboardIsUp(long createdAt)
    {
        var root = Find<View>(Resource.Id.taskeditor_root);
        void Check(object? sender, EventArgs e)
        {
            if (ViewCompat.GetRootWindowInsets(root)?.IsVisible(WindowInsetsCompat.Type.Ime()) != true)
            {
                return;
            }

            root.ViewTreeObserver!.GlobalLayout -= Check;
            var now = SystemClock.ElapsedRealtime();
            _services.Logger.Debug(
                "Add accepted typing {SinceAddStarted} ms after it started and {SinceProcessStarted} ms after the app process started",
                now - createdAt, now - Process.StartElapsedRealtime);
        }

        root.ViewTreeObserver!.GlobalLayout += Check;
    }
}
