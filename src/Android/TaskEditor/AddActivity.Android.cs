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
[Activity(Name = AddActivityName.Value, Exported = false, WindowSoftInputMode = SoftInput.StateAlwaysVisible | SoftInput.AdjustResize)]
internal sealed class AddActivity : AppCompatActivity, IActivityResultCallback
{
    private const string FocusedKey = "memoria.add.focused";
    private const string SelectionsKey = "memoria.add.selections";

    private readonly FieldStyler _titleStyler = new();
    private readonly FieldStyler _descriptionStyler = new();

    private AddDependencies _services = null!;
    private AddEditor _editor = null!;
    private EditText _title = null!;
    private EditText _description = null!;
    private TextView _message = null!;
    private ChipGroup _chipGroup = null!;
    private Chip _addTag = null!;
    private (View View, ToolbarButton Button)[] _buttons = [];
    private ActivityResultLauncher _picker = null!;
    private ListPopupWindow _slashPopup = null!;
    private BackCallback _backCallback = null!;
    private IReadOnlyList<ISnippet>? _shownSnippets;
    private IReadOnlyList<TagChip>? _shownChips;
    private Color _textColor;
    private bool _rendering;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var createdAt = SystemClock.ElapsedRealtime();
        _services = AddActivityServices.Current.Get();
        _editor = _services.NewEditor();
        SetContentView(Resource.Layout.taskeditor_add);

        _title = Find<EditText>(Resource.Id.taskeditor_title);
        _description = Find<EditText>(Resource.Id.taskeditor_description);
        _message = Find<TextView>(Resource.Id.taskeditor_message);
        _chipGroup = Find<ChipGroup>(Resource.Id.taskeditor_tag_chips);
        _addTag = Find<Chip>(Resource.Id.taskeditor_add_tag);
        _textColor = new Color(_description.CurrentTextColor);
        _picker = RegisterForActivityResult(new ActivityResultContracts.PickVisualMedia(), this);
        ConnectSlashList();

        ConnectMenu();
        ConnectToolbar();
        ConnectFields();
        _addTag.Click += (_, _) => AddTagDialog.Show(this, _editor, typed => Command(() => _editor.AddTag(typed)));
        LogWhenKeyboardIsUp(createdAt);

        _editor.Open(PlaceIn(savedInstanceState));
        Render();
    }

    protected override void OnStop()
    {
        base.OnStop();
        Sync();
        _editor.Stop();
    }

    // Since API 28 this runs after OnStop, which has synced the fields into the editor.
    protected override void OnSaveInstanceState(Bundle outState)
    {
        base.OnSaveInstanceState(outState);
        var place = _editor.Place;
        outState.PutInt(FocusedKey, (int)place.Focused);
        outState.PutIntArray(SelectionsKey, [place.TitleStart, place.TitleLength, place.DescriptionStart, place.DescriptionLength]);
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
        _slashPopup = new ListPopupWindow(this)
        {
            AnchorView = _description,
            Width = ViewGroup.LayoutParams.MatchParent,
            InputMethodMode = ListPopupWindowInputMethodMode.Needed,
        };
        _slashPopup.ItemClick += (_, e) => ChooseSnippet(_shownSnippets![e.Position]);
        _slashPopup.DismissEvent += (_, _) =>
        {
            if (_shownSnippets is not null)
            {
                _editor.CloseSlashList();
                RenderSlashList();
            }
        };
        _backCallback = new BackCallback(() => { _editor.CloseSlashList(); RenderSlashList(); });
        OnBackPressedDispatcher.AddCallback(this, _backCallback);
        Find<SelectionEditText>(Resource.Id.taskeditor_description).SelectionMoved += (_, _) => SelectionMoved();
    }

    private sealed class BackCallback(Action closed) : OnBackPressedCallback(false)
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

    private T Find<T>(int id) where T : View => (T)FindViewById(id)!;

    private void ConnectMenu()
    {
        var actions = new Dictionary<int, Action>
        {
            [Resource.Id.taskeditor_save] = Save,
            [Resource.Id.taskeditor_clear] = () => Command(_editor.Clear),
        };
        var toolbar = Find<MaterialToolbar>(Resource.Id.taskeditor_toolbar);
        toolbar.InflateMenu(Resource.Menu.taskeditor_add);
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
            view.AfterTextChanged += (_, _) => Typed(field, view);
            view.FocusChange += (_, e) =>
            {
                if (e.HasFocus)
                {
                    _editor.FocusedField = field;
                    RenderToolbar();
                }
            };
        }
    }

    private void Save()
    {
        Sync();
        var close = _editor.Save();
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

    private static TextAndSelection Snapshot(EditText view)
    {
        var text = view.Text ?? "";
        var start = Math.Clamp(Math.Min(view.SelectionStart, view.SelectionEnd), 0, text.Length);
        var end = Math.Clamp(Math.Max(view.SelectionStart, view.SelectionEnd), start, text.Length);
        return new TextAndSelection(text, start, end - start);
    }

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
    }

    // The cursor moved. Text changes are handled when their text arrives, so only a move in the text the editor already holds counts.
    private void SelectionMoved()
    {
        var snapshot = Snapshot(_description);
        if (_rendering || snapshot.Text != _editor.Description.Text || snapshot == _editor.Description)
        {
            return;
        }

        _editor.Edit(EditorField.Description, snapshot);
        RenderSlashList();
    }

    private void RenderSlashList()
    {
        var snippets = _editor.SlashList;
        _backCallback.Enabled = snippets is not null;
        if (snippets is null)
        {
            _shownSnippets = null;
            if (_slashPopup.IsShowing)
            {
                _slashPopup.Dismiss();
            }

            return;
        }

        if (_shownSnippets is not null && _shownSnippets.SequenceEqual(snippets) && _slashPopup.IsShowing)
        {
            return;
        }

        _shownSnippets = snippets;
        _slashPopup.SetAdapter(new ArrayAdapter<string>(this, AndroidResource.Layout.SimpleListItem1, [.. snippets.Select(snippet => snippet.Name)]));
        _slashPopup.Show();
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
            .Apply(view.EditableText!, _editor.SpansOf(field), TextLooks.Of(IsDark()), _textColor);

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
        var chips = _editor.Chips;
        if (_shownChips is not null && _shownChips.SequenceEqual(chips))
        {
            return;
        }

        _shownChips = chips;
        _chipGroup.RemoveAllViews();
        foreach (var chip in chips)
        {
            _chipGroup.AddView(NewChip(chip));
        }
    }

    private Chip NewChip(TagChip tag)
    {
        var fill = IsDark() ? tag.Color.Dark : tag.Color.Light;
        var chip = new Chip(this)
        {
            Text = tag.Tag,
            Checkable = true,
            Checked = tag.IsChecked,
            Enabled = tag.IsEnabled,
            ChipBackgroundColor = ColorStateList.ValueOf(Color.ParseColor(fill.Background)),
            CheckedIconTint = ColorStateList.ValueOf(Color.ParseColor(fill.Text)),
            Alpha = tag.IsChecked ? 1f : 0.65f,
        };
        chip.SetTextColor(Color.ParseColor(fill.Text));
        chip.Click += (_, _) => Command(() => _editor.ToggleChip(tag.Tag));
        return chip;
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
