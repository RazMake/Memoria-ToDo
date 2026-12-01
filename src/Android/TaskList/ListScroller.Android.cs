using Android.Content;
using Android.Views;
using AndroidX.RecyclerView.Widget;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>
/// Scrolls smoothly in one movement to bring a span of rows into view. When the span's last row is laid out, it shows the rows
/// from the first to the last with as little movement as possible; when they're taller than the list, it puts the first row's top
/// at the list's top. When the last row isn't laid out yet, it targets the first row and puts its top at the list's top, which the
/// list's end limits, so a long span never scrolls past its first row.
/// </summary>
internal sealed class ListScroller : LinearSmoothScroller
{
    private readonly int _first;
    private readonly bool _toTop;

    private ListScroller(Context context, int first, int target, bool toTop) : base(context)
    {
        _first = first;
        _toTop = toTop;
        TargetPosition = target;
    }

    /// <summary>Chooses the scrolling by whether the span's last row is laid out now.</summary>
    public static ListScroller For(Context context, RecyclerView.LayoutManager layout, int first, int last) =>
        first == last || layout.FindViewByPosition(last) is not null
            ? new ListScroller(context, first, last, false)
            : new ListScroller(context, first, first, true);

    public override int CalculateDyToMakeVisible(View? view, int snapPreference)
    {
        if (LayoutManager is not { } layout || view is null)
        {
            return base.CalculateDyToMakeVisible(view, snapPreference);
        }

        if (_toTop)
        {
            return layout.PaddingTop - view.Top;
        }

        var dy = base.CalculateDyToMakeVisible(view, snapPreference);
        var first = layout.FindViewByPosition(_first) ?? view;
        return first.Top + dy < layout.PaddingTop ? layout.PaddingTop - first.Top : dy;
    }
}
