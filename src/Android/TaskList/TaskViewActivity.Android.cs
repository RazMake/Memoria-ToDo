using Android.App;
using Android.OS;
using Android.Content.Res;
using Android.Views;
using Android.Widget;
using AndroidX.AppCompat.App;
using AndroidX.RecyclerView.Widget;
using AndroidX.SwipeRefreshLayout.Widget;
using Google.Android.Material.AppBar;
using Google.Android.Material.FloatingActionButton;
using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Tasks;
using Orientation = Android.Widget.Orientation;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Task View: a top app bar with a Settings item, an empty list area, and a floating Add button. It only passes taps on.</summary>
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
    private ITagChipRow _tags = null!;
    private TextView _message = null!;
    private LinearLayout _undo = null!;
    private LinearLayout _banner = null!;
    private TextView _bannerText = null!;
    private Button _bannerAction = null!;
    private TextView _undoLabel = null!;
    private EditText _search = null!;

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
                _search.Visibility = _search.Visibility == ViewStates.Visible ? ViewStates.Gone : ViewStates.Visible;
                if (_search.Visibility == ViewStates.Visible)
                {
                    _search.RequestFocus();
                }
                else
                {
                    _search.Text = "";
                }
            }
            else
            {
                _actions.SettingsTapped();
            }
        };

        _search = FindViewById<EditText>(Resource.Id.tasklist_search)!;
        _search.AfterTextChanged += (_, _) => _model.SetSearch(_search.Text ?? "");
        ContactAliasList.Attach(this, _search, _actions.Contacts, _actions.Logger);
        _banner = FindViewById<LinearLayout>(Resource.Id.tasklist_banner)!;
        _bannerText = FindViewById<TextView>(Resource.Id.tasklist_banner_text)!;
        _bannerAction = FindViewById<Button>(Resource.Id.tasklist_banner_action)!;
        _bannerAction.Click += (_, _) => _model.BannerActionTapped();
        _message = FindViewById<TextView>(Resource.Id.tasklist_message)!;
        _undo = FindViewById<LinearLayout>(Resource.Id.tasklist_undo_bar)!;
        _undoLabel = FindViewById<TextView>(Resource.Id.tasklist_undo_label)!;
        FindViewById<Button>(Resource.Id.tasklist_undo)!.Click += (_, _) => _model.Undo();
        _tags = TagChipRow.Create(this);
        _tags.Tapped += (_, tag) => _model.ToggleTag(tag);
        FindViewById<FrameLayout>(Resource.Id.tasklist_tags)!.AddView(_tags.View);
        _list = new RecyclerView(this);
        _list.SetLayoutManager(new LinearLayoutManager(this));
        _rows = new TaskRows(this, _model);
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
        new ItemTouchHelper(new TaskGestures(_rows, _model)).AttachToRecyclerView(_list);

        FindViewById<FloatingActionButton>(Resource.Id.tasklist_add_button)!.Click += (_, _) => _actions.AddTapped();
    }

    protected override void OnStart()
    {
        base.OnStart();
        _model.Changed += ModelChanged;
        _model.ScrollRequested += ScrollRequested;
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
        _actions.TagColors.Changed -= ModelChanged;
        _actions.Sync.Changed -= SyncChanged;
        _actions.Sync.Stop();
        _model.Stop();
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

    private void ScrollRequested(object? sender, string id) => Ui.Post(() =>
    {
        var index = _rows.IndexOf(id);
        if (index >= 0)
        {
            _list.ScrollToPosition(index);
        }
    });

    private void Render()
    {
        if (_model.SearchText.Length > 0)
        {
            _search.Visibility = ViewStates.Visible;
        }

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
        _undo.Visibility = _model.UndoPending ? ViewStates.Visible : ViewStates.Gone;
        _undoLabel.Text = _model.UndoLabel;
        _tags.Show(_model.FilterChips(_actions.TagColors));
        _rows.Refresh();
    }
}

internal sealed class TaskRows(TaskViewActivity activity, TaskViewModel model) : RecyclerView.Adapter
{
    private List<TaskItem?> _items = [];
    public (string Task, string Target, bool Before)? Drop { get; private set; }
    public override int ItemCount => _items.Count;
    public TaskItem? TaskAt(int position) => position >= 0 && position < _items.Count ? _items[position] : null;
    public int IndexOf(string id) => _items.FindIndex(task => task?.Id == id);
    public override int GetItemViewType(int position) => _items[position] is null ? 1 : 0;

    public void Refresh()
    {
        if (model.DescriptionView is { } view)
        {
            (view.View.Parent as ViewGroup)?.RemoveView(view.View);
        }
        _items = [.. model.OpenTasks];
        if (model.ResolvedCount > 0)
        {
            _items.Add(null);
            _items.AddRange(model.ResolvedTasks);
        }

        NotifyDataSetChanged();
    }

