using System.IO;
using System.Text;
using System.Text.Json;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>The start-up move of this device's identity files from the app's own folder to the folder both apps share.</summary>
[Unit]
public sealed class DeviceFolderMoveTests
{
    private const string Old = @"C:\Move tests\Memoria-ToDo";
    private const string Shared = @"C:\Move tests\Memoria";
    private const string Key = "device-key.json";
    private const string Hosts = "known-hosts.json";
    private const string Name = "device-name.txt";

    private readonly FakeFileSystem files = new();
    private readonly InMemoryLogSink log = new();

    public static readonly TheoryData<string> IdentityFiles = new() { Key, Hosts, Name };

    [Theory]
    [MemberData(nameof(IdentityFiles))]
    public void Moves_a_file_only_the_old_folder_has(string file)
    {
        Put(Old, file, "old content");

        Run();

        Assert.Equal(Bytes("old content"), files.ReadFile(Path.Combine(Shared, file)));
        Assert.False(files.FileExists(Path.Combine(Old, file)));
        log.Events.SingleAt(LogEventLevel.Information, file);
    }

    [Fact]
    public void Changes_nothing_when_neither_folder_has_any_of_the_files()
    {
        Run();

        Assert.Empty(files.AllFilesUnder(Old));
        Assert.Empty(files.AllFilesUnder(Shared));
        Assert.DoesNotContain(log.Events, entry => entry.Level >= LogEventLevel.Information);
    }

    [Theory]
    [MemberData(nameof(IdentityFiles))]
    public void Changes_nothing_when_only_the_shared_folder_has_the_file(string file)
    {
        Put(Shared, file, "shared content");

        Run();

        Assert.Equal(Bytes("shared content"), files.ReadFile(Path.Combine(Shared, file)));
        Assert.Empty(files.AllFilesUnder(Old));
        Assert.DoesNotContain(log.Events, entry => entry.Level >= LogEventLevel.Information);
    }

    [Theory]
    [MemberData(nameof(IdentityFiles))]
    public void Deletes_the_old_file_when_both_have_the_same_bytes(string file)
    {
        Put(Old, file, "same");
        Put(Shared, file, "same");

        Run();

        Assert.Equal(Bytes("same"), files.ReadFile(Path.Combine(Shared, file)));
        Assert.False(files.FileExists(Path.Combine(Old, file)));
        log.Events.SingleAt(LogEventLevel.Information, file);
    }

    [Fact]
    public void Keeps_the_shared_device_name_and_deletes_the_old_one_with_one_warning_naming_both_names()
    {
        Put(Old, Name, "Old laptop");
        Put(Shared, Name, "Shared laptop");

        Run();

        Assert.Equal(Bytes("Shared laptop"), files.ReadFile(Path.Combine(Shared, Name)));
        Assert.False(files.FileExists(Path.Combine(Old, Name)));
        log.Events.SingleAt(LogEventLevel.Warning, "Old laptop", "Shared laptop");
    }

    [Fact]
    public void Joins_two_different_trust_files_with_the_shared_keys_winning_and_deletes_the_old_one()
    {
        PutHosts(Old, ("a.example.org", 22, "SHA256:old-a"), ("c.example.org", 22, "SHA256:c"));
        PutHosts(Shared, ("a.example.org", 22, "SHA256:shared-a"), ("b.example.org", 22, "SHA256:b"));

        Run();

        Assert.Equal(
            ["a.example.org:22=SHA256:shared-a", "b.example.org:22=SHA256:b", "c.example.org:22=SHA256:c"],
            HostsIn(Path.Combine(Shared, Hosts)));
        Assert.False(files.FileExists(Path.Combine(Old, Hosts)));
        Assert.NotEmpty(log.Events.At(LogEventLevel.Information, Hosts));
        Assert.DoesNotContain(log.Events, entry => entry.Level >= LogEventLevel.Warning);
    }

    [Fact]
    public void Keeps_the_shared_key_and_renames_the_old_one_to_an_unused_name_with_one_warning_naming_both_files()
    {
        Put(Old, Key, "old key");
        Put(Shared, Key, "shared key");

        Run();

        Assert.Equal(Bytes("shared key"), files.ReadFile(Path.Combine(Shared, Key)));
        Assert.Equal(Bytes("old key"), files.ReadFile(Path.Combine(Old, "device-key.unused.json")));
        Assert.False(files.FileExists(Path.Combine(Old, Key)));
        log.Events.SingleAt(LogEventLevel.Warning, Path.Combine(Old, Key), Path.Combine(Shared, Key));
    }

