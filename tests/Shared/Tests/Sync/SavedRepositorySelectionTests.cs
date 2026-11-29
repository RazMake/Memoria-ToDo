using System.Text;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// The selected clone's folder, kept as one text file on this device. The stores read the folder it holds; a selection
/// is saved first, so a failed save leaves the old folder current.
/// </summary>
[Unit]
public sealed class SavedRepositorySelectionTests
{
    private static readonly string DeviceFolder = Path.GetFullPath("selection-tests-device");
    private static readonly string Setting = Path.Combine(DeviceFolder, "repository-folder.txt");
    private static readonly string BadFolder = Path.GetFullPath("selection-tests-bad");
    private static readonly string Existing = Path.GetFullPath("selection-tests-existing");
    private static readonly string Tasks = Path.GetFullPath("selection-tests-tasks");
    private static readonly string Default = Path.GetFullPath("selection-tests-default");

    // What the selection tells the stores to use, in order; BadFolder is a folder the stores cannot adopt.
    private readonly List<string?> used = [];

    private readonly InMemoryLogSink log = new();

    private IRepositorySelection Selection(IFileSystem files, string? defaultFolder = null) =>
        SavedRepositorySelection.Create(files, UseRepositoryFolder, Setting, defaultFolder, log.CreateLogger());

    private void UseRepositoryFolder(string? folder)
    {
        if (folder == BadFolder)
        {
            throw new IOException("The stores cannot adopt this folder.");
        }

        used.Add(folder);
    }

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    // Arguments

