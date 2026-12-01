using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using Google.Android.Material.Card;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

[UX("TaskView"), Collection(NativeScreenCollection.Name)]
public sealed class TaskViewSwipeUxTests
{
    [Fact]
    public async Task a_short_slide_springs_back_and_a_long_slide_deletes_with_an_undo_above_the_add_button()
    {
        var services = new TaskViewTestServices();
        services.Add("Task C");
        services.Add("Task B");
        services.Add("Task A");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        RecyclerView list = null!;
        View row = null!;
        (long Start, float X, float Y) press = default;
        await screen.CheckAsync(activity =>
        {
            list = TaskViewViews.ListOf(activity);
            row = TaskViewViews.RowTitled(list, "Task B");
            var card = Assert.IsType<MaterialCardView>(TaskViewViews.Descendants(row).First(view => view.Id == Resource.Id.tasklist_task_card));
            Assert.True(card.StrokeWidth > 0);
            var (x, y) = TaskViewViews.Center(row);
            press = TaskViewViews.Press(list, x, y);
            TaskViewViews.MoveTo(list, press, x - row.Width * 0.3f, y);
            var background = TaskViewViews.Descendants(row).First(view => view.Id == Resource.Id.tasklist_swipe_background);
            var slide = TaskViewViews.ColorOf(background);
            Assert.True(global::Android.Graphics.Color.GetRedComponent(slide) > global::Android.Graphics.Color.GetBlueComponent(slide) + 40, "A delete slide uncovers red.");
            TaskViewViews.Release(list, press, x - row.Width * 0.3f, y);
        });
        await MainThread.InvokeOnMainThreadAsync(() => TaskViewViews.WhenDrawn(list, () => CardOf(row).TranslationX == 0));
        await screen.CheckAsync(_ =>
        {
            Assert.Equal(3, services.Tasks.All.Count(task => task.Resolved is null));
            Assert.Empty(TaskViewViews.InAnyWindow(Resource.Id.snackbar_text));
        });

        var deleted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await screen.CheckAsync(activity =>
        {
            var model = TaskViewServices.Current.Get().Model;
            model.Changed += (_, _) => { if (model.UndoPending) { deleted.TrySetResult(); } };
            var (x, y) = TaskViewViews.Center(row);
            press = TaskViewViews.Press(list, x, y);
            TaskViewViews.MoveTo(list, press, x - row.Width * 0.8f, y);
            TaskViewViews.Release(list, press, x - row.Width * 0.8f, y);
        });
        await deleted.Task.WaitAsync(TestWait.ForSignal);

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(["Task A", "Task C"], TaskViewViews.TaskTitles(list));
            var undo = TaskViewViews.InAnyWindow(Resource.Id.snackbar_action).Concat(TaskViewViews.Descendants(activity.Window!.DecorView))
                .OfType<Button>().First(button => button.Text == "Undo");
            var add = activity.FindViewById(Resource.Id.tasklist_add_button)!;
            var undoAt = new int[2];
            var addAt = new int[2];
            undo.GetLocationOnScreen(undoAt);
            add.GetLocationOnScreen(addAt);
            Assert.True(undoAt[1] + undo.Height <= addAt[1], "The Undo bar is above the add button.");
            Assert.True(undo.PerformClick());
        });
        await screen.CheckAsync(activity =>
        {
            Assert.Equal(["Task A", "Task B", "Task C"], TaskViewViews.TaskTitles(list));
            var restored = TaskViewViews.RowTitled(list, "Task B");
            Assert.Equal(0f, CardOf(restored).TranslationX);
        });
    }

    private static View CardOf(View row) =>
        TaskViewViews.Descendants(row).First(view => view.Id == Resource.Id.tasklist_task_card);
}
