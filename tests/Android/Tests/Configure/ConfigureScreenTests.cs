using Memoria.ToDo.Android.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Configure.Tests;

[Unit]
[Collection(ConfigureServicesCollection.Name)]
public sealed class ConfigureScreen_creating_and_showing
{
    private const string ConfigureActivity = "memoria.todo.configure.ConfigureActivity";

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void rejects_each_null_argument(int index)
    {
        var s = new ConfigureTestServices();
        var swipe = new OnOffSettingFile(s.Files, s.SwipeFile, false, "Swipe", Serilog.Core.Logger.None);
        var opener = new RecordingScreenOpener();
        var logger = s.Log.CreateLogger();

        Assert.Throws<ArgumentNullException>(() => ConfigureScreen.Create(
            index == 0 ? null! : s.Shared, index == 1 ? null! : swipe, index == 2 ? null! : s.Sync,
            index == 3 ? null! : s.Repository, index == 4 ? null! : s.Rules, index == 5 ? null! : s.Files,
            index == 6 ? null! : s.Time, index == 7 ? null! : s.ClonesFolder,
            index == 8 ? null! : opener, index == 9 ? null! : logger));
    }

    [Fact]
    public void rejects_a_clones_folder_that_is_not_a_full_path()
    {
        var s = new ConfigureTestServices();
        var swipe = new OnOffSettingFile(s.Files, s.SwipeFile, false, "Swipe", Serilog.Core.Logger.None);

        Assert.Throws<ArgumentException>(() => ConfigureScreen.Create(
            s.Shared, swipe, s.Sync, s.Repository, s.Rules, s.Files, s.Time, Path.Combine("clones", "relative"),
            new RecordingScreenOpener(), s.Log.CreateLogger()));
    }

    [Fact]
    public void opens_the_configure_activity_once_per_show()
    {
        var opener = new RecordingScreenOpener();
        var screen = ConfigureTestServices.Create(opener, new InMemoryLogSink().CreateLogger());

        screen.Show();
        Assert.Equal([ConfigureActivity], opener.Opened);

        screen.Show();
        Assert.Equal([ConfigureActivity, ConfigureActivity], opener.Opened);
    }

    [Fact]
    public void writes_nothing_at_information_or_above()
    {
        var sink = new InMemoryLogSink();

        ConfigureTestServices.Create(new RecordingScreenOpener(), sink.CreateLogger()).Show();

        sink.Events.AssertNothingAtInformationOrAbove();
    }
}
