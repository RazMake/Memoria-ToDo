using Android.App;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using AndroidX.RecyclerView.Widget;
using AndroidX.SwipeRefreshLayout.Widget;
using Google.Android.Material.AppBar;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

[UX("TaskView"), Collection(NativeScreenCollection.Name)]
public sealed class TaskViewContentUxTests
{
    [Fact]
    public async Task expanding_a_saved_task_opens_it_in_the_editor_and_shows_it_expanded_in_a_new_web_view_when_edit_closes()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("A saved task", "**Description**", "work");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var title = Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title));
            Assert.Equal("A saved task", title.Text);
            Assert.True(title.PerformClick());
        });
        await screen.CheckAsync(activity =>
        {
            var edit = Assert.IsAssignableFrom<Button>(activity.FindViewById(Resource.Id.tasklist_edit));
            Assert.True(edit.PerformClick());
            Assert.Equal(task.Id, Assert.Single(services.Edit.Opened).Started.Id);
            Assert.Same(services.Views.Single(), TaskViewServices.Current.Get().Model.DescriptionView);

            // Edit opens in front of the same Task View, which stops and releases its web view; Save or Back then starts it again.
            TaskViewViews.StopAndStart(activity);
            Assert.True(services.Views[0].Disposed, "Stopping releases the description's web view.");
        });

        // The render the start posted runs before this check does; a list that still used the released web view would end the app there.
        await screen.CheckAsync(activity =>
        {
            Assert.Equal(2, services.Views.Count);
            var fresh = services.Views[1];
            Assert.False(fresh.Disposed);
            Assert.NotEmpty(fresh.Pages);
            Assert.Same(fresh, TaskViewServices.Current.Get().Model.DescriptionView);
            Assert.Equal(task.Id, TaskViewServices.Current.Get().Model.ExpandedTask!.Id);
            Assert.NotNull(fresh.View.Parent);
            Assert.Equal("A saved task", Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title)).Text);
            Assert.NotNull(activity.FindViewById(Resource.Id.tasklist_edit));
        });

        await screen.CheckAsync(activity => Assert.True(activity.FindViewById(Resource.Id.tasklist_edit)!.PerformClick()));
        await screen.CheckAsync(activity => Assert.Equal(2, services.Edit.Opened.Count));
    }

    [Fact]
    public async Task recreating_task_view_keeps_its_search_and_back_closes_it_without_leaving_the_screen()
    {
        var services = new TaskViewTestServices();
        services.Add("Find this");
        services.Add("Other");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var toolbar = Assert.IsType<MaterialToolbar>(activity.FindViewById(Resource.Id.tasklist_toolbar));
            var menu = Assert.IsAssignableFrom<IMenu>(toolbar.Menu);
            Assert.True(menu.PerformIdentifierAction(Resource.Id.tasklist_search_action, 0));
            var search = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.tasklist_search));
            search.Text = "Find";
        });

        await screen.RecreateAsync();

        await screen.CheckAsync(activity =>
        {
            var search = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.tasklist_search));
            Assert.Equal(ViewStates.Visible, search.Visibility);
            Assert.Equal("Find", search.Text);
            var title = Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title));
            Assert.Equal("Find this", title.Text);
            TaskViewViews.Back(activity.Window!.DecorView);
        });

        await screen.CheckAsync(activity =>
        {
            var search = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.tasklist_search));
            Assert.Equal(ViewStates.Gone, search.Visibility);
            Assert.Equal("", search.Text);
            Assert.Equal(3, TaskViewViews.ListOf(activity).GetAdapter()!.ItemCount);
            Assert.False(activity.IsFinishing);
            Assert.False(activity.OnBackPressedDispatcher.HasEnabledCallbacks);
            var toolbar = Assert.IsType<MaterialToolbar>(activity.FindViewById(Resource.Id.tasklist_toolbar));
            Assert.True(Assert.IsAssignableFrom<IMenu>(toolbar.Menu).PerformIdentifierAction(Resource.Id.tasklist_search_action, 0));
        });

        await screen.RecreateAsync();

        await screen.CheckAsync(activity =>
        {
            var search = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.tasklist_search));
            Assert.Equal(ViewStates.Visible, search.Visibility);
            Assert.Equal("", search.Text);
            TaskViewViews.Back(activity.Window!.DecorView);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(ViewStates.Gone, activity.FindViewById(Resource.Id.tasklist_search)!.Visibility);
            Assert.Equal(3, TaskViewViews.ListOf(activity).GetAdapter()!.ItemCount);
            Assert.False(activity.IsFinishing);
            Assert.False(activity.OnBackPressedDispatcher.HasEnabledCallbacks);
        });
    }

    [Fact]
    public async Task tapping_a_title_link_opens_the_browser_without_expanding_the_task()
    {
        var services = new TaskViewTestServices();
        services.Add("Read [Website](https://example.com/)", "Description");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var title = Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title));
            TapTitle(title, 6);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(["https://example.com/"], services.Browser.Opened);
            Assert.Empty(services.Views);
            var edit = Assert.IsAssignableFrom<Button>(activity.FindViewById(Resource.Id.tasklist_edit));
            Assert.Equal(ViewStates.Gone, edit.Visibility);
            TapTitle(Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title)), 1);
        });
        await screen.CheckAsync(activity =>
        {
            var edit = Assert.IsAssignableFrom<Button>(activity.FindViewById(Resource.Id.tasklist_edit));
            Assert.Equal(ViewStates.Visible, edit.Visibility);
            Assert.Single(services.Views);
        });
    }

    [Fact]
    public async Task choosing_a_contact_in_the_search_box_fills_in_its_alias_and_keeps_only_the_tasks_that_mention_it()
    {
        var services = new TaskViewTestServices();
        services.UseContacts(TaskViewTestServices.Ana(), TaskViewTestServices.Bob());
        services.Add($"Call {TaskViewTestServices.OldBob}");
        services.Add($"Call {TaskViewTestServices.OldAna}");
        services.Add("Unrelated");
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var toolbar = Assert.IsType<MaterialToolbar>(activity.FindViewById(Resource.Id.tasklist_toolbar));
            Assert.True(Assert.IsAssignableFrom<IMenu>(toolbar.Menu).PerformIdentifierAction(Resource.Id.tasklist_search_action, 0));
            var search = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.tasklist_search));
            search.RequestFocus();
            foreach (var key in "@ana")
            {
                search.EditableText!.Insert(search.SelectionStart, new Java.Lang.String(key.ToString()));
            }

            var popup = AliasPopupList();
            Assert.Equal(1, popup.Count);
            Assert.Equal("Ana Pop (anap)", popup.Adapter!.GetItem(0)?.ToString());

            popup.PerformItemClick(null, 0, popup.Adapter.GetItemId(0));

            Assert.Equal("@anap", search.Text);
        });

        await screen.CheckAsync(activity =>
        {
            var list = TaskViewViews.ListOf(activity);
            Assert.Equal(2, list.GetAdapter()!.ItemCount); // the "No tag" heading and the one task that mentions Ana
            var title = Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title));
            Assert.Contains("Ana Pop", title.Text);
        });
    }

    [Fact]
    public async Task shows_a_banner_under_the_top_app_bar_and_calls_its_action_when_tapped()
    {
        var acted = 0;
        var services = new TaskViewTestServices();
        services.Add("A task");
        var taskView = await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        taskView.ShowBanner(new TaskViewBanner("Version 2 is ready", "Install", () => acted++));
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var banner = activity.FindViewById(Resource.Id.tasklist_banner)!;
            Assert.Equal(ViewStates.Visible, banner.Visibility);
            Assert.Equal("Version 2 is ready", Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_banner_text)).Text);
            var toolbar = activity.FindViewById(Resource.Id.tasklist_toolbar)!;
            var toolbarAt = new int[2];
            var bannerAt = new int[2];
            toolbar.GetLocationOnScreen(toolbarAt);
            banner.GetLocationOnScreen(bannerAt);
            Assert.True(bannerAt[1] >= toolbarAt[1] + toolbar.Height);
            var action = Assert.IsAssignableFrom<Button>(activity.FindViewById(Resource.Id.tasklist_banner_action));
            Assert.Equal("Install", action.Text);

            Assert.True(action.PerformClick());

            Assert.Equal(1, acted);
        });
    }

    // The "@" list is a popup window of its own, so it's found among the window roots, as no handle to it is published.
    private static ListView AliasPopupList() =>
        TaskViewViews.WindowRoots().Select(root => ListIn(root)).OfType<ListView>().FirstOrDefault()
            ?? throw new InvalidOperationException("The \"@\" list isn't showing.");

    private static ListView? ListIn(View view)
    {
        if (view is ListView list)
        {
            return list;
        }

        if (view is ViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                if (ListIn(group.GetChildAt(i)!) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }

    private static void TapTitle(TextView title, int offset) => TaskViewViews.TapTitle(title, offset);
}
