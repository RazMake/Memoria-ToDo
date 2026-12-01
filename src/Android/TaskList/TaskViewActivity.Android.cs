using Android.App;
using Android.OS;
using Android.Content.Res;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using AndroidX.AppCompat.App;
using AndroidX.RecyclerView.Widget;
using AndroidX.SwipeRefreshLayout.Widget;
using Google.Android.Material.AppBar;
using Google.Android.Material.BottomSheet;
using Google.Android.Material.FloatingActionButton;
using Google.Android.Material.Snackbar;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Android.TaskEditor;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Task View: a top app bar with a Settings item, the tasks under their tag headings, and a floating Add button. It only passes taps on.</summary>
[Activity(Name = TaskViewActivityName.Value, Exported = false)]
internal sealed class TaskViewActivity : AppCompatActivity
{
    private static readonly Handler Ui = new(Looper.MainLooper!);
    private TaskViewActions _actions = null!;
    private TaskViewModel _model = null!;
    private RecyclerView _list = null!;
    private SwipeRefreshLayout _refresh = null!;
    private TextView _syncStatus = null!;
    private TaskRows _rows = null!;
    private TextView _message = null!;
    private LinearLayout _banner = null!;
    private TextView _bannerText = null!;
    private Button _bannerAction = null!;
    private EditText _search = null!;
    private OnBackPressedCallback _searchBack = null!;
    private Snackbar? _undo;
    private string? _undoShown;
    private BottomSheetDialog? _card;
    private Dialog? _image;
    private IDescriptionWebView? _imageShown;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        _actions = TaskViewServices.Current.Get();
        _model = _actions.Model;
        SetContentView(Resource.Layout.tasklist_task_view);

        var toolbar = FindViewById<MaterialToolbar>(Resource.Id.tasklist_toolbar)!;
        toolbar.InflateMenu(Resource.Menu.tasklist_task_view);
        toolbar.MenuItemClick += (_, e) =>
        {
            if (e.Item!.ItemId == Resource.Id.tasklist_search_action)
            {
                if (_model.SearchOpen)
                {
                    _model.CloseSearch();
                    Render();
                }
                else
                {
                    _model.OpenSearch();
                    Render();
                    _search.RequestFocus();
                }
            }
            else
            {
                _actions.SettingsTapped();
            }
        };

        _search = FindViewById<EditText>(Resource.Id.tasklist_search)!;
        _search.AfterTextChanged += (_, _) => _model.SetSearch(_search.Text ?? "");
        // Added before the alias list attaches its own callback, which must keep taking Back first.
        _searchBack = new SearchBackCallback(() =>
        {
            _model.CloseSearch();
            Render();
        });
        OnBackPressedDispatcher.AddCallback(this, _searchBack);
        ContactAliasList.Attach(this, _search, _actions.Contacts, _actions.Logger);
        _banner = FindViewById<LinearLayout>(Resource.Id.tasklist_banner)!;
        _bannerText = FindViewById<TextView>(Resource.Id.tasklist_banner_text)!;
        _bannerAction = FindViewById<Button>(Resource.Id.tasklist_banner_action)!;
        _bannerAction.Click += (_, _) => _model.BannerActionTapped();
        _message = FindViewById<TextView>(Resource.Id.tasklist_message)!;
        _list = new RecyclerView(this);
        _list.SetLayoutManager(new LinearLayoutManager(this));
        _rows = new TaskRows(this, _model, _actions.TagColors);
        _list.SetAdapter(_rows);
        _refresh = FindViewById<SwipeRefreshLayout>(Resource.Id.tasklist_refresh)!;
        _refresh.AddView(_list,
            new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        _refresh.Refresh += async (_, _) =>
        {
            await _actions.Sync.PullAsync();
            RenderSync();
        };
        _syncStatus = FindViewById<TextView>(Resource.Id.tasklist_sync_status)!;
        _syncStatus.Click += (_, _) => _actions.Sync.StatusTapped();

        // The touch watcher goes first, so it sees each press before the helper starts a swipe.
        var touches = new ListTouches(_model.ListTouched);
        _list.AddOnItemTouchListener(touches);
        var helper = new ItemTouchHelper(new TaskGestures(_rows, _model, touches));
        helper.AttachToRecyclerView(_list);
        _rows.StartDrag = helper.StartDrag;

        FindViewById<FloatingActionButton>(Resource.Id.tasklist_add_button)!.Click += (_, _) => _actions.AddTapped();
    }

