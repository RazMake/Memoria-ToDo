using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>Both pages show the repository's address, which Sync holds.</summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureSetup_showing_the_repository
{
    private const string Address = "git@example.com:tasks.git";

    private readonly ConfigureTestServices _s = new();

    [Fact]
    public void has_no_address_before_a_repository_is_set_up()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, RepositoryAddress = null });

        Assert.Null(_s.Setup().RepositoryAddress);
    }

    [Fact]
    public async Task shows_the_address_sync_holds_after_a_setup_changed_it()
    {
        _s.SetupControl.AcceptedAddresses[Address] = null;
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        var setup = _s.Setup();

        await setup.SetUpAsync(Address);

        Assert.Equal(Address, setup.RepositoryAddress);
    }

    [Fact]
    public void shows_an_address_sync_published_elsewhere()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { RepositoryAddress = "git@host.example:me/other.git" });

        Assert.Equal("git@host.example:me/other.git", _s.Setup().RepositoryAddress);
    }

    [Fact]
    public async Task refuses_an_address_sync_does_not_accept_with_the_example_the_setup_page_also_shows()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        var setup = _s.Setup();

        await setup.SetUpAsync("https://github.com/owner/repository");

        Assert.Contains("git@github.com:owner/repository.git", setup.Message);
        Assert.Empty(_s.SetupControl.Clones);
    }
}
