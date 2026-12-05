using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>The parenthesis color syntax <c>:name(text)</c> in titles and descriptions, including balanced parentheses and nesting.</summary>
[Unit]
public class StyledSpansColorParenthesesTests
{
    [Fact]
    public void Gives_the_text_of_each_palette_color_that_color()
    {
        foreach (var color in Palette.Colors)
        {
            var spans = Analyzed.OfDescription($"a :{color.Name}(urgent) b");

            Assert.All(spans.Over("urgent"), s => Assert.Equal(color.Name, s.Color));
            Assert.All(spans.Over($":{color.Name}("), s =>
            {
                Assert.Equal(color.Name, s.Color);
                Assert.True(s.Styles.HasFlag(SpanStyle.Marker));
            });
            Assert.All(spans.Over(")"), s =>
            {
                Assert.Equal(color.Name, s.Color);
                Assert.True(s.Styles.HasFlag(SpanStyle.Marker));
            });
            Assert.All(spans.Over("a "), s => Assert.Null(s.Color));
            Assert.All(spans.Over(" b"), s => Assert.Null(s.Color));
        }
    }

    [Fact]
    public void Colors_text_in_a_title_too()
    {
        var spans = Analyzed.OfTitle("call :red(mom (today)) now");

        Assert.All(spans.Over("mom (today)"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("call "), s => Assert.Null(s.Color));
        Assert.All(spans.Over(" now"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Keeps_balanced_nested_parentheses_inside_the_color_and_leaves_following_text_uncolored()
    {
        var spans = Analyzed.OfDescription(":red(call me (later (soon))) after");

        Assert.All(spans.Over("call me (later (soon))"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Keeps_text_after_an_escaped_parenthesis_colored()
    {
        var spans = Analyzed.OfDescription(":red(smile :\\) and \\( later) after");

        Assert.All(spans.Over("later"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Theory]
    [InlineData(":red(call `f(` now) after")]
    [InlineData(":red(call `)` now) after")]
    public void Ignores_unmatched_parentheses_inside_inline_code(string markdown)
    {
        var spans = Analyzed.OfDescription(markdown);

        Assert.All(spans.Over("now"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Theory]
    [InlineData(":red([docs](https://x)) after", "docs", "https://x")]
    [InlineData(":red([docs](https://en.wikipedia.org/wiki/Foo_(bar))) after", "docs", "https://en.wikipedia.org/wiki/Foo_(bar)")]
    [InlineData(":red([docs](https://x \"say :)\")) after", "docs", "https://x")]
    [InlineData(":red([docs (v2)](https://x)) after", "docs (v2)", "https://x")]
    [InlineData(":red([docs )](https://x)) after", "docs )", "https://x")]
    [InlineData(":red([docs (](https://x)) after", "docs (", "https://x")]
    public void Keeps_parentheses_in_a_links_label_address_and_title_inside_the_color(string markdown, string label, string address)
    {
        var spans = Analyzed.OfDescription(markdown);

        Assert.All(spans.Over(label), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.Equal(address, s.LinkAddress);
        });
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Theory]
    [InlineData(":red(![chart (v2)](img.png)) after")]
    [InlineData(":red(![chart )](img.png)) after")]
    [InlineData(":red(![chart (](img.png)) after")]
    public void Keeps_parentheses_in_an_image_inside_the_color(string markdown)
    {
        var spans = Analyzed.OfDescription(markdown);

        Assert.All(spans.Over("chart"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Theory]
    [InlineData(":red(see https://example.com) after", "https://example.com")]
    [InlineData(":red(see https://en.wikipedia.org/wiki/Foo_(bar)) after", "https://en.wikipedia.org/wiki/Foo_(bar)")]
    [InlineData(":red(see https://x.org/a(b)c) after", "https://x.org/a(b)c")]
    public void Keeps_parentheses_in_a_typed_web_address_without_breaking_the_color(string markdown, string url)
    {
        var spans = Analyzed.OfDescription(markdown);

        Assert.All(spans.Over(url), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.Equal(url, s.LinkAddress);
        });
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Theory]
    [InlineData("see https://x.org/a(b", "see https://x.org/a(b")]
    [InlineData("see www.x.org/a(b", "see www.x.org/a(b")]
    [InlineData("see https://x.org/a\\(b", "see https://x.org/a(b")]
    [InlineData("see www.x.org/a\\(b", "see www.x.org/a(b")]
    public void Closes_a_color_and_keeps_plain_text_unchanged_after_escaping_an_unclosed_url_like_tail(
        string text,
        string expectedVisibleText)
    {
        var markdown = $":red({ColorText.Escaped(text)}) after";
        var spans = Analyzed.OfDescription(markdown);

        Assert.Equal($"{expectedVisibleText} after", StyledSpans.PlainText(markdown, MarkdownField.Description));
        Assert.All(spans.Over("see "), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Keeps_parentheses_inside_a_nested_bracket_inline_link_label_from_closing_the_color()
    {
        var spans = Analyzed.OfDescription(":red([a [b )] c](https://x)) after");

        Assert.All(spans.Over("a [b )] c"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.Equal("https://x", s.LinkAddress);
        });
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Keeps_parentheses_inside_a_reference_link_label_from_closing_the_color()
    {
        var spans = Analyzed.OfDescription(":red([docs )][p]) after\n\n[p]: https://x");

        Assert.All(spans.Over("docs )"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.Equal("https://x", s.LinkAddress);
        });
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Closes_a_color_when_brackets_start_a_malformed_link_destination()
    {
        var spans = Analyzed.OfDescription(":red(see [draft)](broken");

        Assert.All(spans.Over("see [draft"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.Null(s.LinkAddress);
        });
        Assert.All(spans.Over("](broken"), s =>
        {
            Assert.Null(s.Color);
            Assert.Null(s.LinkAddress);
        });
    }

    [Fact]
    public void Colors_parenthesis_text_inside_a_link_label_without_letting_an_unclosed_color_cross_out()
    {
        var closed = Analyzed.OfDescription("[:red(docs (v2))](https://x) after");
        Assert.All(closed.Over("docs (v2)"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.Equal("https://x", s.LinkAddress);
        });
        Assert.All(closed.Over("after"), s => Assert.Null(s.Color));

        var unclosed = Analyzed.OfDescription("[:red(docs](https://x)) after");
        Analyzed.AssertNoColor(unclosed);
        Assert.All(unclosed.Over(":red(docs"), s => Assert.Equal("https://x", s.LinkAddress));
    }

    [Fact]
    public void Keeps_emphasis_and_parenthesis_color_properly_nested()
    {
        var wrapped = Analyzed.OfDescription("*foo :red(bar) baz*");
        Assert.All(wrapped.Over("bar"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.True(s.Styles.HasFlag(SpanStyle.Italic));
        });
        Assert.All(wrapped.Over("foo "), s => Assert.True(s.Styles.HasFlag(SpanStyle.Italic)));

        var crossing = Analyzed.OfDescription(":red(foo *bar) baz*");
        Assert.All(crossing.Over("foo *bar"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.False(s.Styles.HasFlag(SpanStyle.Italic));
        });
        Assert.All(crossing.Over(" baz*"), s =>
        {
            Assert.Null(s.Color);
            Assert.False(s.Styles.HasFlag(SpanStyle.Italic));
        });
    }

    [Fact]
    public void Does_not_let_a_parenthesis_or_bracket_cross_an_inner_unclosed_color_of_the_other_form()
    {
        var parenOuter = Analyzed.OfDescription(":red(a :blue[b) c]");
        Assert.All(parenOuter.Over(":red(a "), s => Assert.Null(s.Color));
        Assert.All(parenOuter.Over("b) c"), s => Assert.Equal("blue", s.Color));

        var bracketOuter = Analyzed.OfDescription(":red[a :blue(b] c)");
        Assert.All(bracketOuter.Over(":red[a "), s => Assert.Null(s.Color));
        Assert.All(bracketOuter.Over("b] c"), s => Assert.Equal("blue", s.Color));
    }

    [Fact]
    public void Closes_a_color_when_an_unclosed_square_bracket_sits_inside_it()
    {
        var spans = Analyzed.OfDescription(":red(see [draft) after");

        Assert.All(spans.Over("see [draft"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Closes_a_color_when_plain_square_brackets_hold_a_closing_parenthesis_without_forming_a_link()
    {
        var spans = Analyzed.OfDescription(":red(see [a)] after");

        Assert.All(spans.Over("see [a"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("] after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Colors_nested_parenthesis_colors_with_the_inner_color_winning_inside()
    {
        var spans = Analyzed.OfDescription(":red(outer :blue(inner (deep)) tail) after");

        Assert.All(spans.Over("outer "), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("inner (deep)"), s => Assert.Equal("blue", s.Color));
        Assert.All(spans.Over(" tail"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Keeps_outer_parenthesis_depth_balanced_around_a_nested_color()
    {
        var spans = Analyzed.OfDescription(":red(a (b :blue(c)) d) after");

        Assert.All(spans.Over("c"), s => Assert.Equal("blue", s.Color));
        Assert.All(spans.Over(" d"), s => Assert.Equal("red", s.Color));
        Assert.All(spans.Over("after"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Supports_mixing_parenthesis_and_older_bracket_colors_when_nested()
    {
        var outerParen = Analyzed.OfDescription(":red(a :blue[b] c) after");
        Assert.All(outerParen.Over("a "), s => Assert.Equal("red", s.Color));
        Assert.All(outerParen.Over("b"), s => Assert.Equal("blue", s.Color));
        Assert.All(outerParen.Over(" c"), s => Assert.Equal("red", s.Color));
        Assert.All(outerParen.Over("after"), s => Assert.Null(s.Color));

        var outerBracket = Analyzed.OfDescription(":red[a :blue(b) c] after");
        Assert.All(outerBracket.Over("a "), s => Assert.Equal("red", s.Color));
        Assert.All(outerBracket.Over("b"), s => Assert.Equal("blue", s.Color));
        Assert.All(outerBracket.Over(" c"), s => Assert.Equal("red", s.Color));
        Assert.All(outerBracket.Over("after"), s => Assert.Null(s.Color));
    }

    [Theory]
    [InlineData(":red(text]")]
    [InlineData(":red[text)")]
    [InlineData(":red(urgent")]
    [InlineData(":red(call (later)")]
    [InlineData(":teal(urgent)")]
    [InlineData("a:red(urgent)")]
    [InlineData("\\:red(urgent)")]
    public void Leaves_unclosed_mismatched_unknown_attached_or_escaped_directives_as_plain_text(string markdown)
    {
        var spans = Analyzed.OfDescription(markdown);

        Assert.All(spans.All, s => Assert.Null(s.Color));
    }

    [Fact]
    public void Marks_an_empty_parenthesis_color_without_coloring_neighbours()
    {
        var spans = Analyzed.OfDescription("a :red() b");

        Assert.All(spans.Over(":red()"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.True(s.Styles.HasFlag(SpanStyle.Marker));
        });
        Assert.All(spans.Over("a "), s => Assert.Null(s.Color));
        Assert.All(spans.Over(" b"), s => Assert.Null(s.Color));
    }

    [Fact]
    public void Combines_parenthesis_color_with_bold_italic_and_inline_code()
    {
        var spans = Analyzed.OfDescription(":red(**bold** _italic_ `code`)");

        Assert.All(spans.Over("bold"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.True(s.Styles.HasFlag(SpanStyle.Bold));
        });
        Assert.All(spans.Over("italic"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.True(s.Styles.HasFlag(SpanStyle.Italic));
        });
        Assert.All(spans.Over("code"), s =>
        {
            Assert.Equal("red", s.Color);
            Assert.True(s.Styles.HasFlag(SpanStyle.Code));
        });
    }
}
