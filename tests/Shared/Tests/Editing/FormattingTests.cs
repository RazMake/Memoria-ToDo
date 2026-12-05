using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Editing.Tests;

[Unit]
public class FormattingTests
{
    private static readonly string[] Palette = ["red", "orange", "green", "blue", "purple", "gray"];

    public static TheoryData<Func<TextAndSelection, TextAndSelection>, string> Wrappers => new()
    {
        { Formatting.Bold, "**" },
        { Formatting.Italic, "*" },
        { Formatting.Strikethrough, "~~" },
        { Formatting.InlineCode, "`" },
    };

    private static string Apply(Func<TextAndSelection, TextAndSelection> command, string marked) =>
        Marked.Show(command(Marked.Field(marked)));

    [Theory]
    [MemberData(nameof(Wrappers))]
    public void A_wrapping_command_puts_its_markers_around_the_selection(Func<TextAndSelection, TextAndSelection> command, string marker)
    {
        Assert.Equal($"say {marker}«hello»{marker} now", Apply(command, "say «hello» now"));
    }

    [Theory]
    [MemberData(nameof(Wrappers))]
    public void A_wrapping_command_with_no_selection_inserts_both_markers_with_the_cursor_between(Func<TextAndSelection, TextAndSelection> command, string marker)
    {
        Assert.Equal($"say {marker}«»{marker} now", Apply(command, "say «» now"));
    }

    [Theory]
    [MemberData(nameof(Wrappers))]
    public void A_wrapping_command_removes_its_markers_from_text_that_already_has_them(Func<TextAndSelection, TextAndSelection> command, string marker)
    {
        Assert.Equal("say «hello» now", Apply(command, $"say {marker}«hello»{marker} now"));
    }

    [Fact]
    public void Bold_wraps_the_whole_text_when_all_of_it_is_selected()
    {
        Assert.Equal("**«all of it»**", Apply(Formatting.Bold, "«all of it»"));
    }

    [Fact]
    public void Color_wraps_the_selection_in_the_chosen_colors_markers()
    {
        var result = Formatting.Color(Marked.Field("an «urgent» job"), "red", Palette);

        Assert.Equal("an :red(«urgent») job", Marked.Show(result));
    }

    [Fact]
    public void Color_with_no_selection_inserts_both_markers_with_the_cursor_between()
    {
        var result = Formatting.Color(Marked.Field("an «» job"), "green", Palette);

        Assert.Equal("an :green(«») job", Marked.Show(result));
    }

    [Fact]
    public void Color_with_the_texts_own_color_removes_the_color()
    {
        var result = Formatting.Color(Marked.Field("an :red[«urgent»] job"), "red", Palette);

        Assert.Equal("an «urgent» job", Marked.Show(result));
    }

    [Fact]
    public void Color_with_another_color_replaces_the_texts_color()
    {
        var result = Formatting.Color(Marked.Field(":red[«urgent»]"), "blue", Palette);

        Assert.Equal(":blue(«urgent»)", Marked.Show(result));
    }

    [Fact]
    public void Color_rejects_a_name_that_is_not_in_the_palette()
    {
        Assert.Throws<ArgumentException>(() => Formatting.Color(Marked.Field("«urgent»"), "pink", Palette));
    }

    [Fact]
    public void Color_rejects_a_name_that_differs_from_a_palette_name_only_in_case()
    {
        Assert.Throws<ArgumentException>(() => Formatting.Color(Marked.Field("«urgent»"), "Red", Palette));
    }

    [Theory]
    [InlineData(1, "# ")]
    [InlineData(2, "## ")]
    [InlineData(3, "### ")]
    public void Heading_puts_its_hashes_and_a_space_at_the_start_of_the_line(int level, string prefix)
    {
        var result = Formatting.Heading(Marked.Field("buy «milk»"), level);

        Assert.Equal($"{prefix}buy «milk»", Marked.Show(result));
    }

    [Fact]
    public void Heading_changes_only_the_line_the_selection_is_on()
    {
        var result = Formatting.Heading(Marked.Field("first\nsec«ond»\nthird"), 2);

        Assert.Equal("first\n## sec«ond»\nthird", Marked.Show(result));
    }

    [Fact]
    public void Heading_with_a_cursor_in_empty_text_makes_an_empty_heading()
    {
        var result = Formatting.Heading(Marked.Field("«»"), 1);

        Assert.Equal("# «»", Marked.Show(result));
    }

    [Fact]
    public void Heading_of_the_same_level_again_removes_the_heading()
    {
        var result = Formatting.Heading(Marked.Field("## «milk»"), 2);

        Assert.Equal("«milk»", Marked.Show(result));
    }

