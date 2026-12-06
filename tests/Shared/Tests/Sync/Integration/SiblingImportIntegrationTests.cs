using Memoria.ToDo.Shared.Contacts.Tests;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests.Integration;

/// <summary>
/// The desktop's import of the Obsidian branch's contact files into memoria-todo, against real git
/// (docs/architecture/sync.md, "`.autocomplete/` files cross between the two apps' branches"; the base rule is in
/// docs/architecture/multi-app-sync.md). The Obsidian plugin's side is played by commits made straight on the origin's
/// orphan memoria-obsidian branch.
/// </summary>
[Integration]
public sealed class SiblingImportIntegrationTests
{
    private const string AppBranch = OriginRepository.AppBranch;
    private const string Sibling = "memoria-obsidian";
    private const string Subject = "Import .autocomplete/ from memoria-obsidian";
    private const string Team = ".autocomplete/contacts/team.json";
    private const string Pronouns = ".autocomplete/dataTypes/pronouns.json";
    private const string Careers = ".autocomplete/dataTypes/careerPaths.json";
    private const string Templates = ".autocomplete/expandTemplates/x.json";
    private const string Note = "notes/vault.md";
    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(60);

    private static string Person(string alias, string name, params (string Key, string Value)[] fields) =>
        ContactFiles.Group(1000 + int.Parse(alias), ContactFiles.Person(alias, name, fields));

    private static string Ana(params (string Key, string Value)[] fields) => Person("1", "Ana", fields);

    // The data type files Contacts needs, which every contact folder here has, plus the given files.
    private static Dictionary<string, string> Files(params (string Path, string Text)[] files) =>
        new Dictionary<string, string>
        {
            [Pronouns] = ContactFiles.DataType("pronouns"),
            [Careers] = ContactFiles.DataType("careerPaths"),
        }.Concat(files.Select(file => KeyValuePair.Create(file.Path, file.Text))).ToDictionary();

    private static OriginRepository MainWith(string path, params (string Path, string Text)[] files) =>
        OriginRepository.CreateWith(path, Files(files));

    private static string Trailer(string branch, string sha) => $"Memoria-Synced-Peer: {branch} {sha}";

    private static IReadOnlyDictionary<string, string> AnaOn(SyncWorld world, string path = Team) =>
        ContactFiles.Read(world.Origin.ReadBytesOn(AppBranch, path)!).WithAlias("1");

    private static IReadOnlyDictionary<string, string> AnaOnDisk(Device device, string path = Team) =>
        ContactFiles.Read(System.Text.Encoding.UTF8.GetBytes(device.ReadFile(path)!)).WithAlias("1");

    private static int ImportCommits(SyncWorld world) =>
        world.Origin.MessagesOn(AppBranch).Count(message => message.StartsWith(Subject, StringComparison.Ordinal));

    private static string TipMessage(SyncWorld world) => world.Origin.TipMessageOf(AppBranch)!.TrimEnd('\n');