    [Theory]
    [InlineData(new[] { "device-key.unused.json" }, "device-key.unused-2.json")]
    [InlineData(new[] { "device-key.unused.json", "device-key.unused-2.json" }, "device-key.unused-3.json")]
    public void Renames_a_conflicting_old_key_to_the_first_free_numbered_name(string[] taken, string expected)
    {
        Put(Old, Key, "newest old key");
        Put(Shared, Key, "shared key");
        foreach (var name in taken)
            Put(Old, name, "earlier " + name);

        Run();

        Assert.Equal(Bytes("newest old key"), files.ReadFile(Path.Combine(Old, expected)));
        foreach (var name in taken)
            Assert.Equal(Bytes("earlier " + name), files.ReadFile(Path.Combine(Old, name)));
        Assert.False(files.FileExists(Path.Combine(Old, Key)));
        Assert.Equal(Bytes("shared key"), files.ReadFile(Path.Combine(Shared, Key)));
    }

    [Theory]
    [MemberData(nameof(IdentityFiles))]
    public void Leaves_both_files_and_warns_when_the_old_file_cannot_be_read(string file)
    {
        Put(Old, file, "old content");
        Put(Shared, file, "shared content");
        files.FailReadsUnder(Old);

        Run();

        Assert.Equal(Bytes("shared content"), files.ReadFile(Path.Combine(Shared, file)));
        Assert.True(files.FileExists(Path.Combine(Old, file)));
        log.Events.SingleAt(LogEventLevel.Warning, file);
    }

    [Fact]
    public void Leaves_both_files_and_warns_when_the_shared_file_cannot_be_read()
    {
        Put(Old, Name, "Old laptop");
        Put(Shared, Name, "Shared laptop");
        files.FailReadsUnder(Shared);

        Run();

        Assert.True(files.FileExists(Path.Combine(Old, Name)));
        log.Events.SingleAt(LogEventLevel.Warning, Name);
    }

    [Theory]
    [InlineData(true, """{"version":2,"hosts":[]}""")]
    [InlineData(true, """{"version":1,"hosts":[{"host":"a.example.org","port":22}]}""")]
    [InlineData(false, """{"version":2,"hosts":[]}""")]
    [InlineData(false, """{"version":1,"hosts":[{"host":"a.example.org","port":22}]}""")]
    public void Leaves_both_trust_files_and_warns_when_one_has_an_unknown_version_or_a_malformed_entry(bool inOldFolder, string unusable)
    {
        var usable = JsonSerializer.Serialize(new { version = 1, hosts = new[] { new { host = "b.example.org", port = 22, fingerprint = "SHA256:b" } } });
        Put(Old, Hosts, inOldFolder ? unusable : usable);
        Put(Shared, Hosts, inOldFolder ? usable : unusable);

        Run();

        Assert.Equal(Bytes(inOldFolder ? unusable : usable), files.ReadFile(Path.Combine(Old, Hosts)));
        Assert.Equal(Bytes(inOldFolder ? usable : unusable), files.ReadFile(Path.Combine(Shared, Hosts)));
        log.Events.SingleAt(LogEventLevel.Warning, Hosts);
    }

    [Fact]
    public void Goes_on_with_the_other_files_after_one_file_cannot_be_used()
    {
        Put(Old, Hosts, """{"version":2,"hosts":[]}""");
        Put(Shared, Hosts, """{"version":1,"hosts":[]}""");
        Put(Old, Name, "Old laptop");

        Run();

        Assert.Equal(Bytes("Old laptop"), files.ReadFile(Path.Combine(Shared, Name)));
        Assert.False(files.FileExists(Path.Combine(Old, Name)));
    }

    [Theory]
    [MemberData(nameof(IdentityFiles))]
    public void Fails_and_keeps_the_old_file_when_it_cannot_be_moved(string file)
    {
        Put(Old, file, "old content");
        files.FailWritesUnder(Shared);

        Assert.ThrowsAny<IOException>(Run);

        Assert.Equal(Bytes("old content"), files.ReadFile(Path.Combine(Old, file)));
        Assert.Empty(files.AllFilesUnder(Shared));
    }

