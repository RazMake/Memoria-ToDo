using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Rendering.Tests;

/// <summary>Escaping unmatched parentheses so text stays whole inside <c>:name(…)</c>.</summary>
[Unit]
public sealed class ColorTextTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("urgent", "urgent")]
    [InlineData("call me (later)", "call me (later)")]
    [InlineData("a (b (c)) d", "a (b (c)) d")]
    [InlineData("smile :\\)", "smile :\\)")]
    [InlineData("open \\(", "open \\(")]
    [InlineData("`f(` and `)`", "`f(` and `)`")]
    [InlineData("[docs](https://en.wikipedia.org/wiki/Foo_(bar))", "[docs](https://en.wikipedia.org/wiki/Foo_(bar))")]
    [InlineData("[docs](https://x.com \"say :)\")", "[docs](https://x.com \"say :)\")")]
    [InlineData("![chart](img.png \"say :)\")", "![chart](img.png \"say :)\")")]
    [InlineData("<https://x.org/a(b>", "<https://x.org/a(b>")]
    [InlineData("https://en.wikipedia.org/wiki/Foo_(bar)", "https://en.wikipedia.org/wiki/Foo_(bar)")]
    [InlineData("see https://x.org/a(b) more", "see https://x.org/a(b) more")]
    [InlineData("a :blue(hi) b", "a :blue(hi) b")]
    public void Keeps_balanced_or_protected_parentheses_unchanged(string text, string expected)
    {
        Assert.Equal(expected, ColorText.Escaped(text));
    }

    [Theory]
    [InlineData("smile :)", "smile :\\)")]
    [InlineData("open (", "open \\(")]
    [InlineData(")(", "\\)\\(")]
    [InlineData("((a)", "\\((a)")]
    [InlineData("(a))", "(a)\\)")]
    [InlineData("\\\\)", "\\\\\\)")]
    [InlineData("\\( )", "\\( \\)")]
    [InlineData("[smile :)](https://x)", "[smile :\\)](https://x)")]
    [InlineData("[a (b](https://x) c)", "[a \\(b](https://x) c\\)")]
    [InlineData("a :blue(hi", "a :blue\\(hi")]
    [InlineData("a :blue[hi", "a :blue\\[hi")]
    [InlineData("a :blue(hi (there)", "a :blue\\(hi (there)")]
    [InlineData("a :blue[smile :)]", "a :blue[smile :\\)]")]
    [InlineData("see https://x.org/a(b", "see https\\://x.org/a\\(b")]
    [InlineData("see www.x.org/a(b", "see www\\.x.org/a\\(b")]
    [InlineData("https://x.org/a\\(b", "https\\://x.org/a\\(b")]
    [InlineData("see https://x.org/a\\(b", "see https\\://x.org/a\\(b")]
    [InlineData("www.x.org/a\\(b", "www\\.x.org/a\\(b")]
    [InlineData("see https://x.org/a(b more", "see https://x.org/a\\(b more")]
    [InlineData("# heading (\n- item )", "# heading (\n- item )")]
    public void Escapes_only_parentheses_that_would_close_or_break_a_surrounding_color(string text, string expected)
    {
        Assert.Equal(expected, ColorText.Escaped(text));
    }

    [Fact]
    public void Refuses_missing_text()
    {
        Assert.Throws<ArgumentNullException>(() => ColorText.Escaped(null!));
    }
}
