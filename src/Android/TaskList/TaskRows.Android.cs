using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>The list's rows: group headings, task cards, and the "N resolved" row. It asks the model for what to show and passes taps on.</summary>
internal sealed class TaskRows(TaskViewActivity activity, TaskViewModel model, ITagColors tagColors) : RecyclerView.Adapter
{
    private const int TaskType = 0;
    private const int ResolvedType = 1;
    private const int GroupType = 2;

    private IReadOnlyList<ListEntry> _entries = [];
    private View? _watched;

    /// <summary>Starts dragging the row's task. Set once, by the list's gesture helper.</summary>
    public Action<RecyclerView.ViewHolder> StartDrag { get; set; } = _ => { };

    public (string Task, string Target, bool Before)? Drop { get; private set; }
    public override int ItemCount => _entries.Count;
    public ListEntry? EntryAt(int position) => position >= 0 && position < _entries.Count ? _entries[position] : null;
    public TaskEntry? TaskAt(int position) => EntryAt(position) as TaskEntry;
    public (int First, int Last)? SpanOf(ScrollRequest request) => ListEntry.SpanOf(_entries, request);

    public override int GetItemViewType(int position) => _entries[position] switch
    {
        TaskEntry => TaskType,
        GroupEntry => GroupType,
        _ => ResolvedType,
    };

    public void Refresh()
    {
        if (model.DescriptionView is { } view)
        {
            (view.View.Parent as ViewGroup)?.RemoveView(view.View);
        }

        WatchHeightOf(model.DescriptionView?.View);
        _entries = ListEntry.Of(model);
        NotifyDataSetChanged();
    }

    // The page's height arrives after the page draws, so the list may need to scroll again to keep the whole task in view.
    // The model releases a description's web view when Task View stops, so the list never touches the old view again: it only forgets it.
    private void WatchHeightOf(View? view)
    {
        if (view == _watched)
        {
            return;
        }

        _watched = view;
        if (view is not null)
        {
            view.LayoutChange += HeightMayHaveChanged;
        }
    }

    private void HeightMayHaveChanged(object? sender, View.LayoutChangeEventArgs e)
    {
        if (ReferenceEquals(sender, _watched) && e.Bottom - e.Top != e.OldBottom - e.OldTop)
        {
            model.DescriptionHeightChanged();
        }
    }

    /// <summary>Moves a task in the list while it's dragged, only among its own group's tasks or among the resolved ones.</summary>
    public bool Drag(int from, int to)
    {
        if (TaskAt(from) is not { } source || TaskAt(to) is not { } target || !source.SharesListWith(target))
        {
            return false;
        }

        var moved = _entries.ToList();
        moved.RemoveAt(from);
        moved.Insert(to, source);
        _entries = moved;
        Drop = (source.Task.Id, target.Task.Id, from > to);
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
        switch (viewType)
        {
            case ResolvedType:
                var button = new Button(activity) { Id = Resource.Id.tasklist_resolved };
                button.Click += (_, _) => model.ToggleResolved();
                return new ResolvedRow(button);
            case GroupType:
                return new GroupRow(activity, model, tagColors);
            default:
                return new TaskRow(LayoutInflater.From(activity)!.Inflate(Resource.Layout.tasklist_task_row, parent, false)!, model, StartDragFrom);
        }
    }

    private void StartDragFrom(RecyclerView.ViewHolder holder) => StartDrag(holder);

    public override void OnBindViewHolder(RecyclerView.ViewHolder holder, int position)
    {
        switch (holder, _entries[position])
        {
            case (ResolvedRow row, ResolvedEntry resolved):
                row.Button.Text = activity.GetString(Resource.String.tasklist_resolved_count, resolved.Count);
                break;
            case (GroupRow row, GroupEntry group):
                row.Show(group);
                break;
            case (TaskRow row, TaskEntry task):
                row.Show(task.Task);
                break;
        }
    }

    private sealed class ResolvedRow(Button button) : RecyclerView.ViewHolder(button)
    {
        public Button Button => button;
    }
}
