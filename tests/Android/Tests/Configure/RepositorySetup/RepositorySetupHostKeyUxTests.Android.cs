using Android.Widget;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Android.Configure.Tests.ConfigureUxViews;

namespace Memoria.ToDo.Android.Configure.Tests.RepositorySetup;

[UX("RepositorySetup"), Collection(NativeScreenCollection.Name)]
public sealed class RepositorySetupHostKeyUxTests
{
    private const string Address = "git@git.example.com:tasks.git";

    [Fact]
    public async Task shows_a_custom_hosts_fingerprint_trusts_exactly_that_key_on_accept_and_then_goes_on_with_set_up()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.AcceptedAddresses[Address] = null;
        services.SetupControl.Publish(new FakeSyncSetupState
        {
            IsConfigured = false,
            PublicKey = "ssh-rsa test-key",
            HostKey = new FakeSshHostKey("git.example.com", 22, "ssh-ed25519", "SHA256:offered", CanAccept: true),
        });
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<RepositorySetupActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            services.SetupControl.Failure = new IOException("The host's key isn't trusted");
            Find<EditText>(activity, Resource.Id.configure_repository_address).Text = Address;
            Tap(activity, Resource.Id.configure_repository_set_up);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.True(IsShown(activity, Resource.Id.configure_repository_host_key));
            Assert.Contains("SHA256:offered", TextOf(activity, Resource.Id.configure_repository_host_fingerprint));
            Assert.Contains("isn't trusted", TextOf(activity, Resource.Id.configure_repository_message));
            Assert.False(activity.IsFinishing);
            services.SetupControl.Failure = null;

            Tap(activity, Resource.Id.configure_repository_accept_host_key);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal("SHA256:offered", services.SetupControl.AcceptedFingerprint);
            Assert.False(activity.IsFinishing);

            Tap(activity, Resource.Id.configure_repository_set_up);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(Address, Assert.Single(services.SetupControl.Clones).Address);
            Assert.True(activity.IsFinishing);
        });
    }
}
