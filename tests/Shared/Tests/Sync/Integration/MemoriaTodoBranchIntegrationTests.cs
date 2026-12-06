using LibGit2Sharp;
using Memoria.ToDo.Shared.Contacts.Tests;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests.Integration;

/// <summary>
/// Sync's own branch, memoria-todo, and the old branch it leaves alone, against real git
/// (docs/architecture/sync.md, "Sync uses the memoria-todo branch and moves a clone off main once", "Legacy contact files
/// move to .autocomplete/ in every pass" and "Commits an older app pushes to the old branch still merge in").
/// </summary>
[Integration]
public sealed class MemoriaTodoBranchIntegrationTests
{
    private const string AppBranch = OriginRepository.AppBranch;
    private const string OldBranch = OriginRepository.OldBranch;
    private const string OldTeam = "autocomplete/contacts/team.json";
    private const string NewTeam = ".autocomplete/contacts/team.json";
    private const string OldPronouns = "autocomplete/contacts/dataTypes/pronouns.json";
    private const string NewPronouns = ".autocomplete/dataTypes/pronouns.json";
    private const string OldUnknown = "autocomplete/contacts/dataTypes/unknown.json";
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(60);

    private static string Ana(params (string Key, string Value)[] fields) =>
        ContactFiles.Group(1000, ContactFiles.Person("1", "Ana", fields));

    // The data type files Contacts needs, in the new layout.
    private static Dictionary<string, string> NewLayout() => new()
    {
        [NewTeam] = Ana(("title", "Dev")),
        [NewPronouns] = ContactFiles.DataType("pronouns"),
        [".autocomplete/dataTypes/careerPaths.json"] = ContactFiles.DataType("careerPaths"),
    };

    // What an app that hasn't been updated left on the old branch.
    private static Dictionary<string, string> OldLayout(string team) => new()
    {
        [OldTeam] = team,
        [OldPronouns] = ContactFiles.DataType("pronouns"),
        ["autocomplete/contacts/dataTypes/careerPaths.json"] = ContactFiles.DataType("careerPaths"),
    };

    private static string FullPath(Device device, string path) =>
        Path.Combine(device.CloneFolder, path.Replace('/', Path.DirectorySeparatorChar));

