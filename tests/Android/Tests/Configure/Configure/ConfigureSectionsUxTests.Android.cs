using Android.App;
using Android.Widget;
using Google.Android.Material.AppBar;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Android.Configure.Tests.ConfigureUxViews;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

[UX("Configure"), Collection(NativeScreenCollection.Name)]
public sealed class ConfigureSectionsUxTests
{
    private static void AssertOnlyOpen(Activity activity, int open)
    {
        int[] bodies = [Resource.Id.configure_section_behavior, Resource.Id.configure_section_app_identity, Resource.Id.configure_section_sync_settings];
        for (var index = 0; index < bodies.Length; index++)
        {
            Assert.Equal(index == open, IsShown(activity, bodies[index]));
        }
    }

    [Fact]
    public async Task opens_a_new_phone_on_app_identity_and_moves_between_the_sections_one_open_at_a_time()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, PublicKey = null });
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<ConfigureActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.Equal("Configure", Find<MaterialToolbar>(activity, Resource.Id.configure_toolbar).Title);
            Assert.Equal("Behavior", TextOf(activity, Resource.Id.configure_heading_behavior));
            Assert.Equal("App Identity", TextOf(activity, Resource.Id.configure_heading_app_identity));
            Assert.Equal("Sync settings", TextOf(activity, Resource.Id.configure_heading_sync_settings));
            Assert.True(ScreenY(activity, Resource.Id.configure_heading_behavior) < ScreenY(activity, Resource.Id.configure_heading_app_identity));
            Assert.True(ScreenY(activity, Resource.Id.configure_heading_app_identity) < ScreenY(activity, Resource.Id.configure_heading_sync_settings));
            AssertOnlyOpen(activity, open: 1);

            Tap(activity, Resource.Id.configure_heading_sync_settings);
            AssertOnlyOpen(activity, open: 2);

            Tap(activity, Resource.Id.configure_heading_sync_settings);
            AssertOnlyOpen(activity, open: 2);

            Tap(activity, Resource.Id.configure_heading_behavior);
            AssertOnlyOpen(activity, open: 0);
        });

        await screen.RecreateAsync();
        await screen.CheckAsync(activity => AssertOnlyOpen(activity, open: 0));
    }
}
