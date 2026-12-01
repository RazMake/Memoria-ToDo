using Android.Views;
using Android.Widget;
using Google.Android.Material.Card;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

[UX("TaskView"), Collection(NativeScreenCollection.Name)]
public sealed class TaskViewLongPressUxTests
{
    [Fact]
    public async Task long_pressing_selects_a_title_word_and_a_mention_opens_a_card_that_can_show_all_details()
    {
        var services = new TaskViewTestServices();
        services.UseContacts(ContactFiles.Person("ana", "Ana Pop", ("alias", "anap"), ("location", "Cluj")));
        services.Add($"Plan budget with {TaskViewTestServices.OldAna}", $"Talk to {TaskViewTestServices.OldAna}");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        TextView title = null!;

        await screen.CheckAsync(activity =>
        {
            var list = TaskViewViews.ListOf(activity);
            title = TaskViewViews.TitleIn(TaskViewViews.RowTitled(list, "Plan budget with Ana Pop"));
        });
        await TaskViewViews.LongPressTitleAsync(title, 7, () => TaskViewViews.WhenDrawn(title, () => title.HasSelection));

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
            Assert.Null(TaskViewServices.Current.Get().Model.ExpandedTask);
            TaskViewViews.TapTitle(title, 2);
            Assert.NotNull(TaskViewServices.Current.Get().Model.ExpandedTask);
        });

        // The expansion re-renders the list, which rebinds the row; a press held while that render is pending would be cancelled.
        var mention = 0;
        await screen.CheckAsync(activity =>
        {
            title = TaskViewViews.TitleIn(TaskViewViews.RowTitled(TaskViewViews.ListOf(activity), "Plan budget with Ana Pop"));
            mention = title.Text!.IndexOf("Ana", StringComparison.Ordinal);
        });
        await TaskViewViews.LongPressTitleAsync(title, mention + 1, CardShown);

        await screen.CheckAsync(_ =>
        {
            Assert.Empty(services.Browser.Opened);
            var heading = Assert.IsAssignableFrom<TextView>(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading).Single());
            Assert.Contains("Ana Pop", heading.Text);
            Assert.Contains("Team", TaskViewViews.TextOf(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_group_heading).Single()));
            var fields = TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_field).Select(TaskViewViews.TextOf).ToList();
            Assert.Contains(fields, field => field.Contains("Alias"));
            Assert.DoesNotContain(fields, field => field.Contains("Location"));
            var showAll = Assert.IsAssignableFrom<Button>(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_show_all).Single());
            Assert.True(showAll.PerformClick());
        });

        await screen.CheckAsync(_ =>
        {
            var fields = TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_field).Select(TaskViewViews.TextOf).ToList();
            Assert.Contains(fields, field => field.Contains("Location"));
            Assert.Contains(fields, field => field.Contains("ID"));
            services.Views.Single().LongPress("contact:ana");
        });
        await screen.CheckAsync(_ =>
        {
            Assert.NotEmpty(TaskViewViews.InAnyWindow(Resource.Id.tasklist_card_heading));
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
