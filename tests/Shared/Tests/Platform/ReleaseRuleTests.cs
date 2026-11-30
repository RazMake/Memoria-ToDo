using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Platform.Tests;

/// <summary>Which of the repository's GitHub releases belong to each app.</summary>
[Unit]
public sealed class ReleaseRuleTests
{
    [Theory]
    [InlineData("v1.4.0", 1, 4, 0)]
    [InlineData("v0.0.1", 0, 0, 1)]
    [InlineData("v10.20.30", 10, 20, 30)]
    public void Desktop_gives_the_version_of_a_published_desktop_release(string tag, int major, int minor, int patch)
    {
        Assert.Equal(new ReleaseVersion(major, minor, patch), ReleaseRule.Desktop.VersionOf(tag, draft: false, prerelease: false));
    }

    [Fact]
    public void Desktop_gives_a_version_above_the_largest_long()
    {
        var version = ReleaseRule.Desktop.VersionOf("v1.0.18446744073709551616", draft: false, prerelease: false);

        Assert.Equal(ReleaseVersion.Parse("1.0.18446744073709551616"), version);
    }

    [Theory]
    [InlineData("android-v1.4.0")]
    [InlineData("android-v0.0.1")]
    public void Desktop_ignores_an_Android_release(string tag)
    {
        Assert.Null(ReleaseRule.Desktop.VersionOf(tag, draft: false, prerelease: false));
    }

    [Fact]
    public void Desktop_ignores_a_draft()
    {
        Assert.Null(ReleaseRule.Desktop.VersionOf("v1.4.0", draft: true, prerelease: false));
    }

    [Fact]
    public void Desktop_ignores_a_prerelease()
    {
        Assert.Null(ReleaseRule.Desktop.VersionOf("v1.4.0", draft: false, prerelease: true));
    }

    [Fact]
    public void Desktop_ignores_a_draft_prerelease()
    {
        Assert.Null(ReleaseRule.Desktop.VersionOf("v1.4.0", draft: true, prerelease: true));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.4.0")]
    [InlineData("V1.4.0")]
    [InlineData("v1.4")]
    [InlineData("v1.4.0.1")]
    [InlineData("v1.4.x")]
    [InlineData("v-1.4.0")]
    [InlineData("v1.4.0-beta")]
    [InlineData("v1.4.0 ")]
    [InlineData(" v1.4.0")]
    [InlineData("v1.4.0\n")]
    [InlineData("xv1.4.0")]
    [InlineData("v01.4.0")]
    [InlineData("v1.04.0")]
    [InlineData("v1.4.00")]
    public void Desktop_ignores_a_malformed_tag(string tag)
    {
        Assert.Null(ReleaseRule.Desktop.VersionOf(tag, draft: false, prerelease: false));
    }

    [Theory]
    [InlineData("android-v1.4.0", 1, 4, 0)]
    [InlineData("android-v0.0.1", 0, 0, 1)]
    [InlineData("android-v10.20.30", 10, 20, 30)]
    public void Android_gives_the_version_of_a_published_Android_release(string tag, int major, int minor, int patch)
    {
        Assert.Equal(new ReleaseVersion(major, minor, patch), ReleaseRule.Android.VersionOf(tag, draft: false, prerelease: false));
    }

    [Fact]
    public void Android_gives_a_version_above_the_largest_long()
    {
        var version = ReleaseRule.Android.VersionOf("android-v1.0.18446744073709551616", draft: false, prerelease: false);

        Assert.Equal(ReleaseVersion.Parse("1.0.18446744073709551616"), version);
    }

    [Theory]
    [InlineData("v1.4.0")]
    [InlineData("v0.0.1")]
    public void Android_ignores_a_desktop_release(string tag)
    {
        Assert.Null(ReleaseRule.Android.VersionOf(tag, draft: false, prerelease: false));
    }

    [Fact]
    public void Android_ignores_a_draft()
    {
        Assert.Null(ReleaseRule.Android.VersionOf("android-v1.4.0", draft: true, prerelease: false));
    }

    [Fact]
    public void Android_ignores_a_prerelease()
    {
        Assert.Null(ReleaseRule.Android.VersionOf("android-v1.4.0", draft: false, prerelease: true));
    }

    [Fact]
    public void Android_ignores_a_draft_prerelease()
    {
        Assert.Null(ReleaseRule.Android.VersionOf("android-v1.4.0", draft: true, prerelease: true));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.4.0")]
    [InlineData("android-1.4.0")]
    [InlineData("Android-v1.4.0")]
    [InlineData("android-v1.4")]
    [InlineData("android-v1.4.0.1")]
    [InlineData("android-v1.4.x")]
    [InlineData("android-v-1.4.0")]
    [InlineData("android-v1.4.0-beta")]
    [InlineData("android-v1.4.0 ")]
    [InlineData(" android-v1.4.0")]
    [InlineData("android-v1.4.0\n")]
    [InlineData("android-v01.4.0")]
    [InlineData("android-v1.04.0")]
    [InlineData("android-v1.4.00")]
    public void Android_ignores_a_malformed_tag(string tag)
    {
        Assert.Null(ReleaseRule.Android.VersionOf(tag, draft: false, prerelease: false));
    }

    [Fact]
    public void Desktop_throws_for_a_null_tag()
    {
        Assert.Throws<ArgumentNullException>(() => ReleaseRule.Desktop.VersionOf(null!, draft: false, prerelease: false));
    }

    [Fact]
    public void Android_throws_for_a_null_tag()
    {
        Assert.Throws<ArgumentNullException>(() => ReleaseRule.Android.VersionOf(null!, draft: false, prerelease: false));
    }

    [Fact]
    public void Desktop_keeps_the_ten_highest_release_feeds()
    {
        Assert.Equal(10, ReleaseRule.Desktop.MaximumReleaseFeeds);
    }

    [Fact]
    public void Android_has_no_release_feed_limit()
    {
        Assert.Null(ReleaseRule.Android.MaximumReleaseFeeds);
    }
}
