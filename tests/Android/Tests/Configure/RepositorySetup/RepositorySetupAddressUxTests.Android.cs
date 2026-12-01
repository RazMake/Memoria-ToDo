using Android.Widget;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Android.Configure.Tests.ConfigureUxViews;

namespace Memoria.ToDo.Android.Configure.Tests.RepositorySetup;

[UX("RepositorySetup"), Collection(NativeScreenCollection.Name)]
public sealed class RepositorySetupAddressUxTests
{
    private const string Address = "git@example.com:tasks.git";

    [Fact]
    public async Task shows_the_ssh_line_clones_the_typed_address_and_closes_after_the_setup_succeeds()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.AcceptedAddresses[Address] = null;
        services.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, PublicKey = "ssh-rsa test-key" });
        services.Sync.SyncOperation = _ =>
        {
            services.Configured(true);
            return Task.FromResult<ISyncStatus>(new FakeSyncStatus { LastSuccessfulSync = DateTimeOffset.UtcNow });
        };
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<RepositorySetupActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.Equal(
                "Use your repository's SSH address, not its HTTPS one. For example: git@github.com:owner/repository.git.",
                TextOf(activity, Resource.Id.configure_repository_hint));
            Assert.Equal("", TextOf(activity, Resource.Id.configure_repository_address));
            Assert.False(IsShown(activity, Resource.Id.configure_repository_host_key));
            Assert.False(IsShown(activity, Resource.Id.configure_repository_try_again));
            Assert.False(activity.IsFinishing);

            Find<EditText>(activity, Resource.Id.configure_repository_address).Text = Address;
            Tap(activity, Resource.Id.configure_repository_set_up);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(Address, Assert.Single(services.SetupControl.Clones).Address);
            Assert.True(activity.IsFinishing);
        });
    }
}
