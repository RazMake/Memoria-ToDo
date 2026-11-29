using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Configure.Tests;

internal static class ConfigureTestServices
{
    public static IConfigureScreen Create(RecordingScreenOpener opener, Serilog.ILogger logger)
    {
        var files = new FakeFileSystem();
        var setting = new OnOffSettingFile(files, Path.Combine(Path.GetTempPath(), "android-configure-tests", "swipe"),
            false, "Swipe", Serilog.Core.Logger.None);
        return ConfigureScreen.Create(new FakeSharedTaskSettings(), setting, opener, logger);
    }
}
