using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Platform.Tests;

/// <summary>The shared characters and marker builder for colored text.</summary>
[Unit]
public sealed class ColorMarkersTests
{
    [Fact]
    public void Builds_the_opening_parenthesis_marker_for_a_valid_color_name()
    {
        Assert.Equal(":red(", ColorMarkers.OpenFor("red"));
        Assert.Equal(":az(", ColorMarkers.OpenFor("az"));
    }

    [Theory]
    [InlineData('a', true)]
    [InlineData('z', true)]
    [InlineData('A', false)]
    [InlineData('0', false)]
    [InlineData('-', false)]
    [InlineData('é', false)]
    public void Allows_only_lowercase_ascii_letters_in_color_names(char c, bool allowed)
    {
        Assert.Equal(allowed, ColorMarkers.IsNameCharacter(c));
    }

    [Fact]
    public void Refuses_a_missing_color_name()
    {
        Assert.Throws<ArgumentNullException>(() => ColorMarkers.OpenFor(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Red")]
    [InlineData("red1")]
    [InlineData("red-orange")]
    [InlineData("red(")]
    public void Refuses_an_empty_or_invalid_color_name(string name)
    {
        Assert.Throws<ArgumentException>(() => ColorMarkers.OpenFor(name));
    }
}
