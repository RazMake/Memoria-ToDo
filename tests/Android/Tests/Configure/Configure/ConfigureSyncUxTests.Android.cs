using Android.Views;
using Android.Widget;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Android.Configure.Tests.ConfigureUxViews;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

[UX("Configure"), Collection(NativeScreenCollection.Name)]
public sealed class ConfigureSyncUxTests
{
    private const string Address = "git@example.com:tasks.git";

    private static readonly int[] SetupButtons =
    [
        Resource.Id.configure_save_device_name, Resource.Id.configure_generate_key, Resource.Id.configure_show_key,
        Resource.Id.configure_share_key, Resource.Id.configure_copy_key, Resource.Id.configure_change_repository,
        Resource.Id.configure_sync_now, Resource.Id.configure_try_again,
    ];

    [Fact]
    public async Task shows_the_repository_and_a_failing_sync_on_a_configured_phone_runs_sync_now_and_saves_a_new_deletion_delay()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = true, PublicKey = "ssh-rsa test-key", RepositoryAddress = Address });
        services.Sync.Publish(new FakeSyncStatus
        {
            State = SyncState.Error,
            Failure = SyncFailure.Connection,
            Details = "The host rejected the key",
            LastSuccessfulSync = DateTimeOffset.UtcNow,
            HasPendingChanges = true,
        });
        var pass = new TaskCompletionSource<ISyncStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        services.Sync.SyncOperation = _ => pass.Task;
        var passEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            services.Screen();
            var setup = ConfigureServices.Current.Get().Setup;
            var sawBusy = false;
            setup.Changed += (_, _) =>
            {
                sawBusy |= setup.Busy;
                if (sawBusy && !setup.Busy)
                {
                    passEnded.TrySetResult();
                }
            };
        });
        await using var screen = await NativeScreen<ConfigureActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.True(IsShown(activity, Resource.Id.configure_section_sync_settings));
            Assert.Equal(Address, TextOf(activity, Resource.Id.configure_repository));
            Assert.Equal("Change", TextOf(activity, Resource.Id.configure_change_repository));
            Assert.True(IsShown(activity, Resource.Id.configure_sync_status));
            var status = TextOf(activity, Resource.Id.configure_sync_status);
            Assert.Contains("Last successful sync:", status);
            Assert.Contains("Changes wait to be synced.", status);
            Assert.Contains("The host rejected the key", status);
            Assert.True(IsShown(activity, Resource.Id.configure_sync_now));
            Assert.Equal("7", TextOf(activity, Resource.Id.configure_deletion_delay));

            Tap(activity, Resource.Id.configure_sync_now);
        });

        // While the pass runs, every button that uses the setup waits, shown or not; the delay's Save doesn't use it.
        await screen.CheckAsync(activity =>
        {
            Assert.Equal(1, services.Sync.SyncCount);
            foreach (var id in SetupButtons)
            {
                Assert.False(Find<View>(activity, id).Enabled, $"Button {activity.Resources!.GetResourceEntryName(id)} stays enabled while a pass runs.");
            }

            Assert.True(Find<View>(activity, Resource.Id.configure_save_delay).Enabled);
        });

        pass.SetResult(services.Sync.Status);
        await passEnded.Task.WaitAsync(TestWait.ForSignal);

        await screen.CheckAsync(activity =>
        {
            foreach (var id in SetupButtons)
            {
                Assert.True(Find<View>(activity, id).Enabled, $"Button {activity.Resources!.GetResourceEntryName(id)} stays disabled after the pass ended.");
            }

            Assert.Contains("The host rejected the key", TextOf(activity, Resource.Id.configure_message));
            Find<EditText>(activity, Resource.Id.configure_deletion_delay).Text = "14";
            Tap(activity, Resource.Id.configure_save_delay);
            Assert.Equal(14, services.Shared.DeletionDelayDays);
        });
    }
}