    private static async Task<ISyncStatus> PassAsync(Device device)
    {
        var ct = TestContext.Current.CancellationToken;
        var status = await device.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);
        Assert.Null(status.Failure);
        return status;
    }

    // A pass that skips a file it can't read still completes, and its status names InvalidFile (docs/architecture/sync.md, Failure modes).
    private static async Task<ISyncStatus> PassThatSkipsAFileAsync(Device device)
    {
        var ct = TestContext.Current.CancellationToken;
        var status = await device.Sync.SyncNowAsync(ct).WaitAsync(Bound, ct);
        Assert.Equal(SyncFailure.InvalidFile, status.Failure);
        return status;
    }

    private static Device DesktopAt(SyncWorld world, string name, InMemoryLogSink? logs = null) =>
        world.AddDevice(name, syncLogger: logs?.CreateLogger(), importsSiblingBranch: true);

    // A desktop that cloned the origin and ran the passes that import the sibling's first commit.
    private static async Task<Device> ImportedAsync(SyncWorld world, string name, InMemoryLogSink? logs = null)
    {
        var device = DesktopAt(world, name, logs);
        await device.ConnectAsync(TestContext.Current.CancellationToken);
        await PassAsync(device);
        return device;
    }

    [Fact]
    public async Task A_pass_on_an_origin_without_memoria_obsidian_imports_nothing_and_commits_nothing()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = DesktopAt(world, "laptop");
            await a.ConnectAsync(TestContext.Current.CancellationToken);
            a.AddTask("Buy milk", "Two litres");

            await PassAsync(a);

            Assert.Equal(0, ImportCommits(world));
            Assert.DoesNotContain(Sibling, world.Origin.BranchNames);
            Assert.DoesNotContain(Sibling, a.FetchedRemoteBranches());
        }, path => MainWith(path, (Team, Ana(("title", "Dev")))));
    }

    [Fact]
    public async Task The_first_import_merges_the_siblings_contact_files_with_no_base_commits_with_a_trailer_and_pushes_once()
    {
        var logs = new InMemoryLogSink();
        await SyncWorld.RunAsync(async world =>
        {
            var o1 = world.Origin.TipOf(Sibling)!;
            var a = DesktopAt(world, "laptop", logs);
            await a.ConnectAsync(TestContext.Current.CancellationToken);
            var task = a.AddTask("Buy milk", "Two litres");

            await PassAsync(a);

            Assert.Equal($"{Subject}\n\n{Trailer(Sibling, o1)}", TipMessage(world));
            Assert.Equal("laptop", world.Origin.MainTipCommit!.Value.AuthorName);
            Assert.Equal(1, ImportCommits(world));
            var ana = AnaOn(world);
            Assert.Equal("Lead", ana["title"]);
            Assert.Equal("Cluj", ana["location"]);
            Assert.Equal("Bob", ContactFiles.Read(world.Origin.ReadBytesOn(AppBranch, ".autocomplete/contacts/sibling.json")!).WithAlias("2")["fullName"]);
            Assert.Equal("Lead", AnaOnDisk(a)["title"]);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, $"tasks/{task.Id}.json"));
            Assert.NotEmpty(logs.Events.At(LogEventLevel.Information, o1));
            Assert.Equal(o1, world.Origin.TipOf(Sibling));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files(
                (Team, Ana(("title", "Lead"), ("location", "Cluj"))),
                (".autocomplete/contacts/sibling.json", Person("2", "Bob")),
                (Templates, "{}"),
                (Note, "vault note")), "Plugin edit");
            return origin;
        });
    }

    [Fact]
    public async Task Files_contacts_does_not_hold_never_reach_memoria_todo_and_the_origin_branch_of_the_sibling_is_never_pushed_to()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var before = world.Origin.TipOf(Sibling);
            var a = DesktopAt(world, "laptop");
            await a.ConnectAsync(TestContext.Current.CancellationToken);

            await PassAsync(a);

            Assert.Equal(1, ImportCommits(world));
            Assert.Null(world.Origin.ReadOn(AppBranch, Note));
            Assert.Null(world.Origin.ReadOn(AppBranch, Templates));
            Assert.Null(world.Origin.ReadOn(AppBranch, "tasks/from-vault.json"));
            Assert.Null(a.ReadFile(Note));
            Assert.Null(a.ReadFile(Templates));
            Assert.Equal(before, world.Origin.TipOf(Sibling));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead"))), (Templates, "{}"), (Note, "vault note"), ("tasks/from-vault.json", "{}")), "Plugin edit");
            return origin;
        });
    }

    [Fact]
    public async Task A_second_pass_with_nothing_new_on_the_sibling_makes_no_commit()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ImportedAsync(world, "laptop");
            var tip = world.Origin.TipOf(AppBranch);

            await PassAsync(a);

            Assert.Equal(tip, world.Origin.TipOf(AppBranch));
            Assert.Equal(1, ImportCommits(world));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin edit");
            return origin;
        });
    }

    [Fact]
    public async Task The_sibling_wins_a_field_both_sides_changed_since_the_base_while_other_edits_of_each_side_are_kept()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ImportedAsync(world, "laptop");
            a.WriteFile(Team, Ana(("title", "Lead"), ("location", "Cluj"), ("phone", "1")));
            world.Origin.CommitOn(Sibling, Files((Team, Ana(("title", "Chief"), ("location", "Cluj")))), "Plugin edit");

            await PassAsync(a);

            var ana = AnaOn(world);
            Assert.Equal("Chief", ana["title"]);
            Assert.Equal("1", ana["phone"]);
            Assert.Equal("Cluj", ana["location"]);
            Assert.Equal("Chief", AnaOnDisk(a)["title"]);
            Assert.Equal(2, ImportCommits(world));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"), ("location", "Cluj"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Dev"), ("location", "Cluj")))), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task A_refused_write_while_importing_leaves_the_contact_file_whole_and_fails_the_pass_as_local_storage()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var files = WriteRefusingFileSystem.OverRealFiles();
            var a = world.AddDevice("laptop", importsSiblingBranch: true, syncFiles: files);
            await a.ConnectAsync(TestContext.Current.CancellationToken);
            await PassAsync(a);
            var local = Ana(("title", "Lead"), ("location", "Cluj"), ("phone", "1"));
            a.WriteFile(Team, local);
            world.Origin.CommitOn(Sibling, Files((Team, Ana(("title", "Chief"), ("location", "Cluj")))), "Plugin edit");
            files.RefuseWritesTo(Team);

            var status = await a.Sync.SyncNowAsync(TestContext.Current.CancellationToken).WaitAsync(Bound, TestContext.Current.CancellationToken);

            Assert.Equal(local, a.ReadFile(Team));
            Assert.Equal(SyncState.Error, status.State);
            Assert.Equal(SyncFailure.LocalStorage, status.Failure);
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"), ("location", "Cluj"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Dev"), ("location", "Cluj")))), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task A_deletion_on_either_side_since_the_base_propagates()
    {
        const string goneBySibling = ".autocomplete/contacts/gone-by-sibling.json";
        const string goneByDevice = ".autocomplete/contacts/gone-by-device.json";
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ImportedAsync(world, "laptop");
            a.DeleteFile(goneByDevice);
            world.Origin.RemoveOn(Sibling, goneBySibling, "Plugin deletes a contact file");

            await PassAsync(a);

            Assert.Null(world.Origin.ReadOn(AppBranch, goneBySibling));
            Assert.Null(world.Origin.ReadOn(AppBranch, goneByDevice));
            Assert.Null(a.ReadFile(goneBySibling));
            Assert.Null(a.ReadFile(goneByDevice));
            Assert.NotNull(world.Origin.ReadOn(AppBranch, Team));
        }, path =>
        {
            var contacts = new[] { (Team, Ana()), (goneBySibling, Person("2", "Bob")), (goneByDevice, Person("3", "Cara")) };
            var origin = MainWith(path, contacts);
            origin.CommitOn(Sibling, Files(contacts), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task An_addition_on_either_side_since_the_base_is_kept()
    {
        const string addedBySibling = ".autocomplete/contacts/added-by-sibling.json";
        const string addedByDevice = ".autocomplete/contacts/added-by-device.json";
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ImportedAsync(world, "laptop");
            a.WriteFile(addedByDevice, Person("4", "Dan"));
            world.Origin.CommitOn(Sibling, Files((addedBySibling, Person("5", "Eve"))), "Plugin adds a contact file");

            await PassAsync(a);

            Assert.NotNull(world.Origin.ReadOn(AppBranch, addedBySibling));
            Assert.NotNull(world.Origin.ReadOn(AppBranch, addedByDevice));
            Assert.NotNull(a.ReadFile(addedBySibling));
            Assert.NotNull(a.ReadFile(addedByDevice));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana()));
            origin.CommitOn(Sibling, Files((Team, Ana())), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task An_import_commits_even_when_the_merge_changes_no_file_so_the_trailer_moves_forward()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ImportedAsync(world, "laptop");
            world.Origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin edits the title");
            await PassAsync(a);
            // The plugin now writes exactly the bytes Contacts wrote for the merged file, so the next import has nothing to change.
            var written = System.Text.Encoding.UTF8.GetString(world.Origin.ReadBytesOn(AppBranch, Team)!);
            var o2 = world.Origin.CommitOn(Sibling, Files((Team, written)), "Plugin writes the merged bytes");

            await PassAsync(a);

            Assert.Equal($"{Subject}\n\n{Trailer(Sibling, o2)}", TipMessage(world));
            Assert.Equal(3, ImportCommits(world));
            Assert.True(world.Origin.TipChangesNoFile(AppBranch));
            Assert.Equal("Lead", AnaOn(world)["title"]);
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Dev")))), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task The_trailer_is_found_through_a_second_parent_when_another_device_imported_and_this_one_merged_that_import()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var device1 = await ImportedAsync(world, "device1");
            var device2 = DesktopAt(world, "device2");
            await device2.ConnectAndSyncAsync(TestContext.Current.CancellationToken);
            world.Origin.CommitOn(Sibling, Files((Team, Ana(("phone", "7")))), "Plugin sets the phone number to 7");
            await PassAsync(device1);
            device2.AddTask("Local work", "Makes the merge of device 1's import a two-parent merge");
            await PassAsync(device2);
            Assert.Equal("7", AnaOnDisk(device2)["phone"]);
            device2.WriteFile(Team, Ana(("phone", "8")));
            world.Origin.CommitOn(Sibling, Files((".autocomplete/contacts/cara.json", Person("3", "Cara"))), "Plugin adds a contact file");

            await PassAsync(device2);

            Assert.Equal("8", AnaOn(world)["phone"]);
            Assert.Equal("8", AnaOnDisk(device2)["phone"]);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, ".autocomplete/contacts/cara.json"));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("phone", "6"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("phone", "6")))), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task The_base_is_the_tree_of_the_commit_the_trailer_names_not_of_the_commit_carrying_it()
    {
        const string zoe = ".autocomplete/contacts/zoe.json";
        await SyncWorld.RunAsync(async world =>
        {
            var a = DesktopAt(world, "laptop");
            await a.ConnectAsync(TestContext.Current.CancellationToken);
            a.WriteFile(zoe, Person("9", "Zoe"));
            await PassAsync(a);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, zoe));
            world.Origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin edit");

            await PassAsync(a);

            Assert.NotNull(world.Origin.ReadOn(AppBranch, zoe));
            Assert.NotNull(a.ReadFile(zoe));
            Assert.Equal("Lead", AnaOn(world)["title"]);
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Dev")))), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task When_the_siblings_trailer_names_the_commit_carrying_this_branchs_trailer_that_commits_files_are_the_base()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = await ImportedAsync(world, "laptop");
            a.WriteFile(Team, Ana(("level", "3")));
            world.Origin.CommitOn(Sibling, Files((".autocomplete/contacts/bob.json", Person("2", "Bob"))), "Plugin adds a contact file");
            await PassAsync(a);
            var a1 = world.Origin.TipOf(AppBranch)!;
            Assert.StartsWith(Subject, TipMessage(world), StringComparison.Ordinal);
            world.Origin.CommitOn(
                Sibling,
                Files((Team, Ana(("level", "3"))), (".autocomplete/contacts/cara.json", Person("3", "Cara"))),
                $"Import .autocomplete/ from memoria-todo\n\n{Trailer(AppBranch, a1)}");
            a.WriteFile(Team, Ana(("level", "4")));

            await PassAsync(a);

            Assert.Equal("4", AnaOn(world)["level"]);
            Assert.Equal("4", AnaOnDisk(a)["level"]);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, ".autocomplete/contacts/cara.json"));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("level", "1"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("level", "1")))), "Plugin start");
            return origin;
        });
    }

    [Fact]
    public async Task When_two_desktops_imported_the_same_sibling_commit_the_siblings_trailer_naming_either_import_makes_that_commits_files_the_base()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var o1 = world.Origin.TipOf(Sibling)!;
            var device = DesktopAt(world, "laptop");
            await device.ConnectAsync(TestContext.Current.CancellationToken);
            device.WriteFile(Team, Ana(("title", "Dev"), ("level", "3")));
            await PassAsync(device);
            var ownImport = world.Origin.TipOf(AppBranch)!;
            Assert.Equal($"{Subject}\n\n{Trailer(Sibling, o1)}", TipMessage(world));
            Assert.Equal("3", AnaOn(world)["level"]);
            // Another desktop imported the same commit o1 without having seen this one's import; its push replaced the origin's tip.
            world.Origin.CommitOn("other-desktop", Files((Team, Ana(("title", "Lead")))), $"{Subject}\n\n{Trailer(Sibling, o1)}", fromBranch: OriginRepository.OldBranch);
            world.Origin.PointAtTipOf(AppBranch, "other-desktop");
            // The walk meets the merged-in import first, so the sibling's trailer must name this device's own import to defeat a walk that keeps only that one.
            world.Origin.CommitOn(
                Sibling,
                Files((Team, Ana(("title", "Lead"), ("level", "3")))),
                $"Import .autocomplete/ from memoria-todo\n\n{Trailer(AppBranch, ownImport)}");
            device.WriteFile(Team, Ana(("title", "Lead"), ("level", "4")));

            await PassAsync(device);

            Assert.Equal("4", AnaOn(world)["level"]);
            Assert.Equal("4", AnaOnDisk(device)["level"]);
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin edit");
            return origin;
        });
    }

    [Fact]
    public async Task An_unreadable_contact_file_on_the_sibling_stops_the_import_with_no_commit_lists_the_file_still_pushes_and_the_next_pass_tries_again()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = DesktopAt(world, "laptop");
            await a.ConnectAsync(TestContext.Current.CancellationToken);
            var task = a.AddTask("Buy milk", "Two litres");

            var status = await PassThatSkipsAFileAsync(a);

            Assert.Equal(0, ImportCommits(world));
            Assert.Contains(status.SkippedFiles, file => file.RelativePath == Team);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, $"tasks/{task.Id}.json"));
            Assert.Equal("Dev", AnaOn(world)["title"]);

            var o2 = world.Origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin repairs the file");
            await PassAsync(a);

            Assert.Equal($"{Subject}\n\n{Trailer(Sibling, o2)}", TipMessage(world));
            Assert.Equal("Lead", AnaOn(world)["title"]);
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, "this is not a contact file")), "Plugin breaks the file");
            return origin;
        });
    }

    [Fact]
    public async Task An_unreadable_contact_file_on_this_branch_stops_the_import_with_no_commit_and_lists_the_file()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var a = DesktopAt(world, "laptop");
            await a.ConnectAsync(TestContext.Current.CancellationToken);
            a.WriteFile(Team, "this is not a contact file");
            var task = a.AddTask("Buy milk", "Two litres");

            var status = await PassThatSkipsAFileAsync(a);

            Assert.Equal(0, ImportCommits(world));
            Assert.Contains(status.SkippedFiles, file => file.RelativePath == Team);
            Assert.NotNull(world.Origin.ReadOn(AppBranch, $"tasks/{task.Id}.json"));
            Assert.Equal("this is not a contact file", a.ReadFile(Team));
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin edit");
            return origin;
        });
    }

    [Fact]
    public async Task A_device_that_does_not_import_the_sibling_never_fetches_it_and_never_imports()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var phone = world.AddDevice("phone", importsSiblingBranch: false);
            await phone.ConnectAndSyncAsync(TestContext.Current.CancellationToken);
            phone.AddTask("Buy milk", "Two litres");

            await PassAsync(phone);

            Assert.DoesNotContain(Sibling, phone.FetchedRemoteBranches());
            Assert.Equal(0, ImportCommits(world));
            Assert.Equal("Dev", AnaOn(world)["title"]);
            Assert.Equal("Dev", AnaOnDisk(phone)["title"]);
        }, path =>
        {
            var origin = MainWith(path, (Team, Ana(("title", "Dev"))));
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead")))), "Plugin edit");
            return origin;
        });
    }

    [Fact]
    public async Task A_new_desktop_clone_of_a_remote_with_only_memoria_obsidian_starts_with_its_contact_files_and_the_first_pass_commits_them_with_the_trailer()
    {
        await SyncWorld.RunAsync(async world =>
        {
            var o1 = world.Origin.TipOf(Sibling)!;
            var a = DesktopAt(world, "laptop");
            string? seenTeam = null;
            string? seenPronouns = null;
            string? seenNote = null;
            string? seenTemplates = null;

            await a.ConnectAsync(TestContext.Current.CancellationToken, (_, _) =>
            {
                seenTeam = a.ReadFile(Team);
                seenPronouns = a.ReadFile(Pronouns);
                seenNote = a.ReadFile(Note);
                seenTemplates = a.ReadFile(Templates);
                return Task.CompletedTask;
            });

            Assert.Equal("Lead", ContactFiles.Read(System.Text.Encoding.UTF8.GetBytes(seenTeam!)).WithAlias("1")["title"]);
            Assert.NotNull(seenPronouns);
            Assert.Null(seenNote);
            Assert.Null(seenTemplates);

            await PassAsync(a);

            Assert.Equal($"{Subject}\n\n{Trailer(Sibling, o1)}", TipMessage(world));
            Assert.Equal("Lead", AnaOn(world)["title"]);
            Assert.Null(world.Origin.ReadOn(AppBranch, Note));
            Assert.Equal(o1, world.Origin.TipOf(Sibling));
        }, path =>
        {
            var origin = OriginRepository.CreateUnborn(path);
            origin.CommitOn(Sibling, Files((Team, Ana(("title", "Lead"))), (Templates, "{}"), (Note, "vault note")), "Plugin edit");
            return origin;
        });
    }
}
