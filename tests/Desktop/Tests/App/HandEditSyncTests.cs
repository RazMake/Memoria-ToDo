using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The app asks Sync for a pass 30 quiet seconds after the last hand edit to a data type file or the mention templates file,
/// through the watch the clone reload already has.
/// </summary>
[Unit]
public sealed class HandEditSyncTests : IDisposable
{
    private const string Clone = HandEditSyncRig.Clone;
    private const string Other = HandEditSyncRig.Other;
    private const string File = HandEditSyncRig.DataTypeFile;
    private static readonly TimeSpan SyncWait = HandEditSyncRig.SyncWait;
    private static readonly TimeSpan Millisecond = TimeSpan.FromMilliseconds(1);
    private static readonly TimeSpan ReloadWait = CloneReloadsRig.Wait;

    private readonly HandEditSyncRig r = new();

    public void Dispose() => r.Dispose();

    private static string Windows(string path) => HandEditSyncRig.Windows(path);

    private FakeFolderWatcher.Watch WatchClone()
    {
        r.Reloads.Watch(Clone);
        return r.Watcher.Watches[^1];
    }

    private void Elapse(TimeSpan by) => r.Time.Advance(by);

    // ---- The wait ----

    [Fact]
    public void A_recognized_change_requests_sync_for_the_watched_folder_at_30_quiet_seconds_and_not_before()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(SyncWait - Millisecond);
        Assert.Empty(r.Sync.RequestedFolders);
        Elapse(Millisecond);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void Every_recognized_change_restarts_the_wait()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromSeconds(20));
        watch.Changed(Windows(r.Rules.FolderName + "/mentionTemplates.json"));
        Elapse(TimeSpan.FromSeconds(20));
        watch.Changed(Windows(File));
        Elapse(SyncWait - Millisecond);
        Assert.Empty(r.Sync.RequestedFolders);
        Elapse(Millisecond);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_change_that_counts_for_nothing_does_not_restart_the_wait()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromSeconds(20));
        watch.Changed(@"tasks\a.json");
        Elapse(TimeSpan.FromSeconds(10));

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void The_reload_still_runs_on_its_own_half_second_wait_and_the_sync_request_on_its_own_30_seconds()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromMilliseconds(500));
        Assert.Equal(1, r.Loads);
        Assert.Empty(r.Sync.RequestedFolders);
        Elapse(SyncWait - TimeSpan.FromMilliseconds(500));

        Assert.Equal([Clone], r.Sync.RequestedFolders);
        Assert.Equal(1, r.Loads);
    }

    [Fact]
    public void Each_change_restarts_the_wait_while_the_reload_runs_after_every_quiet_half_second()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromSeconds(10));
        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromSeconds(10));

        Assert.Equal(2, r.Loads);
        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_timer_call_that_comes_before_the_wait_after_the_last_change_has_passed_requests_nothing_and_the_request_follows_the_real_wait()
    {
        var time = new ManualTimerTime();
        using var wait = new HandEditSyncWait(r.Sync, r.Rules, time, r.Logs.CreateLogger());
        var changes = wait.Watching(Clone);

        changes.Changed(Windows(File));
        time.Move(SyncWait);
        changes.Changed(Windows(File));
        time.Fire();

        Assert.Empty(r.Sync.RequestedFolders);
        time.Move(SyncWait);
        time.Fire();
        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void There_is_one_request_per_quiet_period_and_none_while_nothing_changes()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(SyncWait);
        Elapse(TimeSpan.FromMinutes(10));
        Assert.Single(r.Sync.RequestedFolders);

        watch.Changed(Windows(File));
        Elapse(SyncWait);
        Assert.Equal([Clone, Clone], r.Sync.RequestedFolders);
        Elapse(TimeSpan.FromMinutes(10));
        Assert.Equal(2, r.Sync.RequestedFolders.Count);
    }

    // ---- Which changes count ----

    [Theory]
    [InlineData(HandEditSyncRig.DataTypeFile)]
    [InlineData(HandEditSyncRig.TemplatesFile)]
    [InlineData(HandEditSyncRig.ContactsFolder)]
    [InlineData(HandEditSyncRig.AutocompleteFolder)]
    public void A_change_to_a_file_or_a_parent_folder_Contacts_recognizes_counts_with_backslashes_turned_into_slashes(string path)
    {
        var watch = WatchClone();

        watch.Changed(Windows(path));
        Elapse(SyncWait);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Theory]
    [InlineData(HandEditSyncRig.DataTypeFile, "autocomplete/contacts/old.json")]
    [InlineData("autocomplete/contacts/old.json", HandEditSyncRig.DataTypeFile)]
    public void A_rename_counts_when_its_old_or_its_new_path_is_recognized(string oldPath, string newPath)
    {
        var watch = WatchClone();

        watch.Changed(Windows(oldPath));
        watch.Changed(Windows(newPath));
        Elapse(SyncWait);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Theory]
    [InlineData(@"tasks\a.json")]
    [InlineData(@"autocomplete\contacts\team.json")]
    [InlineData(@"autocomplete\other")]
    [InlineData("notes.txt")]
    public void A_change_to_a_path_Contacts_does_not_recognize_starts_nothing(string path)
    {
        var watch = WatchClone();

        watch.Changed(path);
        Elapse(TimeSpan.FromMinutes(5));

        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Theory]
    [InlineData(".git")]
    [InlineData(@".git\autocomplete\contacts\pronouns.json")]
    public void A_change_to_the_git_folder_or_a_file_in_it_starts_nothing(string path)
    {
        r.Rules.Affect(path.Replace('\\', '/'));
        var watch = WatchClone();

        watch.Changed(path);
        Elapse(TimeSpan.FromMinutes(5));

        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_path_Contacts_rejects_is_logged_as_an_error_starts_nothing_throws_nothing_and_the_reload_still_runs()
    {
        const string rejected = "rejected.json";
        r.Rules.Reject(rejected);
        var watch = WatchClone();
        var before = r.Logs.Events.Count;

        var thrown = Record.Exception(() => watch.Changed(rejected));
        Elapse(TimeSpan.FromMinutes(1));

        Assert.Null(thrown);
        r.Logs.After(before).SingleAt(LogEventLevel.Error, rejected);
        Assert.Empty(r.Sync.RequestedFolders);
        Assert.Equal(1, r.Loads);
    }

    // ---- The wait ends with the folder ----

    [Fact]
    public void Selecting_another_folder_cancels_the_wait_and_the_next_change_asks_for_the_new_folder()
    {
        var first = WatchClone();
        first.Changed(Windows(File));
        Elapse(TimeSpan.FromSeconds(10));

        r.Reloads.Watch(Other);
        Elapse(TimeSpan.FromMinutes(1));
        Assert.Empty(r.Sync.RequestedFolders);

        r.Watcher.Watches[1].Changed(Windows(File));
        Elapse(SyncWait);
        Assert.Equal([Other], r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_late_report_from_the_watch_that_was_replaced_starts_nothing()
    {
        var first = WatchClone();
        r.Reloads.Watch(Other);

        first.Changed(Windows(File));
        Elapse(TimeSpan.FromMinutes(1));

        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_failed_selection_that_moves_the_watch_cancels_the_wait()
    {
        var clone = WatchClone();
        clone.Changed(Windows(File));
        r.Part.FailToNotify = new IOException("A notice failed.");

        Assert.Throws<IOException>(() => r.Reloads.Select(Other, r.Repository.Select));
        Elapse(TimeSpan.FromMinutes(1));

        Assert.Empty(r.Sync.RequestedFolders);
        r.Watcher.Watches[^1].Changed(Windows(File));
        Elapse(SyncWait);
        Assert.Equal([Other], r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_failed_selection_that_keeps_the_old_folder_cancels_the_wait_and_the_next_change_asks_for_the_old_folder()
    {
        var clone = WatchClone();
        clone.Changed(Windows(File));
        r.Part.FailToLoad = new IOException("The read failed.");

        Assert.Throws<IOException>(() => r.Reloads.Select(Other, r.Repository.Select));
        Elapse(TimeSpan.FromMinutes(1));

        Assert.Empty(r.Sync.RequestedFolders);
        r.Watcher.Watches[^1].Changed(Windows(File));
        Elapse(SyncWait);
        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void Stopping_the_watch_with_no_folder_cancels_the_wait()
    {
        var watch = WatchClone();
        watch.Changed(Windows(File));

        r.Reloads.Watch(null);
        Elapse(TimeSpan.FromMinutes(1));

        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Fact]
    public void Disposing_the_reloads_cancels_the_wait_and_later_reports_start_nothing()
    {
        var watch = WatchClone();
        watch.Changed(Windows(File));

        r.Reloads.Dispose();
        Elapse(TimeSpan.FromMinutes(1));
        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromMinutes(1));

        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_timer_call_for_a_folder_no_longer_watched_requests_nothing()
    {
        var time = new ManualTimerTime();
        using var wait = new HandEditSyncWait(r.Sync, r.Rules, time, r.Logs.CreateLogger());
        var changes = wait.Watching(Clone);
        changes.Changed(Windows(File));
        wait.Watching(Other);
        time.Move(SyncWait);

        time.Fire();

        Assert.Empty(r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_timer_call_after_the_wait_was_stopped_requests_nothing()
    {
        var time = new ManualTimerTime();
        using var wait = new HandEditSyncWait(r.Sync, r.Rules, time, r.Logs.CreateLogger());
        var changes = wait.Watching(Clone);
        changes.Changed(Windows(File));
        wait.Stop();
        time.Move(SyncWait);

        time.Fire();

        Assert.Empty(r.Sync.RequestedFolders);
    }

    // ---- When the watcher loses track ----

    [Fact]
    public void An_overflow_asks_for_sync_after_30_quiet_seconds_and_reloads_as_before()
    {
        var watch = WatchClone();

        watch.Overflowed();
        Elapse(TimeSpan.FromMilliseconds(500));
        Assert.Equal(1, r.Loads);
        Elapse(SyncWait - TimeSpan.FromMilliseconds(500) - Millisecond);
        Assert.Empty(r.Sync.RequestedFolders);
        Elapse(Millisecond);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void An_overflow_restarts_the_wait_a_change_started()
    {
        var watch = WatchClone();

        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromSeconds(20));
        watch.Overflowed();
        Elapse(SyncWait - Millisecond);
        Assert.Empty(r.Sync.RequestedFolders);
        Elapse(Millisecond);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_watcher_error_logs_the_existing_warning_and_schedules_one_final_request_after_30_seconds()
    {
        var watch = WatchClone();
        var before = r.Logs.Events.Count;

        watch.Failed(new IOException("The watcher broke."));
        r.Logs.After(before).SingleAt(LogEventLevel.Warning, Clone);
        Elapse(SyncWait - Millisecond);
        Assert.Empty(r.Sync.RequestedFolders);
        Elapse(Millisecond);

        Assert.Equal([Clone], r.Sync.RequestedFolders);
        watch.Changed(Windows(File));
        Elapse(TimeSpan.FromMinutes(5));
        Assert.Single(r.Sync.RequestedFolders);
    }

    // ---- The log and failures ----

    [Fact]
    public void A_request_logs_information_naming_the_folder_the_change_count_and_the_first_path()
    {
        var watch = WatchClone();
        r.Rules.Affect("first.json");
        var before = r.Logs.Events.Count;

        watch.Changed("first.json");
        watch.Changed(@"tasks\ignored.json");
        watch.Changed(Windows(File));
        watch.Changed(Windows(HandEditSyncRig.TemplatesFile));
        Elapse(SyncWait);

        r.Logs.After(before).SingleAt(LogEventLevel.Information, Clone, "3", "first.json");
    }

    [Fact]
    public void A_request_Sync_refuses_as_not_ready_logs_a_warning_and_nothing_else_comes_of_it()
    {
        var watch = WatchClone();
        r.Sync.RequestSyncFailure = new SyncNotReadyException("No repository is selected.");
        watch.Changed(Windows(File));
        Elapse(ReloadWait);
        var before = r.Logs.Events.Count;

        var thrown = Record.Exception(() => Elapse(SyncWait - ReloadWait));

        Assert.Null(thrown);
        var entries = r.Logs.After(before);
        entries.SingleAt(LogEventLevel.Warning, Clone);
        Assert.DoesNotContain(entries, entry => entry.Level == LogEventLevel.Error);
        Assert.DoesNotContain(entries, entry => entry.Level == LogEventLevel.Information && entry.Names(Clone));
        Elapse(TimeSpan.FromMinutes(5));
        Assert.Single(r.Sync.RequestedFolders);
    }

    [Fact]
    public void A_request_that_fails_unexpectedly_logs_an_error_with_the_exception_throws_nothing_and_a_later_change_tries_again()
    {
        var watch = WatchClone();
        var failure = new InvalidOperationException("Sync broke.");
        r.Sync.RequestSyncFailure = failure;
        watch.Changed(Windows(File));
        Elapse(ReloadWait);
        var before = r.Logs.Events.Count;

        var thrown = Record.Exception(() => Elapse(SyncWait - ReloadWait));

        Assert.Null(thrown);
        var entries = r.Logs.After(before);
        Assert.True(entries.SingleAt(LogEventLevel.Error, Clone).HasException(failure));
        Assert.DoesNotContain(entries, entry => entry.Level == LogEventLevel.Information && entry.Names(Clone));

        r.Sync.RequestSyncFailure = null;
        watch.Changed(Windows(File));
        Elapse(SyncWait);
        Assert.Equal([Clone, Clone], r.Sync.RequestedFolders);
    }
}
