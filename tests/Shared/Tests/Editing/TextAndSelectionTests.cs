using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Editing.Tests;

[Unit]
public class TextAndSelectionTests
{
    [Theory]
    [InlineData("hello", 1, 3)]
    [InlineData("hello", 2, 3)]
    [InlineData("hello", 0, 0)]
    [InlineData("hello", 5, 0)]
    [InlineData("", 0, 0)]
    public void Accepts_a_selection_inside_the_text_or_a_cursor_at_either_end(string text, int start, int length)
    {
        var field = new TextAndSelection(text, start, length);

        Assert.Equal((text, start, length), (field.Text, field.SelectionStart, field.SelectionLength));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(2, -1)]
    [InlineData(3, 3)]
    [InlineData(6, 0)]
    public void Rejects_a_negative_start_or_length_and_a_selection_that_ends_past_the_text(int start, int length)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextAndSelection("hello", start, length));
    }

    // Replacing

    [Fact]
    public void Replacing_from_before_the_cursor_removes_the_text_typed_up_to_it()
    {
        var result = new TextAndSelection("due /da soon", 7, 0).Replacing(4, "X");

        Assert.Equal(new TextAndSelection("due X soon", 5, 0), result);
    }

    [Fact]
    public void Replacing_from_the_start_of_a_selection_replaces_the_selection()
    {
        var result = new TextAndSelection("abcdef", 1, 3).Replacing(1, "XY");

        Assert.Equal(new TextAndSelection("aXYef", 3, 0), result);
    }

    [Fact]
    public void Replacing_from_inside_a_selection_keeps_the_text_before_from_and_replaces_the_rest_of_the_selection()
    {
        var result = new TextAndSelection("abcdef", 1, 4).Replacing(3, "X");

        Assert.Equal(new TextAndSelection("abcXf", 4, 0), result);
    }

    [Fact]
    public void Replacing_from_before_a_selection_replaces_everything_from_there_to_the_selections_end()
    {
        var result = new TextAndSelection("abcdef", 2, 2).Replacing(0, "X");

        Assert.Equal(new TextAndSelection("Xef", 1, 0), result);
    }

    [Fact]
    public void Replacing_with_empty_text_only_removes_and_leaves_the_cursor_at_from()
    {
        var result = new TextAndSelection("ab /im cd", 6, 0).Replacing(3, "");

        Assert.Equal(new TextAndSelection("ab  cd", 3, 0), result);
    }

    [Fact]
    public void Replacing_at_the_cursor_inserts_the_text_there()
    {
        var result = new TextAndSelection("ab", 1, 0).Replacing(1, "X");

        Assert.Equal(new TextAndSelection("aXb", 2, 0), result);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Replacing_rejects_a_from_that_is_negative_or_past_the_end_of_the_selection(int from)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TextAndSelection("abcdef", 1, 2).Replacing(from, "X"));
    }

    [Fact]
    public void Replacing_rejects_null_text()
    {
        Assert.Throws<ArgumentNullException>(() => new TextAndSelection("abc", 1, 0).Replacing(0, null!));
    }
}
