using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>A task's outlined card, with the color and icon a swipe uncovers behind it, and the handle that starts a drag.</summary>
internal sealed class TaskRow : RecyclerView.ViewHolder
{
    private const float FadedAlpha = 0.5f;

    private readonly TaskViewModel _model;
    private readonly TextView _title;
    private readonly FrameLayout _description;
    private readonly TextView _plain;
    private readonly Button _edit;
    private readonly View _background;
    private readonly ImageView _icon;
    private SwipeLook? _look;
    private TaskItem? _task;

    public TaskRow(View itemView, TaskViewModel model, Action<RecyclerView.ViewHolder> startDrag) : base(itemView)
    {
        _model = model;
        Card = itemView.FindViewById(Resource.Id.tasklist_task_card)!;
        _background = itemView.FindViewById(Resource.Id.tasklist_swipe_background)!;
        _icon = itemView.FindViewById<ImageView>(Resource.Id.tasklist_swipe_icon)!;
        _title = itemView.FindViewById<TextView>(Resource.Id.tasklist_task_title)!;
        _description = itemView.FindViewById<FrameLayout>(Resource.Id.tasklist_description)!;
        _plain = itemView.FindViewById<TextView>(Resource.Id.tasklist_plain_description)!;
        _edit = itemView.FindViewById<Button>(Resource.Id.tasklist_edit)!;
        _title.Click += (_, _) => _model.Expand(_task!.Id);
        _edit.Click += (_, _) => _model.EditExpanded();

        // A drag starts only from the handle: a long press selects text or shows a card.
        itemView.FindViewById(Resource.Id.tasklist_drag_handle)!.Touch += (_, e) =>
        {
            if (e.Event?.ActionMasked == MotionEventActions.Down)
            {
                startDrag(this);
            }

            e.Handled = false;
        };
    }

    /// <summary>The card that slides aside while a swipe uncovers its action.</summary>
    public View Card { get; }

    public TaskItem? Task => _task;

    public void Show(TaskItem task)
    {
        _task = task;
        MarkdownText.ShowTitle(_title, _model.TitleOf(task), _model.OpenLink, _model.ShowContactCard);
        var expanded = _model.ExpandedTask?.Id == task.Id;
        _edit.Visibility = expanded ? ViewStates.Visible : ViewStates.Gone;
        _description.RemoveAllViews();
        _plain.Visibility = ViewStates.Gone;
        if (!expanded)
        {
            return;
        }

        if (_model.PlainDescription is { } plain)
        {
            _plain.Text = plain;
            _plain.Visibility = ViewStates.Visible;
        }
        else if (_model.DescriptionView is { } view)
        {
            (view.View.Parent as ViewGroup)?.RemoveView(view.View);
            _description.AddView(view.View);
        }
    }

    /// <summary>Shows what a swipe uncovers: the look's color behind the card and its white icon on the side the card leaves, faded until a release would act.</summary>
    public void ShowSwipe(SwipeLook look, bool toTheLeft, bool wouldAct)
    {
        if (_look != look)
        {
            _look = look;
            var color = Palette.Colors.Single(candidate => candidate.Name == look.ColorName).Light;
            _background.Background = new ColorDrawable(Color.ParseColor(color));
            _icon.SetImageResource(look.Kind switch
            {
                SwipeKind.Delete => Resource.Drawable.tasklist_ic_delete,
                SwipeKind.Reopen => Resource.Drawable.tasklist_ic_reopen,
                _ => Resource.Drawable.tasklist_ic_resolve,
            });
        }

        var gravity = GravityFlags.CenterVertical | (toTheLeft ? GravityFlags.End : GravityFlags.Start);
        if (_icon.LayoutParameters is FrameLayout.LayoutParams parameters && parameters.Gravity != gravity)
        {
            parameters.Gravity = gravity;
            _icon.LayoutParameters = parameters;
        }
        _background.Alpha = wouldAct ? 1f : FadedAlpha;
        _background.Visibility = ViewStates.Visible;
    }

    /// <summary>Hides the swipe's color again, once the card is back in place or gone.</summary>
    public void EndSwipe()
    {
        _look = null;
        _background.Visibility = ViewStates.Invisible;
    }
}
