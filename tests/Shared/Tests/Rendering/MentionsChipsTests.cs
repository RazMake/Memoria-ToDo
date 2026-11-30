using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>The mentions that show as chips: those whose own Markdown holds no line break, since a chip is one piece of one line.</summary>
[Unit]
public class MentionsChipsTests
{
    private const string Ana = "[Ana Pop](contact:ana \"{fullName}\")";

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Keeps_a_mention_on_one_line(bool title)
    {
        var chips = Mentions.Chips($"a {Ana} b", title);

        var chip = Assert.Single(chips);
        Assert.Equal("contact:ana", chip.Address);
        Assert.Equal(2, chip.Start);
        Assert.Equal(Ana.Length, chip.Length);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    [InlineData("\r")]
    public void Leaves_out_a_mention_that_spans_a_line_break(string lineBreak)
    {
        var text = $"a [Ana{lineBreak}Pop](contact:ana \"{{fullName}}\") b";

        Assert.Empty(Mentions.Chips(text, false));
    }

    [Fact]
    public void Keeps_a_mention_on_one_line_beside_one_across_a_line_break()
    {
        var text = $"{Ana}\n[Bo\nLi](contact:bo \"{{fullName}}\")";

        Assert.Equal("contact:ana", Assert.Single(Mentions.Chips(text, false)).Address);
    }

    [Fact]
    public void Keeps_a_mention_that_follows_a_line_break_in_the_text_around_it()
    {
        var text = $"line\n{Ana}\nnext";

        Assert.Equal(5, Assert.Single(Mentions.Chips(text, false)).Start);
    }

    [Fact]
    public void Keeps_the_order_of_Ins_mentions()
    {
        var text = $"{Ana} and [Bo](contact:bo \"{{fullName}}\")";

        Assert.Equal(["contact:ana", "contact:bo"], Mentions.Chips(text, false).Select(chip => chip.Address));
    }

    [Fact]
    public void Finds_none_in_text_without_mentions()
    {
        Assert.Empty(Mentions.Chips("plain\ntext", false));
    }

    [Fact]
    public void Rejects_null_markdown()
    {
        Assert.Throws<ArgumentNullException>(() => Mentions.Chips(null!, false));
    }
}
