using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>
/// Setup runs top to bottom: the device name, Generate key, the repository's address, then Set up. Each step calls Sync's
/// setup, and Configure keeps no setup state of its own.
/// </summary>
[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureSetup_running_the_steps
{
    private const string Address = "git@example.com:tasks.git";

    private readonly ConfigureTestServices _s = new();

    private ConfigureSetup Unconfigured()
    {
        _s.SetupControl.AcceptedAddresses[Address] = null;
        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        return _s.Setup();
    }

    // The device name

    [Fact]
    public async Task shows_the_device_name_sync_holds_and_saves_a_changed_one_through_sync()
    {
        var setup = Unconfigured();
        Assert.Equal("Test device", setup.DeviceName);

        await setup.SetDeviceNameAsync("My phone");

        Assert.Equal("My phone", _s.SetupControl.State.DeviceName);
        Assert.Equal("My phone", setup.DeviceName);
    }

    [Fact]
    public void keeps_no_state_so_it_shows_what_sync_publishes_after_any_change()
    {
        var setup = Unconfigured();

        _s.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, DeviceName = "Changed elsewhere", PublicKey = "ssh-rsa key-from-sync" });

        Assert.Equal("Changed elsewhere", setup.DeviceName);
        Assert.Equal("ssh-rsa key-from-sync", setup.PublicKey);
    }

    [Fact]
    public async Task tells_the_screen_when_sync_publishes_a_change()
    {
        var setup = Unconfigured();
        var changed = 0;
        setup.Changed += (_, _) => changed++;

        await setup.SetDeviceNameAsync("Pixel");

        Assert.True(changed > 0);
    }

    // Generate key

    [Fact]
    public async Task generate_key_makes_the_key_through_sync_and_shows_its_public_key()
    {
        var setup = Unconfigured();
        Assert.Null(setup.PublicKey);

        await setup.GenerateKeyAsync();

        Assert.Equal(1, _s.SetupControl.GenerateCount);
        Assert.NotNull(_s.SetupControl.State.PublicKey);
        Assert.Equal(_s.SetupControl.State.PublicKey, setup.PublicKey);
        Assert.Equal("", setup.Message);
    }

    [Fact]
    public async Task a_keystore_that_cannot_make_the_key_shows_the_error_and_leaves_the_phone_unconfigured()
    {
        var setup = Unconfigured();
        _s.SetupControl.Failure = new IOException("The Keystore refused the key");

        await setup.GenerateKeyAsync();

        Assert.Contains("The Keystore refused the key", setup.Message);
        Assert.Null(setup.PublicKey);
        Assert.False(_s.SetupControl.State.IsConfigured);
        Assert.False(setup.StatusVisible);
        var failure = _s.SetupControl.Failure!;
        Assert.Single(_s.Log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    // Set up

    [Fact]
    public async Task set_up_clones_into_a_new_clone_folder_inside_the_clones_folder_then_runs_the_first_sync()
    {
        var setup = Unconfigured();
        var clonedBeforeSync = false;
        _s.Sync.SyncOperation = _ =>
        {
            clonedBeforeSync = _s.SetupControl.Clones.Count == 1;
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus());
        };

        await setup.SetUpAsync(Address);

        var (address, folder) = Assert.Single(_s.SetupControl.Clones);
        Assert.Equal(Address, address);
        Assert.Equal(_s.ClonesFolder, Path.GetDirectoryName(folder));
        Assert.Matches(@"^clone-\d{8}T\d{9}Z$", Path.GetFileName(folder));
        Assert.True(clonedBeforeSync);
        Assert.Equal(1, _s.Sync.SyncCount);
        Assert.Equal(folder, _s.SetupControl.State.RepositoryFolder);
        Assert.False(setup.TryAgainVisible);
        Assert.Equal("", setup.Message);
    }

    [Fact]
    public async Task set_up_names_the_new_clone_folder_after_the_time_it_is_given_in_utc_to_the_millisecond()
    {
        var setup = Unconfigured();
        _s.Time.UseLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("nine-ahead", TimeSpan.FromHours(9), "nine-ahead", "nine-ahead"));

        await setup.SetUpAsync(Address);

        var (_, folder) = Assert.Single(_s.SetupControl.Clones);
        Assert.Equal(Path.Combine(_s.ClonesFolder, "clone-20260304T050607089Z"), folder);
    }

    [Fact]
    public async Task set_up_with_an_address_sync_refuses_says_so_and_clones_nothing()
    {
        var setup = Unconfigured();

        await setup.SetUpAsync("not an address");

        Assert.NotEqual("", setup.Message);
        Assert.Empty(_s.SetupControl.Clones);
        Assert.Equal(0, _s.Sync.SyncCount);
    }

    [Fact]
    public async Task a_clone_that_fails_shows_the_error_without_a_sync_or_a_try_again_button()
    {
        var setup = Unconfigured();
        _s.SetupControl.Failure = new IOException("The host rejected the key");

        await setup.SetUpAsync(Address);

        Assert.Contains("The host rejected the key", setup.Message);
        Assert.Equal(0, _s.Sync.SyncCount);
        Assert.False(setup.TryAgainVisible);
        Assert.False(setup.StatusVisible);
        var failure = _s.SetupControl.Failure!;
        Assert.Single(_s.Log.Events, entry => entry.Level == LogEventLevel.Error && entry.HasException(failure));
    }

    // The host key of a custom host

    [Fact]
    public async Task a_custom_hosts_key_shows_its_fingerprint_and_accept_trusts_exactly_that_key()
    {
        var setup = Unconfigured();

        _s.SetupControl.Publish(new FakeSyncSetupState
        {
            IsConfigured = false,
            HostKey = new FakeSshHostKey("git.example.com", 22, "ssh-ed25519", "SHA256:offered", CanAccept: true),
        });

        Assert.Equal("SHA256:offered", setup.HostKeyFingerprint);
        await setup.AcceptHostKeyAsync();
        Assert.Equal("SHA256:offered", _s.SetupControl.AcceptedFingerprint);
    }

    [Fact]
    public async Task a_host_key_that_cannot_be_accepted_shows_no_fingerprint_and_accept_does_nothing()
    {
        var setup = Unconfigured();
        _s.SetupControl.Publish(new FakeSyncSetupState
        {
            IsConfigured = false,
            HostKey = new FakeSshHostKey("github.com", 22, "ssh-ed25519", "SHA256:builtin", CanAccept: false),
        });

        await setup.AcceptHostKeyAsync();

        Assert.Null(setup.HostKeyFingerprint);
        Assert.Null(_s.SetupControl.AcceptedFingerprint);
    }

    [Fact]
    public async Task set_up_against_an_untrusted_host_shows_the_error_and_the_fingerprint_and_selects_nothing()
    {
        var setup = Unconfigured();
        _s.SelectPhoneFolder();
        _s.SetupControl.Publish(_s.SetupControl.Snapshot with
        {
            HostKey = new FakeSshHostKey("git.example.com", 22, "ssh-ed25519", "SHA256:offered", CanAccept: true),
        });
        _s.SetupControl.Failure = new IOException("The host's key isn't trusted");

        await setup.SetUpAsync(Address);

        Assert.Contains("isn't trusted", setup.Message);
        Assert.Equal("SHA256:offered", setup.HostKeyFingerprint);
        Assert.Equal(_s.PhoneFolder, _s.SetupControl.State.RepositoryFolder);
        Assert.Equal(0, _s.Sync.SyncCount);
    }

    // The first sync

    [Fact]
    public async Task a_first_sync_that_fails_keeps_the_clone_and_leaves_try_again_which_runs_sync_now_only()
    {
        var setup = Unconfigured();
        var failed = true;
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(failed
            ? new FakeSyncStatus { State = SyncState.Error, Failure = SyncFailure.Connection, Details = "The host rejected the key" }
            : new FakeSyncStatus());

        await setup.SetUpAsync(Address);

        Assert.True(setup.TryAgainVisible);
        Assert.Contains("The host rejected the key", setup.Message);
        var folder = _s.NewClone;
        Assert.Equal(folder, _s.SetupControl.State.RepositoryFolder);

        failed = false;
        await setup.TryAgainAsync();

        Assert.False(setup.TryAgainVisible);
        Assert.Equal("", setup.Message);
        Assert.Equal(2, _s.Sync.SyncCount);
        Assert.Single(_s.SetupControl.Clones);
        Assert.Equal(folder, _s.SetupControl.State.RepositoryFolder);
    }

    [Fact]
    public async Task a_first_sync_that_throws_because_sync_is_not_ready_shows_sync_reason_and_leaves_try_again()
    {
        var setup = Unconfigured();
        _s.Sync.NotReady = new SyncNotReadyException("This device has no key yet.");

        await setup.SetUpAsync(Address);

        Assert.True(setup.TryAgainVisible);
        Assert.Contains("This device has no key yet.", setup.Message);
    }
}