    private static void Write(Device device, string path, string text)
    {
        var full = FullPath(device, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private static string CurrentBranch(Device device)
    {
        using var repo = new Repository(device.CloneFolder);
        return repo.Head.FriendlyName;
    }

    private static async Task<Device> ConfiguredAsync(SyncWorld world, string name, InMemoryLogSink? logs = null)
    {
        var device = world.AddDevice(name, syncLogger: logs?.CreateLogger());
        await device.ConnectAndSyncAsync(TestContext.Current.CancellationToken);
        return device;
    }

    [Fact]
    public async Task A_new_clone_checks_out_memoria_todo_and_fetches_only_the_old_branch_of_an_origin_with_other_branches()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            world.Origin.CommitOn("memoria-obsidian", new Dictionary<string, string> { ["note.md"] = "n" }, "Plugin", fromBranch: OldBranch);
            world.Origin.CommitOn("other", new Dictionary<string, string> { ["x.md"] = "x" }, "Other", fromBranch: OldBranch);
            var a = world.AddDevice("a", importsSiblingBranch: false);

            await a.ConnectAsync(ct);

            Assert.Equal(AppBranch, CurrentBranch(a));
            Assert.Equal([OldBranch], a.FetchedRemoteBranches());
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_new_clone_moves_the_old_contact_files_before_the_preparation_step_sees_the_folder()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = world.AddDevice("a");
            var seen = new List<bool>();

            await a.ConnectAsync(ct, (folder, _) =>
            {
                seen.Add(File.Exists(FullPath(a, NewTeam)));
                seen.Add(File.Exists(FullPath(a, NewPronouns)));
                seen.Add(!File.Exists(FullPath(a, OldTeam)));
                seen.Add(!File.Exists(FullPath(a, OldPronouns)));
                seen.Add(File.Exists(FullPath(a, OldUnknown)));
                return Task.CompletedTask;
            });

            Assert.Equal([true, true, true, true, true], seen);
        }, path => OriginRepository.CreateWith(
            path, new Dictionary<string, string>(OldLayout(Ana(("title", "Dev")))) { [OldUnknown] = "{}" }));
    }

    [Fact]
    public async Task The_first_commit_of_an_origin_without_commits_is_memoria_todo_and_main_is_never_created()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = world.AddDevice("a");
            await a.ConnectAsync(ct);
            Assert.Equal(AppBranch, CurrentBranch(a));
            var task = a.AddTask("First", "Nothing on the origin yet");

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            Assert.Equal([AppBranch], world.Origin.BranchNames);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, $"tasks/{task.Id}.json"));
        });
    }

    [Fact]
    public async Task The_push_creates_memoria_todo_on_the_origin_and_leaves_main_as_the_default_branch_untouched()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var mainBefore = world.Origin.TipOf(OldBranch);
            var a = await ConfiguredAsync(world, "a", logs);
            a.AddTask("Buy milk", "Two litres");

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            Assert.Equal([OldBranch, AppBranch], world.Origin.BranchNames.Order(StringComparer.Ordinal));
            Assert.Equal(mainBefore, world.Origin.TipOf(OldBranch));
            Assert.Equal(OldBranch, world.Origin.DefaultBranch);
            Assert.NotEqual(mainBefore, world.Origin.TipOf(AppBranch));
            Assert.NotEmpty(logs.Events.At(LogEventLevel.Information, AppBranch));
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_pass_fetches_only_the_branches_it_uses()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a");
            world.Origin.CommitOn("other", new Dictionary<string, string> { ["x.md"] = "x" }, "Other", fromBranch: OldBranch);
            a.AddTask("Buy milk", "Two litres");

            await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.DoesNotContain("other", a.FetchedRemoteBranches());
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task While_the_origin_has_no_memoria_todo_the_pass_merges_the_old_branch_field_by_field()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = world.AddDevice("a");
            await a.ConnectAsync(ct);
            Write(a, NewTeam, Ana(("title", "Lead")));
            world.Origin.CommitOnOldBranch(new Dictionary<string, string> { [NewTeam] = Ana(("title", "Dev"), ("location", "Cluj")) }, "Older device");

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            var merged = ContactFiles.Read(world.Origin.ReadBytesOn(AppBranch, NewTeam)!).WithAlias("1");
            Assert.Equal("Lead", merged["title"]);
            Assert.Equal("Cluj", merged["location"]);
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_clone_on_the_old_branch_is_renamed_to_memoria_todo_keeping_its_unpushed_commit()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a", logs);
            const string Local = ".autocomplete/contacts/local.json";
            string unpushed;
            using (var repo = new Repository(a.CloneFolder))
            {
                repo.Branches.Rename(repo.Branches[AppBranch], OldBranch);
                Assert.Equal(OldBranch, repo.Head.FriendlyName);
                Write(a, Local, ContactFiles.Group(2000, ContactFiles.Person("9", "Zed")));
                Commands.Stage(repo, Local);
                var who = new Signature("a", "a@example.org", DateTimeOffset.UtcNow);
                unpushed = repo.Commit("Local commit", who, who).Sha;
            }

            var before = logs.Events.Count;
            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            Assert.Equal(AppBranch, CurrentBranch(a));
            using (var repo = new Repository(a.CloneFolder))
            {
                Assert.Null(repo.Branches[OldBranch]);
                Assert.Contains(repo.Commits, commit => commit.Sha == unpushed);
            }

            Assert.NotNull(world.Origin.ReadBytesOn(AppBranch, Local));
            Assert.NotEmpty(logs.After(before).At(LogEventLevel.Information, OldBranch, AppBranch));
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task Any_other_branch_checked_out_is_refused_with_an_error_naming_memoria_todo()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a", logs);
            using (var repo = new Repository(a.CloneFolder))
            {
                Commands.Checkout(repo, repo.Branches.Add("feature", repo.Head.Tip));
                // Without a local memoria-todo, only the refusal stops a silent rename of "feature".
                repo.Branches.Remove(AppBranch);
            }

            var before = logs.Events.Count;
            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Equal(SyncFailure.Repository, status.Failure);
            Assert.Contains(AppBranch, status.Details);
            Assert.Equal("feature", CurrentBranch(a));
            using (var repo = new Repository(a.CloneFolder))
            {
                Assert.Null(repo.Branches[AppBranch]);
            }

            Assert.NotEmpty(logs.After(before).At(LogEventLevel.Error, AppBranch));
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_clone_on_the_old_branch_that_already_has_a_memoria_todo_branch_is_refused_with_an_error_naming_both_branches()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a", logs);
            string tip;
            using (var repo = new Repository(a.CloneFolder))
            {
                tip = repo.Branches[AppBranch].Tip.Sha;
                Commands.Checkout(repo, repo.Branches.Add(OldBranch, repo.Head.Tip));
            }

            var before = logs.Events.Count;
            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Equal(SyncFailure.Repository, status.Failure);
            Assert.Contains(AppBranch, status.Details);
            Assert.Contains($"'{OldBranch}'", status.Details);
            Assert.Equal(OldBranch, CurrentBranch(a));
            using (var repo = new Repository(a.CloneFolder))
            {
                Assert.Equal(tip, repo.Branches[AppBranch].Tip.Sha);
            }

            Assert.NotEmpty(logs.After(before).At(LogEventLevel.Error, OldBranch, AppBranch));
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_pass_moves_the_old_contact_files_to_the_new_layout_and_leaves_files_it_does_not_map()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var a = world.AddDevice("a", syncLogger: logs.CreateLogger());
            await a.ConnectAsync(ct);
            Write(a, OldTeam, Ana(("title", "Dev"), ("location", "Cluj")));
            var before = logs.Events.Count;

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            Assert.False(File.Exists(FullPath(a, OldTeam)));
            Assert.True(File.Exists(FullPath(a, OldUnknown)));
            Assert.Equal("Cluj", ContactFiles.Read(File.ReadAllBytes(FullPath(a, NewTeam))).WithAlias("1")["location"]);
            Assert.Null(world.Origin.ReadBytesOn(AppBranch, OldTeam));
            Assert.NotNull(world.Origin.ReadBytesOn(AppBranch, NewTeam));
            Assert.Contains($"Delete: {OldTeam}", world.Origin.TipMessageOf(AppBranch));
            Assert.NotEmpty(logs.After(before).At(LogEventLevel.Information, OldTeam, NewTeam));
        }, path => OriginRepository.CreateWith(
            path, new Dictionary<string, string>(NewLayout()) { [OldUnknown] = "{}" }));
    }

    [Fact]
    public async Task A_pass_folds_an_old_file_into_the_new_one_keeping_every_contact_and_the_new_files_fields()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a");
            Write(a, NewTeam, Ana(("title", "Lead")));
            Write(a, OldTeam, ContactFiles.Group(
                1000,
                ContactFiles.Person("1", "Ana", ("title", "Dev"), ("location", "Cluj")),
                ContactFiles.Person("2", "Bob")));

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            Assert.False(File.Exists(FullPath(a, OldTeam)));
            var folded = ContactFiles.Read(File.ReadAllBytes(FullPath(a, NewTeam)));
            Assert.Equal(["1", "2"], folded.Aliases.Order(StringComparer.Ordinal));
            Assert.Equal("Lead", folded.WithAlias("1")["title"]);
            Assert.Equal("Cluj", folded.WithAlias("1")["location"]);
            Assert.Null(world.Origin.ReadBytesOn(AppBranch, OldTeam));
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_refused_write_while_folding_an_old_file_leaves_the_new_file_whole_and_fails_the_pass_as_local_storage()
    {
        var ct = TestContext.Current.CancellationToken;
        await SyncWorld.RunAsync(async world =>
        {
            var files = WriteRefusingFileSystem.OverRealFiles();
            var a = world.AddDevice("a", syncFiles: files);
            await a.ConnectAndSyncAsync(ct);
            Write(a, NewTeam, Ana(("title", "Lead")));
            Write(a, OldTeam, ContactFiles.Group(1000, ContactFiles.Person("1", "Ana", ("location", "Cluj")), ContactFiles.Person("2", "Bob")));
            var before = File.ReadAllBytes(FullPath(a, NewTeam));
            files.RefuseWritesTo(NewTeam);

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Equal(before, File.ReadAllBytes(FullPath(a, NewTeam)));
            Assert.Equal(SyncState.Error, status.State);
            Assert.Equal(SyncFailure.LocalStorage, status.Failure);
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }

    [Fact]
    public async Task A_commit_an_older_device_pushed_to_main_merges_into_memoria_todo_with_old_paths_mapped_and_a_warning_and_main_is_not_pushed_to()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a", logs);
            Write(a, NewTeam, Ana(("title", "Lead")));
            Assert.Null((await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct)).Failure);
            var olderDevice = world.Origin.CommitOnOldBranch(
                new Dictionary<string, string> { [OldTeam] = Ana(("title", "Dev"), ("location", "Cluj")) }, "Older device");
            var before = logs.Events.Count;

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            Assert.Equal(olderDevice, world.Origin.TipOf(OldBranch));
            Assert.Null(world.Origin.ReadBytesOn(AppBranch, OldTeam));
            var merged = ContactFiles.Read(world.Origin.ReadBytesOn(AppBranch, NewTeam)!).WithAlias("1");
            Assert.Equal("Lead", merged["title"]);
            Assert.Equal("Cluj", merged["location"]);
            Assert.NotEmpty(logs.After(before).At(LogEventLevel.Warning, OldBranch));
        }, path => OriginRepository.CreateWith(path, OldLayout(Ana(("title", "Dev")))));
    }

    [Fact]
    public async Task A_pass_logs_no_warning_when_the_old_branch_has_nothing_new()
    {
        var ct = TestContext.Current.CancellationToken;
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ConfiguredAsync(world, "a", logs);
            a.AddTask("Buy milk", "Two litres");
            var before = logs.Events.Count;

            var status = await a.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);

            Assert.Null(status.Failure);
            logs.After(before).AssertNoProblems();
        }, path => OriginRepository.CreateWith(path, NewLayout()));
    }
}
