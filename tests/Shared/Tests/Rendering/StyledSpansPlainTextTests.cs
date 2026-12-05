using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>The text a reader sees: the field's Markdown without its markers. A task reference and the home-screen widget show a title this way.</summary>
[Unit]
public class StyledSpansPlainTextTests
{
    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Keeps_text_that_has_no_Markdown(MarkdownField field)
    {
        Assert.Equal("Buy milk", StyledSpans.PlainText("Buy milk", field));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Gives_empty_text_for_empty_Markdown(MarkdownField field)
    {
        Assert.Equal("", StyledSpans.PlainText("", field));
    }

    [Theory]
    [InlineData(MarkdownField.Title, "**Buy** milk", "Buy milk")]
    [InlineData(MarkdownField.Description, "**Buy** milk", "Buy milk")]
    [InlineData(MarkdownField.Title, "_a_ ~~b~~ `c`", "a b c")]
    [InlineData(MarkdownField.Description, "_a_ ~~b~~ `c`", "a b c")]
    [InlineData(MarkdownField.Title, "***both***", "both")]
    public void Drops_the_marks_of_bold_italic_strikethrough_and_code(MarkdownField field, string markdown, string expected)
    {
        Assert.Equal(expected, StyledSpans.PlainText(markdown, field));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Shows_a_links_text_without_its_address(MarkdownField field)
    {
        Assert.Equal("see docs now", StyledSpans.PlainText("see [docs](https://x.com/a) now", field));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Shows_a_colored_phrase_without_its_color_directive(MarkdownField field)
    {
        Assert.Equal("an urgent job", StyledSpans.PlainText("an :red[urgent] job", field));
        Assert.Equal("an urgent job", StyledSpans.PlainText("an :red(urgent) job", field));
        Assert.Equal("call me (later) after", StyledSpans.PlainText(":red(call me (later)) after", field));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Shows_a_mentions_stored_text_without_its_address_and_template(MarkdownField field)
    {
        Assert.Equal("Call Ana now", StyledSpans.PlainText("Call [Ana](contact:a1 \"{firstName}\") now", field));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Shows_an_escaped_character_without_its_backslash(MarkdownField field)
    {
        Assert.Equal("a * b", StyledSpans.PlainText("a \\* b", field));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Keeps_the_marks_of_text_that_isnt_closed_as_typed(MarkdownField field)
    {
        Assert.Equal("a **b", StyledSpans.PlainText("a **b", field));
        Assert.Equal(":red[urgent", StyledSpans.PlainText(":red[urgent", field));
        Assert.Equal(":red(urgent", StyledSpans.PlainText(":red(urgent", field));
    }

    [Fact]
    public void Drops_the_hashes_of_a_heading_in_a_description()
    {
        Assert.Equal("Plan", StyledSpans.PlainText("## Plan", MarkdownField.Description));
    }

    [Fact]
    public void Keeps_a_hash_in_a_title_as_typed()
    {
        Assert.Equal("## Plan", StyledSpans.PlainText("## Plan", MarkdownField.Title));
    }

    [Fact]
    public void Keeps_the_line_breaks_between_a_descriptions_paragraphs()
    {
        Assert.Equal("One x\n\nTwo", StyledSpans.PlainText("One **x**\n\nTwo", MarkdownField.Description));
    }

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void Rejects_null_Markdown(MarkdownField field)
    {
        Assert.Throws<ArgumentNullException>(() => StyledSpans.PlainText(null!, field));
    }
}
