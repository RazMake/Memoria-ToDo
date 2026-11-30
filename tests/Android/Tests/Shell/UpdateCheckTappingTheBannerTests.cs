using System.Net;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// What a tap on the update banner does: ask for the permission to install apps, or download the APK, check it, and hand it
/// to Android's installer. A fake GitHub, a fake file system for the cache folder, and a fake installer stand for the rest.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class UpdateCheck_tapping_the_banner
{
    private static readonly byte[] ApkBytes = "the new apk"u8.ToArray();

    private static async Task<ShellWorld> WorldOffering(FakeAsset? asset = null, bool mayInstall = true)
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.Installer.MayInstallApps = mayInstall;
        world.GitHub.Releases.Add(new FakeRelease("android-v1.4.0", [asset ?? new FakeAsset("memoria.apk", ApkBytes)]));
        world.ScreenStarts();
        await world.UpdatesIdle();
        return world;
    }

    private static async Task Tap(ShellWorld world)
    {
        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();
    }

    private static void AssertGivenUp(ShellWorld world, int loggedBefore)
    {
        Assert.Empty(world.Installer.Installs);
        Assert.Null(world.TaskView.CurrentBanner);
        Assert.Single(world.Log.After(loggedBefore), entry => entry.Level == LogEventLevel.Warning);
        Assert.Empty(world.Files.ListFiles(ShellWorld.CacheFolder));
    }

    [Fact]
    public async Task opens_androids_setting_and_downloads_nothing_when_the_app_may_not_install_apps_yet()
    {
        var world = await WorldOffering(mayInstall: false);

        await Tap(world);

        Assert.Equal(1, world.Installer.SettingOpened);
        Assert.Equal(0, world.GitHub.Downloads);
        Assert.Empty(world.Installer.Installs);
    }

    [Fact]
    public async Task keeps_the_banner_when_it_opens_the_setting()
    {
        var world = await WorldOffering(mayInstall: false);

        await Tap(world);

        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal("Version 1.4.0 is available", banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
    }

    [Fact]
    public async Task installs_on_the_next_tap_once_the_user_has_allowed_it()
    {
        var world = await WorldOffering(mayInstall: false);
        await Tap(world);

        world.Installer.MayInstallApps = true;
        await Tap(world);

        var install = Assert.Single(world.Installer.Installs);
        Assert.Equal(ApkBytes, install.Content);
    }

    [Fact]
    public async Task does_not_open_the_setting_when_the_app_may_install_apps()
    {
        var world = await WorldOffering();

        await Tap(world);

        Assert.Equal(0, world.Installer.SettingOpened);
    }

    [Fact]
    public async Task downloads_the_apk_into_the_cache_folder_and_hands_it_to_the_installer()
    {
        var world = await WorldOffering();

        await Tap(world);

        var install = Assert.Single(world.Installer.Installs);
        Assert.Equal(ApkBytes, install.Content);
        Assert.StartsWith(ShellWorld.CacheFolder, install.Path);
        Assert.Equal(1, world.GitHub.Downloads);
    }

    [Fact]
    public async Task says_it_is_downloading_with_no_action_until_the_download_ends()
    {
        var world = await WorldOffering();
        var held = world.GitHub.HoldDownloads();

        world.TaskView.CurrentBanner!.Act!();

        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal("Downloading version 1.4.0…", banner.Text);
        Assert.Null(banner.ActionLabel);
        Assert.Null(banner.Act);
        Assert.Empty(world.Installer.Installs);

        held.SetResult();
        await world.UpdatesIdle();
    }

    [Fact]
    public async Task offers_the_install_again_after_the_handoff_since_shell_cannot_learn_whether_it_happened()
    {
        var world = await WorldOffering();

        await Tap(world);

        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal("Version 1.4.0 is available", banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
        Assert.NotNull(banner.Act);
    }

    [Fact]
    public async Task replaces_any_older_download_so_only_the_new_apk_is_kept()
    {
        var world = await WorldOffering();
        var old = Path.Combine(ShellWorld.CacheFolder, "old.apk");
        world.Files.WriteFile(old, "an older download"u8);

        await Tap(world);

        var install = Assert.Single(world.Installer.Installs);
        Assert.Equal([install.Path], world.Files.ListFiles(ShellWorld.CacheFolder));
        Assert.False(world.Files.FileExists(old));
    }

    [Fact]
    public async Task hands_over_an_apk_whose_digest_matches()
    {
        var world = await WorldOffering(new FakeAsset("memoria.apk", ApkBytes, Digest: FakeAsset.DigestOf(ApkBytes)));

        await Tap(world);

        Assert.Single(world.Installer.Installs);
    }

    [Fact]
    public async Task gives_up_when_the_size_is_not_the_one_github_reports()
    {
        var world = await WorldOffering(new FakeAsset("memoria.apk", ApkBytes, ReportedSize: ApkBytes.Length + 1));
        var logged = world.Log.Events.Count;

        await Tap(world);

        AssertGivenUp(world, logged);
    }

    [Fact]
    public async Task gives_up_when_the_digest_does_not_match()
    {
        var wrong = FakeAsset.DigestOf("other bytes"u8.ToArray());
        var world = await WorldOffering(new FakeAsset("memoria.apk", ApkBytes, Digest: wrong));
        var logged = world.Log.Events.Count;

        await Tap(world);

        AssertGivenUp(world, logged);
    }

    [Fact]
    public async Task gives_up_when_the_download_is_refused()
    {
        var world = await WorldOffering();
        world.GitHub.DownloadStatus = HttpStatusCode.NotFound;
        var logged = world.Log.Events.Count;

        await Tap(world);

        AssertGivenUp(world, logged);
    }

    [Fact]
    public async Task gives_up_when_the_network_fails_during_the_download()
    {
        var world = await WorldOffering();
        world.GitHub.ThrowOnSend = new HttpRequestException("The connection dropped.");
        var logged = world.Log.Events.Count;

        await Tap(world);

        AssertGivenUp(world, logged);
    }

    [Fact]
    public async Task starts_one_download_when_the_banner_is_tapped_twice_before_it_changes()
    {
        var world = await WorldOffering();
        var banner = world.TaskView.CurrentBanner!;
        var held = world.GitHub.HoldDownloads();

        banner.Act!();
        banner.Act!();
        held.SetResult();
        await world.UpdatesIdle();

        Assert.Equal(1, world.GitHub.Downloads);
        Assert.Single(world.Installer.Installs);
    }

    [Fact]
    public async Task checks_nothing_more_in_the_process_after_a_failed_download_and_offers_the_version_again_in_the_next_process()
    {
        var world = await WorldOffering();
        world.GitHub.DownloadStatus = HttpStatusCode.NotFound;
        await Tap(world);
        Assert.Null(world.TaskView.CurrentBanner);
        world.ScreenLeavesFront();

        world.Time.Advance(TimeSpan.FromDays(2));
        world.ScreenStarts();
        await world.UpdatesIdle();
        Assert.Equal([1], world.GitHub.ListedPages);
        Assert.Null(world.TaskView.CurrentBanner);

        var next = new ShellWorld(installedVersion: "1.3.0", files: world.Files, time: world.Time);
        next.GitHub.Releases.Add(new FakeRelease("android-v1.4.0", [new FakeAsset("memoria.apk", ApkBytes)]));
        next.ScreenStarts();
        await next.UpdatesIdle();

        Assert.Equal([1], next.GitHub.ListedPages);
        Assert.Equal("Version 1.4.0 is available", next.TaskView.CurrentBanner?.Text);
    }

    [Fact]
    public async Task logs_one_warning_with_the_exception_keeps_the_banner_and_does_not_crash_when_opening_the_install_setting_throws()
    {
        var world = await WorldOffering(mayInstall: false);
        var failure = new InvalidOperationException("No screen shows the setting.");
        world.Installer.OpenSettingFailure = failure;
        var logged = world.Log.Events.Count;

        var thrown = Record.Exception(() => world.TaskView.CurrentBanner!.Act!());
        await world.UpdatesIdle();

        Assert.Null(thrown);
        var warning = Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Warning);
        Assert.True(warning.HasException(failure));
        var banner = world.TaskView.CurrentBanner;
        Assert.NotNull(banner);
        Assert.Equal("Version 1.4.0 is available", banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
        Assert.Equal(0, world.GitHub.Downloads);
    }

    [Fact]
    public async Task tries_to_open_the_install_setting_again_on_a_later_tap_after_it_threw()
    {
        var world = await WorldOffering(mayInstall: false);
        world.Installer.OpenSettingFailure = new InvalidOperationException("No screen shows the setting.");
        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();
        Assert.Equal(1, world.Installer.SettingOpened);

        world.Installer.OpenSettingFailure = null;
        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();

        Assert.Equal(2, world.Installer.SettingOpened);
        Assert.Equal("Version 1.4.0 is available", world.TaskView.CurrentBanner?.Text);
    }

    [Fact]
    public async Task logs_the_download_at_information_and_no_warning_when_it_succeeds()
    {
        var world = await WorldOffering();
        var logged = world.Log.Events.Count;

        await Tap(world);

        Assert.NotEmpty(world.Log.After(logged).At(LogEventLevel.Information));
        world.Log.After(logged).AssertNoProblems();
    }
}
