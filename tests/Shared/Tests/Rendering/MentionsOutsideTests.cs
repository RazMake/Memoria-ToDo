using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>Moving an offset out of a mention, so a cursor never sits inside a chip.</summary>
[Unit]
public class MentionsOutsideTests
{
    // One mention covers 10 to 20 (even length), another 30 to 35 (odd length).
    private static readonly Mention[] Two = [Chip(10, 10), Chip(30, 5)];

    private static Mention Chip(int start, int length) => new(start, length, "contact:a1", "{fullName}", "Ana");

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(25)]
    [InlineData(36)]
    public void Leaves_an_offset_outside_every_mention_unchanged(int offset)
    {
        Assert.Equal(offset, Mentions.Outside(Two, offset));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    [InlineData(30)]
    [InlineData(35)]
    public void Leaves_an_offset_at_a_mentions_start_or_end_unchanged(int offset)
    {
        Assert.Equal(offset, Mentions.Outside(Two, offset));
    }

    [Fact]
    public void Leaves_every_offset_unchanged_when_there_are_no_mentions()
    {
        Assert.Equal(7, Mentions.Outside([], 7));
    }

    [Theory]
    [InlineData(11, 10)]
    [InlineData(14, 10)]
    [InlineData(32, 30)]
    public void Moves_an_offset_in_the_first_half_of_a_mention_to_its_start(int offset, int expected)
    {
        Assert.Equal(expected, Mentions.Outside(Two, offset));
    }

    [Theory]
    [InlineData(16, 20)]
    [InlineData(19, 20)]
    [InlineData(33, 35)]
    [InlineData(34, 35)]
    public void Moves_an_offset_in_the_second_half_of_a_mention_to_its_end(int offset, int expected)
    {
        Assert.Equal(expected, Mentions.Outside(Two, offset));
    }

    [Fact]
    public void Moves_an_offset_in_the_middle_of_a_mention_to_its_end_on_a_tie()
    {
        Assert.Equal(20, Mentions.Outside(Two, 15));
    }
}
