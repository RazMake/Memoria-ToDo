using System.Text;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;
using static Memoria.ToDo.Desktop.App.Tests.ExamplesRig;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// How the examples are written: never over a file that exists, undone when a write fails or is cancelled, with a log entry when they're added.
/// The clone is a made-up folder on an in-memory disk, and the bundle is a small made-up one.
/// </summary>
[Unit]
public sealed class RepositoryExamplesWriteTests
{
    private const string AnotherWritersFile = ".autocomplete/contacts/me.json";

    [Fact]
    public async Task A_file_that_appears_where_an_example_goes_after_the_empty_check_fails_the_attempt_and_is_not_replaced()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 1)
                rig.Put(AnotherWritersFile, "another writer's file");
        };

        await Assert.ThrowsAnyAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        var state = rig.State();
        Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes("another writer's file")), state[AnotherWritersFile]);
    }

    [Fact]
    public async Task A_failed_attempt_leaves_only_the_files_that_were_there_before_and_the_ones_another_writer_made()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 1)
                rig.Put(AnotherWritersFile, "another writer's file");
        };

        await Assert.ThrowsAnyAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Equal([AnotherWritersFile, "README.md"], rig.State().Keys);
    }

    [Fact]
    public async Task Cancellation_before_writing_writes_nothing()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        var before = rig.State();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rig.AddAsync(cancelled.Token));

        Assert.Equal(before, rig.State());
        rig.Logs.Events.AssertNothingAtInformationOrAbove();
    }

    [Fact]
    public async Task Cancellation_while_writing_removes_what_the_attempt_wrote_and_throws_the_cancellation()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        var before = rig.State();
        using var cancelling = new CancellationTokenSource();
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 3)
                cancelling.Cancel();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rig.AddAsync(cancelling.Token));

        Assert.Equal(before, rig.State());
    }

    [Fact]
    public async Task A_write_that_fails_part_way_removes_the_files_the_attempt_made_and_throws_that_failure()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        var before = rig.State();
        var failure = new IOException("The disk is full.");
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 3)
                throw failure;
        };

        var thrown = await Assert.ThrowsAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
        Assert.Equal(before, rig.State());
        rig.Logs.Events.AssertNothingAtInformationOrAbove();
    }

    [Fact]
    public async Task A_failed_attempt_keeps_a_file_another_writer_made_in_the_meantime_and_every_pre_existing_file()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        rig.Put("settings.json", "mine");
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 2)
                rig.Put(".autocomplete/contacts/other-group.json", "another writer's group");
            if (count == 3)
                throw new IOException("The disk is full.");
        };

        await Assert.ThrowsAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Equal([".autocomplete/contacts/other-group.json", "README.md", "settings.json"], rig.State().Keys);
    }

    [Fact]
    public async Task When_cleanup_also_fails_both_failures_are_thrown_together_naming_the_files_left_behind()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        var writeFailure = new IOException("The disk is full.");
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 3)
                throw writeFailure;
        };
        rig.Files.DeleteFailure = path => path.EndsWith("README.md", StringComparison.Ordinal) ? null : new IOException("Delete refused.");

        var thrown = await Assert.ThrowsAsync<AggregateException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        var left = rig.State().Keys.Where(path => path != "README.md").ToList();
        Assert.NotEmpty(left);
        Assert.Same(writeFailure, thrown.InnerExceptions[0]);
        Assert.Contains(thrown.InnerExceptions.Skip(1), inner => inner.Message.Contains("Delete refused.", StringComparison.Ordinal) || inner.InnerException?.Message == "Delete refused.");
        var everything = string.Join('\n', thrown.InnerExceptions.Select(inner => inner.ToString()));
        Assert.All(left, path => Assert.Contains(PathOf(path), everything, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Cleanup_never_deletes_a_file_that_was_there_before()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        rig.Put("LICENSE");
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 2)
                throw new IOException("The disk is full.");
        };
        var deleted = new List<string>();
        rig.Files.DeleteFailure = path =>
        {
            deleted.Add(path);
            return null;
        };

        await Assert.ThrowsAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.DoesNotContain(deleted, path => path.EndsWith("README.md", StringComparison.Ordinal) || path.EndsWith("LICENSE", StringComparison.Ordinal));
        Assert.Contains("README.md", rig.State().Keys);
        Assert.Contains("LICENSE", rig.State().Keys);
    }

    [Fact]
    public async Task Cancellation_during_the_last_examples_write_still_cancels_and_removes_every_example()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        var before = rig.State();
        using var cancelling = new CancellationTokenSource();
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == rig.Bundle.Count)
                cancelling.Cancel();
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => rig.AddAsync(cancelling.Token));

        Assert.Equal(before, rig.State());
    }

    [Fact]
    public async Task Cleanup_leaves_an_example_someone_replaced_with_other_content_and_removes_the_rest_and_throws_the_original_failure()
    {
        var rig = new ExamplesRig();
        rig.Put("README.md");
        var failure = new IOException("The disk is full.");
        string? replaced = null;
        rig.Files.OnWrite = (count, _) =>
        {
            if (count != 3)
                return;
            replaced = rig.State().Keys.First(path => rig.Bundle.ContainsKey(path));
            rig.Put(replaced, "someone else's edit");
            throw failure;
        };

        var thrown = await Assert.ThrowsAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Same(failure, thrown);
        Assert.Equal(2, rig.State().Count);
        Assert.Contains("README.md", rig.State().Keys);
        Assert.Equal(Convert.ToBase64String(Encoding.UTF8.GetBytes("someone else's edit")), rig.State()[replaced!]);
    }

    [Fact]
    public async Task Adding_examples_logs_one_information_entry_naming_the_folder_and_the_number_of_files()
    {
        var rig = new ExamplesRig();

        await rig.AddAsync(TestContext.Current.CancellationToken);

        rig.Logs.Events.SingleAt(LogEventLevel.Information, Folder, rig.Bundle.Count.ToString());
        rig.Logs.Events.AssertNoProblems();
    }

    [Fact]
    public async Task A_failed_attempt_logs_nothing_at_information()
    {
        var rig = new ExamplesRig();
        rig.Files.OnWrite = (count, _) =>
        {
            if (count == 2)
                throw new IOException("The disk is full.");
        };

        await Assert.ThrowsAsync<IOException>(() => rig.AddAsync(TestContext.Current.CancellationToken));

        Assert.Empty(rig.Logs.Events.At(LogEventLevel.Information, Folder));
    }
}
