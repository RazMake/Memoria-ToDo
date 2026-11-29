using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>
/// Setup carries the phone's tasks into the new clone: the step Configure passes to Sync's clone copies what the clone
/// lacks from the selected folder, merges settings.json and tags.json, and cleans up after a failure. The old folder goes
/// only after the first sync succeeds.
/// </summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureSetup_carrying_in_the_phones_tasks
{
    private const string Address = "git@example.com:tasks.git";
    private const string TaskA = "01968f4e-0000-7000-8000-00000000000a";
    private const string TaskB = "01968f4e-0000-7000-8000-00000000000b";
    private const string TaskC = "01968f4e-0000-7000-8000-00000000000c";

    private readonly ConfigureTestServices _s = new();
    private readonly ConfigureSetup _setup;

    public ConfigureSetup_carrying_in_the_phones_tasks()
    {
        _s.SetupControl.AcceptedAddresses[Address] = null;
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        _s.SelectPhoneFolder();
        _setup = _s.Setup();
    }

    /// <summary>What the git clone holds, put in the new folder when the clone is made.</summary>
    private void CloneHolds(Action<string> fill) =>
        _s.SetupControl.Cloned = folder =>
        {
            fill(folder);
            return Task.CompletedTask;
        };

    private string? Old(string path) => _s.Read(_s.PhoneFolder, path);

    // What is copied

    [Fact]
    public async Task copies_each_task_file_the_clone_lacks_with_its_images_and_leaves_the_old_folder_whole_for_now()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        _s.Write(_s.PhoneFolder, $"tasks/{TaskB}.json", "task b");
        _s.Write(_s.PhoneFolder, $"images/{TaskA}/a1.png", "image a1");
        _s.Write(_s.PhoneFolder, $"images/{TaskA}/a2.png", "image a2");
        _s.Write(_s.PhoneFolder, $"images/{TaskB}/b1.png", "image b1");
        var oldKeptWhileSyncing = false;
        _s.Sync.SyncOperation = _ =>
        {
            oldKeptWhileSyncing = Old($"tasks/{TaskA}.json") == "task a" && _s.HasAnyFile(_s.PhoneFolder);
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        var clone = _s.NewClone;
        Assert.Equal("task a", _s.Read(clone, $"tasks/{TaskA}.json"));
        Assert.Equal("task b", _s.Read(clone, $"tasks/{TaskB}.json"));
        Assert.Equal("image a1", _s.Read(clone, $"images/{TaskA}/a1.png"));
        Assert.Equal("image a2", _s.Read(clone, $"images/{TaskA}/a2.png"));
        Assert.Equal("image b1", _s.Read(clone, $"images/{TaskB}/b1.png"));
        Assert.True(oldKeptWhileSyncing);
    }

    [Fact]
    public async Task replaces_the_clones_task_with_the_phones_when_the_phones_was_edited_later_and_copies_the_others()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "phone's version of a", "2026-03-01T00:00:00.000Z");
        _s.Write(_s.PhoneFolder, $"tasks/{TaskB}.json", "task b");
        CloneHolds(clone => _s.WriteTask(clone, TaskA, "clone's version of a", "2026-02-01T00:00:00.000Z"));

        await _setup.SetUpAsync(Address);

        Assert.Equal("phone's version of a", _s.TaskTitle(_s.NewClone, TaskA));
        Assert.Equal("task b", _s.Read(_s.NewClone, $"tasks/{TaskB}.json"));
        Assert.NotEmpty(_s.Rules.TaskMerges);
        Assert.All(_s.Rules.TaskMerges, merge =>
        {
            Assert.Equal(TaskA, merge.TaskId);
            Assert.Null(merge.Basis);
        });
    }

    [Fact]
    public async Task keeps_the_clones_task_when_the_clones_was_edited_later()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "phone's version of a", "2026-02-01T00:00:00.000Z");
        CloneHolds(clone => _s.WriteTask(clone, TaskA, "clone's version of a", "2026-03-01T00:00:00.000Z"));

        await _setup.SetUpAsync(Address);

        Assert.Equal("clone's version of a", _s.TaskTitle(_s.NewClone, TaskA));
    }

    [Fact]
    public async Task copies_the_images_of_a_merged_task_that_the_clone_lacks_and_keeps_the_ones_it_has()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "phone's version of a", "2026-02-01T00:00:00.000Z");
        _s.Write(_s.PhoneFolder, $"images/{TaskA}/a1.png", "phone's a1");
        _s.Write(_s.PhoneFolder, $"images/{TaskA}/a2.png", "phone's a2");
        CloneHolds(clone =>
        {
            _s.WriteTask(clone, TaskA, "clone's version of a", "2026-03-01T00:00:00.000Z");
            _s.Write(clone, $"images/{TaskA}/a1.png", "clone's a1");
        });

        await _setup.SetUpAsync(Address);

        Assert.Equal("clone's a1", _s.Read(_s.NewClone, $"images/{TaskA}/a1.png"));
        Assert.Equal("phone's a2", _s.Read(_s.NewClone, $"images/{TaskA}/a2.png"));
    }

    [Fact]
    public async Task leaves_the_clones_own_tasks_in_place()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        CloneHolds(clone => _s.Write(clone, $"tasks/{TaskC}.json", "task c"));

        await _setup.SetUpAsync(Address);

        Assert.Equal("task c", _s.Read(_s.NewClone, $"tasks/{TaskC}.json"));
        Assert.Equal("task a", _s.Read(_s.NewClone, $"tasks/{TaskA}.json"));
    }

    // Settings and tags

    [Fact]
    public async Task merges_settings_and_tags_with_no_basis_so_neither_side_is_dropped()
    {
        _s.Write(_s.PhoneFolder, "settings.json", "phone settings");
        _s.Write(_s.PhoneFolder, "tags.json", "phone tags");
        CloneHolds(clone =>
        {
            _s.Write(clone, "settings.json", "clone settings");
            _s.Write(clone, "tags.json", "clone tags");
        });

        await _setup.SetUpAsync(Address);

        Assert.NotEmpty(_s.Rules.SettingsMerges);
        Assert.All(_s.Rules.SettingsMerges, merge => Assert.Null(merge.Basis));
        Assert.NotEmpty(_s.Rules.TagMerges);
        Assert.All(_s.Rules.TagMerges, merge => Assert.Null(merge.Basis));
        var mergedSettings = _s.Read(_s.NewClone, "settings.json")!;
        Assert.Contains("phone settings", mergedSettings);
        Assert.Contains("clone settings", mergedSettings);
        var mergedTags = _s.Read(_s.NewClone, "tags.json")!;
        Assert.Contains("phone tags", mergedTags);
        Assert.Contains("clone tags", mergedTags);
    }

    [Fact]
    public async Task brings_over_settings_and_tags_the_clone_does_not_have()
    {
        _s.Write(_s.PhoneFolder, "settings.json", "phone settings");
        _s.Write(_s.PhoneFolder, "tags.json", "phone tags");

        await _setup.SetUpAsync(Address);

        Assert.Equal("phone settings", _s.Read(_s.NewClone, "settings.json"));
        Assert.Equal("phone tags", _s.Read(_s.NewClone, "tags.json"));
    }

    [Fact]
    public async Task keeps_the_clones_settings_and_tags_when_the_phone_has_none()
    {
        CloneHolds(clone =>
        {
            _s.Write(clone, "settings.json", "clone settings");
            _s.Write(clone, "tags.json", "clone tags");
        });

        await _setup.SetUpAsync(Address);

        Assert.Equal("clone settings", _s.Read(_s.NewClone, "settings.json"));
        Assert.Equal("clone tags", _s.Read(_s.NewClone, "tags.json"));
    }

    [Fact]
    public async Task sets_up_when_no_folder_is_selected_and_has_nothing_to_carry()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });

        await _setup.SetUpAsync(Address);

        Assert.Equal("", _setup.Message);
        Assert.Equal(1, _s.Sync.SyncCount);
        Assert.False(_s.HasAnyFile(_s.NewClone));
    }

    // The old folder

    [Fact]
    public async Task deletes_the_old_folder_only_after_the_first_sync_succeeds_and_logs_it()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        var oldWhileSyncing = false;
        _s.Sync.SyncOperation = _ =>
        {
            oldWhileSyncing = _s.HasAnyFile(_s.PhoneFolder);
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.True(oldWhileSyncing);
        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
        Assert.Single(_s.Log.Events.At(LogEventLevel.Information, _s.PhoneFolder), entry => !entry.Names(_s.NewClone));
    }

    [Fact]
    public async Task keeps_the_old_folder_when_the_first_sync_fails()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(
            new FakeSyncStatus { State = SyncState.Offline, Failure = SyncFailure.Connection, Details = "Can't reach the host" });

        await _setup.SetUpAsync(Address);

        Assert.Equal("task a", Old($"tasks/{TaskA}.json"));
        Assert.Equal("task a", _s.Read(_s.NewClone, $"tasks/{TaskA}.json"));
    }

    [Fact]
    public async Task a_try_again_that_succeeds_deletes_the_old_folder_and_logs_it()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        var failed = true;
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(failed
            ? new FakeSyncStatus { State = SyncState.Offline, Failure = SyncFailure.Connection, Details = "Can't reach the host" }
            : new FakeSyncStatus());
        await _setup.SetUpAsync(Address);
        Assert.True(_s.HasAnyFile(_s.PhoneFolder));

        failed = false;
        await _setup.TryAgainAsync();

        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
        Assert.Equal("task a", _s.Read(_s.NewClone, $"tasks/{TaskA}.json"));
        Assert.Single(_s.Log.Events.At(LogEventLevel.Information, _s.PhoneFolder), entry => !entry.Names(_s.NewClone));
    }

    [Fact]
    public async Task an_old_folder_that_cannot_be_deleted_logs_a_warning_naming_it_and_shows_no_message()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        _s.Files.FailDeletesUnder(_s.PhoneFolder);

        await _setup.SetUpAsync(Address);

        Assert.NotEmpty(_s.Log.Events.At(LogEventLevel.Warning, _s.PhoneFolder));
        Assert.Equal("", _setup.Message);
        Assert.False(_setup.TryAgainVisible);
        Assert.Equal(_s.NewClone, _s.SetupControl.State.RepositoryFolder);
    }

    [Fact]
    public async Task logs_the_carried_tasks_at_information_naming_the_old_folder_and_the_new_clone_before_the_first_sync()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        var carriedBeforeSync = -1;
        _s.Sync.SyncOperation = _ =>
        {
            carriedBeforeSync = _s.Log.Events.At(LogEventLevel.Information).Count(entry =>
            {
                var folders = entry.Properties.Values.OfType<ScalarValue>().Select(value => value.Value).ToList();
                return folders.Contains(_s.PhoneFolder) && folders.Contains(_s.NewClone);
            });
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.Equal(1, carriedBeforeSync);
    }

    // The catch-up: the old folder is carried in once more, just before it is deleted

    [Fact]
    public async Task carries_a_task_saved_into_the_old_folder_after_the_copy_into_the_new_clone_and_only_then_deletes_the_old_folder()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "saved before the copy", "2026-02-01T00:00:00.000Z");
        var oldFolderHeldWhenCatchingUp = false;
        _s.Sync.SyncOperation = _ =>
        {
            _s.WriteTask(_s.PhoneFolder, TaskB, "saved after the copy", "2026-02-02T00:00:00.000Z");
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };
        _s.Repository.Updating = () => oldFolderHeldWhenCatchingUp = _s.Has(_s.PhoneFolder, $"tasks/{TaskB}.json");

        await _setup.SetUpAsync(Address);

        Assert.Equal([_s.NewClone], _s.Repository.Updates);
        Assert.True(oldFolderHeldWhenCatchingUp);
        Assert.Equal("saved after the copy", _s.TaskTitle(_s.NewClone, TaskB));
        Assert.Equal("saved before the copy", _s.TaskTitle(_s.NewClone, TaskA));
        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
    }

    [Fact]
    public async Task the_catch_up_brings_a_later_edit_of_a_task_made_in_the_old_folder_after_the_copy()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "before the copy", "2026-02-01T00:00:00.000Z");
        _s.Sync.SyncOperation = _ =>
        {
            _s.WriteTask(_s.PhoneFolder, TaskA, "edited on the phone after the copy", "2026-04-01T00:00:00.000Z");
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.Equal("edited on the phone after the copy", _s.TaskTitle(_s.NewClone, TaskA));
    }

    [Fact]
    public async Task the_catch_up_keeps_a_task_edited_in_the_clone_later_than_the_old_folders_copy()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "phone's version of a", "2026-02-01T00:00:00.000Z");
        _s.Sync.SyncOperation = _ =>
        {
            _s.WriteTask(_s.NewClone, TaskA, "edited in the clone", "2026-03-01T00:00:00.000Z");
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.Equal("edited in the clone", _s.TaskTitle(_s.NewClone, TaskA));
        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
    }

    [Fact]
    public async Task the_catch_up_does_not_bring_back_a_task_deleted_in_the_clone_after_the_copy_and_still_deletes_the_old_folder()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "deleted in the clone", "2026-02-01T00:00:00.000Z");
        _s.WriteTask(_s.PhoneFolder, TaskB, "kept in the clone", "2026-02-02T00:00:00.000Z");
        _s.Sync.SyncOperation = _ =>
        {
            _s.Files.DeleteFile(Path.Combine(_s.NewClone, "tasks", $"{TaskA}.json"));
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.False(_s.Has(_s.NewClone, $"tasks/{TaskA}.json"));
        Assert.Equal("kept in the clone", _s.TaskTitle(_s.NewClone, TaskB));
        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
        Assert.Equal("", _setup.Message);
    }

    [Fact]
    public async Task the_catch_up_does_not_copy_back_the_images_of_a_task_deleted_in_the_clone_after_the_copy()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "deleted in the clone", "2026-02-01T00:00:00.000Z");
        _s.Write(_s.PhoneFolder, $"images/{TaskA}/a1.png", "image a1");
        _s.Sync.SyncOperation = _ =>
        {
            _s.Files.DeleteFile(Path.Combine(_s.NewClone, "tasks", $"{TaskA}.json"));
            _s.Files.DeleteFolder(Path.Combine(_s.NewClone, "images", TaskA));
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.False(_s.Has(_s.NewClone, $"images/{TaskA}/a1.png"));
        Assert.False(_s.Has(_s.NewClone, $"tasks/{TaskA}.json"));
    }

    [Fact]
    public async Task the_catch_up_brings_back_a_task_deleted_in_the_clone_when_it_was_edited_in_the_old_folder_after_the_copy()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "before the copy", "2026-02-01T00:00:00.000Z");
        _s.Sync.SyncOperation = _ =>
        {
            _s.Files.DeleteFile(Path.Combine(_s.NewClone, "tasks", $"{TaskA}.json"));
            _s.WriteTask(_s.PhoneFolder, TaskA, "edited after the copy", "2026-04-01T00:00:00.000Z");
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.Equal("edited after the copy", _s.TaskTitle(_s.NewClone, TaskA));
        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
    }

    [Fact]
    public async Task the_catch_up_carries_settings_and_tags_again_even_when_the_clone_lost_them()
    {
        _s.Write(_s.PhoneFolder, "tags.json", "phone tags");
        _s.Sync.SyncOperation = _ =>
        {
            _s.Files.DeleteFile(Path.Combine(_s.NewClone, "tags.json"));
            _s.Write(_s.PhoneFolder, "settings.json", "phone settings saved after the copy");
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await _setup.SetUpAsync(Address);

        Assert.Equal("phone tags", _s.Read(_s.NewClone, "tags.json"));
        Assert.Equal("phone settings saved after the copy", _s.Read(_s.NewClone, "settings.json"));
    }

    [Fact]
    public async Task a_task_file_both_folders_hold_byte_for_byte_that_tasks_cannot_read_does_not_stop_setup_and_stays_as_it_is()
    {
        const string Unreadable = "a task from a newer version that Tasks can't read";
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", Unreadable);
        CloneHolds(clone => _s.Write(clone, $"tasks/{TaskA}.json", Unreadable));

        await _setup.SetUpAsync(Address);

        Assert.Equal("", _setup.Message);
        Assert.Equal(Unreadable, _s.Read(_s.NewClone, $"tasks/{TaskA}.json"));
        Assert.False(_s.HasAnyFile(_s.PhoneFolder));
        Assert.Equal(1, _s.Sync.SyncCount);
    }

    [Fact]
    public async Task a_failed_catch_up_keeps_the_old_folder_logs_the_error_and_shows_it()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "saved before the copy", "2026-02-01T00:00:00.000Z");
        var failure = new IOException("The late tasks could not be carried over");
        _s.Repository.UpdateFailure = failure;

        await _setup.SetUpAsync(Address);

        Assert.Contains("The late tasks could not be carried over", _setup.Message);
        Assert.Equal("saved before the copy", _s.TaskTitle(_s.PhoneFolder, TaskA));
        Assert.Equal(_s.NewClone, _s.SetupControl.State.RepositoryFolder);
        Assert.Single(_s.Log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    [Fact]
    public async Task asks_for_no_catch_up_when_the_first_sync_fails()
    {
        _s.WriteTask(_s.PhoneFolder, TaskA, "saved before the copy", "2026-02-01T00:00:00.000Z");
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(
            new FakeSyncStatus { State = SyncState.Offline, Failure = SyncFailure.Connection, Details = "Can't reach the host" });

        await _setup.SetUpAsync(Address);

        Assert.Empty(_s.Repository.Updates);
    }

    [Fact]
    public async Task asks_for_no_catch_up_when_no_folder_was_selected()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });

        await _setup.SetUpAsync(Address);

        Assert.Empty(_s.Repository.Updates);
    }

    // When carrying in fails or is cancelled

    [Fact]
    public async Task a_failed_copy_deletes_the_new_clone_keeps_the_old_selection_and_shows_and_logs_the_error()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        var failure = new IOException("The phone's storage is full");
        CloneHolds(clone =>
        {
            _s.Write(clone, "README.md", "cloned");
            _s.Files.FailWritesUnder(Path.Combine(clone, "tasks"), failure);
        });

        await _setup.SetUpAsync(Address);

        Assert.Contains("The phone's storage is full", _setup.Message);
        Assert.False(_s.HasAnyFile(_s.NewClone));
        Assert.Equal("task a", Old($"tasks/{TaskA}.json"));
        Assert.Equal(_s.PhoneFolder, _s.SetupControl.State.RepositoryFolder);
        Assert.Equal(0, _s.Sync.SyncCount);
        Assert.False(_setup.TryAgainVisible);
        Assert.Single(_s.Log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
        Assert.DoesNotContain(_s.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task a_cancelled_copy_deletes_the_new_clone_and_keeps_the_old_selection_and_tasks()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        CloneHolds(clone => _s.Write(clone, "README.md", "cloned"));
        _s.Files.FailReadsUnder(Path.Combine(_s.PhoneFolder, "tasks"), new OperationCanceledException());

        await _setup.SetUpAsync(Address);

        Assert.False(_s.HasAnyFile(_s.NewClone));
        Assert.Equal(_s.PhoneFolder, _s.SetupControl.State.RepositoryFolder);
        _s.Files.StopFailing();
        Assert.Equal("task a", Old($"tasks/{TaskA}.json"));
        Assert.Equal(0, _s.Sync.SyncCount);
    }

    [Fact]
    public async Task a_new_clone_that_cannot_be_deleted_logs_a_warning_naming_it_and_the_error_still_shows()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");
        var failure = new IOException("The phone's storage is full");
        CloneHolds(clone =>
        {
            _s.Write(clone, "README.md", "cloned");
            _s.Files.FailWritesUnder(Path.Combine(clone, "tasks"), failure);
            _s.Files.FailDeletesUnder(clone);
        });

        await _setup.SetUpAsync(Address);

        Assert.Contains("The phone's storage is full", _setup.Message);
        Assert.NotEmpty(_s.Log.Events.At(LogEventLevel.Warning, Path.GetFileName(_s.NewClone)));
        Assert.Equal(_s.PhoneFolder, _s.SetupControl.State.RepositoryFolder);
    }

    [Fact]
    public async Task a_copy_that_works_leaves_no_warning()
    {
        _s.Write(_s.PhoneFolder, $"tasks/{TaskA}.json", "task a");

        await _setup.SetUpAsync(Address);

        _s.Log.Events.AssertNoProblems();
    }
}
