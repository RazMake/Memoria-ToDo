using System.IO;
using Memoria.ToDo.Desktop.Fakes;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.Configure.Tests;

/// <summary>
/// One-click pairing in <see cref="RepositoryChange"/>: reading the list the other Memoria apps share each time the
/// Configure menu opens, the choice to use one of its repositories, and Use, which runs Clone's steps. How the list's
/// file is read is RepositoriesFileTests'; how the section shows the rows is RepositorySectionPairingTests'.
/// </summary>
[Unit]
public class RepositoryChangePairingTests : IDisposable
{
    private const string Address = "git@example.com:shared.git";
    private const string Folder = @"C:\Users\me\Memoria-ToDo";

    private readonly FakeSyncService _sync = new();
    private readonly FakeSetupActions _actions = new();
    private readonly FakeRepositoryExamples _examples = new();
    private readonly FakeSharedRepositories _shared = new();
    private readonly InMemoryLogSink _log = new();
    private readonly SyncUi _ui;
    private readonly RepositoryChange _change;
    private int _changed;

    public RepositoryChangePairingTests()
    {
        _ui = new SyncUi(_sync, _actions, post => post(), _log.CreateLogger());
        _change = new RepositoryChange(_ui, _examples, _shared, () => _changed++);
        _examples.Added = false;
    }

    public void Dispose() => _ui.Dispose();

    private FakeSyncSetup Setup => _sync.SetupControl;

    private static SharedRepository Repo(string address, params string[] apps) => new(address, apps);

    // Reading the list.

    [Fact]
    public void Offers_no_repository_before_the_list_is_read()
    {
        Assert.Empty(_change.SharedRepositories);
        Assert.Equal(0, _shared.Reads);
    }

    [Fact]
    public void Reading_offers_the_repositories_the_list_gives_in_its_order()
    {
        _shared.Unlinked = [Repo("git@example.com:b.git", "Obsidian"), Repo("git@example.com:a.git", "Obsidian", "Other")];

        _change.ReadSharedRepositories();

        Assert.Equal(["git@example.com:b.git", "git@example.com:a.git"], _change.SharedRepositories.Select(r => r.Address));
        Assert.Equal(["Obsidian", "Other"], _change.SharedRepositories[1].Apps);
    }

    [Fact]
    public void Reads_the_list_again_each_time_and_offers_what_it_holds_then()
    {
        _shared.Unlinked = [Repo(Address, "Obsidian")];
        _change.ReadSharedRepositories();

        _shared.Unlinked = [];
        _change.ReadSharedRepositories();

        Assert.Equal(2, _shared.Reads);
        Assert.Empty(_change.SharedRepositories);
    }

    [Fact]
    public void A_list_that_cannot_be_read_offers_nothing_and_the_message_says_why()
    {
        _shared.Unlinked = [Repo(Address, "Obsidian")];
        _change.ReadSharedRepositories();
        _shared.Failure = new InvalidDataException("The file's version isn't 1.");

        _change.ReadSharedRepositories();

        Assert.Empty(_change.SharedRepositories);
        Assert.Equal(
            "The list of repositories other Memoria apps use couldn't be read: The file's version isn't 1.", _change.Message);
    }

