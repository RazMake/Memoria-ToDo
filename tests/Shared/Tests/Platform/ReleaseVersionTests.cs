using System.Numerics;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Platform.Tests;

/// <summary>A release's version: reading it from text and ordering versions.</summary>
[Unit]
public sealed class ReleaseVersionTests
{
    [Theory]
    [InlineData("1.4.0", 1, 4, 0)]
    [InlineData("0.0.0", 0, 0, 0)]
    [InlineData("12.345.6789", 12, 345, 6789)]
    public void Reads_three_whole_numbers(string text, int major, int minor, int patch)
    {
        Assert.Equal(new ReleaseVersion(major, minor, patch), ReleaseVersion.Parse(text));
    }

    [Fact]
    public void Reads_numbers_above_the_largest_long()
    {
        var parsed = ReleaseVersion.Parse("99999999999999999999.9223372036854775808.18446744073709551616");

        Assert.Equal(new ReleaseVersion(
            BigInteger.Parse("99999999999999999999"),
            BigInteger.Parse("9223372036854775808"),
            BigInteger.Parse("18446744073709551616")), parsed);
    }

    [Theory]
    [InlineData("1.2")]
    [InlineData("1")]
    [InlineData("1.2.3.4")]
    public void Rejects_text_without_exactly_three_parts(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Theory]
    [InlineData("v1.2.3")]
    [InlineData("android-v1.2.3")]
    public void Rejects_a_tag_prefix(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Theory]
    [InlineData("-1.2.3")]
    [InlineData("1.-2.3")]
    [InlineData("+1.2.3")]
    [InlineData("1.2.+3")]
    public void Rejects_a_sign_on_a_part(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData(".2.3")]
    [InlineData("1..3")]
    [InlineData("1.2.")]
    public void Rejects_empty_text_and_empty_parts(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Theory]
    [InlineData(" 1.2.3")]
    [InlineData("1.2.3 ")]
    [InlineData("1. 2.3")]
    [InlineData("1.2.3\n")]
    [InlineData("\t1.2.3")]
    public void Rejects_whitespace(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Theory]
    [InlineData("1.2.x")]
    [InlineData("a.b.c")]
    [InlineData("1.2.3-beta")]
    [InlineData("1.2.3+build")]
    [InlineData("1.2.3a")]
    [InlineData("1,2,3")]
    [InlineData("1.2.0x3")]
    [InlineData("１.2.3")]
    public void Rejects_letters_and_other_characters(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Theory]
    [InlineData("01.2.3")]
    [InlineData("1.02.3")]
    [InlineData("1.2.03")]
    [InlineData("00.2.3")]
    public void Rejects_a_part_with_a_leading_zero(string text)
    {
        Assert.Null(ReleaseVersion.Parse(text));
    }

    [Fact]
    public void Throws_for_null_text()
    {
        Assert.Throws<ArgumentNullException>(() => ReleaseVersion.Parse(null!));
    }

    [Theory]
    [InlineData(2, 0, 0, 1, 9, 9)]
    [InlineData(1, 0, 0, 0, 99, 99)]
    public void Orders_by_major_before_minor_and_patch(int highMajor, int highMinor, int highPatch, int lowMajor, int lowMinor, int lowPatch)
    {
        var high = new ReleaseVersion(highMajor, highMinor, highPatch);
        var low = new ReleaseVersion(lowMajor, lowMinor, lowPatch);

        Assert.True(high.CompareTo(low) > 0);
        Assert.True(low.CompareTo(high) < 0);
    }

    [Fact]
    public void Orders_by_minor_when_majors_are_equal_regardless_of_patch()
    {
        var high = new ReleaseVersion(1, 3, 0);
        var low = new ReleaseVersion(1, 2, 99);

        Assert.True(high.CompareTo(low) > 0);
        Assert.True(low.CompareTo(high) < 0);
    }

    [Fact]
    public void Orders_by_patch_when_major_and_minor_are_equal()
    {
        var high = new ReleaseVersion(1, 2, 4);
        var low = new ReleaseVersion(1, 2, 3);

        Assert.True(high.CompareTo(low) > 0);
        Assert.True(low.CompareTo(high) < 0);
    }

    [Fact]
    public void Orders_numbers_by_value_not_by_text()
    {
        var high = ReleaseVersion.Parse("1.10.0");
        var low = ReleaseVersion.Parse("1.9.0");

        Assert.True(high!.Value.CompareTo(low!.Value) > 0);
    }

    [Fact]
    public void Orders_numbers_above_the_largest_long()
    {
        var high = ReleaseVersion.Parse("1.0.18446744073709551616");
        var low = ReleaseVersion.Parse("1.0.9223372036854775808");

        Assert.True(high!.Value.CompareTo(low!.Value) > 0);
    }

    [Fact]
    public void Treats_equal_versions_as_equal()
    {
        Assert.Equal(0, new ReleaseVersion(1, 2, 3).CompareTo(new ReleaseVersion(1, 2, 3)));
    }
}