    [Fact]
    public void Creating_the_selection_without_a_file_system_is_refused()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => SavedRepositorySelection.Create(null!, UseRepositoryFolder, Setting, null, log.CreateLogger()));

        Assert.Equal("files", error.ParamName);
    }

    [Fact]
    public void Creating_the_selection_without_a_way_to_use_the_folder_is_refused()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => SavedRepositorySelection.Create(new FakeFileSystem(), null!, Setting, null, log.CreateLogger()));

        Assert.Equal("useRepositoryFolder", error.ParamName);
    }

    [Fact]
    public void Creating_the_selection_without_a_setting_file_is_refused()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => SavedRepositorySelection.Create(new FakeFileSystem(), UseRepositoryFolder, null!, null, log.CreateLogger()));

        Assert.Equal("settingFile", error.ParamName);
    }

    [Fact]
    public void Creating_the_selection_without_a_logger_is_refused()
    {
        var error = Assert.Throws<ArgumentNullException>(
            () => SavedRepositorySelection.Create(new FakeFileSystem(), UseRepositoryFolder, Setting, null, null!));

        Assert.Equal("logger", error.ParamName);
    }

    [Fact]
    public void Creating_the_selection_with_a_setting_file_that_is_not_a_full_path_is_refused()
    {
        var error = Assert.Throws<ArgumentException>(
            () => SavedRepositorySelection.Create(new FakeFileSystem(), UseRepositoryFolder, "repository-folder.txt", null, log.CreateLogger()));

        Assert.Equal("settingFile", error.ParamName);
    }

    [Fact]
    public void Creating_the_selection_with_a_default_folder_that_is_not_a_full_path_is_refused()
    {
        var error = Assert.Throws<ArgumentException>(
            () => SavedRepositorySelection.Create(new FakeFileSystem(), UseRepositoryFolder, Setting, "clone", log.CreateLogger()));

        Assert.Equal("defaultFolder", error.ParamName);
    }

    [Fact]
    public void Creating_the_selection_reads_no_file_and_leaves_the_stores_unchanged()
    {
        var files = new FakeFileSystem();
        files.WriteFile(Setting, Bytes(Existing));
        files.FailReadsUnder(DeviceFolder);

        _ = Selection(files);

        Assert.Empty(used);
    }

    // Load

    [Fact]
    public void No_saved_selection_leaves_the_stores_without_a_repository()
    {
        var files = new FakeFileSystem();

        Selection(files).Load();

        Assert.Equal([null], used);
        Assert.Empty(files.AllFilesUnder(DeviceFolder));
    }

    [Fact]
    public void No_saved_selection_makes_the_default_folder_current_and_saves_nothing()
    {
        var files = new FakeFileSystem();

        Selection(files, Default).Load();

        Assert.Equal([Default], used);
        Assert.Empty(files.AllFilesUnder(DeviceFolder));
    }

    [Fact]
    public void A_saved_selection_is_used_instead_of_the_default_folder()
    {
        var files = new FakeFileSystem();
        files.WriteFile(Setting, Bytes(Existing));

        Selection(files, Default).Load();

        Assert.Equal([Existing], used);
    }

    [Fact]
    public void An_empty_saved_selection_leaves_the_stores_without_a_repository_even_with_a_default_folder()
    {
        var files = new FakeFileSystem();
        files.WriteFile(Setting, Bytes(""));

        Selection(files, Default).Load();

        Assert.Equal([null], used);
    }

    [Fact]
    public void An_unreadable_selection_is_not_replaced_by_the_default_folder()
    {
        var inner = new FakeFileSystem();
        inner.WriteFile(Setting, Bytes(Existing));
        var files = new UnprobeableFileSystem(inner, Setting);

        Assert.Throws<UnauthorizedAccessException>(() => Selection(files, Default).Load());

        Assert.Empty(used);
    }

    [Fact]
    public void Loading_an_unreadable_selection_reports_the_read_error_and_leaves_the_stores_unchanged()
    {
        var inner = new FakeFileSystem();
        inner.WriteFile(Setting, Bytes(Existing));
        var files = new UnprobeableFileSystem(inner, Setting);

        Assert.Throws<UnauthorizedAccessException>(() => Selection(files).Load());

        Assert.Empty(used);
        Assert.Equal(0, files.Writes);
    }

    [Fact]
    public void Loading_a_saved_path_that_is_not_a_full_path_reports_invalid_data_and_keeps_the_file()
    {
        var files = new FakeFileSystem();
        var saved = Bytes("not-a-full-path");
        files.WriteFile(Setting, saved);

        Assert.Throws<InvalidDataException>(() => Selection(files).Load());

        Assert.Empty(used);
        Assert.Equal(saved, files.ReadFile(Setting));
    }

    [Fact]
    public void Loading_a_saved_path_makes_that_folder_current_and_adds_no_second_setting()
    {
        var files = new FakeFileSystem();
        files.WriteFile(Setting, Bytes(Existing + "\r\n"));

        Selection(files).Load();

        Assert.Equal([Existing], used);
        Assert.Equal([Setting], files.AllFilesUnder(DeviceFolder));
    }

    // Select

    [Fact]
    public void Selecting_persists_the_folder_and_makes_the_same_folder_current()
    {
        var files = new FakeFileSystem();

        Selection(files).Select(Tasks);

        Assert.Equal([Tasks], used);
        Assert.Equal(Tasks, Encoding.UTF8.GetString(files.ReadFile(Setting)));
    }

    [Fact]
    public void A_selection_saved_by_one_run_is_loaded_by_the_next_instead_of_the_default_folder()
    {
        var files = new FakeFileSystem();
        Selection(files, Default).Select(Tasks);
        used.Clear();

        Selection(files, Default).Load();

        Assert.Equal([Tasks], used);
    }

    [Fact]
    public void Failed_persistence_keeps_the_old_folder_current()
    {
        var files = new FakeFileSystem();
        var selection = Selection(files);
        selection.Select(Path.GetFullPath("selection-tests-old"));
        files.FailWritesUnder(DeviceFolder);

        Assert.Throws<IOException>(() => selection.Select(Path.GetFullPath("selection-tests-new")));

        Assert.Equal([Path.GetFullPath("selection-tests-old")], used);
        Assert.Equal(Path.GetFullPath("selection-tests-old"), Encoding.UTF8.GetString(files.ReadFile(Setting)));
    }

    [Fact]
    public void A_folder_the_stores_cannot_adopt_restores_the_exact_previous_setting_and_keeps_the_old_folder()
    {
        var files = new FakeFileSystem();
        var previous = Bytes(Existing + "\r\n");
        files.WriteFile(Setting, previous);
        var selection = Selection(files);
        selection.Load();

        Assert.Throws<IOException>(() => selection.Select(BadFolder));

        Assert.Equal([Existing], used);
        Assert.Equal(previous, files.ReadFile(Setting));
    }

    [Fact]
    public void A_folder_the_stores_cannot_adopt_removes_a_setting_that_did_not_exist_before()
    {
        var files = new FakeFileSystem();
        var selection = Selection(files, Default);
        selection.Load();

        Assert.Throws<IOException>(() => selection.Select(BadFolder));

        Assert.Equal([Default], used);
        Assert.False(files.FileExists(Setting));
    }

    [Fact]
    public void A_failed_adoption_and_a_failed_restore_are_both_reported()
    {
        var inner = new FakeFileSystem();
        inner.WriteFile(Setting, Bytes(Existing));
        var selection = Selection(new WriteLimitedFileSystem(inner, allowedWrites: 1));
        selection.Load();

        var failure = Assert.Throws<AggregateException>(() => selection.Select(BadFolder));

        Assert.Equal(2, failure.InnerExceptions.Count);
        Assert.All(failure.InnerExceptions, error => Assert.IsAssignableFrom<IOException>(error));
        Assert.Single(failure.InnerExceptions, error => error.Message == WriteLimitedFileSystem.RefusalMessage);
        Assert.Equal([Existing], used);
    }

    [Fact]
    public void Selecting_never_overwrites_a_setting_that_cannot_be_read()
    {
        var inner = new FakeFileSystem();
        var previous = Bytes(Existing);
        inner.WriteFile(Setting, previous);
        var files = new UnprobeableFileSystem(inner, Setting);

        Assert.Throws<UnauthorizedAccessException>(() => Selection(files).Select(Tasks));

        Assert.Equal(0, files.Writes);
        Assert.Equal(previous, inner.ReadFile(Setting));
        Assert.Empty(used);
    }

    // Logging

    [Fact]
    public void Selecting_a_folder_logs_one_information_entry_that_names_the_folder_and_no_problem()
    {
        var selection = Selection(new FakeFileSystem());

        selection.Select(Tasks);

        var entry = log.Events.SingleAt(LogEventLevel.Information, Tasks);
        Assert.Null(entry.Exception);
        log.Events.AssertNoProblems();
    }

    [Fact]
    public void Selecting_a_folder_the_stores_cannot_adopt_logs_no_chosen_folder_and_leaves_the_failure_to_the_caller()
    {
        var selection = Selection(new FakeFileSystem());

        Assert.Throws<IOException>(() => selection.Select(BadFolder));

        Assert.DoesNotContain(log.Events, entry => entry.Level == LogEventLevel.Information);
        log.Events.AssertNoProblems();
    }

    [Fact]
    public void A_selection_that_cannot_be_saved_logs_no_chosen_folder_and_leaves_the_failure_to_the_caller()
    {
        var files = new FakeFileSystem();
        files.FailWritesUnder(DeviceFolder);

        Assert.Throws<IOException>(() => Selection(files).Select(Path.GetFullPath("selection-tests-new")));

        Assert.DoesNotContain(log.Events, entry => entry.Level == LogEventLevel.Information);
        log.Events.AssertNoProblems();
    }
}
