using System.IO;
using System.Text;
using System.Text.Json.Nodes;
using Memoria.ToDo.Desktop.Configure;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>This app's part of repositories.json, the list of clones both apps share.</summary>
[Unit]
public sealed class RepositoriesFileTests
{
    private const string Path = @"C:\Repositories tests\Memoria\repositories.json";
    private const string Url = "git@github.com:user/memoria.git";
    private const string Clone = @"C:\Users\me\Memoria-ToDo";

    private readonly FakeFileSystem inner = new();
    private readonly InMemoryLogSink log = new();
    private int writes;

    [Fact]
    public void Creates_the_file_with_one_entry_when_it_is_missing()
    {
        Record(Clone, Url);

        var root = Read();
        Assert.Equal(1, (int)root["version"]!);
        var entry = Assert.Single(root["repositories"]!.AsArray());
        Assert.Equal(Url, (string)entry!["remoteUrl"]!);
        Assert.Equal(Clone, (string)entry["apps"]!["memoria-todo"]!["localPath"]!);
        log.Events.SingleAt(LogEventLevel.Information, Url);
    }

    [Fact]
    public void Adds_this_app_to_the_entry_with_the_same_address_and_keeps_the_other_apps_part()
    {
        Put("""
            {"version":1,"repositories":[{"remoteUrl":"git@github.com:user/memoria.git",
              "apps":{"memoria-obsidian":{"vaults":[{"vaultPath":"C:\\Vault"}]}}}]}
            """);

        Record(Clone, Url);

        var entry = Assert.Single(Read()["repositories"]!.AsArray());
        Assert.Equal(Clone, (string)entry!["apps"]!["memoria-todo"]!["localPath"]!);
        Assert.Equal(@"C:\Vault", (string)entry["apps"]!["memoria-obsidian"]!["vaults"]![0]!["vaultPath"]!);
    }

    [Fact]
    public void Changes_the_path_of_an_entry_this_app_already_has()
    {
        Record(@"C:\Old clone", Url);

        Record(Clone, Url);

        var entry = Assert.Single(Read()["repositories"]!.AsArray());
        Assert.Equal(Clone, (string)entry!["apps"]!["memoria-todo"]!["localPath"]!);
    }

    [Fact]
    public void Matches_an_address_exactly_so_a_different_spelling_is_another_repository()
    {
        const string Other = "git@github.com:User/Memoria.git";
        Put("""{"version":1,"repositories":[{"remoteUrl":"git@github.com:User/Memoria.git","apps":{"memoria-obsidian":{"vaults":[]}}}]}""");

        Record(Clone, Url);

        var entries = Read()["repositories"]!.AsArray();
        Assert.Equal(2, entries.Count);
        var existing = entries.Single(e => (string)e!["remoteUrl"]! == Other)!;
        Assert.Null(existing["apps"]!["memoria-todo"]);
        var added = entries.Single(e => (string)e!["remoteUrl"]! == Url)!;
        Assert.Equal(Clone, (string)added["apps"]!["memoria-todo"]!["localPath"]!);
    }

    [Fact]
    public void Removes_this_app_from_every_other_entry_and_keeps_an_entry_that_still_has_another_app()
    {
        Put("""
            {"version":1,"repositories":[
              {"remoteUrl":"git@host:a/shared.git","apps":{"memoria-todo":{"localPath":"C:\\A"},"memoria-obsidian":{"vaults":[]}}},
              {"remoteUrl":"git@host:b/b.git","apps":{"memoria-todo":{"localPath":"C:\\B"}}}]}
            """);

        Record(Clone, Url);

        var entries = Read()["repositories"]!.AsArray();
        Assert.Equal([Url, "git@host:a/shared.git"], entries.Select(e => (string)e!["remoteUrl"]!).Order(StringComparer.Ordinal).ToArray());
        var kept = entries.Single(e => (string)e!["remoteUrl"]! == "git@host:a/shared.git")!;
        Assert.Null(kept["apps"]!["memoria-todo"]);
        Assert.NotNull(kept["apps"]!["memoria-obsidian"]);
    }

