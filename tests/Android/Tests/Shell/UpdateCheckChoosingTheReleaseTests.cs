using System.Net;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// Which release the update check offers: the highest of this app's published releases that has exactly one APK, when it is
/// higher than the installed version. Which tag is whose, and which version is higher, is the shared release rule's.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class UpdateCheck_choosing_the_release
{
    private static async Task<ShellWorld> Check(string installed, params FakeRelease[] releases)
    {
        var world = new ShellWorld(installedVersion: installed);
        world.GitHub.Releases.AddRange(releases);
        world.ScreenStarts();
        await world.UpdatesIdle();
        return world;
    }

    private static string? OfferedText(ShellWorld world) => world.TaskView.CurrentBanner?.Text;

    [Fact]
    public async Task shows_a_banner_that_names_the_newer_version_with_the_action_install()
    {
        var world = await Check("1.3.0", FakeRelease.Android("1.4.0"));

        var banner = Assert.Single(world.TaskView.Banners);
        Assert.NotNull(banner);
        Assert.Equal("Version 1.4.0 is available", banner.Text);
        Assert.Equal("Install", banner.ActionLabel);
        Assert.NotNull(banner.Act);
    }

    [Theory]
    [InlineData("1.4.0", "1.4.0")]
    [InlineData("1.4.1", "1.4.0")]
    [InlineData("1.10.0", "1.9.0")]
    [InlineData("2.0.0", "1.99.99")]
    public async Task shows_no_banner_when_the_release_is_not_higher_than_the_installed_version(string installed, string release)
    {
        var world = await Check(installed, FakeRelease.Android(release));

        Assert.Empty(world.TaskView.Banners);
        world.Log.Events.AssertNoProblems();
    }

    [Fact]
    public async Task compares_the_parts_as_numbers_so_1_10_0_is_higher_than_1_9_0()
    {
        var world = await Check("1.9.0", FakeRelease.Android("1.10.0"));

        Assert.Equal("Version 1.10.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task shows_no_banner_when_there_are_no_releases()
    {
        var world = await Check("1.3.0");

        Assert.Empty(world.TaskView.Banners);
        world.Log.Events.AssertNoProblems();
    }

    [Fact]
    public async Task offers_the_highest_version_wherever_it_is_in_the_list()
    {
        var world = await Check(
            "1.3.0", FakeRelease.Android("1.4.0"), FakeRelease.Android("1.6.0"), FakeRelease.Android("1.5.0"));

        Assert.Equal("Version 1.6.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task ignores_a_draft()
    {
        var world = await Check("1.3.0", FakeRelease.Android("1.9.0", draft: true), FakeRelease.Android("1.4.0"));

        Assert.Equal("Version 1.4.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task ignores_a_prerelease()
    {
        var world = await Check("1.3.0", FakeRelease.Android("1.9.0", prerelease: true), FakeRelease.Android("1.4.0"));

        Assert.Equal("Version 1.4.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task ignores_a_desktop_release()
    {
        var world = await Check("1.3.0", FakeRelease.Desktop("9.0.0"));

        Assert.Empty(world.TaskView.Banners);
    }

    [Fact]
    public async Task ignores_a_release_that_has_no_apk()
    {
        var noApk = new FakeRelease("android-v1.9.0", [new FakeAsset("notes.txt", [1])]);

        var world = await Check("1.3.0", noApk, FakeRelease.Android("1.4.0"));

        Assert.Equal("Version 1.4.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task ignores_a_release_that_has_two_apks()
    {
        var twoApks = new FakeRelease("android-v1.9.0", [FakeAsset.Apk("a.apk"), FakeAsset.Apk("b.apk")]);

        var world = await Check("1.3.0", twoApks, FakeRelease.Android("1.4.0"));

        Assert.Equal("Version 1.4.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task offers_a_release_whose_one_apk_comes_with_other_files()
    {
        var release = new FakeRelease(
            "android-v1.4.0", [new FakeAsset("notes.txt", [1]), FakeAsset.Apk("memoria.apk"), new FakeAsset("memoria.apk.sha256", [2])]);

        var world = await Check("1.3.0", release);

        Assert.Equal("Version 1.4.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task reads_every_page_until_one_has_fewer_than_100_releases()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.AddRange(Enumerable.Range(0, 249).Select(number => FakeRelease.Desktop($"1.0.{number}")));
        world.GitHub.Releases.Add(FakeRelease.Android("1.9.0"));

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1, 2, 3], world.GitHub.ListedPages);
        Assert.Equal("Version 1.9.0 is available", OfferedText(world));
    }

    [Fact]
    public async Task asks_for_another_page_after_a_page_of_exactly_100_releases()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.AddRange(Enumerable.Range(0, 100).Select(number => FakeRelease.Desktop($"1.0.{number}")));

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1, 2], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task asks_for_no_other_page_after_a_page_of_fewer_than_100_releases()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.AddRange(Enumerable.Range(0, 99).Select(number => FakeRelease.Desktop($"1.0.{number}")));

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Equal([1], world.GitHub.ListedPages);
    }

    [Fact]
    public async Task ends_with_a_warning_and_no_banner_when_github_answers_with_an_error()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.Add(FakeRelease.Android("1.4.0"));
        world.GitHub.ReleaseListStatus = HttpStatusCode.Forbidden;

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Empty(world.TaskView.Banners);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task ends_with_a_warning_and_no_banner_when_the_answer_is_not_json()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.ReleaseListBody = "<html>rate limited</html>";

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Empty(world.TaskView.Banners);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""[{"draft":false,"prerelease":false,"assets":[]}]""")]
    [InlineData("""[{"tag_name":"android-v1.4.0","draft":false,"prerelease":false}]""")]
    [InlineData("""["a release"]""")]
    public async Task ends_with_a_warning_and_no_banner_when_the_answer_is_not_a_list_of_releases(string body)
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.ReleaseListBody = body;

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Empty(world.TaskView.Banners);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task ends_with_a_warning_and_no_banner_when_the_network_fails()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.ThrowOnSend = new HttpRequestException("No network.");

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Empty(world.TaskView.Banners);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task ends_with_a_warning_and_no_banner_when_a_later_page_fails_even_if_an_earlier_one_had_a_newer_release()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.Add(FakeRelease.Android("1.4.0"));
        world.GitHub.Releases.AddRange(Enumerable.Range(0, 120).Select(number => FakeRelease.Desktop($"1.0.{number}")));
        world.GitHub.FailingPage = 2;

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.Empty(world.TaskView.Banners);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task logs_the_check_at_information_and_no_warning_when_it_finds_an_update()
    {
        var world = new ShellWorld(installedVersion: "1.3.0");
        world.GitHub.Releases.Add(FakeRelease.Android("1.4.0"));
        var logged = world.Log.Events.Count;

        world.ScreenStarts();
        await world.UpdatesIdle();

        Assert.NotEmpty(world.Log.After(logged).At(LogEventLevel.Information));
        world.Log.After(logged).AssertNoProblems();
    }
}
