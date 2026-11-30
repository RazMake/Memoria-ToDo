using System.Net.Http.Headers;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>Update-check edge cases: a time file that can't be saved, and an installer handoff that throws.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class UpdateCheck_when_the_device_or_installer_fails
{
    private static readonly byte[] ApkBytes = "the new apk"u8.ToArray();

    private static ShellWorld WorldOffering(bool newer = true)
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.Add(new FakeRelease(newer ? "android-v1.4.0" : "android-v1.3.0", [new FakeAsset("memoria.apk", ApkBytes)]));
        return world;
    }

    [Fact]
    public async Task logs_one_warning_when_the_time_cannot_be_saved_after_a_check_that_found_nothing_newer()
    {
        var world = WorldOffering(newer: false);
        world.Files.FailWritesUnder(ShellWorld.DeviceFolder);

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task still_shows_the_result_and_logs_no_warning_for_an_offer_since_it_saves_no_time()
    {
        var world = WorldOffering();
        world.Files.FailWritesUnder(ShellWorld.DeviceFolder);

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal("Version 1.4.0 is available", world.TaskView.CurrentBanner?.Text);
        world.Log.Events.AssertNoProblems();
    }

    [Fact]
    public async Task checks_again_on_the_next_screen_start_when_the_time_could_not_be_saved()
    {
        var world = WorldOffering(newer: false);
        world.Files.FailWritesUnder(ShellWorld.DeviceFolder);
        world.ScreenStarts();
        await world.UpdatesIdle();

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1, 1], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task removes_the_banner_and_logs_one_warning_when_the_installer_handoff_throws()
    {
        var world = WorldOffering();
        world.Installer.InstallFailure = new InvalidOperationException("No app opens the APK.");
        world.ScreenStarts();
        await world.UpdatesIdle();
        var logged = world.Log.Events.Count;

        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();

        Assert.Null(world.TaskView.CurrentBanner);
        var warning = Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Warning);
        Assert.True(warning.HasException(world.Installer.InstallFailure));
    }

    [Fact]
    public async Task keeps_the_downloaded_apk_when_the_installer_handoff_throws()
    {
        var world = WorldOffering();
        world.Installer.InstallFailure = new InvalidOperationException("No app opens the APK.");
        world.ScreenStarts();
        await world.UpdatesIdle();

        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();

        var kept = Assert.Single(world.Files.ListFiles(ShellWorld.CacheFolder));
        Assert.Equal(ApkBytes, world.Files.ReadFile(kept));
    }

    [Fact]
    public async Task checks_nothing_more_in_the_process_and_offers_the_version_again_in_the_next_process_after_the_installer_handoff_threw()
    {
        var world = WorldOffering();
        world.Installer.InstallFailure = new InvalidOperationException("No app opens the APK.");
        world.ScreenStarts();
        await world.UpdatesIdle();
        world.TaskView.CurrentBanner!.Act!();
        await world.UpdatesIdle();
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
}

/// <summary>GitHub rejects API requests that have no User-Agent, so the client the public Connect uses must send one.</summary>
[Unit]
public sealed class GitHubClient_headers
{
    [Fact]
    public void sends_a_user_agent_naming_the_app_and_its_version()
    {
        using var client = GitHubClient.Create("1.4.0");

        Assert.Equal("Memoria-ToDo/1.4.0", client.DefaultRequestHeaders.UserAgent.ToString());
    }

    [Fact]
    public void asks_for_the_github_json_media_type()
    {
        using var client = GitHubClient.Create("1.4.0");

        Assert.Contains(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"), client.DefaultRequestHeaders.Accept);
    }

    [Fact]
    public void names_the_version_it_is_given()
    {
        using var client = GitHubClient.Create("2.0.7");

        Assert.Equal("Memoria-ToDo/2.0.7", client.DefaultRequestHeaders.UserAgent.ToString());
    }
}