    [Fact]
    public void Keeps_fields_it_does_not_know_at_every_level()
    {
        Put("""
            {"version":1,"future":"root","repositories":[
              {"remoteUrl":"git@github.com:user/memoria.git","note":"entry","apps":{"other-app":{"x":1},"memoria-todo":{"localPath":"C:\\Old","extra":"mine"}}},
              {"remoteUrl":"git@host:b/b.git","tag":"kept","apps":{"memoria-obsidian":{"vaults":[],"v":2}}}]}
            """);

        Record(Clone, Url);

        var root = Read();
        Assert.Equal("root", (string)root["future"]!);
        var entries = root["repositories"]!.AsArray();
        var mine = entries.Single(e => (string)e!["remoteUrl"]! == Url)!;
        Assert.Equal("entry", (string)mine["note"]!);
        Assert.Equal(1, (int)mine["apps"]!["other-app"]!["x"]!);
        Assert.Equal("mine", (string)mine["apps"]!["memoria-todo"]!["extra"]!);
        Assert.Equal(Clone, (string)mine["apps"]!["memoria-todo"]!["localPath"]!);
        var other = entries.Single(e => (string)e!["remoteUrl"]! == "git@host:b/b.git")!;
        Assert.Equal("kept", (string)other["tag"]!);
        Assert.Equal(2, (int)other["apps"]!["memoria-obsidian"]!["v"]!);
    }