    protected override void OnStart()
    {
        base.OnStart();
        _model.Changed += ModelChanged;
        _model.ScrollRequested += ScrollRequested;
        _model.CardRequested += CardRequested;
        _actions.TagColors.Changed += ModelChanged;
        _actions.Sync.Changed += SyncChanged;
        _model.Start(action => Ui.Post(action), (Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes);
        _actions.Sync.Start(action => Ui.Post(action));
        RenderSync();
    }

    protected override void OnStop()
    {
        _model.Changed -= ModelChanged;
        _model.ScrollRequested -= ScrollRequested;
        _model.CardRequested -= CardRequested;
        _actions.TagColors.Changed -= ModelChanged;
        _actions.Sync.Changed -= SyncChanged;
        _actions.Sync.Stop();
        _model.Stop();
        _card?.Dismiss();
        _card = null;
        RenderImage();
        _undo?.Dismiss();
        _undo = null;
        _undoShown = null;
        base.OnStop();
    }

    private void ModelChanged(object? sender, EventArgs args) => Ui.Post(Render);

    private void SyncChanged(object? sender, EventArgs args) => Ui.Post(RenderSync);

    private void RenderSync()
    {
        _refresh.Refreshing = _actions.Sync.Refreshing;
        var line = _actions.Sync.StatusLine;
        _syncStatus.Text = line;
        _syncStatus.Visibility = line is null ? ViewStates.Gone : ViewStates.Visible;
    }

    // Posted after the render, so the rows the request names are in the list when it scrolls.
    private void ScrollRequested(object? sender, ScrollRequest request) => Ui.Post(() => Ui.Post(() =>
    {
        if (_rows.SpanOf(request) is { } span)
        {
            var layout = _list.GetLayoutManager()!;
            layout.StartSmoothScroll(ListScroller.For(this, layout, span.First, span.Last));
        }
    }));

    private void CardRequested(object? sender, ContactDetails details) => Ui.Post(() =>
    {
        _card?.Dismiss();
        _card = ContactCardSheet.Show(this, details);
    });

    private void Render()
    {
        _search.Visibility = _model.SearchOpen ? ViewStates.Visible : ViewStates.Gone;
        _searchBack.Enabled = _model.SearchOpen;

        if (_search.Text != _model.SearchText)
        {
            _search.Text = _model.SearchText;
        }

        _message.Text = _model.Message;
        var banner = _model.Banner;
        _banner.Visibility = banner is null ? ViewStates.Gone : ViewStates.Visible;
        _bannerText.Text = banner?.Text ?? "";
        _bannerAction.Text = banner?.ActionLabel ?? "";
        _bannerAction.Visibility = banner?.ActionLabel is null ? ViewStates.Gone : ViewStates.Visible;
        _message.Visibility = _model.Message.Length == 0 ? ViewStates.Gone : ViewStates.Visible;
        RenderUndo();
        RenderImage();
        _rows.Refresh();
    }

    // The viewer is a full-screen dialog over Task View, showing the model's image web view. Back cancels the dialog, which closes the
    // viewer in the model; the model also closes it when Task View stops or the viewer fails, and then the dialog goes with it.
    private void RenderImage()
    {
        var view = _model.ImageView;
        if (view == _imageShown)
        {
            return;
        }

        _image?.Dismiss();
        _image = null;
        _imageShown = view;
        if (view is null)
        {
            return;
        }

        (view.View.Parent as ViewGroup)?.RemoveView(view.View);
        _image = new ComponentDialog(this, global::Android.Resource.Style.ThemeBlackNoTitleBarFullScreen);
        _image.SetContentView(view.View, new ViewGroup.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent));
        _image.CancelEvent += (_, _) => _model.CloseImage();
        _image.Show();
    }

    // A Snackbar above the Add button; it stays until Undo is tapped or something else makes the delete final.
    private void RenderUndo()
    {
        if (!_model.UndoPending)
        {
            _undo?.Dismiss();
            _undo = null;
            _undoShown = null;
            return;
        }

        if (_undo is { IsShownOrQueued: true } && _undoShown == _model.UndoLabel)
        {
            return;
        }

        _undo?.Dismiss();
        _undoShown = _model.UndoLabel;
        _undo = (Snackbar)Snackbar.Make(FindViewById(Resource.Id.tasklist_root)!, _model.UndoLabel, Snackbar.LengthIndefinite)!
            .SetAction(Resource.String.tasklist_undo, _ => _model.Undo())!
            .SetAnchorView(Resource.Id.tasklist_add_button)!;
        _undo.Show();
    }

    private sealed class SearchBackCallback(Action closed) : OnBackPressedCallback(false)
    {
        public override void HandleOnBackPressed() => closed();
    }
}
