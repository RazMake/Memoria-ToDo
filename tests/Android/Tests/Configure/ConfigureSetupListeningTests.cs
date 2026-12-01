using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>
/// Only the page in front listens to the setup. Android starts a new page before it stops the old one, so the page
/// behind stopping must not stop the page in front from listening.
/// </summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureSetup_listening_from_two_pages
{
    private readonly ConfigureTestServices _s = new();
    private readonly ConfigureSetup _setup;
    private int _changed;
    private int _postedByFront;

    public ConfigureSetup_listening_from_two_pages()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = true });
        _s.Screen();
        _setup = ConfigureServices.Current.Get().Setup;
        _setup.Changed += (_, _) => _changed++;
    }

    private IDisposable StartPageBehind() => _setup.Start(action => action());

    private IDisposable StartPageInFront() => _setup.Start(action =>
    {
        _postedByFront++;
        action();
    });

    [Fact]
    public void stopping_the_page_behind_after_the_page_in_front_started_leaves_the_front_page_listening()
    {
        var behind = StartPageBehind();
        using var front = StartPageInFront();

        behind.Dispose();
        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Error, Failure = SyncFailure.Connection, Details = "Pass failed" });

        Assert.True(_changed > 0);
        Assert.Contains("Pass failed", _setup.Details);
        Assert.Equal(1, _s.Sync.StatusSubscriberCount);
    }

    [Fact]
    public void runs_the_front_pages_post_for_a_setup_change_after_the_page_behind_stopped()
    {
        var behind = StartPageBehind();
        using var front = StartPageInFront();
        behind.Dispose();
        var before = _postedByFront;

        _s.SetupControl.Publish(_s.SetupControl.Snapshot with { DeviceName = "Changed elsewhere" });

        Assert.True(_postedByFront > before);
    }

    [Fact]
    public async Task a_step_the_front_page_runs_after_the_page_behind_stopped_still_runs_a_sync()
    {
        var behind = StartPageBehind();
        using var front = StartPageInFront();
        behind.Dispose();

        await _setup.SyncNowAsync();

        Assert.Equal(1, _s.Sync.SyncCount);
    }

    [Fact]
    public void nobody_listens_once_the_front_page_stops()
    {
        var behind = StartPageBehind();
        var front = StartPageInFront();
        behind.Dispose();

        front.Dispose();
        var changedBefore = _changed;
        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Error, Details = "Late" });
        _s.SetupControl.Publish(_s.SetupControl.Snapshot with { DeviceName = "Late" });

        Assert.Equal(changedBefore, _changed);
        Assert.Equal(0, _s.Sync.StatusSubscriberCount);
    }

    [Fact]
    public void a_single_page_stopping_stops_listening()
    {
        var only = StartPageBehind();
        only.Dispose();
        var changedBefore = _changed;

        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Error, Details = "Late" });

        Assert.Equal(changedBefore, _changed);
        Assert.Equal(0, _s.Sync.StatusSubscriberCount);
    }
}
