using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Google.Android.Material.Card;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

[UX("TaskView"), Collection(NativeScreenCollection.Name)]
public sealed class TaskViewGroupsUxTests
{
    [Fact]
    public async Task groups_collapse_cards_are_outlined_new_content_scrolls_into_view_and_the_handle_drags()
    {
        var services = new TaskViewTestServices();
        services.TagOrder.Seed("work", "home");
        // Enough resolved tasks to be taller than any phone screen, so opening them must keep "N resolved" in view.
        for (var i = 0; i < 30; i++)
        {
            services.Tasks.Resolve(services.Add($"Done {i}").Id);
        }
        for (var i = 0; i < 10; i++)
        {
            services.Add($"Loose {i}");
        }

        services.Add("Home one", "", "home");
        services.Add("Work one", "", "work");
        var second = services.Add("Work two", "", "work");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        RecyclerView list = null!;

        await screen.CheckAsync(activity =>
        {
            list = TaskViewViews.ListOf(activity);
            var headings = TaskViewViews.Rows(list).SelectMany(TaskViewViews.Descendants)
                .Where(view => view.Id == Resource.Id.tasklist_group_heading).Select(TaskViewViews.TextOf).ToList();
            Assert.Equal(["work", "home", "No tag"], headings.Select(text => text.Split(' ')[0] == "No" ? "No tag" : text.Trim()));
            Assert.Equal(["Work two", "Work one", "Home one"], TaskViewViews.TaskTitles(list).Take(3));

            foreach (var row in TaskViewViews.Rows(list).Where(row => TaskViewViews.Descendants(row).Any(view => view.Id == Resource.Id.tasklist_task_title)))
            {
                var card = Assert.IsType<MaterialCardView>(TaskViewViews.Descendants(row).First(view => view.Id == Resource.Id.tasklist_task_card));
                Assert.True(card.StrokeWidth > 0, "A task is an outlined card.");
            }

            Assert.All(TaskViewViews.Descendants(TaskViewViews.Heading(list, "work")!), view => Assert.IsNotType<MaterialCardView>(view));
            Assert.True(TaskViewViews.Heading(list, "work")!.PerformClick());
        });

        await screen.CheckAsync(activity =>
        {
            Assert.DoesNotContain("Work one", TaskViewViews.TaskTitles(list));
            var count = TaskViewViews.Descendants(TaskViewViews.Heading(list, "work")!).Single(view => view.Id == Resource.Id.tasklist_group_count);
            Assert.Contains("2", TaskViewViews.TextOf(count));
            Assert.True(TaskViewViews.Heading(list, "work")!.PerformClick());
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Contains("Work one", TaskViewViews.TaskTitles(list));
            var handle = TaskViewViews.Descendants(TaskViewViews.RowTitled(list, "Work two")).First(view => view.Id == Resource.Id.tasklist_drag_handle);
            var below = TaskViewViews.RowTitled(list, "Work one");
            var from = ListPoint(list, handle);
            var press = TaskViewViews.Press(list, from.X, from.Y);
            TaskViewViews.MoveTo(list, press, from.X, below.Bottom + 5);
            TaskViewViews.Release(list, press, from.X, below.Bottom + 5);
        });

        await screen.CheckAsync(_ =>
        {
            var work = services.Tasks.All.Where(task => task.Tags.Contains("work")).Select(task => task.Title).ToList();
            Assert.Equal(["Work one", "Work two"], work);
            Assert.Equal(second.Id, services.Tasks.All.Single(task => task.Title == "Work two").Id);
        });

        await MainThread.InvokeOnMainThreadAsync(() => ScrolledToEnd(list));
        await screen.CheckAsync(activity =>
        {
            var last = TaskViewViews.RowTitled(list, TaskViewViews.TaskTitles(list).Last());
            Assert.True(TaskViewViews.TitleIn(last).PerformClick());
        });
        await MainThread.InvokeOnMainThreadAsync(() => TaskViewViews.WhenDrawn(list, () => ExpandedTaskRevealed(list, services)));

        // The expanded description pushed the resolved button down, so bring it back on screen before tapping it.
        await MainThread.InvokeOnMainThreadAsync(() => ScrolledToEnd(list));
        await screen.CheckAsync(activity =>
        {
            var button = Assert.IsAssignableFrom<Button>(ResolvedRow(list)!.SelectMany(TaskViewViews.Descendants)
                .First(view => view.Id == Resource.Id.tasklist_resolved));
            Assert.True(button.PerformClick());
        });
        await MainThread.InvokeOnMainThreadAsync(() => TaskViewViews.WhenDrawn(list, () => list.ScrollState == RecyclerView.ScrollStateIdle && ResolvedControlAndFirstTaskInView(list)));

        await screen.CheckAsync(_ =>
        {
            Assert.True(ResolvedControlAndFirstTaskInView(list), "The \"N resolved\" row and the first resolved task are both in view, though the opened tasks are taller than the screen.");
        });
    }

    // The resolved button's row and the row below it, or null when the button's row isn't laid out.
    private static IReadOnlyList<View>? ResolvedRow(RecyclerView list)
    {
        var rows = TaskViewViews.Rows(list);
        var index = rows.ToList().FindIndex(row => TaskViewViews.Descendants(row).Any(view => view.Id == Resource.Id.tasklist_resolved));
        return index < 0 ? null : [.. rows.Skip(index).Take(2)];
    }

    private static bool ResolvedControlAndFirstTaskInView(RecyclerView list)
    {
        if (ResolvedRow(list) is not [var button, var first])
        {
            return false;
        }

        var firstTitle = TaskViewViews.Descendants(first).OfType<TextView>().FirstOrDefault(view => view.Id == Resource.Id.tasklist_task_title);
        return firstTitle?.Text?.StartsWith("Done ", StringComparison.Ordinal) == true
            && button.Top >= 0 && first.Bottom <= list.Height;
    }

    private static Task ScrolledToEnd(RecyclerView list)
    {
        list.ScrollToPosition(list.GetAdapter()!.ItemCount - 1);
        return TaskViewViews.WhenDrawn(list, () => ResolvedRow(list) is not null);
    }

    // A task that fits the list is fully in view; one taller than the list has its top at the list's top edge.
    private static bool ExpandedTaskRevealed(RecyclerView list, TaskViewTestServices services)
    {
        View? row = services.Views.LastOrDefault()?.View;
        while (row?.Parent is not null && row.Parent is not RecyclerView)
        {
            row = row.Parent as View;
        }

        if (row?.Parent is null || list.ScrollState != RecyclerView.ScrollStateIdle)
        {
            return false;
        }

        var layout = list.GetLayoutManager()!;
        var top = layout.GetDecoratedTop(row);
        var bottom = layout.GetDecoratedBottom(row);
        var viewportBottom = list.Height - list.PaddingBottom;
        return bottom - top <= viewportBottom - list.PaddingTop
            ? top >= list.PaddingTop && bottom <= viewportBottom
            : top == list.PaddingTop;
    }

    private static (float X, float Y) ListPoint(RecyclerView list, View view)
    {
        var at = new int[2];
        var listAt = new int[2];
        view.GetLocationOnScreen(at);
        list.GetLocationOnScreen(listAt);
        return (at[0] - listAt[0] + view.Width / 2f, at[1] - listAt[1] + view.Height / 2f);
    }
}
