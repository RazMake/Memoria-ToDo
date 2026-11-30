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
    public async Task expanding_a_saved_task_shows_edit_and_opens_that_task_in_the_editor()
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
            var edit = Assert.IsType<Button>(activity.FindViewById(Resource.Id.tasklist_edit));
            Assert.True(edit.PerformClick());
            Assert.Equal(task.Id, Assert.Single(services.Edit.Opened).Started.Id);
        });
    }

    [Fact]
    public async Task recreating_task_view_keeps_its_active_search_visible()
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
            var edit = Assert.IsType<Button>(activity.FindViewById(Resource.Id.tasklist_edit));
            Assert.Equal(ViewStates.Gone, edit.Visibility);
            TapTitle(Assert.IsAssignableFrom<TextView>(activity.FindViewById(Resource.Id.tasklist_task_title)), 1);
        });
        await screen.CheckAsync(activity =>
        {
            var edit = Assert.IsType<Button>(activity.FindViewById(Resource.Id.tasklist_edit));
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
            var refresh = Refresh(activity);
            var list = Assert.IsType<RecyclerView>(Enumerable.Range(0, refresh.ChildCount).Select(refresh.GetChildAt).First(child => child is RecyclerView));
            Assert.Equal(1, list.GetAdapter()!.ItemCount);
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

    private static SwipeRefreshLayout Refresh(Activity activity) =>
        Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));

    // The "@" list is a popup window of its own, so it's found among the window's roots, as no handle to it is published.
    private static ListView AliasPopupList()
    {
        using var manager = Java.Lang.Class.ForName("android.view.WindowManagerGlobal")!;
        var global = manager.GetMethod("getInstance")!.Invoke(null)!;
        var names = JNIEnv.GetArray<string>(manager.GetMethod("getViewRootNames")!.Invoke(global)!.Handle) ?? [];
        var rootOf = manager.GetMethod("getRootView", Java.Lang.Class.FromType(typeof(Java.Lang.String)))!;
        foreach (var name in names)
        {
            if (rootOf.Invoke(global, new Java.Lang.String(name)) is { } root && ListIn(root.JavaCast<View>()) is { } list)
            {
                return list;
            }
        }

        throw new InvalidOperationException("The \"@\" list isn't showing.");
    }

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

    private static void TapTitle(TextView title, int offset)
    {
        var layout = Assert.IsAssignableFrom<global::Android.Text.Layout>(title.Layout);
        var x = layout.GetPrimaryHorizontal(offset) + title.TotalPaddingLeft - title.ScrollX;
        var y = (layout.GetLineTop(0) + layout.GetLineBottom(0)) / 2f + title.TotalPaddingTop - title.ScrollY;
        var time = SystemClock.UptimeMillis();
        using var down = MotionEvent.Obtain(time, time, MotionEventActions.Down, x, y, 0);
        using var up = MotionEvent.Obtain(time, time, MotionEventActions.Up, x, y, 0);
        title.DispatchTouchEvent(down);
        title.DispatchTouchEvent(up);
    }
}