    [Fact]
    public void A_list_that_cannot_be_read_is_logged_as_an_error_with_its_exception()
    {
        var failure = new IOException("The file is locked.");
        _shared.Failure = failure;

        _change.ReadSharedRepositories();

        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    [Fact]
    public void A_list_that_cannot_be_read_tells_the_window()
    {
        _shared.Failure = new IOException("The file is locked.");
        var before = _changed;

        _change.ReadSharedRepositories();

        Assert.True(_changed > before);
    }

    [Fact]
    public void A_later_read_that_works_removes_the_message_of_the_failed_one()
    {
        _shared.Failure = new IOException("The file is locked.");
        _change.ReadSharedRepositories();
        _shared.Failure = null;
        _shared.Unlinked = [Repo(Address, "Obsidian")];

        _change.ReadSharedRepositories();

        Assert.Null(_change.Message);
        Assert.Single(_change.SharedRepositories);
    }

    [Fact]
    public void A_read_that_works_does_not_log_a_problem()
    {
        _shared.Unlinked = [Repo(Address, "Obsidian")];

        _change.ReadSharedRepositories();

        _log.Events.AssertNoProblems();
    }

    // Choosing.

    [Fact]
    public void Choosing_to_use_a_shared_repository_shows_its_controls_and_clears_an_earlier_message()
    {
        _shared.Failure = new IOException("The file is locked.");
        _change.ReadSharedRepositories();
        Assert.NotNull(_change.Message);

        _change.Choose(RepositoryChoice.UseSharedRepository);

        Assert.Equal(RepositoryChoice.UseSharedRepository, _change.Choice);
        Assert.True(_change.ControlsVisible);
        Assert.Null(_change.Message);
    }

    [Fact]
    public void The_folder_starts_as_Memoria_ToDo_in_the_user_profile()
    {
        Assert.Equal(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), AppName.Value),
            RepositoryChange.DefaultSharedFolder);
        Assert.EndsWith("Memoria-ToDo", RepositoryChange.DefaultSharedFolder, StringComparison.Ordinal);
    }

    // Use.

    [Fact]
    public async Task Use_clones_the_address_into_the_folder_then_runs_one_sync_and_hides_the_controls()
    {
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(Address, $"  {Folder}  ");

        Assert.Equal([(Address, Folder)], Setup.Clones);
        Assert.Empty(Setup.Selections);
        Assert.Equal(1, _sync.SyncCount);
        Assert.False(_change.ControlsVisible);
        Assert.Null(_change.Message);
    }

    [Fact]
    public async Task Use_adds_examples_before_the_first_sync_and_before_the_clone_is_selected_as_Clone_does()
    {
        int? syncsAtAdd = null;
        string? selectedAtAdd = null;
        _examples.OnCall = _ =>
        {
            syncsAtAdd = _sync.SyncCount;
            selectedAtAdd = Setup.State.RepositoryFolder;
        };
        Setup.Publish(new FakeSyncSetupState { RepositoryFolder = @"C:\Old" });
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(Address, Folder);

        Assert.Equal([Folder], _examples.Folders);
        Assert.Equal(0, syncsAtAdd);
        Assert.Equal(@"C:\Old", selectedAtAdd);
        Assert.Equal(1, _sync.SyncCount);
    }

    [Fact]
    public async Task Use_announces_added_examples_once_the_first_sync_succeeds()
    {
        _examples.Added = true;
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(Address, Folder);

        Assert.Equal(
            "The repository was empty, so the app added examples. Change or delete them as you like.", _change.Message);
    }

    [Theory]
    [InlineData("", Folder)]
    [InlineData(Address, "")]
    [InlineData(Address, "   ")]
    public async Task Use_with_a_missing_address_or_folder_shows_the_message_Clone_shows_and_changes_nothing(string address, string folder)
    {
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(address, folder);

        Assert.Equal("Enter the repository's address and the local folder.", _change.Message);
        Assert.Empty(Setup.Clones);
        Assert.Empty(_examples.Folders);
        Assert.Equal(0, _sync.SyncCount);
        Assert.True(_change.ControlsVisible);
    }

    [Fact]
    public async Task A_clone_that_fails_shows_its_error_and_the_controls_again_without_a_sync()
    {
        var failure = new IOException("The repository isn't reachable.");
        Setup.Failure = failure;
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(Address, Folder);

        Assert.Equal("The repository isn't reachable.", _change.Message);
        Assert.True(_change.ControlsVisible);
        Assert.Equal(0, _sync.SyncCount);
        Assert.Contains(_log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    [Fact]
    public async Task A_failure_to_add_examples_shows_its_reason_and_prevents_the_first_sync()
    {
        _examples.Failure = new IOException("Disk is full.");
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(Address, Folder);

        Assert.Equal("Disk is full.", _change.Message);
        Assert.True(_change.ControlsVisible);
        Assert.Equal(0, _sync.SyncCount);
    }

    [Fact]
    public async Task Use_logs_the_repository_picked_and_the_folder_at_Information()
    {
        _change.Choose(RepositoryChoice.UseSharedRepository);

        await _change.ChangeAsync(Address, Folder);

        _log.Events.SingleAt(LogEventLevel.Information, Address, Folder);
    }

    [Fact]
    public async Task A_retry_after_a_failure_uses_the_new_folder()
    {
        Setup.Failure = new IOException("The folder isn't empty.");
        _change.Choose(RepositoryChoice.UseSharedRepository);
        await _change.ChangeAsync(Address, Folder);
        Setup.Failure = null;

        await _change.ChangeAsync(Address, @"C:\Other folder");

        Assert.Equal(@"C:\Other folder", Setup.Clones.Last().Item2);
        Assert.Equal(1, _sync.SyncCount);
        Assert.Null(_change.Message);
    }
}