    [Fact]
    public void Does_not_write_when_nothing_changes()
    {
        Record(Clone, Url);
        var before = inner.ReadFile(Path);
        var writesBefore = writes;
        var entriesBefore = log.Events.Count;

        Record(Clone, Url);

        Assert.Equal(writesBefore, writes);
        Assert.Equal(before, inner.ReadFile(Path));
        Assert.DoesNotContain(log.Events.Skip(entriesBefore), entry => entry.Level >= LogEventLevel.Information);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"version":2,"repositories":[]}""")]
    [InlineData("""{"repositories":[]}""")]
    public void Leaves_a_file_it_cannot_use_alone_and_logs_an_error(string content)
    {
        Put(content);

        Record(Clone, Url);

        Assert.Equal(Encoding.UTF8.GetBytes(content), inner.ReadFile(Path));
        Assert.Equal(1, writes); // only the test's own Put
        log.Events.SingleAt(LogEventLevel.Error, Path);
    }

    [Fact]
    public void Leaves_a_file_it_cannot_read_alone_and_logs_an_error()
    {
        Put("""{"version":1,"repositories":[]}""");
        var before = inner.ReadFile(Path);
        inner.FailReadsUnder(System.IO.Path.GetDirectoryName(Path)!);

        Record(Clone, Url);

        inner.StopFailing();
        Assert.Equal(before, inner.ReadFile(Path));
        log.Events.SingleAt(LogEventLevel.Error, Path);
    }

    [Fact]
    public void Logs_an_error_and_goes_on_when_the_file_cannot_be_written()
    {
        inner.FailWritesUnder(System.IO.Path.GetDirectoryName(Path)!);

        Record(Clone, Url);

        Assert.False(inner.FileExists(Path));
        log.Events.SingleAt(LogEventLevel.Error, Path);
    }

    private void Record(string localPath, string remoteUrl)
    {
        var files = new HookedFileSystem(inner) { OnWrite = (_, _) => writes++ };
        new RepositoriesFile(files, Path, log.CreateLogger()).Record(localPath, remoteUrl);
    }

    // ReadUnlinked: the repositories other apps use that this app doesn't, for one-click pairing in Configure.

    private IReadOnlyList<SharedRepository> ReadUnlinked()
    {
        var files = new HookedFileSystem(inner) { OnWrite = (_, _) => writes++ };
        return new RepositoriesFile(files, Path, log.CreateLogger()).ReadUnlinked();
    }

    [Fact]
    public void ReadUnlinked_gives_an_empty_list_when_there_is_no_file()
    {
        Assert.Empty(ReadUnlinked());
    }

    [Fact]
    public void ReadUnlinked_gives_an_empty_list_when_the_file_has_no_repositories()
    {
        Put("""{"version":1,"repositories":[]}""");

        Assert.Empty(ReadUnlinked());
    }

    [Fact]
    public void ReadUnlinked_gives_each_address_as_written_in_the_files_order_with_Obsidian_by_its_display_name()
    {
        Put("""
            {"version":1,"repositories":[
              {"remoteUrl":"git@host:b/B.git","apps":{"memoria-obsidian":{"vaults":[]}}},
              {"remoteUrl":"git@host:a/a.git","apps":{"memoria-obsidian":{"vaults":[]}}}]}
            """);

        var list = ReadUnlinked();

        Assert.Equal(["git@host:b/B.git", "git@host:a/a.git"], list.Select(r => r.Address));
        Assert.All(list, repository => Assert.Equal(["Obsidian"], repository.Apps));
    }

    [Fact]
    public void ReadUnlinked_shows_an_app_key_it_does_not_know_as_written_after_the_apps_before_it()
    {
        Put("""{"version":1,"repositories":[{"remoteUrl":"git@host:a/a.git","apps":{"memoria-obsidian":{},"memoria-future":{"x":1}}}]}""");

        var repository = Assert.Single(ReadUnlinked());

        Assert.Equal(["Obsidian", "memoria-future"], repository.Apps);
    }

    [Fact]
    public void ReadUnlinked_hides_every_entry_this_app_is_in_even_when_another_app_shares_it()
    {
        Put("""
            {"version":1,"repositories":[
              {"remoteUrl":"git@host:a/shared.git","apps":{"memoria-todo":{"localPath":"C:\\A"},"memoria-obsidian":{"vaults":[]}}},
              {"remoteUrl":"git@host:b/mine.git","apps":{"memoria-todo":{"localPath":"C:\\B"}}},
              {"remoteUrl":"git@host:c/other.git","apps":{"memoria-obsidian":{"vaults":[]}}}]}
            """);

        var list = ReadUnlinked();

        Assert.Equal(["git@host:c/other.git"], list.Select(r => r.Address));
    }

    [Fact]
    public void ReadUnlinked_changes_nothing_in_the_file_and_writes_nothing()
    {
        Put("""{"version":1,"future":true,"repositories":[{"remoteUrl":"git@host:c/other.git","apps":{"memoria-obsidian":{}}}]}""");
        var before = inner.ReadFile(Path);
        var writesBefore = writes;

        ReadUnlinked();

        Assert.Equal(writesBefore, writes);
        Assert.Equal(before, inner.ReadFile(Path));
    }

    [Fact]
    public void ReadUnlinked_does_not_log_a_problem_for_a_usable_file_or_a_missing_one()
    {
        ReadUnlinked();
        Put("""{"version":1,"repositories":[{"remoteUrl":"git@host:c/other.git","apps":{"memoria-obsidian":{}}}]}""");

        ReadUnlinked();

        log.Events.AssertNoProblems();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"repositories":[]}""")]
    [InlineData("""{"version":2,"repositories":[]}""")]
    [InlineData("""{"version":"1","repositories":[]}""")]
    [InlineData("""{"version":1}""")]
    [InlineData("""{"version":1,"repositories":{}}""")]
    [InlineData("""{"version":1,"repositories":[1]}""")]
    [InlineData("""{"version":1,"repositories":[{"apps":{}}]}""")]
    [InlineData("""{"version":1,"repositories":[{"remoteUrl":5,"apps":{}}]}""")]
    [InlineData("""{"version":1,"repositories":[{"remoteUrl":"git@host:a/a.git"}]}""")]
    [InlineData("""{"version":1,"repositories":[{"remoteUrl":"git@host:a/a.git","apps":[]}]}""")]
    [InlineData("""{"version":1,"repositories":[{"remoteUrl":"git@host:a/a.git","apps":{"memoria-todo":{}}},{"remoteUrl":"git@host:b/b.git"}]}""")]
    public void ReadUnlinked_rejects_a_file_it_cannot_use_with_an_InvalidDataException_and_leaves_it_alone(string content)
    {
        Put(content);
        var before = inner.ReadFile(Path);

        Assert.Throws<InvalidDataException>(ReadUnlinked);

        Assert.Equal(before, inner.ReadFile(Path));
        Assert.Equal(1, writes); // only the test's own Put
    }

    [Fact]
    public void ReadUnlinked_throws_an_IOException_when_the_file_cannot_be_opened()
    {
        Put("""{"version":1,"repositories":[]}""");
        inner.FailReadsUnder(System.IO.Path.GetDirectoryName(Path)!);

        Assert.Throws<IOException>(ReadUnlinked);
    }

    private void Put(string json)
    {
        inner.WriteFile(Path, Encoding.UTF8.GetBytes(json));
        writes++;
    }

    private JsonNode Read() => JsonNode.Parse(inner.ReadFile(Path))!;
}
