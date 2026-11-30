using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>Banners go through the static <see cref="TaskViewServices"/>, so these tests run in its collection.</summary>
[Unit]
[Collection(TaskViewServicesCollection.Name)]
public sealed class TaskViewScreen_showing_a_banner
{
    private readonly TaskViewTestServices _services = new();
    private readonly ITaskViewScreen _screen;
    private readonly TaskViewModel _model;

    public TaskViewScreen_showing_a_banner()
    {
        _screen = _services.Screen();
        _model = TaskViewServices.Current.Get().Model;
    }

    [Fact]
    public void shows_no_banner_until_one_is_shown()
    {
        Assert.Null(_model.Banner);
    }

    [Fact]
    public void shows_the_banner_given()
    {
        var banner = new TaskViewBanner("Version 2 is ready", "Install", () => { });

        _screen.ShowBanner(banner);

        Assert.Same(banner, _model.Banner);
    }

    [Fact]
    public void replaces_the_banner_shown_with_the_next_one()
    {
        _screen.ShowBanner(new TaskViewBanner("Version 2 is ready", "Install", () => { }));
        var next = new TaskViewBanner("Version 3 is ready", null, null);

        _screen.ShowBanner(next);

        Assert.Same(next, _model.Banner);
    }

    [Fact]
    public void removes_the_banner_when_given_null()
    {
        _screen.ShowBanner(new TaskViewBanner("Version 2 is ready", null, null));

        _screen.ShowBanner(null);

        Assert.Null(_model.Banner);
    }

    [Fact]
    public void keeps_the_banner_while_task_view_closes_and_opens_again()
    {
        var banner = new TaskViewBanner("Version 2 is ready", "Install", () => { });
        _model.Start(action => action(), false);
        _screen.ShowBanner(banner);

        _model.Stop();
        _model.Start(action => action(), false);

        Assert.Same(banner, _model.Banner);
    }

    [Fact]
    public void shows_a_banner_given_before_task_view_opens()
    {
        var banner = new TaskViewBanner("Version 2 is ready", null, null);
        _screen.ShowBanner(banner);

        _model.Start(action => action(), false);

        Assert.Same(banner, _model.Banner);
    }

    [Fact]
    public async Task reaches_the_screen_when_called_from_another_thread()
    {
        var banner = new TaskViewBanner("Version 2 is ready", "Install", () => { });
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _model.Start(action => action(), false);
        _model.Changed += (_, _) => changed.TrySetResult();

        await Task.Run(() => _screen.ShowBanner(banner), TestContext.Current.CancellationToken)
            .WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        await changed.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        Assert.Same(banner, _model.Banner);
    }

    [Fact]
    public void tells_the_screen_when_the_banner_changes()
    {
        var changes = 0;
        _model.Start(action => action(), false);
        _model.Changed += (_, _) => changes++;

        _screen.ShowBanner(new TaskViewBanner("Version 2 is ready", null, null));
        _screen.ShowBanner(null);

        Assert.Equal(2, changes);
    }

    [Fact]
    public void tapping_the_action_calls_it_once_and_logs_at_information()
    {
        var acted = 0;
        _screen.ShowBanner(new TaskViewBanner("Version 2 is ready", "Install", () => acted++));
        _model.Start(action => action(), false);

        _model.BannerActionTapped();

        Assert.Equal(1, acted);
        Assert.Contains(_services.Log.Events, entry => entry.Level == LogEventLevel.Information);
    }
}
