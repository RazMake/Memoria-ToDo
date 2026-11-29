using Android.Views;
using Android.Widget;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

[UX("Configure"), Collection(NativeScreenCollection.Name)]
public sealed class ConfigureSetupUxTests
{
    private const string Address = "git@example.com:tasks.git";

    [Fact]
    public async Task generates_the_key_takes_the_address_sets_up_and_shows_the_sync_status()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.AcceptedAddresses[Address] = null;
        services.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        services.Sync.SyncOperation = _ =>
        {
            services.Configured(true);
            var status = new FakeSyncStatus { LastSuccessfulSync = DateTimeOffset.UtcNow };
            services.Sync.Publish(status);
            return Task.FromResult<ISyncStatus>(status);
        };
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<ConfigureActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.Equal(ViewStates.Gone, activity.FindViewById(Resource.Id.configure_sync_status)!.Visibility);
            Assert.True(activity.FindViewById<Button>(Resource.Id.configure_generate_key)!.PerformClick());
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(services.SetupControl.State.PublicKey, activity.FindViewById<TextView>(Resource.Id.configure_public_key)!.Text);
            activity.FindViewById<EditText>(Resource.Id.configure_address)!.Text = Address;
            Assert.True(activity.FindViewById<Button>(Resource.Id.configure_set_up)!.PerformClick());
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(Address, Assert.Single(services.SetupControl.Clones).Address);
            var status = activity.FindViewById<TextView>(Resource.Id.configure_sync_status)!;
            Assert.Equal(ViewStates.Visible, status.Visibility);
            Assert.Contains("Last successful sync:", status.Text);
        });
    }
}
