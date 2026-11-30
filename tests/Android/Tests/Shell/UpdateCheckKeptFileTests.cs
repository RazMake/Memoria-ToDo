using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// Shell hands the APK to Android's installer only while one of the app's screens is started. A download that ends with no
/// screen started keeps the verified file and says it is ready to install, and a tap on that banner hands the file off
/// without downloading again. A screen start never hands off by itself, and the kept file serves only this process.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class UpdateCheck_when_the_download_ends_with_no_screen_started
{
    private static readonly byte[] ApkBytes = "the new apk"u8.ToArray();

    private const string Available = "Version 1.4.0 is available";
    private const string Ready = "Version 1.4.0 is ready to install";

    private static ShellWorld NewProcess(FakeFileSystem? files = null, FakeTimeProvider? time = null)
    {
        var world = new ShellWorld(installedVersion: "1.3.0", files: files, time: time);
        world.GitHub.Releases.Add(new FakeRelease("android-v1.4.0", [new FakeAsset("memoria.apk", ApkBytes)]));
        return world;
    }

    /// <summary>The check offered the version while a screen was started, and the user tapped Install, whose download is held.</summary>
    private static async Task<(ShellWorld World, TaskCompletionSource Download)> TappedWhileDownloading()
    {
        var world = NewProcess();
        world.ScreenStarts();
        await world.UpdatesIdle();
        var download = world.GitHub.HoldDownloads();
        world.TaskView.CurrentBanner!.Act!();
        return (world, download);
    }

    /// <summary>The download ended after the user left: the file is kept, and the banner says it is ready.</summary>
    private static async Task<ShellWorld> WorldWithKeptFile()
    {
        var (world, download) = await TappedWhileDownloading();
        world.ScreenLeavesFront();
        download.SetResult();
        await world.UpdatesIdle();
        return world;
    }

    private static async Task Tap(ShellWorld world)
    {
        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();
    }

    // The download ends

    [Fact]
    public async Task hands_the_file_over_at_once_when_it_ends_while_a_screen_is_started_and_offers_the_install_again()
    {
        var (world, download) = await TappedWhileDownloading();
        world.ScreenStarts(ShellWorld.AddActivity);
        world.ScreenStops();

        download.SetResult();
        await world.UpdatesIdle();

        var install = Assert.Single(world.Installer.Installs);
        Assert.Equal(ApkBytes, install.Content);
        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal(Available, banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
    }

    [Fact]
    public async Task keeps_the_verified_file_and_hands_nothing_over_when_it_ends_with_no_screen_started()
    {
        var world = await WorldWithKeptFile();

        Assert.Empty(world.Installer.Installs);
        var kept = Assert.Single(world.Files.ListFiles(ShellWorld.CacheFolder));
        Assert.Equal(ApkBytes, world.Files.ReadFile(kept));
    }

    [Fact]
    public async Task says_the_version_is_ready_to_install_with_the_install_action_when_it_ends_with_no_screen_started()
    {
        var world = await WorldWithKeptFile();

        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal(Ready, banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
        Assert.NotNull(banner.Act);
    }

    [Fact]
    public async Task counts_a_screen_that_android_is_recreating_as_started_when_the_download_ends()
    {
        var (world, download) = await TappedWhileDownloading();
        world.ScreenStops(recreating: true);

        download.SetResult();
        await world.UpdatesIdle();

        Assert.Single(world.Installer.Installs);
    }

    // The handoff is posted to the main thread, where screen starts and stops are reported

    [Fact]
    public async Task keeps_the_file_and_says_it_is_ready_when_the_last_screen_stops_before_the_posted_handoff_runs()
    {
        var (world, download) = await TappedWhileDownloading();
        world.MainThread.Queue();
        download.SetResult();
        await world.MainThread.Posted();
        world.ScreenStops();

        world.MainThread.RunPosted();
        await world.UpdatesIdle();

        Assert.Empty(world.Installer.Installs);
        var kept = Assert.Single(world.Files.ListFiles(ShellWorld.CacheFolder));
        Assert.Equal(ApkBytes, world.Files.ReadFile(kept));
        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal(Ready, banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
    }

    [Fact]
    public async Task hands_the_file_over_when_a_screen_starts_before_the_posted_handoff_runs_after_it_ended_with_none_started()
    {
        var (world, download) = await TappedWhileDownloading();
        world.ScreenLeavesFront();
        world.MainThread.Queue();
        download.SetResult();
        await world.MainThread.Posted();
        world.ScreenStarts();

        world.MainThread.RunPosted();
        await world.UpdatesIdle();

        var install = Assert.Single(world.Installer.Installs);
        Assert.Equal(ApkBytes, install.Content);
    }

    [Fact]
    public async Task hands_nothing_over_and_keeps_the_ready_banner_when_the_last_screen_stops_before_the_posted_handoff_of_a_tap_runs()
    {
        var world = await WorldWithKeptFile();
        world.ScreenStarts();
        world.MainThread.Queue();
        world.TaskView.CurrentBanner!.Act!();
        await world.MainThread.Posted();
        world.ScreenStops();

        world.MainThread.RunPosted();
        await world.UpdatesIdle();

        Assert.Empty(world.Installer.Installs);
        Assert.Equal(Ready, world.TaskView.CurrentBanner?.Text);
        Assert.Equal(1, world.GitHub.Downloads);
    }

    // The tap on the ready banner

    [Fact]
    public async Task hands_the_kept_file_over_on_the_tap_without_downloading_again_and_offers_the_install_again()
    {
        var world = await WorldWithKeptFile();
        world.ScreenStarts();

        await Tap(world);

        Assert.Equal(1, world.GitHub.Downloads);
        var install = Assert.Single(world.Installer.Installs);
        Assert.Equal(ApkBytes, install.Content);
        Assert.StartsWith(ShellWorld.CacheFolder, install.Path);
        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal(Available, banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
    }

    [Fact]
    public async Task opens_androids_setting_and_keeps_the_ready_banner_when_the_app_may_not_install_apps_yet()
    {
        var world = await WorldWithKeptFile();
        world.Installer.MayInstallApps = false;
        world.ScreenStarts();

        await Tap(world);

        Assert.Equal(1, world.Installer.SettingOpened);
        Assert.Empty(world.Installer.Installs);
        Assert.Equal(1, world.GitHub.Downloads);
        Assert.Equal(Ready, world.TaskView.CurrentBanner?.Text);
    }

    [Fact]
    public async Task hands_the_kept_file_over_on_the_next_tap_once_the_user_has_allowed_it()
    {
        var world = await WorldWithKeptFile();
        world.Installer.MayInstallApps = false;
        world.ScreenStarts();
        await Tap(world);

        world.Installer.MayInstallApps = true;
        await Tap(world);

        Assert.Single(world.Installer.Installs);
        Assert.Equal(1, world.GitHub.Downloads);
    }

    [Fact]
    public async Task logs_one_warning_with_the_exception_removes_the_banner_and_keeps_the_file_when_the_handoff_throws()
    {
        var world = await WorldWithKeptFile();
        world.Installer.InstallFailure = new InvalidOperationException("No app opens the APK.");
        world.ScreenStarts();
        var logged = world.Log.Events.Count;

        await Tap(world);

        var warning = Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Warning);
        Assert.True(warning.HasException(world.Installer.InstallFailure));
        Assert.Null(world.TaskView.CurrentBanner);
        var kept = Assert.Single(world.Files.ListFiles(ShellWorld.CacheFolder));
        Assert.Equal(ApkBytes, world.Files.ReadFile(kept));
        Assert.Equal(1, world.GitHub.Downloads);
    }

    [Fact]
    public async Task shows_no_banner_and_checks_nothing_more_for_the_rest_of_the_process_after_the_handoff_of_the_kept_file_threw()
    {
        var world = await WorldWithKeptFile();
        world.Installer.InstallFailure = new InvalidOperationException("No app opens the APK.");
        world.ScreenStarts();
        await Tap(world);
        world.ScreenLeavesFront();

        world.Time.Advance(TimeSpan.FromDays(2));
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Null(world.TaskView.CurrentBanner);
        Assert.Equal([1], world.GitHub.ListedPages);
    }

    // A screen start

    [Theory]
    [InlineData(ShellWorld.AddActivity)]
    [InlineData(ShellWorld.TaskViewActivity)]
    [InlineData(ShellWorld.ConfigureActivity)]
    [InlineData("entry")]
    public async Task hands_nothing_over_by_itself_when_a_screen_starts_and_the_banner_stays_ready_to_install(string screen)
    {
        var world = await WorldWithKeptFile();

        world.ScreenStarts(screen == "entry" ? ShellWorld.EntryActivity : screen);
        await world.UpdatesIdle();

        Assert.Empty(world.Installer.Installs);
        Assert.Equal(Ready, world.TaskView.CurrentBanner?.Text);
    }

    // The next process

    [Fact]
    public async Task offers_the_version_again_in_the_next_process_and_downloads_it_again_on_the_tap()
    {
        var world = await WorldWithKeptFile();

        var next = NewProcess(world.Files, world.Time);
        next.ScreenStarts();
        await next.UpdatesIdle();
        Assert.Equal(Available, next.TaskView.CurrentBanner?.Text);
        Assert.Equal([1], next.GitHub.ListedPages);

        await Tap(next);

        Assert.Equal(1, next.GitHub.Downloads);
        Assert.Single(next.Installer.Installs);
    }
}
