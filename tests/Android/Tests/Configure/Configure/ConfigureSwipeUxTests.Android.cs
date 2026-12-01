using Android.Widget;
using Google.Android.Material.MaterialSwitch;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Testing;
using Xunit;
using static Memoria.ToDo.Android.Configure.Tests.ConfigureUxViews;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

[UX("Configure"), Collection(NativeScreenCollection.Name)]
public sealed class ConfigureSwipeUxTests
{
    [Fact]
    public async Task swaps_the_swipe_sides_with_one_switch_and_changes_the_phones_swipe_setting()
    {
        var services = new ConfigureTestServices();
        services.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = true, PublicKey = "ssh-rsa test-key" });
        IConfigureScreen? configured = null;
        await MainThread.InvokeOnMainThreadAsync(() => configured = services.Screen());
        await using var screen = await NativeScreen<ConfigureActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            Assert.True(IsShown(activity, Resource.Id.configure_section_behavior));
            Assert.Equal("Delete", TextOf(activity, Resource.Id.configure_swipe_left_action));
            Assert.Equal("Resolve", TextOf(activity, Resource.Id.configure_swipe_right_action));
            Assert.False(IsShown(activity, Resource.Id.configure_swipe_left_note));
            Assert.True(IsShown(activity, Resource.Id.configure_swipe_right_note));
            Assert.Equal("Reopens resolved tasks", TextOf(activity, Resource.Id.configure_swipe_right_note));
            Assert.Equal("Swipe left deletes. Swipe right resolves, or reopens a resolved task.",
                Find<TextView>(activity, Resource.Id.configure_swipe_description).ContentDescription);
            var swap = Find<MaterialSwitch>(activity, Resource.Id.configure_swap_sides);
            Assert.Equal("Swap sides", swap.Text);
            Assert.False(swap.Checked);
            Assert.False(configured!.PhoneSettings.ResolveSwipesLeft);

            // A MaterialSwitch toggles on click even though nothing handles the click itself, so PerformClick returns false.
            swap.PerformClick();

            Assert.True(swap.Checked);
            Assert.Equal("Resolve", TextOf(activity, Resource.Id.configure_swipe_left_action));
            Assert.Equal("Delete", TextOf(activity, Resource.Id.configure_swipe_right_action));
            Assert.True(IsShown(activity, Resource.Id.configure_swipe_left_note));
            Assert.Equal("Reopens resolved tasks", TextOf(activity, Resource.Id.configure_swipe_left_note));
            Assert.False(IsShown(activity, Resource.Id.configure_swipe_right_note));
            Assert.Equal("Swipe left resolves, or reopens a resolved task. Swipe right deletes.",
                Find<TextView>(activity, Resource.Id.configure_swipe_description).ContentDescription);
            Assert.True(configured.PhoneSettings.ResolveSwipesLeft);
        });
    }
}
