using Android.Graphics;
using Android.Views;
using AndroidX.RecyclerView.Widget;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>
/// The list's swipes and drag. A swipe slides the task's card aside to show what it will do, and acts only when the slide is deliberate.
/// A drag starts only from a task's handle, never from a long press, and stays within the task's group or the resolved tasks.
/// </summary>
internal sealed class TaskGestures(TaskRows rows, TaskViewModel model, ListTouches touches) : ItemTouchHelper.Callback
{
    // The card must slide past this share of the list's width, clearly beyond Android's default half, before letting go acts.
    private const float SwipeShare = 0.6f;

    public override bool IsLongPressDragEnabled => false;

    public override int GetMovementFlags(RecyclerView recyclerView, RecyclerView.ViewHolder holder) =>
        rows.TaskAt(holder.BindingAdapterPosition) is null ? 0
            : MakeMovementFlags(ItemTouchHelper.Up | ItemTouchHelper.Down, ItemTouchHelper.Left | ItemTouchHelper.Right);

    public override bool OnMove(RecyclerView recyclerView, RecyclerView.ViewHolder source, RecyclerView.ViewHolder target) =>
        rows.Drag(source.BindingAdapterPosition, target.BindingAdapterPosition);

    public override float GetSwipeThreshold(RecyclerView.ViewHolder viewHolder) => SwipeShare;

    // A fling never acts alone: only the distance does.
    public override float GetSwipeEscapeVelocity(float defaultValue) => float.MaxValue;

    public override void OnSwiped(RecyclerView.ViewHolder holder, int direction)
    {
        if (rows.TaskAt(holder.BindingAdapterPosition) is { } entry)
        {
            model.Swipe(entry.Task.Id, direction == ItemTouchHelper.Left);
        }
    }

    // The look is set as the swipe starts, so the color is there before the first frame draws.
    public override void OnSelectedChanged(RecyclerView.ViewHolder? viewHolder, int actionState)
    {
        if (actionState == ItemTouchHelper.ActionStateSwipe && viewHolder is TaskRow row)
        {
            Show(row, touches.MovesLeft, false);
            DefaultUIUtil.OnSelected(row.Card);
            return;
        }

        base.OnSelectedChanged(viewHolder, actionState);
    }

    public override void OnChildDraw(Canvas c, RecyclerView recyclerView, RecyclerView.ViewHolder viewHolder,
        float dX, float dY, int actionState, bool isCurrentlyActive)
    {
        if (actionState == ItemTouchHelper.ActionStateSwipe && viewHolder is TaskRow row)
        {
            Show(row, dX < 0 || (dX == 0 && touches.MovesLeft), Math.Abs(dX) > recyclerView.Width * SwipeShare);
            DefaultUIUtil.OnDraw(c, recyclerView, row.Card, dX, dY, actionState, isCurrentlyActive);
            return;
        }

        base.OnChildDraw(c, recyclerView, viewHolder, dX, dY, actionState, isCurrentlyActive);
    }

    public override void OnChildDrawOver(Canvas c, RecyclerView recyclerView, RecyclerView.ViewHolder? viewHolder,
        float dX, float dY, int actionState, bool isCurrentlyActive)
    {
        if (actionState == ItemTouchHelper.ActionStateSwipe && viewHolder is TaskRow row)
        {
            DefaultUIUtil.OnDrawOver(c, recyclerView, row.Card, dX, dY, actionState, isCurrentlyActive);
            return;
        }

        base.OnChildDrawOver(c, recyclerView, viewHolder, dX, dY, actionState, isCurrentlyActive);
    }

    public override void ClearView(RecyclerView recyclerView, RecyclerView.ViewHolder viewHolder)
    {
        base.ClearView(recyclerView, viewHolder);
        if (viewHolder is TaskRow row)
        {
            DefaultUIUtil.ClearView(row.Card);
            row.EndSwipe();
        }

        rows.FinishDrag();
    }

    private void Show(TaskRow row, bool left, bool wouldAct)
    {
        if (row.Task is { } task)
        {
            row.ShowSwipe(SwipeLook.Of(model.ResolveSwipesLeft, task.Resolved is not null, left), left, wouldAct);
        }
    }
}
