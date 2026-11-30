using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// The update check runs when one of the app's screens starts, which is when the app opens or the user comes back to it,
/// and at most once a day. A fake GitHub stands for the network, and a fake file system for the device folder.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class UpdateCheck_when_it_runs
{
    private static async Task<ShellWorld> WorldChecked(FakeFileSystem? files = null, FakeTimeProvider? time = null, bool fail = false, bool newer = true)
    {
        var world = new ShellWorld(installedVersion: "1.3.0", files: files, time: time);
        world.GitHub.Releases.Add(FakeRelease.Android(newer ? "1.4.0" : "1.3.0"));
        if (fail) world.GitHub.ReleaseListStatus = System.Net.HttpStatusCode.InternalServerError;
        world.ScreenStarts();
        await world.UpdatesIdle();
        return world;
    }

    [Fact]
    public async Task checks_when_a_screen_starts_and_there_was_no_check_before()
    {
        var world = await WorldChecked();

        Assert.Equal([1], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task checks_nothing_before_a_screen_starts()
    {
        var world = new ShellWorld();

        await world.UpdatesIdle();

        Assert.Empty(world.GitHub.ListedPages);
        Assert.Empty(world.TaskView.Banners);
    }

    [Fact]
    public async Task checks_again_when_the_user_comes_back_after_24_hours_and_nothing_newer_was_found()
    {
        var world = await WorldChecked(newer: false);
        world.ScreenLeavesFront();

        world.Time.Advance(TimeSpan.FromHours(24));
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1, 1], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task does_not_check_again_in_the_process_after_an_offer_even_24_hours_or_more_later()
    {
        var world = await WorldChecked();
        world.ScreenLeavesFront();

        world.Time.Advance(TimeSpan.FromHours(24));
        world.ScreenStarts();
        await world.UpdatesIdle();
        world.ScreenLeavesFront();
        world.Time.Advance(TimeSpan.FromDays(3));
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1], world.GitHub.ListedPages);
        Assert.Equal("Version 1.4.0 is available", world.TaskView.CurrentBanner?.Text);
    }

    [Fact]
    public async Task does_not_check_again_when_the_user_comes_back_within_24_hours()
    {
        var world = await WorldChecked(newer: false);
        world.ScreenLeavesFront();

        world.Time.Advance(TimeSpan.FromHours(24) - TimeSpan.FromSeconds(1));
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task counts_a_failed_check_as_a_check()
    {
        var world = await WorldChecked(fail: true);
        world.ScreenLeavesFront();

        world.Time.Advance(TimeSpan.FromHours(1));
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task starts_one_check_when_two_screens_start_before_the_first_check_ends()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        var held = world.GitHub.HoldReleaseList();

        world.ScreenStarts();
        world.ScreenStarts(ShellWorld.ConfigureActivity);
        held.SetResult();
        await world.UpdatesIdle();

        Assert.Single(world.GitHub.ListedPages);
    }

    [Fact]
    public async Task keeps_the_time_of_the_last_check_in_a_file_in_the_device_folder()
    {
        var world = await WorldChecked(newer: false);

        Assert.True(world.Files.FileExists(ShellWorld.UpdateCheckTimeFile));
    }

    [Fact]
    public async Task writes_no_time_file_when_the_check_finds_a_newer_version()
    {
        var world = await WorldChecked();

        Assert.Equal("Version 1.4.0 is available", world.TaskView.CurrentBanner?.Text);
        Assert.False(world.Files.FileExists(ShellWorld.UpdateCheckTimeFile));
    }

    [Fact]
    public async Task keeps_the_time_of_a_failed_check_too()
    {
        var world = await WorldChecked(fail: true);

        Assert.True(world.Files.FileExists(ShellWorld.UpdateCheckTimeFile));
    }

    [Fact]
    public async Task writes_the_time_only_when_the_check_ends()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.Add(FakeRelease.Android("1.3.0"));
        var held = world.GitHub.HoldReleaseList();

        world.ScreenStarts();
        await world.GitHub.ReleaseListRequested.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        Assert.False(world.Files.FileExists(ShellWorld.UpdateCheckTimeFile));
        held.SetResult();
        await world.UpdatesIdle();

        Assert.True(world.Files.FileExists(ShellWorld.UpdateCheckTimeFile));
    }

    [Fact]
    public async Task a_new_process_reads_the_time_and_does_not_check_again_within_24_hours()
    {
        var files = new FakeFileSystem();
        var time = new FakeTimeProvider();
        await WorldChecked(files, time, newer: false);

        time.Advance(TimeSpan.FromHours(23));
        var second = new ShellWorld(installedVersion: "1.3.0", files: files, time: time);
        second.ScreenStarts();
        await second.UpdatesIdle();

        Assert.Empty(second.GitHub.ListedPages);
    }

    [Fact]
    public async Task a_new_process_checks_again_after_an_offer_and_shows_the_banner()
    {
        var files = new FakeFileSystem();
        var time = new FakeTimeProvider();
        await WorldChecked(files, time);

        var second = new ShellWorld(installedVersion: "1.3.0", files: files, time: time);
        second.GitHub.Releases.Add(FakeRelease.Android("1.4.0"));
        second.ScreenStarts();
        await second.UpdatesIdle();

        Assert.Equal([1], second.GitHub.ListedPages);
        Assert.Equal("Version 1.4.0 is available", second.TaskView.CurrentBanner?.Text);
    }

    [Fact]
    public async Task a_new_process_checks_once_24_hours_have_passed_since_the_last_check()
    {
        var files = new FakeFileSystem();
        var time = new FakeTimeProvider();
        await WorldChecked(files, time, newer: false);

        time.Advance(TimeSpan.FromHours(24));
        var second = new ShellWorld(installedVersion: "1.3.0", files: files, time: time);
        second.ScreenStarts();
        await second.UpdatesIdle();

        Assert.Equal([1], second.GitHub.ListedPages);
    }

    [Fact]
    public async Task checks_now_and_logs_a_warning_when_the_time_file_holds_no_time()
    {
        var files = new FakeFileSystem();
        files.WriteFile(ShellWorld.UpdateCheckTimeFile, "not a time"u8);

        var world = new ShellWorld(installedVersion: "1.3.0", files: files);
        world.GitHub.Releases.Add(FakeRelease.Android("1.4.0"));
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1], world.GitHub.ListedPages);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task checks_now_and_logs_a_warning_when_the_time_file_cannot_be_read()
    {
        var files = new FakeFileSystem();
        files.WriteFile(ShellWorld.UpdateCheckTimeFile, "x"u8);
        files.FailReadsUnder(ShellWorld.DeviceFolder);

        var world = new ShellWorld(installedVersion: "1.3.0", files: files);
        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1], world.GitHub.ListedPages);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task logs_no_warning_when_the_time_file_does_not_exist_yet()
    {
        var world = await WorldChecked();

        world.Log.Events.AssertNoProblems();
    }

    [Fact]
    public async Task logs_each_check_at_information()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.Add(FakeRelease.Android("1.3.0"));
        var logged = world.Log.Events.Count;

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.NotEmpty(world.Log.After(logged).At(LogEventLevel.Information));
    }
}