    public bool Drag(int from, int to)
    {
        var source = TaskAt(from);
        var target = TaskAt(to);
        if (source is null || target is null || (source.Resolved is null) != (target.Resolved is null))
        {
            return false;
        }

        _items.RemoveAt(from);
        _items.Insert(to, source);
        Drop = (source.Id, target.Id, from > to);
        NotifyItemMoved(from, to);
        return true;
    }

    public void FinishDrag()
    {
        if (Drop is { } drop)
        {
            Drop = null;
            model.Move(drop.Task, drop.Target, drop.Before);
        }
    }

    public override RecyclerView.ViewHolder OnCreateViewHolder(ViewGroup parent, int viewType)
    {
        if (viewType == 1)
        {
            var button = new Button(activity) { Id = Resource.Id.tasklist_resolved };
            button.Click += (_, _) => model.ToggleResolved();
            return new ResolvedRow(button);
        }

        return new TaskRow(activity, model);
    }

    public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
    {
        if (holder is ResolvedRow resolved)
        {
            resolved.Button.Text = activity.GetString(Resource.String.tasklist_resolved_count, model.ResolvedCount);
        }
        else
        {
            ((TaskRow)holder).Show(_items[position]!);
        }
    }

    private sealed class ResolvedRow(Button button) : RecyclerView.ViewHolder(button)
    {
        public Button Button => button;
    }

    private sealed class TaskRow : RecyclerView.ViewHolder
    {
        private readonly TaskViewModel _model;
        private readonly TextView _title;
        private readonly FrameLayout _description;
        private readonly TextView _plain;
        private readonly Button _edit;
        private TaskItem? _task;

        public TaskRow(TaskViewActivity activity, TaskViewModel model) : base(new LinearLayout(activity))
        {
            _model = model;
            var layout = (LinearLayout)ItemView;
            layout.Orientation = Orientation.Vertical;
            layout.LayoutParameters = new RecyclerView.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
            layout.SetPadding(16, 8, 16, 8);
            _title = new TextView(activity) { Id = Resource.Id.tasklist_task_title, TextSize = 18 };
            _title.SetPadding(0, 12, 0, 12);
            _title.Click += (_, _) => _model.Expand(_task!.Id);
            _description = new FrameLayout(activity);
            _plain = new TextView(activity);
            _edit = new Button(activity) { Id = Resource.Id.tasklist_edit, Text = activity.GetString(Resource.String.tasklist_edit) };
            _edit.Click += (_, _) => _model.EditExpanded();
            layout.AddView(_title);
            layout.AddView(_description);
            layout.AddView(_edit);
        }

        public void Show(TaskItem task)
        {
            _task = task;
            MarkdownText.ShowTitle(_title, _model.TitleOf(task), _model.OpenLink);
            var expanded = _model.ExpandedTask?.Id == task.Id;
            _edit.Visibility = expanded ? ViewStates.Visible : ViewStates.Gone;
            _description.RemoveAllViews();
            if (!expanded)
            {
                return;
            }

            if (_model.PlainDescription is { } plain)
            {
                _plain.Text = plain;
                _description.AddView(_plain);
            }
            else if (_model.DescriptionView is { } view)
            {
                (view.View.Parent as ViewGroup)?.RemoveView(view.View);
                _description.AddView(view.View);
            }
        }
    }
}

internal sealed class TaskGestures(TaskRows rows, TaskViewModel model) : ItemTouchHelper.Callback
{
    public override int GetMovementFlags(RecyclerView recyclerView, RecyclerView.ViewHolder holder) =>
        rows.TaskAt(holder.BindingAdapterPosition) is null ? 0
            : MakeMovementFlags(ItemTouchHelper.Up | ItemTouchHelper.Down, ItemTouchHelper.Left | ItemTouchHelper.Right);

    public override bool OnMove(RecyclerView recyclerView, RecyclerView.ViewHolder source, RecyclerView.ViewHolder target) =>
        rows.Drag(source.BindingAdapterPosition, target.BindingAdapterPosition);

    public override void OnSwiped(RecyclerView.ViewHolder holder, int direction)
    {
        if (rows.TaskAt(holder.BindingAdapterPosition) is { } task)
        {
            model.Swipe(task.Id, direction == ItemTouchHelper.Left);
        }
    }

    public override void ClearView(RecyclerView recyclerView, RecyclerView.ViewHolder viewHolder)
    {
        base.ClearView(recyclerView, viewHolder);
        rows.FinishDrag();
    }
}