    [Fact]
    public void Heading_of_another_level_replaces_the_heading()
    {
        var result = Formatting.Heading(Marked.Field("# «milk»"), 3);

        Assert.Equal("### «milk»", Marked.Show(result));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(-1)]
    public void Heading_rejects_a_level_outside_1_to_3(int level)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Formatting.Heading(Marked.Field("«milk»"), level));
    }

    [Fact]
    public void Bold_wraps_a_selection_that_spans_several_lines_as_one_stretch()
    {
        Assert.Equal("**«one\ntwo»**", Apply(Formatting.Bold, "«one\ntwo»"));
    }

    [Fact]
    public void Color_wraps_text_that_is_already_bold_without_touching_the_bold_markers()
    {
        var result = Formatting.Color(Marked.Field("**«urgent»**"), "red", Palette);

        Assert.Equal("**:red(«urgent»)**", Marked.Show(result));
    }

    [Fact]
    public void Color_escapes_an_unmatched_parenthesis_in_the_selection()
    {
        var result = Formatting.Color(Marked.Field("«smile :)»"), "red", Palette);

        Assert.Equal(":red(«smile :\\)»)", Marked.Show(result));
    }

    [Fact]
    public void Color_keeps_parentheses_inside_inline_code_unchanged()
    {
        var result = Formatting.Color(Marked.Field("«`f(`»"), "red", Palette);

        Assert.Equal(":red(«`f(`»)", Marked.Show(result));
    }

    [Fact]
    public void Color_leaves_balanced_parentheses_in_the_selection_unchanged()
    {
        var result = Formatting.Color(Marked.Field("«call me (later)»"), "red", Palette);

        Assert.Equal(":red(«call me (later)»)", Marked.Show(result));
    }

    [Theory]
    [InlineData("«open (»", ":red(«open \\(»)")]
    [InlineData("«)(»", ":red(«\\)\\(»)")]
    [InlineData("«smile :\\)»", ":red(«smile :\\)»)")]
    [InlineData("«\\\\)»", ":red(«\\\\\\)»)")]
    [InlineData("«[docs](https://x.com \"say :)\")»", ":red(«[docs](https://x.com \"say :)\")»)")]
    [InlineData("«https://en.wikipedia.org/wiki/Foo_(bar)»", ":red(«https://en.wikipedia.org/wiki/Foo_(bar)»)")]
    [InlineData("«https://x.org/a(b»", ":red(«https\\://x.org/a\\(b»)")]
    [InlineData("«[smile :)](https://x)»", ":red(«[smile :\\)](https://x)»)")]
    [InlineData("«[a (b](https://x) c)»", ":red(«[a \\(b](https://x) c\\)»)")]
    [InlineData("«a :blue(hi»", ":red(«a :blue\\(hi»)")]
    [InlineData("«a :blue(hi)»", ":red(«a :blue(hi)»)")]
    public void Color_escapes_only_parentheses_that_would_break_the_color(string before, string expected)
    {
        var result = Formatting.Color(Marked.Field(before), "red", Palette);

        Assert.Equal(expected, Marked.Show(result));
    }

    [Fact]
    public void Color_removes_a_parenthesis_color_when_chosen_again_and_keeps_backslashes_inside()
    {
        var removed = Formatting.Color(Marked.Field("an :red(«smile :\\)») job"), "red", Palette);

        Assert.Equal("an «smile :\\)» job", Marked.Show(removed));

        var recolored = Formatting.Color(removed, "red", Palette);

        Assert.Equal("an :red(«smile :\\)») job", Marked.Show(recolored));
    }

    [Fact]
    public void Color_replaces_a_parenthesis_color_without_touching_its_contents()
    {
        var result = Formatting.Color(Marked.Field(":red(«smile :\\)»)"), "blue", Palette);

        Assert.Equal(":blue(«smile :\\)»)", Marked.Show(result));
    }

    [Theory]
    [InlineData(":red[«smile :)»]", ":blue(«smile :\\)»)")]
    [InlineData(":red[«a \\] b»]", ":blue(«a \\] b»)")]
    [InlineData(":red[«a\\»]", ":blue(«a\\\\»)")]
    public void Color_converts_an_older_bracket_color_to_parentheses_and_escapes_its_contents(string before, string expected)
    {
        var result = Formatting.Color(Marked.Field(before), "blue", Palette);

        Assert.Equal(expected, Marked.Show(result));
    }

    [Theory]
    [InlineData(":red[«urgent»)", ":red[:blue(«urgent»))")]
    [InlineData(":red(«urgent»]", ":red(:blue(«urgent»)]")]
    public void Color_does_not_treat_mismatched_markers_as_an_existing_color(string before, string expected)
    {
        var result = Formatting.Color(Marked.Field(before), "blue", Palette);

        Assert.Equal(expected, Marked.Show(result));
    }

    [Theory]
    [InlineData("a \\«x»", "a :red(«\\x»)")]
    [InlineData("a \\\\\\«x»", "a :red(«\\\\\\x»)")]
    [InlineData("a \\\\«x»", "a \\\\:red(«x»)")]
    [InlineData("«\\»)", ":red(«\\)»)")]
    [InlineData("«a\\»*", ":red(«a\\*»)")]
    [InlineData("«a\\»\nb", ":red(«a\\\n»)b")]
    [InlineData("«a\\»\r\nb", ":red(«a\\\r\n»)b")]
    [InlineData("«a\\» b", ":red(«a\\\\») b")]
    [InlineData("«a\\»", ":red(«a\\\\»)")]
    [InlineData("«a\\\\»)", ":red(«a\\\\»))")]
    [InlineData("\\«»*", ":red(«\\*»)")]
    [InlineData("\\«»a", ":red(«\\\\»)a")]
    [InlineData("\\«»", ":red(«\\\\»)")]
    public void Color_never_splits_an_escape_at_the_selections_edges(string before, string expected)
    {
        var result = Formatting.Color(Marked.Field(before), "red", Palette);

        Assert.Equal(expected, Marked.Show(result));
    }
}
