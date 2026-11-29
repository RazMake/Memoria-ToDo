using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>Configure shows how sync is doing, with Sync now, only once the phone is configured.</summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureSetup_showing_how_sync_is_doing
{
    private readonly ConfigureTestServices _s = new();

    private ConfigureSetup Setup(bool configured)
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = configured });
        return _s.Setup();
    }

    [Fact]
    public void shows_no_status_while_the_phone_is_not_configured_even_when_a_pass_failed()
    {
        var setup = Setup(configured: false);

        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Error, Failure = SyncFailure.Connection, Details = "Pass failed" });

        Assert.False(setup.StatusVisible);
    }

    [Fact]
    public void shows_the_status_once_sync_reports_the_phone_configured_and_tells_the_screen()
    {
        var setup = Setup(configured: false);
        var changed = 0;
        setup.Changed += (_, _) => changed++;

        _s.Configured(true);

        Assert.True(setup.StatusVisible);
        Assert.True(changed > 0);
    }

    [Fact]
    public void says_not_synced_yet_before_a_first_successful_sync()
    {
        var setup = Setup(configured: true);

        Assert.Equal("Not synced yet.", setup.LastSync);
        Assert.Null(setup.Details);
    }

    [Fact]
    public void shows_the_last_successful_sync_waiting_changes_and_the_failure_details_in_sync_words()
    {
        var setup = Setup(configured: true);
        var at = new DateTimeOffset(2026, 11, 20, 13, 5, 0, TimeSpan.Zero);

        _s.Sync.Publish(new FakeSyncStatus
        {
            State = SyncState.Error,
            Failure = SyncFailure.Connection,
            Details = "The host rejected the key",
            LastSuccessfulSync = at,
            HasPendingChanges = true,
        });

        Assert.StartsWith("Last successful sync: ", setup.LastSync);
        Assert.Contains("Changes wait to be synced.", setup.Details);
        Assert.Contains("The host rejected the key", setup.Details);
    }

    [Fact]
    public void follows_each_status_sync_publishes()
    {
        var setup = Setup(configured: true);
        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Error, Failure = SyncFailure.Connection, Details = "Pass failed" });
        Assert.Contains("Pass failed", setup.Details);

        _s.Sync.Publish(new FakeSyncStatus());

        Assert.Null(setup.Details);
    }

    [Fact]
    public async Task sync_now_runs_one_pass_and_shows_nothing_when_it_succeeds()
    {
        var setup = Setup(configured: true);

        await setup.SyncNowAsync();

        Assert.Equal(1, _s.Sync.SyncCount);
        Assert.Equal("", setup.Message);
    }

    [Fact]
    public async Task sync_now_shows_why_a_failed_pass_failed()
    {
        var setup = Setup(configured: true);
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(
            new FakeSyncStatus { State = SyncState.Offline, Failure = SyncFailure.Connection, Details = "Can't reach the host" });

        await setup.SyncNowAsync();

        Assert.Contains("Can't reach the host", setup.Message);
    }

    [Fact]
    public async Task sync_now_shows_sync_reason_when_sync_is_not_ready()
    {
        var setup = Setup(configured: true);
        _s.Sync.NotReady = new SyncNotReadyException("This device has no key yet.");

        await setup.SyncNowAsync();

        Assert.Contains("This device has no key yet.", setup.Message);
    }

    [Fact]
    public void stops_listening_to_sync_when_stopped()
    {
        var setup = Setup(configured: true);
        var changed = 0;
        setup.Changed += (_, _) => changed++;

        setup.Stop();
        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Error, Details = "Late" });

        Assert.Equal(0, changed);
        Assert.Equal(0, _s.Sync.StatusSubscriberCount);
    }
}
