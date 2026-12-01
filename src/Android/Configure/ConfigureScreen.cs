using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.Configure;

/// <summary>Makes the settings screen.</summary>
public static class ConfigureScreen
{
    /// <summary>
    /// Prepares Configure. Its <see cref="IConfigureScreen.Show"/> asks <paramref name="screens"/> to open
    /// Configure's activity, which sets up and shows sync through <paramref name="sync"/>, changes the deletion delay
    /// through <paramref name="sharedSettings"/>, and the swipe direction in <paramref name="swipeLeftResolves"/>.
    /// Setup clones into a new folder inside <paramref name="clonesFolder"/>, and carries in the selected folder's
    /// tasks through <paramref name="files"/> and <paramref name="repositoryRules"/>, and once more through
    /// <paramref name="repository"/> just before it deletes the old folder. It names a new clone's folder after
    /// <paramref name="time"/>. Throws
    /// <see cref="ArgumentNullException"/> when an argument is null, and <see cref="ArgumentException"/> when
    /// <paramref name="clonesFolder"/> isn't a full path.
    /// </summary>
    public static IConfigureScreen Create(ISharedTaskSettings sharedSettings, OnOffSettingFile swipeLeftResolves, ISyncService sync,
        ISyncedRepository repository, IRepositoryFileRules repositoryRules, IFileSystem files, TimeProvider time, string clonesFolder,
        IScreenOpener screens, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(sharedSettings);
        ArgumentNullException.ThrowIfNull(swipeLeftResolves);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(repositoryRules);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(clonesFolder);
        ArgumentNullException.ThrowIfNull(screens);
        ArgumentNullException.ThrowIfNull(logger);
        if (!Path.IsPathFullyQualified(clonesFolder))
        {
            throw new ArgumentException("The folder new clones go in must be a full path.", nameof(clonesFolder));
        }

        var settings = new ConfigureSettings(sharedSettings, swipeLeftResolves, logger);
        var setup = new ConfigureSetup(sync, repository, new ConfigureCarryIn(repositoryRules, files, logger), files, time, clonesFolder, logger);
        ConfigureServices.Current.Set(new ConfigureParts(settings, setup, logger));
        return new OpeningConfigureScreen(screens, settings);
    }
}
