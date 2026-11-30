using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Checks this repository's GitHub Releases when one of the app's screens starts, at most once a day, and shows a newer
/// Android release as a banner in Task View. A tap on the banner asks for the permission to install apps, or downloads the
/// APK and hands it to Android's installer while a screen is started; a download that ends with none keeps the file for
/// a tap to hand over. One check or download runs at a time, off the screen's thread.
/// </summary>
internal sealed class UpdateCheck
{
    private static readonly TimeSpan Every = TimeSpan.FromHours(24);

    private readonly ITaskViewScreen _taskView;
    private readonly LastCheckFile _lastCheck;
    private readonly HttpClient _github;
    private readonly ApkDownload _download;
    private readonly IApkInstaller _installer;
    private readonly ReleaseVersion _installed;
    private readonly TimeProvider _time;
    private readonly StartedScreens _screens;
    private readonly Serilog.ILogger _logger;
    private readonly Action<Action> _post;
    private readonly Lock _gate = new();
    private Task _busy = Task.CompletedTask;
    private bool _offered;
    private string? _keptApk;

    private UpdateCheck(
        ITaskViewScreen taskView, LastCheckFile lastCheck, HttpClient github, ApkDownload download, IApkInstaller installer,
        ReleaseVersion installed, TimeProvider time, StartedScreens screens, Serilog.ILogger logger, Action<Action> post)
    {
        _taskView = taskView;
        _lastCheck = lastCheck;
        _github = github;
        _download = download;
        _installer = installer;
        _installed = installed;
        _time = time;
        _screens = screens;
        _logger = logger;
        _post = post;
    }

    public static UpdateCheck Create(
        ITaskViewScreen taskView, HttpClient github, IApkInstaller installer, IFileSystem files, string deviceFolder,
        ReleaseVersion installed, TimeProvider time, StartedScreens screens, Serilog.ILogger logger, Action<Action> post) =>
        new(taskView, new LastCheckFile(files, Path.Combine(deviceFolder, "last-update-check.txt"), logger), github,
            new ApkDownload(github, files), installer, installed, time, screens, logger, post);

    /// <summary>Completes when no check or download runs.</summary>
    public Task Idle
    {
        get { lock (_gate) { return _busy; } }
    }

    /// <summary>One of the app's screens started: checks now, unless a check or download runs, an update was offered in this process, or the last check was less than 24 hours ago.</summary>
    public void ScreenStarted()
    {
        lock (_gate)
        {
            if (_offered)
            {
                _logger.Debug("A screen started after an update was offered in this process, so no new check starts");
                return;
            }

            if (!_busy.IsCompleted)
            {
                _logger.Debug("A screen started while an update check or download runs, so no new check starts");
                return;
            }

            _busy = Task.Run(CheckIfDueAsync);
        }
    }

    private async Task CheckIfDueAsync()
    {
        var now = _time.GetUtcNow();
        if (_lastCheck.Read() is { } last && last <= now && now - last < Every)
        {
            _logger.Debug("No update check, since the last one was at {Last}", last);
            return;
        }

        _logger.Information("Checking for updates");
        UpdateOffer? offer;
        try
        {
            offer = await AndroidReleases.NewestAsync(_github, _logger);
        }
        catch (Exception failure)
        {
            _logger.Warning(failure, "The update check failed, so it waits for the next day's check");
            _lastCheck.Write(_time.GetUtcNow());
            return;
        }

        if (offer is null || offer.Version.CompareTo(_installed) <= 0)
        {
            _logger.Information("No update is available");
            _lastCheck.Write(_time.GetUtcNow());
            return;
        }

        // No time is kept for an offer, so the next process offers it again, and this process checks no more.
        lock (_gate) { _offered = true; }
        _logger.Information("Version {Version} is available", offer.Label);
        _taskView.ShowBanner(AvailableBanner(offer));
    }

    private TaskViewBanner AvailableBanner(UpdateOffer offer) =>
        new($"Version {offer.Label} is available", "Install", () => Tapped(offer));

    private TaskViewBanner ReadyBanner(UpdateOffer offer) =>
        new($"Version {offer.Label} is ready to install", "Install", () => Tapped(offer));

    private void Tapped(UpdateOffer offer)
    {
        if (!_installer.MayInstallApps)
        {
            _logger.Information("The app may not install apps yet, so Android's setting for it opens");
            try
            {
                _installer.OpenInstallSetting();
            }
            catch (Exception failure)
            {
                _logger.Warning(failure, "Opening Android's setting for installing apps failed, so the banner stays for another tap");
            }

            return;
        }

        lock (_gate)
        {
            if (!_busy.IsCompleted)
            {
                _logger.Debug("The banner was tapped while an update check or download runs, so the tap is ignored");
                return;
            }

            if (_keptApk is null)
                _taskView.ShowBanner(new TaskViewBanner($"Downloading version {offer.Label}…", null, null));
            _busy = Task.Run(() => InstallAsync(offer));
        }
    }

    // The APK is handed to Android's installer only while a screen is started, since Android may refuse to open a screen
    // for a process with none. Otherwise the verified file is kept, for a tap on the ready banner to hand over. The count and
    // the handoff are one step posted to the main thread, where Android reports starts and stops, so a stop can't fall between them.
    private async Task InstallAsync(UpdateOffer offer)
    {
        try
        {
            string? apk;
            lock (_gate) { apk = _keptApk; }
            if (apk is null)
            {
                _logger.Information("Downloading version {Version}", offer.Label);
                apk = await _download.DownloadAsync(offer, _installer.DownloadFolder);
            }

            var handed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            _post(() =>
            {
                try
                {
                    KeepOrHandOver(offer, apk);
                    handed.SetResult();
                }
                catch (Exception failure)
                {
                    handed.SetException(failure);
                }
            });
            await handed.Task;
        }
        catch (Exception failure)
        {
            _logger.Warning(failure, "Updating to version {Version} failed, so no more updates are offered in this process", offer.Label);
            _taskView.ShowBanner(null);
        }
    }

    private void KeepOrHandOver(UpdateOffer offer, string apk)
    {
        if (!_screens.AnyStarted)
        {
            lock (_gate) { _keptApk = apk; }
            _logger.Information("Version {Version} is downloaded and kept, since no screen is started to hand it to Android's installer", offer.Label);
            _taskView.ShowBanner(ReadyBanner(offer));
            return;
        }

        lock (_gate) { _keptApk = null; }
        _installer.Install(apk);
        _logger.Information("Handed version {Version} to Android's installer", offer.Label);
        // Shell can't learn whether the user installed it, so the banner offers the install again.
        _taskView.ShowBanner(AvailableBanner(offer));
    }
}
