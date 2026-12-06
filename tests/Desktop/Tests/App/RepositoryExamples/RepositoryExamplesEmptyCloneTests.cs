using System.Text;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;
using static Memoria.ToDo.Desktop.App.Tests.ExamplesRig;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// A new clone gets the examples only when it has none of the app's data. The trees are Tasks' tasks and images folders, Contacts' folder,
/// and tags.json; a README, a license, .gitignore, and settings.json don't count. The clone is a made-up folder on an in-memory disk.
/// </summary>
[Unit]
public sealed class RepositoryExamplesEmptyCloneTests
{
    [Fact]
    public async Task A_clone_with_no_files_gets_every_example_with_the_bundles_content_and_returns_true()
    {
        var rig = new ExamplesRig();

        Assert.True(await rig.AddAsync(TestContext.Current.CancellationToken));

        var expected = rig.Bundle.ToDictionary(file => file.Key, file => Convert.ToBase64String(file.Value));
        Assert.Equal(expected, rig.State());
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData(".gitignore")]
    [InlineData("LICENSE")]
    [InlineData("LICENSE.txt")]
    [InlineData("settings.json")]
    public async Task A_clone_with_only_a_readme_gitignore_license_or_settings_gets_the_examples_and_keeps_that_file_as_it_was(string existing)
    {
        var rig = new ExamplesRig();
        rig.Put(existing, "not valid settings, and not ours to repair");

        Assert.True(await rig.AddAsync(TestContext.Current.CancellationToken));

        var state = rig.State();
        Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes("not valid settings, and not ours to repair")), state[existing]);
        Assert.All(rig.Bundle.Keys, path => Assert.Contains(path, state.Keys));
        Assert.Equal(rig.Bundle.Count + 1, state.Count);
    }

    [Theory]
    [InlineData("tasks/b8c2e3f4a5d64718a9b0c1d2e3f40516.json")]
    [InlineData("tasks/empty.json")]
    [InlineData("tasks/malformed.json")]
    [InlineData("tasks/notes.txt")]
    [InlineData("images/b8c2e3f4a5d64718a9b0c1d2e3f40516/picture.png")]
    [InlineData("images/not-an-image.txt")]
    [InlineData(".autocomplete/contacts/team.json")]
    [InlineData(".autocomplete/contacts/unknown.txt")]
    [InlineData(".autocomplete/dataTypes/pronouns.json")]
    [InlineData(".autocomplete/expandTemplates/snippet.json")]
    [InlineData("tags.json")]
    public async Task Any_file_in_the_task_image_or_contact_tree_or_tags_json_even_a_malformed_or_unsupported_one_blocks_the_examples_and_nothing_is_written(string existing)
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        rig.Put(existing, "");
        var before = rig.State();

        Assert.False(await rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Equal(before, rig.State());
    }

    [Fact]
    public async Task A_clone_that_isnt_empty_logs_nothing_at_information_or_above()
    {
        var rig = new ExamplesRig();
        rig.Put("tasks/x.txt");

        await rig.AddAsync(TestContext.Current.CancellationToken);

        rig.Logs.Events.AssertNothingAtInformationOrAbove();
    }

    [Fact]
    public async Task Examples_are_added_even_when_a_file_in_another_folder_exists()
    {
        var rig = new ExamplesRig();
        rig.Put("notes/todo.txt");

        Assert.True(await rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Contains("notes/todo.txt", rig.State().Keys);
        Assert.Contains("tags.json", rig.State().Keys);
    }

    [Theory]
    [InlineData("relative\\folder")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_folder_that_is_not_a_full_path_is_refused_before_anything_is_written(string folder)
    {
        var rig = new ExamplesRig();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => rig.Writer.AddIfEmptyAsync(folder, TestContext.Current.CancellationToken));

        Assert.Empty(rig.Disk.AllFilesUnder(Folder));
        Assert.Empty(rig.Disk.AllFilesUnder(Path.GetFullPath("relative")));
        Assert.Empty(rig.Disk.AllFilesUnder(Path.GetFullPath("."))); // A relative folder would land under the working folder.
    }

    [Fact]
    public async Task A_missing_folder_argument_is_refused()
    {
        var rig = new ExamplesRig();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => rig.Writer.AddIfEmptyAsync(null!, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("../outside.json")]
    [InlineData("tasks/../../outside.json")]
    public async Task A_bundle_with_a_path_that_leaves_the_clone_is_refused_before_anything_is_written(string badPath)
    {
        var bundle = new Dictionary<string, byte[]>(SmallBundle()) { [badPath] = [1] };
        var rig = new ExamplesRig(bundle);

        var failure = await Record.ExceptionAsync(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.NotNull(failure);
        Assert.Empty(rig.Disk.AllFilesUnder(Folder));
        Assert.Empty(rig.Disk.AllFilesUnder(@"C:\Clones"));
        Assert.DoesNotContain(rig.Logs.Events, entry => entry.Level == LogEventLevel.Information);
    }
}
