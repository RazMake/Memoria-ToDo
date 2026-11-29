using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// The optional preparation step of <see cref="ISyncSetup.CloneAsync"/>: it runs after the clone and the push-access
/// check succeed and before the clone is selected, and a failed or cancelled step leaves the clone unselected.
/// </summary>
[Unit]
public sealed class PreparedCloneTests
{
    private static readonly string Previous = Path.GetFullPath("previous-clone");

    private readonly SyncFixture f = new();

    private async Task<(string? Folder, int Cloned, IReadOnlyList<string> Selected, string? RepositoryFolder, string? StoreFolder, string? SetupFolder)>
        CloneAndObserveAsync()
    {
        f.WithKey();
        f.Tasks.RepositoryFolder = Previous;
        await using var sync = f.Create();
        (string? Folder, int Cloned, IReadOnlyList<string> Selected, string? RepositoryFolder, string? StoreFolder, string? SetupFolder) seen = default;

        await sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            f.CloneFolder,
            (folder, _) =>
            {
                seen = (folder, f.Git.Cloned.Count, f.Selection.Selected, f.Repository.Folder, f.Tasks.RepositoryFolder, sync.Setup.State.RepositoryFolder);
                return Task.CompletedTask;
            },
            CancellationToken.None);

        return seen;
    }

    [Fact]
    public async Task Prepares_the_new_clone_by_its_folder_after_cloning()
    {
        var seen = await CloneAndObserveAsync();

        Assert.Equal(f.CloneFolder, seen.Folder);
        Assert.Equal(1, seen.Cloned);
    }

    [Fact]
    public async Task Leaves_the_stores_and_the_setup_on_the_previous_folder_while_preparing()
    {
        var seen = await CloneAndObserveAsync();

        Assert.Empty(seen.Selected);
        Assert.Equal(Previous, seen.RepositoryFolder);
        Assert.Equal(Previous, seen.StoreFolder);
        Assert.Equal(Previous, seen.SetupFolder);
    }

    [Fact]
    public async Task Selects_the_clone_when_the_preparation_succeeds()
    {
        f.WithKey();
        await using var sync = f.Create();

        await sync.Setup.CloneAsync(SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.CompletedTask, CancellationToken.None);

        Assert.Equal([f.CloneFolder], f.Selection.Selected);
        Assert.Equal(f.CloneFolder, sync.Setup.State.RepositoryFolder);
        Assert.Equal(SyncFixture.ScpAddress, sync.Setup.State.RepositoryAddress);
    }

    [Fact]
    public async Task Waits_for_the_preparation_to_finish_before_selecting_the_clone()
    {
        f.WithKey();
        var preparing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var sync = f.Create();

        var clone = sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            f.CloneFolder,
            async (_, _) =>
            {
                preparing.SetResult();
                await release.Task;
            },
            CancellationToken.None);
        await preparing.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.False(clone.IsCompleted);
        Assert.Empty(f.Selection.Selected);

        release.SetResult();
        await clone.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal([f.CloneFolder], f.Selection.Selected);
    }

    [Fact]
    public async Task Passes_the_operations_cancellation_token_to_the_preparation()
    {
        f.WithKey();
        using var cancel = new CancellationTokenSource();
        var cancelledInside = false;
        await using var sync = f.Create();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            f.CloneFolder,
            (_, token) =>
            {
                cancel.Cancel();
                cancelledInside = token.IsCancellationRequested;
                token.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            },
            cancel.Token));

        Assert.True(cancelledInside);
    }

    [Fact]
    public async Task A_failed_preparation_leaves_the_clone_unselected_and_keeps_the_previous_selection()
    {
        f.WithKey();
        f.Tasks.RepositoryFolder = Previous;
        var failure = new IOException("The phone's tasks could not be carried over.");
        await using var sync = f.Create();

        var thrown = await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.FromException(failure), CancellationToken.None));

        Assert.Same(failure, thrown);
        Assert.Empty(f.Selection.Selected);
        Assert.Equal(Previous, f.Repository.Folder);
        Assert.Equal(Previous, sync.Setup.State.RepositoryFolder);
    }

    [Fact]
    public async Task A_failed_preparation_is_reported_as_the_sync_status()
    {
        f.WithKey();
        await using var sync = f.Create();

        await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.FromException(new IOException("Carrying failed.")), CancellationToken.None));

        Assert.Equal(SyncState.Error, sync.Status.State);
        Assert.False(string.IsNullOrWhiteSpace(sync.Status.Details));
        Assert.False(sync.Setup.State.IsConfigured);
    }

    [Fact]
    public async Task A_preparation_failing_with_another_kind_of_exception_is_thrown_as_an_io_error_that_keeps_it_as_the_cause()
    {
        f.WithKey();
        var cause = new NotSupportedException("Not carried.");
        await using var sync = f.Create();

        var thrown = await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.FromException(cause), CancellationToken.None));

        Assert.Same(cause, thrown.InnerException);
        Assert.Equal(SyncState.Error, sync.Status.State);
        Assert.Empty(f.Selection.Selected);
    }

    [Theory]
    [InlineData(typeof(ArgumentException))]
    [InlineData(typeof(InvalidOperationException))]
    public async Task A_preparation_failing_with_an_argument_or_state_error_is_reported_and_thrown_as_an_io_error_that_keeps_it_as_the_cause(Type kind)
    {
        f.WithKey();
        f.Tasks.RepositoryFolder = Previous;
        var cause = (Exception)Activator.CreateInstance(kind, "The preparation's own error.")!;
        await using var sync = f.Create();

        var thrown = await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.FromException(cause), CancellationToken.None));

        Assert.Same(cause, thrown.InnerException);
        Assert.Equal(SyncState.Error, sync.Status.State);
        Assert.Empty(f.Selection.Selected);
        Assert.Equal(Previous, sync.Setup.State.RepositoryFolder);
    }

    [Fact]
    public async Task A_cancelled_preparation_leaves_the_clone_unselected_and_keeps_the_previous_selection()
    {
        f.WithKey();
        f.Tasks.RepositoryFolder = Previous;
        using var cancel = new CancellationTokenSource();
        await using var sync = f.Create();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            f.CloneFolder,
            async (_, token) =>
            {
                await cancel.CancelAsync();
                await Task.Delay(Timeout.Infinite, token);
            },
            cancel.Token));

        Assert.Empty(f.Selection.Selected);
        Assert.Equal(Previous, f.Repository.Folder);
        Assert.Equal(Previous, sync.Setup.State.RepositoryFolder);
    }

    [Fact]
    public async Task A_preparation_that_cancels_the_operation_but_returns_normally_is_reported_as_cancelled_and_leaves_the_clone_unselected()
    {
        f.WithKey();
        f.Tasks.RepositoryFolder = Previous;
        using var cancel = new CancellationTokenSource();
        await using var sync = f.Create();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            f.CloneFolder,
            (_, _) =>
            {
                cancel.Cancel();
                return Task.CompletedTask;
            },
            cancel.Token));

        Assert.Empty(f.Selection.Selected);
        Assert.Equal(Previous, f.Repository.Folder);
        Assert.Equal(Previous, sync.Setup.State.RepositoryFolder);
    }

    [Fact]
    public async Task Logs_no_Warning_or_Error_for_a_preparation_that_fails_since_the_caller_that_shows_it_logs_it()
    {
        f.WithKey();
        await using var sync = f.Create();
        var before = f.Logs.Events.Count;

        await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.FromException(new IOException("Carrying failed.")), CancellationToken.None));

        f.Logs.After(before).AssertNoProblems();
    }

    [Fact]
    public async Task A_failed_preparation_keeps_the_previous_saved_selection_for_the_next_start()
    {
        f.WithKey();
        var setting = Path.GetFullPath(Path.Combine("sync-settings", "repository-folder.txt"));
        var saved = SavedRepositorySelection.Create(f.Files, f.Repository.Select, setting, null, f.Logs.CreateLogger());
        saved.Select(Previous);
        await using var sync = SyncService.Create(
            f.Repository, f.Tasks, f.Contacts, f.Files, f.Keys, saved, f.Time, f.DeviceFolder,
            SyncFixture.DefaultDeviceName, null, f.Git, f.Logs.CreateLogger());

        await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => Task.FromException(new IOException("Carrying failed.")), CancellationToken.None));

        string? afterRestart = null;
        SavedRepositorySelection.Create(f.Files, folder => afterRestart = folder, setting, null, f.Logs.CreateLogger()).Load();
        Assert.Equal(Previous, afterRestart);
    }

    [Fact]
    public async Task Does_not_prepare_a_clone_that_failed()
    {
        f.WithKey();
        f.Git.NextCloneFailure = new GitFailureException(SyncFailure.Connection, "No route to host.");
        var prepared = false;
        await using var sync = f.Create();

        await Assert.ThrowsAsync<IOException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => { prepared = true; return Task.CompletedTask; }, CancellationToken.None));

        Assert.False(prepared);
        Assert.Empty(f.Selection.Selected);
    }

    [Fact]
    public async Task Does_not_prepare_when_setup_refuses_the_clone_before_cloning()
    {
        var prepared = false;
        await using var sync = f.Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() => sync.Setup.CloneAsync(
            SyncFixture.ScpAddress, f.CloneFolder, (_, _) => { prepared = true; return Task.CompletedTask; }, CancellationToken.None));

        Assert.False(prepared);
        Assert.Empty(f.Git.Cloned);
    }

    [Fact]
    public async Task Cloning_with_no_preparation_selects_the_clone_as_it_always_did()
    {
        f.WithKey();
        await using var sync = f.Create();

        await sync.Setup.CloneAsync(SyncFixture.ScpAddress, f.CloneFolder, null, CancellationToken.None);

        Assert.Equal([f.CloneFolder], f.Selection.Selected);
        Assert.Equal(f.CloneFolder, sync.Setup.State.RepositoryFolder);
    }
}
