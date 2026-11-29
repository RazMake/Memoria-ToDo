using System.Text.RegularExpressions;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Desktop.App.Tests.ExamplesRig;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The bundled examples as the app reads them: the real Tasks and Contacts stores, over the in-memory disk the writer filled, load every
/// file, and every link in them finds what it names. Unit tests, because both stores take the file system interface.
/// </summary>
[Unit]
public sealed partial class RepositoryExamplesLoadTests
{
    private sealed class Loaded
    {
        public required ExamplesRig Rig { get; init; }
        public required SyncedRepository Repository { get; init; }
        public required ITaskStore Tasks { get; init; }
        public required IContactStore Contacts { get; init; }
    }

    private static async Task<Loaded> LoadAsync()
    {
        var rig = new ExamplesRig(ExampleBundle.Read());
        Assert.True(await rig.AddAsync(TestContext.Current.CancellationToken));
        var repository = new SyncedRepository(Serilog.Core.Logger.None);
        var tasks = TestTaskStore.Create(rig.Disk, new FakeImageEncoder(), new FakeTimeProvider(), @"C:\Device", repository);
        var contacts = TestContactStore.Create(rig.Disk, repository);
        repository.Select(Folder);
        return new Loaded { Rig = rig, Repository = repository, Tasks = tasks, Contacts = contacts };
    }

    [Fact]
    public async Task Every_example_loads_through_the_real_stores_and_none_is_skipped()
    {
        var loaded = await LoadAsync();

        Assert.Empty(loaded.Repository.SkippedFiles.Select(file => $"{file.RelativePath}: {file.Reason}"));
        Assert.Empty(loaded.Contacts.Contacts.SkippedFiles.Select(file => $"{file.RelativePath}: {file.Reason}"));
        loaded.Tasks.RequireReadableSettings();
        Assert.NotEmpty(loaded.Tasks.All);
        Assert.NotEmpty(loaded.Contacts.Contacts.Groups);
        Assert.NotNull(loaded.Contacts.Contacts.Me);
        Assert.All(loaded.Contacts.Contacts.DataTypes, type => Assert.True(type.Loaded, $"{type.RelativePath} didn't load."));
    }

    [Fact]
    public async Task The_example_set_shows_contacts_in_a_team_and_the_own_contact()
    {
        var loaded = await LoadAsync();

        Assert.Contains(loaded.Contacts.Contacts.Groups, group => group.IsTeam && group.Members.Count > 1);
        Assert.NotEmpty(loaded.Contacts.Contacts.MentionTemplates);
    }

    [Fact]
    public async Task Every_mention_in_the_examples_finds_its_contact()
    {
        var loaded = await LoadAsync();
        var mentions = Addresses(loaded).Where(address => address.StartsWith("contact:", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(mentions);
        Assert.All(mentions, address => Assert.NotNull(loaded.Contacts.Contacts.ContactOf(address)));
    }

    [Fact]
    public async Task Every_task_link_in_the_examples_finds_its_task()
    {
        var loaded = await LoadAsync();
        var links = Addresses(loaded).Where(address => address.StartsWith("task:", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(links);
        Assert.All(links, address =>
        {
            var id = loaded.Tasks.TaskIdIn(address);
            Assert.NotNull(id);
            Assert.Contains(loaded.Tasks.All, task => task.Id == id);
        });
    }

    [Fact]
    public async Task Every_image_link_in_the_examples_finds_its_image_file_in_the_clone()
    {
        var loaded = await LoadAsync();
        var images = Addresses(loaded).Where(address => address.StartsWith("images/", StringComparison.Ordinal)).ToList();

        Assert.NotEmpty(images);
        Assert.All(images, address => Assert.True(loaded.Rig.Disk.FileExists(PathOf(address)), $"{address} isn't in the clone."));
    }

    [Fact]
    public async Task Every_example_task_is_open_titled_Example_and_grouped_under_the_example_tag()
    {
        var loaded = await LoadAsync();

        Assert.NotEmpty(loaded.Tasks.All);
        Assert.All(loaded.Tasks.All, task =>
        {
            Assert.StartsWith("Example:", task.Title, StringComparison.Ordinal);
            Assert.Equal("example", task.GroupTag);
            Assert.Null(task.Resolved);
        });
    }

    // The address of every Markdown link, image, or mention in a task's title and description.
    private static IEnumerable<string> Addresses(Loaded loaded) =>
        loaded.Tasks.All
            .SelectMany(task => new[] { task.Title, task.Description })
            .SelectMany(text => MarkdownAddress().Matches(text).Select(match => match.Groups["address"].Value));

    [GeneratedRegex(@"\]\((?<address>[^)\s]+)(?:\s+""[^""]*"")?\)")]
    private static partial Regex MarkdownAddress();
}
