using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// What <see cref="ISyncService.RequestSync"/> refuses at once: invalid arguments, and the not-ready cases Sync already
/// knows without reading any disk. A folder clash or a key that vanished outside the app is found when the pass starts.
/// </summary>
[Unit]
public sealed class RequestSyncNotReadyTests
{
    private readonly SyncFixture f = new();

    private static Task StoppedAsync(ISyncService sync) => sync.StopAsync(CancellationToken.None).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

    // Arguments

    [Fact]
    public async Task Rejects_a_null_folder_and_schedules_no_pass()
    {
        await using var sync = await f.StartedAndSettledAsync();

        Assert.Throws<ArgumentNullException>(() => sync.RequestSync(null!));
        await StoppedAsync(sync);

        Assert.Equal(1, f.Git.PassesStarted);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_an_empty_or_blank_folder_and_schedules_no_pass(string folder)
    {
        await using var sync = await f.StartedAndSettledAsync();

        Assert.Throws<ArgumentException>(() => sync.RequestSync(folder));
        await StoppedAsync(sync);

        Assert.Equal(1, f.Git.PassesStarted);
    }

    // Not ready

    [Fact]
    public async Task Throws_not_ready_at_once_when_no_folder_is_selected()
    {
        f.WithKey();
        await using var sync = f.Create();

        Assert.Throws<SyncNotReadyException>(() => sync.RequestSync(f.CloneFolder));
        await StoppedAsync(sync);

        Assert.Equal(0, f.Git.PassesStarted);
    }

    [Fact]
    public async Task Throws_not_ready_at_once_when_the_setup_state_shows_no_device_key()
    {
        await using var sync = await f.StartedAndSettledAsync();
        await sync.Setup.ForgetKeyAsync(CancellationToken.None);

        Assert.Throws<SyncNotReadyException>(() => sync.RequestSync(f.CloneFolder));
        await StoppedAsync(sync);

        Assert.Equal(1, f.Git.PassesStarted);
    }

    [Fact]
    public async Task Reads_no_disk_when_it_throws_not_ready()
    {
        await using var sync = await f.StartedAndSettledAsync();
        await sync.Setup.ForgetKeyAsync(CancellationToken.None);
        f.Keys.HasKeyFailure = new IOException("The key location can't be read.");
        f.Files.FailReadsUnder(f.DeviceFolder);
        var origins = f.Git.OriginReads;
        var opened = f.Keys.OpenCalls;
        var checks = f.Files.PhysicalChecks;

        Assert.Throws<SyncNotReadyException>(() => sync.RequestSync(f.CloneFolder));

        Assert.Equal(origins, f.Git.OriginReads);
        Assert.Equal(opened, f.Keys.OpenCalls);
        Assert.Equal(checks, f.Files.PhysicalChecks);
    }

    [Fact]
    public async Task Does_not_check_for_a_device_folder_clash_when_called_and_finds_it_when_the_pass_starts()
    {
        f.Keys.SeedKey();
        var parent = Path.GetDirectoryName(f.DeviceFolder)!;
        f.Tasks.RepositoryFolder = parent;
        await using var sync = f.Create();
        var reported = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        sync.StatusChanged += (_, _) =>
        {
            if (sync.Status.Failure is not null)
                reported.TrySetResult();
        };
        sync.Start();
        await reported.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        Assert.NotNull(sync.Setup.State.PublicKey);

        sync.RequestSync(parent);
        await StoppedAsync(sync);

        Assert.Equal(0, f.Git.ConnectionsOpened);
    }

    [Fact]
    public async Task Does_not_check_for_a_key_that_vanished_outside_the_app_when_called_and_finds_it_when_the_pass_starts()
    {
        await using var sync = await f.StartedAndSettledAsync();
        f.Keys.Delete();

        sync.RequestSync(f.CloneFolder);

        await Assert.ThrowsAsync<SyncNotReadyException>(() => sync.SyncNowAsync(CancellationToken.None));
        Assert.Equal(1, f.Git.PassesStarted);
    }
}
