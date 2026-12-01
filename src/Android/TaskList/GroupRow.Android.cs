using Android.Content;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>A group's heading: its tag as one colored chip, or "No tag" as plain text, and how many tasks it hides while collapsed. A tap anywhere on it collapses or expands the group.</summary>
internal sealed class GroupRow : RecyclerView.ViewHolder
{
    private readonly ITagColors _tagColors;
    private readonly ITagChipRow _chips;
    private readonly TextView _noTag;
    private readonly TextView _count;
    private string? _tag;

    public GroupRow(Context context, TaskViewModel model, ITagColors tagColors) : base(new HeadingView(context))
    {
        _tagColors = tagColors;
        var heading = (HeadingView)ItemView;
        heading.Click += (_, _) => model.ToggleGroup(_tag);
        _chips = TagChipRow.Create(context);
        _noTag = new TextView(context) { TextSize = 16 };
        _count = new TextView(context) { Id = Resource.Id.tasklist_group_count };
        _count.SetPadding(Dp(context, 8), 0, 0, 0);
        heading.AddView(_chips.View, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
        heading.AddView(_noTag);
        heading.AddView(_count);
    }

    public void Show(GroupEntry group)
    {
        _tag = group.Tag;
        if (group.Tag is { } tag)
        {
            _chips.Show([new TagChip(tag, true, true, TagColors.ForTag(tag, _tagColors.ColorOf(tag)))]);
            _noTag.Text = "";
        }
        else
        {
            _chips.Show([]);
            _noTag.Text = TagGroups.NoTagText;
        }

        _chips.View.Visibility = group.Tag is null ? ViewStates.Gone : ViewStates.Visible;
        _noTag.Visibility = group.Tag is null ? ViewStates.Visible : ViewStates.Gone;
        _count.Text = group.Collapsed ? ItemView.Context!.GetString(Resource.String.tasklist_group_count, group.Count) : "";
        _count.Visibility = group.Collapsed ? ViewStates.Visible : ViewStates.Gone;
    }

    private static int Dp(Context context, int value) => (int)(value * context.Resources!.DisplayMetrics!.Density);

    // It takes every touch itself, so the chip inside can't take a tap meant for the heading.
    private sealed class HeadingView : LinearLayout
    {
        public HeadingView(Context context) : base(context)
        {
            Id = Resource.Id.tasklist_group_heading;
            Orientation = Orientation.Horizontal;
            SetGravity(GravityFlags.CenterVertical);
            SetPadding(Dp(context, 16), Dp(context, 8), Dp(context, 16), Dp(context, 8));
            Clickable = true;
            Focusable = true;
            LayoutParameters = new RecyclerView.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
        }

        public override bool OnInterceptTouchEvent(MotionEvent? ev) => true;
    }
}
