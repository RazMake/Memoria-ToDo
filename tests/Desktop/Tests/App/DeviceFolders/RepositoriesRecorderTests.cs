using System.Text.Json.Nodes;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>When this app's clone is recorded in repositories.json: whenever Sync's setup reports a configured clone.</summary>
[Unit]
public sealed class RepositoriesRecorderTests
{
    private const string Path = @"C:\Recorder tests\Memoria\repositories.json";
    private const string Url = "git@github.com:user/memoria.git";
    private const string Clone = @"C:\Users\me\Memoria-ToDo";

    private readonly FakeFileSystem files = new();
    private readonly InMemoryLogSink log = new();
    private readonly FakeSyncSetup setup = new();

    [Fact]
    public void Records_a_clone_that_is_already_configured_when_the_app_starts()
    {
        setup.Publish(new FakeSyncSetupState { RepositoryFolder = Clone, RepositoryAddress = Url, IsConfigured = true });

        Start();

        AssertRecorded(Clone);
    }

    [Fact]
    public void Records_the_clone_when_setup_later_reports_one()
    {
        Start();
        Assert.False(files.FileExists(Path));

        setup.Publish(new FakeSyncSetupState { RepositoryFolder = Clone, RepositoryAddress = Url, IsConfigured = true });

        AssertRecorded(Clone);
    }

    [Fact]
    public void Records_the_new_folder_when_the_user_selects_another_clone()
    {
        setup.Publish(new FakeSyncSetupState { RepositoryFolder = @"C:\First", RepositoryAddress = Url, IsConfigured = true });
        Start();

        setup.Publish(new FakeSyncSetupState { RepositoryFolder = Clone, RepositoryAddress = Url, IsConfigured = true });

        AssertRecorded(Clone);
    }

    [Theory]
    [InlineData(null, Url, true)]
    [InlineData(Clone, null, true)]
    [InlineData(Clone, Url, false)]
    public void Records_nothing_until_the_setup_has_a_folder_an_address_and_is_configured(string? folder, string? address, bool configured)
    {
        Start();

        setup.Publish(new FakeSyncSetupState { RepositoryFolder = folder, RepositoryAddress = address, IsConfigured = configured });

        Assert.False(files.FileExists(Path));
    }

    private void Start() => new RepositoriesRecorder(setup, new RepositoriesFile(files, Path, log.CreateLogger()));

    private void AssertRecorded(string localPath)
    {
        var entry = Assert.Single(JsonNode.Parse(files.ReadFile(Path))!["repositories"]!.AsArray());
        Assert.Equal(Url, (string)entry!["remoteUrl"]!);
        Assert.Equal(localPath, (string)entry["apps"]!["memoria-todo"]!["localPath"]!);
    }
}
