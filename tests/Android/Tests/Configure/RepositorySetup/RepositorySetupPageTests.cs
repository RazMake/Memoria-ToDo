using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.RepositorySetup;

/// <summary>The Repository setup page tells the user which address to use, and closes once a setup started on it succeeds.</summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class RepositorySetupPage_setting_up
{
    private const string Address = "git@example.com:tasks.git";

    private readonly ConfigureTestServices _s = new();
    private int _closed;

    private (RepositorySetupPage Page, ConfigureSetup Setup) Create()
    {
        _s.SetupControl.AcceptedAddresses[Address] = null;
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, PublicKey = "ssh-rsa test-key" });
        var setup = _s.Setup();
        var page = new RepositorySetupPage(setup);
        page.CloseRequested += (_, _) => _closed++;
        return (page, setup);
    }

    private static FakeSyncStatus FailedPass() =>
        new() { State = SyncState.Error, Failure = SyncFailure.Connection, Details = "The host rejected the key" };

    // The hint and the address field

    [Fact]
    public void tells_the_user_to_use_the_ssh_address_with_an_example()
    {
        Assert.Equal(
            "Use your repository's SSH address, not its HTTPS one. For example: git@github.com:owner/repository.git.",
            RepositorySetupPage.Hint);
    }

    [Fact]
    public void starts_the_address_field_empty_when_there_is_no_repository_yet()
    {
        var (page, _) = Create();

        Assert.Equal("", page.InitialAddress);
    }

    [Fact]
    public void starts_the_address_field_with_the_current_address()
    {
        _s.SetupControl.Publish(new FakeSyncSetupState { RepositoryAddress = "git@host.example:me/current.git" });
        var page = new RepositorySetupPage(_s.Setup());

        Assert.Equal("git@host.example:me/current.git", page.InitialAddress);
    }

    // Closing

    [Fact]
    public async Task closes_after_a_set_up_started_on_the_page_succeeds()
    {
        var (page, _) = Create();

        await page.SetUpAsync(Address);

        Assert.Equal(1, _closed);
        Assert.Equal(Address, Assert.Single(_s.SetupControl.Clones).Address);
    }

    [Fact]
    public async Task stays_open_when_sync_refuses_the_address()
    {
        var (page, setup) = Create();

        await page.SetUpAsync("not an address");

        Assert.Equal(0, _closed);
        Assert.NotEqual("", setup.Message);
    }

    [Fact]
    public async Task stays_open_when_the_clone_fails()
    {
        var (page, setup) = Create();
        _s.SetupControl.Failure = new IOException("The host rejected the key");

        await page.SetUpAsync(Address);

        Assert.Equal(0, _closed);
        Assert.Contains("The host rejected the key", setup.Message);
    }

    [Fact]
    public async Task stays_open_while_an_untrusted_host_waits_for_accept_then_closes_when_set_up_goes_on()
    {
        var (page, setup) = Create();
        _s.SetupControl.Publish(_s.SetupControl.Snapshot with
        {
            HostKey = new FakeSshHostKey("git.example.com", 22, "ssh-ed25519", "SHA256:offered", CanAccept: true),
        });
        _s.SetupControl.Failure = new IOException("The host's key isn't trusted");

        await page.SetUpAsync(Address);

        Assert.Equal(0, _closed);
        Assert.Equal("SHA256:offered", setup.HostKeyFingerprint);

        _s.SetupControl.Failure = null;
        await setup.AcceptHostKeyAsync();
        await page.SetUpAsync(Address);

        Assert.Equal(1, _closed);
    }

    [Fact]
    public async Task stays_open_when_the_first_sync_fails_and_closes_when_try_again_started_on_the_page_succeeds()
    {
        var (page, setup) = Create();
        var failed = true;
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(failed ? FailedPass() : new FakeSyncStatus());

        await page.SetUpAsync(Address);

        Assert.Equal(0, _closed);
        Assert.True(setup.TryAgainVisible);

        failed = false;
        await page.TryAgainAsync();

        Assert.Equal(1, _closed);
    }

    [Fact]
    public async Task stays_open_when_try_again_fails_again()
    {
        var (page, setup) = Create();
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(FailedPass());
        await page.SetUpAsync(Address);

        await page.TryAgainAsync();

        Assert.Equal(0, _closed);
        Assert.True(setup.TryAgainVisible);
    }

    [Fact]
    public async Task stays_open_when_the_setup_finished_after_it_was_started_elsewhere()
    {
        var (page, setup) = Create();
        var gate = new TaskCompletionSource<ISyncStatus>();
        _s.Sync.SyncOperation = _ => gate.Task;
        var elsewhere = setup.SetUpAsync(Address);
        Assert.True(setup.Busy);

        await page.SetUpAsync(Address);
        Assert.Equal(0, _closed);

        gate.SetResult(new FakeSyncStatus());
        await elsewhere.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(0, _closed);
        Assert.Single(_s.SetupControl.Clones);
    }

    [Fact]
    public async Task closes_for_a_try_again_started_on_the_page_after_a_setup_started_elsewhere_failed()
    {
        var (page, setup) = Create();
        var failed = true;
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(failed ? FailedPass() : new FakeSyncStatus());
        await setup.SetUpAsync(Address);
        Assert.Equal(0, _closed);

        failed = false;
        await page.TryAgainAsync();

        Assert.Equal(1, _closed);
    }
}
