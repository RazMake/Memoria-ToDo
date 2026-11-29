using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.Configure;

/// <summary>Makes the settings screen.</summary>
public static class ConfigureScreen
{
    /// <summary>
    /// Prepares Configure. Its <see cref="IConfigureScreen.Show"/> asks <paramref name="screens"/> to open
    /// Configure's activity. Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static IConfigureScreen Create(ISharedTaskSettings sharedSettings, OnOffSettingFile swipeLeftResolves, IScreenOpener screens, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(sharedSettings);
        ArgumentNullException.ThrowIfNull(swipeLeftResolves);
        ArgumentNullException.ThrowIfNull(screens);
        ArgumentNullException.ThrowIfNull(logger);
        var settings = new ConfigureSettings(sharedSettings, swipeLeftResolves, logger);
        ConfigureServices.Current.Set(settings);
        return new OpeningConfigureScreen(screens, settings);
    }
}
