using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>
/// Widening a range to the mentions it touches, so a deletion that touches a chip removes the whole mention. A mention covers
/// its text from Start up to, not including, its end, so a range that only ends where a mention starts, or starts where one ends,
/// doesn't touch it.
/// </summary>
[Unit]
public class MentionsWidenedTests
{
    // One mention covers 10 to 20, another 30 to 35.
    private static readonly Mention[] Two = [Chip(10, 10), Chip(30, 5)];

    private static Mention Chip(int start, int length) => new(start, length, "contact:a1", "{fullName}", "Ana");

    [Fact]
    public void Leaves_a_range_that_touches_no_mention_unchanged()
    {
        Assert.Equal((0, 5), Mentions.Widened(Two, 0, 5));
        Assert.Equal((22, 28), Mentions.Widened(Two, 22, 28));
        Assert.Equal((40, 50), Mentions.Widened(Two, 40, 50));
    }

    [Fact]
    public void Leaves_every_range_unchanged_when_there_are_no_mentions()
    {
        Assert.Equal((3, 9), Mentions.Widened([], 3, 9));
        Assert.Equal((4, 4), Mentions.Widened([], 4, 4));
    }

    [Fact]
    public void Widens_a_range_inside_a_mention_to_the_whole_mention()
    {
        Assert.Equal((10, 20), Mentions.Widened(Two, 12, 15));
    }

    [Fact]
    public void Widens_a_range_that_overlaps_the_start_of_a_mention_to_cover_it()
    {
        Assert.Equal((5, 20), Mentions.Widened(Two, 5, 12));
    }

    [Fact]
    public void Widens_a_range_that_overlaps_the_end_of_a_mention_to_cover_it()
    {
        Assert.Equal((10, 25), Mentions.Widened(Two, 15, 25));
    }

    [Fact]
    public void Touches_a_mention_when_the_range_reaches_one_character_into_its_start()
    {
        Assert.Equal((5, 20), Mentions.Widened(Two, 5, 11));
    }

    [Fact]
    public void Touches_a_mention_when_the_range_starts_on_its_last_character()
    {
        Assert.Equal((10, 25), Mentions.Widened(Two, 19, 25));
    }

    [Fact]
    public void Leaves_a_range_that_covers_a_whole_mention_as_it_is()
    {
        Assert.Equal((5, 25), Mentions.Widened(Two, 5, 25));
        Assert.Equal((10, 20), Mentions.Widened(Two, 10, 20));
    }

    [Fact]
    public void Widens_a_range_that_touches_two_mentions_to_cover_both()
    {
        Assert.Equal((10, 35), Mentions.Widened(Two, 15, 32));
    }

    [Fact]
    public void Widens_a_range_across_two_mentions_that_touch_each_other()
    {
        Mention[] neighbours = [Chip(10, 10), Chip(20, 10)];

        Assert.Equal((10, 30), Mentions.Widened(neighbours, 15, 25));
    }

    [Fact]
    public void Does_not_touch_a_mention_when_the_range_ends_exactly_where_it_starts()
    {
        Assert.Equal((5, 10), Mentions.Widened(Two, 5, 10));
    }

    [Fact]
    public void Does_not_touch_a_mention_when_the_range_starts_exactly_where_it_ends()
    {
        Assert.Equal((20, 25), Mentions.Widened(Two, 20, 25));
    }

    [Theory]
    [InlineData(11)]
    [InlineData(15)]
    [InlineData(19)]
    public void Widens_an_empty_range_inside_a_mention_to_the_whole_mention(int caret)
    {
        Assert.Equal((10, 20), Mentions.Widened(Two, caret, caret));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(20)]
    public void Leaves_an_empty_range_at_a_mentions_start_or_end_unchanged(int caret)
    {
        Assert.Equal((caret, caret), Mentions.Widened(Two, caret, caret));
    }

    [Fact]
    public void Leaves_an_empty_range_between_mentions_unchanged()
    {
        Assert.Equal((25, 25), Mentions.Widened(Two, 25, 25));
    }

    [Fact]
    public void Rejects_a_negative_start()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Mentions.Widened(Two, -1, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => Mentions.Widened([], -1, -1));
    }

    [Fact]
    public void Rejects_an_end_before_the_start()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Mentions.Widened(Two, 15, 14));
        Assert.Throws<ArgumentOutOfRangeException>(() => Mentions.Widened([], 5, 4));
    }
}