    [Fact]
    public void Fails_and_keeps_both_trust_files_when_the_joined_file_cannot_be_written()
    {
        PutHosts(Old, ("a.example.org", 22, "SHA256:a"));
        PutHosts(Shared, ("b.example.org", 22, "SHA256:b"));
        var sharedBefore = files.ReadFile(Path.Combine(Shared, Hosts));
        var oldBefore = files.ReadFile(Path.Combine(Old, Hosts));
        files.FailWritesUnder(Shared);

        Assert.ThrowsAny<IOException>(Run);

        Assert.Equal(sharedBefore, files.ReadFile(Path.Combine(Shared, Hosts)));
        Assert.Equal(oldBefore, files.ReadFile(Path.Combine(Old, Hosts)));
    }

    [Fact]
    public void Warns_and_goes_on_when_the_old_file_cannot_be_deleted_and_the_next_run_deletes_it()
    {
        Put(Old, Name, "same");
        Put(Shared, Name, "same");
        files.FailDeletesUnder(Old);

        Run();

        Assert.True(files.FileExists(Path.Combine(Old, Name)));
        log.Events.SingleAt(LogEventLevel.Warning, Name);

        files.StopFailing();
        Run();

        Assert.False(files.FileExists(Path.Combine(Old, Name)));
        Assert.Equal(Bytes("same"), files.ReadFile(Path.Combine(Shared, Name)));
    }

    [Fact]
    public void Warns_and_goes_on_when_the_old_trust_file_cannot_be_deleted_after_the_join_and_the_next_run_deletes_it()
    {
        PutHosts(Old, ("a.example.org", 22, "SHA256:a"));
        PutHosts(Shared, ("b.example.org", 22, "SHA256:b"));
        files.FailDeletesUnder(Old);

        Run();

        Assert.True(files.FileExists(Path.Combine(Old, Hosts)));
        log.Events.SingleAt(LogEventLevel.Warning, Hosts);

        files.StopFailing();
        Run();

        Assert.False(files.FileExists(Path.Combine(Old, Hosts)));
        Assert.Equal(["a.example.org:22=SHA256:a", "b.example.org:22=SHA256:b"], HostsIn(Path.Combine(Shared, Hosts)));
    }

    [Fact]
    public void Leaves_every_other_file_in_the_old_folder_alone()
    {
        Put(Old, "repository-folder.txt", @"C:\Tasks");
        Put(Old, "settings.json", "{}");
        Put(Old, @"logs\app.log", "log line");
        Put(Old, Name, "Old laptop");

        Run();

        Assert.Equal(Bytes(@"C:\Tasks"), files.ReadFile(Path.Combine(Old, "repository-folder.txt")));
        Assert.Equal(Bytes("{}"), files.ReadFile(Path.Combine(Old, "settings.json")));
        Assert.Equal(Bytes("log line"), files.ReadFile(Path.Combine(Old, @"logs\app.log")));
        Assert.Equal([Path.Combine(Shared, Name)], files.AllFilesUnder(Shared));
    }

    private void Run() => DeviceFolderMove.Run(files, Old, Shared, log.CreateLogger());

    private void Put(string folder, string file, string content) => files.WriteFile(Path.Combine(folder, file), Bytes(content));

    private void PutHosts(string folder, params (string Host, int Port, string Fingerprint)[] hosts) =>
        files.WriteFile(Path.Combine(folder, Hosts), JsonSerializer.SerializeToUtf8Bytes(new
        {
            version = 1,
            hosts = hosts.Select(h => new { host = h.Host, port = h.Port, fingerprint = h.Fingerprint }),
        }));

    private List<string> HostsIn(string path)
    {
        using var document = JsonDocument.Parse(files.ReadFile(path));
        return [.. document.RootElement.GetProperty("hosts").EnumerateArray().Select(h =>
            $"{h.GetProperty("host").GetString()}:{h.GetProperty("port").GetInt32()}={h.GetProperty("fingerprint").GetString()}")
            .OrderBy(entry => entry, StringComparer.Ordinal)];
    }

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
}
