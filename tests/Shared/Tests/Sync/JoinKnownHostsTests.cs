using System.Text;
using System.Text.Json;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>How the desktop joins two known-hosts.json files when it moves one into the other's folder.</summary>
[Unit]
public sealed class JoinKnownHostsTests
{
    private const string From = @"C:\Join tests\old\known-hosts.json";
    private const string Into = @"C:\Join tests\shared\known-hosts.json";

    private readonly FakeFileSystem files = new();
    private readonly InMemoryLogSink log = new();

    [Fact]
    public void Names_the_two_device_files_Sync_keeps()
    {
        Assert.Equal("known-hosts.json", SyncDeviceFiles.KnownHosts);
        Assert.Equal("device-name.txt", SyncDeviceFiles.DeviceName);
    }

    [Fact]
    public void Writes_every_host_of_both_files_into_the_target()
    {
        Save(From, ("a.example.org", 22, "SHA256:a"));
        Save(Into, ("b.example.org", 22, "SHA256:b"));

        Join();

        Assert.Equal(["a.example.org:22=SHA256:a", "b.example.org:22=SHA256:b"], Hosts(Into));
    }

    [Fact]
    public void Keeps_the_same_host_on_two_ports_as_two_hosts()
    {
        Save(From, ("a.example.org", 2222, "SHA256:other-port"));
        Save(Into, ("a.example.org", 22, "SHA256:b"));

        Join();

        Assert.Equal(["a.example.org:2222=SHA256:other-port", "a.example.org:22=SHA256:b"], Hosts(Into));
    }

    [Fact]
    public void Keeps_the_targets_keys_and_drops_the_sources_for_a_host_and_port_both_list()
    {
        Save(From, ("a.example.org", 22, "SHA256:old"), ("c.example.org", 22, "SHA256:c"));
        Save(Into, ("a.example.org", 22, "SHA256:new1"), ("a.example.org", 22, "SHA256:new2"));

        Join();

        Assert.Equal(["a.example.org:22=SHA256:new1", "a.example.org:22=SHA256:new2", "c.example.org:22=SHA256:c"], Hosts(Into));
    }

    [Fact]
    public void Compares_host_names_without_case_or_a_trailing_dot()
    {
        Save(From, ("Git.Example.ORG.", 22, "SHA256:old"));
        Save(Into, ("git.example.org", 22, "SHA256:new"));

        Join();

        Assert.Equal(["git.example.org:22=SHA256:new"], Hosts(Into));
    }

    [Fact]
    public void Leaves_the_source_file_as_it_was()
    {
        Save(From, ("a.example.org", 22, "SHA256:a"));
        Save(Into, ("b.example.org", 22, "SHA256:b"));
        var before = files.ReadFile(From);

        Join();

        Assert.Equal(before, files.ReadFile(From));
    }

    [Theory]
    [InlineData("""{"version":2,"hosts":[]}""")]
    [InlineData("""{"version":1,"hosts":[{"host":"a.example.org","port":22}]}""")]
    [InlineData("""{"version":1,"hosts":[{"host":"","port":22,"fingerprint":"SHA256:a"}]}""")]
    [InlineData("not json")]
    public void Rejects_a_source_that_cannot_be_used_and_changes_nothing(string content)
    {
        files.WriteFile(From, Encoding.UTF8.GetBytes(content));
        Save(Into, ("b.example.org", 22, "SHA256:b"));
        var before = files.ReadFile(Into);

        Assert.Throws<InvalidDataException>(Join);

        Assert.Equal(before, files.ReadFile(Into));
    }

    [Theory]
    [InlineData("""{"version":2,"hosts":[]}""")]
    [InlineData("""{"version":1,"hosts":[{"host":"a.example.org","port":22}]}""")]
    public void Rejects_a_target_that_cannot_be_used_and_changes_nothing(string content)
    {
        Save(From, ("a.example.org", 22, "SHA256:a"));
        files.WriteFile(Into, Encoding.UTF8.GetBytes(content));
        var fromBefore = files.ReadFile(From);

        Assert.Throws<InvalidDataException>(Join);

        Assert.Equal(Encoding.UTF8.GetBytes(content), files.ReadFile(Into));
        Assert.Equal(fromBefore, files.ReadFile(From));
    }

    [Fact]
    public void Fails_with_the_read_failure_and_changes_nothing_when_a_file_cannot_be_read()
    {
        Save(From, ("a.example.org", 22, "SHA256:a"));
        Save(Into, ("b.example.org", 22, "SHA256:b"));
        var before = files.ReadFile(Into);
        files.FailReadsUnder(@"C:\Join tests\old");

        Assert.ThrowsAny<IOException>(Join);

        Assert.Equal(before, files.ReadFile(Into));
    }

    [Fact]
    public void Rejects_a_missing_argument()
    {
        var logger = log.CreateLogger();

        Assert.Throws<ArgumentNullException>(() => SyncDeviceFiles.JoinKnownHosts(null!, From, Into, logger));
        Assert.Throws<ArgumentNullException>(() => SyncDeviceFiles.JoinKnownHosts(files, null!, Into, logger));
        Assert.Throws<ArgumentNullException>(() => SyncDeviceFiles.JoinKnownHosts(files, From, null!, logger));
        Assert.Throws<ArgumentNullException>(() => SyncDeviceFiles.JoinKnownHosts(files, From, Into, null!));
    }

    private void Join() => SyncDeviceFiles.JoinKnownHosts(files, From, Into, log.CreateLogger());

    private void Save(string path, params (string Host, int Port, string Fingerprint)[] hosts) =>
        files.WriteFile(path, JsonSerializer.SerializeToUtf8Bytes(new
        {
            version = 1,
            hosts = hosts.Select(h => new { host = h.Host, port = h.Port, fingerprint = h.Fingerprint }),
        }));

    // Each host as "host:port=fingerprint", in the file's order, so a test needs no assumption about which entries come first.
    private List<string> Hosts(string path)
    {
        using var document = JsonDocument.Parse(files.ReadFile(path));
        Assert.Equal(1, document.RootElement.GetProperty("version").GetInt32());
        return [.. document.RootElement.GetProperty("hosts").EnumerateArray().Select(h =>
            $"{h.GetProperty("host").GetString()}:{h.GetProperty("port").GetInt32()}={h.GetProperty("fingerprint").GetString()}")
            .OrderBy(entry => entry, StringComparer.Ordinal)];
    }
}
