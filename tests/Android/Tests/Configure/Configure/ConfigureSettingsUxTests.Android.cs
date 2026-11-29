using Android.Widget;
using Google.Android.Material.MaterialSwitch;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests.Configure;

[UX("Configure"), Collection(NativeScreenCollection.Name)]
public sealed class ConfigureSettingsUxTests
{
    [Fact]
    public async Task changes_the_shared_deletion_delay_and_the_phone_only_swipe_direction()
    {
        var shared = new FakeSharedTaskSettings();
        var files = new FakeFileSystem();
        var logger = new InMemoryLogSink().CreateLogger();
        IConfigureScreen? configured = null;
        await MainThread.InvokeOnMainThreadAsync(() =>
            configured = ConfigureScreen.Create(shared,
                new OnOffSettingFile(files, Path.Combine(Path.GetTempPath(), "phone-swipe"), false, "Swipe", logger),
                new RecordingScreenOpener(), logger));
        await using var screen = await NativeScreen<ConfigureActivity>.ShowAsync();
        await screen.CheckAsync(activity =>
        {
            var days = Assert.IsAssignableFrom<EditText>(activity.FindViewById(Resource.Id.configure_deletion_delay));
            Assert.Equal("7", days.Text);
            days.Text = "14";
            Assert.True(activity.FindViewById<Button>(Resource.Id.configure_save_delay)!.PerformClick());
            Assert.Equal(14, shared.DeletionDelayDays);
            var swipe = Assert.IsType<MaterialSwitch>(activity.FindViewById(Resource.Id.configure_swipe_left));
            Assert.False(swipe.Checked);
            swipe.PerformClick();
            Assert.True(swipe.Checked);
            Assert.True(configured!.PhoneSettings.ResolveSwipesLeft);
        });
    }
}
