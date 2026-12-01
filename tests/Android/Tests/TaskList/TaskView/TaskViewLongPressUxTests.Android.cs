using Android.Views;
using Android.Widget;
using Google.Android.Material.Card;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

[UX("TaskView"), Collection(NativeScreenCollection.Name)]
public sealed class TaskViewLongPressUxTests(ITestOutputHelper output)
{
    [Fact]
    public async Task long_pressing_selects_a_title_word_or_opens_a_mentions_card_even_after_memory_is_collected_and_a_tapped_description_image_opens_a_viewer_that_back_closes()
    {
        var services = new TaskViewTestServices();
        services.UseContacts(ContactFiles.Person("ana", "Ana Pop", ("alias", "anap"), ("location", "Cluj")));
        services.Add($"Plan budget with {TaskViewTestServices.OldAna}", $"Talk to {TaskViewTestServices.OldAna}");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        TextView title = null!;
        TaskViewActivity current = null!;

        void WriteSelection(string stage) =>
            output.WriteLine($"{stage}: selection={title.SelectionStart}..{title.SelectionEnd}, selected={title.HasSelection}, focused={title.HasFocus}.");

        await screen.CheckAsync(activity =>
        {
            current = activity;
            var list = TaskViewViews.ListOf(activity);
            title = TaskViewViews.TitleIn(TaskViewViews.RowTitled(list, "Plan budget with Ana Pop"));
        });
        await TaskViewViews.LongPressTitleAsync(current, title, "budget", () => TaskViewViews.WhenDrawn(title, () => title.HasSelection));

        await screen.CheckAsync(activity =>
        {
            Assert.True(title.HasSelection, "A long press selects the word.");
            Assert.Equal("budget", title.Text!.Substring(title.SelectionStart, title.SelectionEnd - title.SelectionStart));
            Assert.Empty(services.Edit.Opened);
            Assert.Null(TaskViewServices.Current.Get().Model.ExpandedTask);
        });

        await screen.CheckAsync(activity =>
        {
            TaskViewViews.TapTitle(title, 2);
            Assert.False(title.HasSelection, "A tap while text is selected only clears the selection.");
            WriteSelection("After clearing the word selection");
            Assert.Null(TaskViewServices.Current.Get().Model.ExpandedTask);
        });

        // After a while of use, .NET and Java have both collected what nothing uses, as the phone's app has; the title still finds its mention.
        await Task.Run(() =>
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            global::Java.Lang.Runtime.GetRuntime()!.Gc();
        });
        await screen.CheckAsync(activity =>
        {
            title = TaskViewViews.TitleIn(TaskViewViews.RowTitled(TaskViewViews.ListOf(activity), "Plan budget with Ana Pop"));
            Assert.Null(TaskViewServices.Current.Get().Model.ExpandedTask);
            WriteSelection("Before holding the mention");
        });
        await TaskViewViews.LongPressTitleAsync(current, title, "Ana Pop", CardShown);

        await screen.CheckAsync(_ =>
        {
            WriteSelection("While the contact card is open");
            Assert.Empty(services.Browser.Opened);
            Assert.Null(TaskViewServices.Current.Get().Model.ExpandedTask);
            var heading = Assert.IsAssignableFrom<TextView>(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading).Single());
            Assert.Contains("Ana Pop", heading.Text);
            Assert.Contains("Team", TaskViewViews.TextOf(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_group_heading).Single()));
            var fields = TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_field).Select(TaskViewViews.TextOf).ToList();
            Assert.Contains(fields, field => field.Contains("Alias"));
            Assert.DoesNotContain(fields, field => field.Contains("Location"));
            var showAll = Assert.IsAssignableFrom<Button>(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_show_all).Single());
            Assert.True(showAll.PerformClick());
        });

        View cardWindow = null!;
        await screen.CheckAsync(_ =>
        {
            var fields = TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_field).Select(TaskViewViews.TextOf).ToList();
            Assert.Contains(fields, field => field.Contains("Location"));
            Assert.Contains(fields, field => field.Contains("ID"));
            cardWindow = Assert.Single(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading)).RootView!;
        });
        await TaskViewViews.BackAndWaitForDismissalAsync(cardWindow);

        await screen.CheckAsync(activity =>
        {
            Assert.Empty(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading));
            title = TaskViewViews.TitleIn(TaskViewViews.RowTitled(TaskViewViews.ListOf(activity), "Plan budget with Ana Pop"));
            WriteSelection("After dismissing the contact card");
            Assert.False(title.HasSelection, "A long press on a mention shows its card without selecting text.");
            TaskViewViews.TapTitle(title, 2);
            Assert.NotNull(TaskViewServices.Current.Get().Model.ExpandedTask);
        });
        await screen.CheckAsync(_ =>
        {
            services.Views.Single().LongPress("contact:ana");
        });
        await screen.CheckAsync(_ =>
        {
            cardWindow = Assert.Single(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading)).RootView!;
        });
        await TaskViewViews.BackAndWaitForDismissalAsync(cardWindow);

        await screen.CheckAsync(_ =>
        {
            Assert.Empty(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading));
            services.Views.Single().TapImage(FakeDescriptionView.CloneImage);
        });

        FakeDescriptionView viewer = null!;
        await screen.CheckAsync(_ =>
        {
            viewer = Assert.Single(services.ImageViews);
            Assert.Same(viewer, TaskViewServices.Current.Get().Model.ImageView);
            Assert.Equal([ImagePage.Of(FakeDescriptionView.CloneImage, FakeDescriptionView.Clone)], viewer.Pages);
            Assert.True(viewer.View.IsAttachedToWindow, "The viewer shows over Task View.");
            Assert.NotNull(TaskViewServices.Current.Get().Model.ExpandedTask);
            TaskViewViews.Back(viewer.View.RootView!);
        });

        await screen.CheckAsync(_ =>
        {
            Assert.Null(TaskViewServices.Current.Get().Model.ImageView);
            Assert.True(viewer.Disposed, "Back releases the viewer's web view.");
            Assert.NotNull(TaskViewServices.Current.Get().Model.ExpandedTask);
            Assert.False(services.Views.Single().Disposed);
        });
    }

    /// <summary>Completes when the model asks for a contact's card, which a long press held on a mention causes.</summary>
    private static Task CardShown()
    {
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskViewServices.Current.Get().Model.CardRequested += (_, _) => shown.TrySetResult();
        return shown.Task.WaitAsync(TestWait.ForSignal);
    }
}
