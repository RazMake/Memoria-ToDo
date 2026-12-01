using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Android.Configure.Tests.ConfigureUxViews;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

[UX("Configure"), Collection(NativeScreenCollection.Name)]
public sealed class ConfigureKeyUxTests
{
    [Fact]
    public async Task makes_the_key_without_showing_it_then_shows_and_hides_it_and_keeps_that_through_a_rotation()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false, PublicKey = null });
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<ConfigureActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.True(IsShown(activity, Resource.Id.configure_section_app_identity));
            Assert.True(IsShown(activity, Resource.Id.configure_generate_key));
            Assert.False(IsShown(activity, Resource.Id.configure_show_key));
            Assert.False(IsShown(activity, Resource.Id.configure_share_key));
            Assert.False(IsShown(activity, Resource.Id.configure_copy_key));
            Tap(activity, Resource.Id.configure_generate_key);
        });

        await screen.CheckAsync(activity =>
        {
            Assert.Equal(1, services.SetupControl.GenerateCount);
            Assert.False(IsShown(activity, Resource.Id.configure_generate_key));
            Assert.True(IsShown(activity, Resource.Id.configure_show_key));
            Assert.True(IsShown(activity, Resource.Id.configure_share_key));
            Assert.True(IsShown(activity, Resource.Id.configure_copy_key));
            Assert.Equal("Show key", TextOf(activity, Resource.Id.configure_show_key));
            Assert.False(IsShown(activity, Resource.Id.configure_public_key));

            Tap(activity, Resource.Id.configure_show_key);

            Assert.True(IsShown(activity, Resource.Id.configure_public_key));
            Assert.Equal(services.SetupControl.State.PublicKey, TextOf(activity, Resource.Id.configure_public_key));
            Assert.Equal("Hide key", TextOf(activity, Resource.Id.configure_show_key));
        });

        await screen.RecreateAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.True(IsShown(activity, Resource.Id.configure_public_key));
            Assert.Equal("Hide key", TextOf(activity, Resource.Id.configure_show_key));

            Tap(activity, Resource.Id.configure_show_key);

            Assert.False(IsShown(activity, Resource.Id.configure_public_key));
            Assert.Equal("Show key", TextOf(activity, Resource.Id.configure_show_key));
        });
    }
}
