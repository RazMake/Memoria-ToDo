using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Editing.Tests;

/// <summary>The bulleted-list command: adds "- " to each selected line, or removes the markers when every selected line has one.</summary>
[Unit]
public class ToggleBulletsTests
{
    private static string Toggle(string marked) => Marked.Show(Lists.ToggleBullets(Marked.Field(marked)));

    [Fact]
    public void Refuses_a_missing_field()
    {
        Assert.Throws<ArgumentNullException>(() => Lists.ToggleBullets(null!));
    }

    [Fact]
    public void Adds_a_marker_to_the_line_the_cursor_is_on_and_keeps_the_cursor_in_the_same_place()
    {
        Assert.Equal("- bu«»y milk", Toggle("bu«»y milk"));
    }

    [Fact]
    public void Adds_a_marker_to_every_selected_line_and_keeps_the_selection_over_the_same_text()
    {
        Assert.Equal("- ab«c\n- de»f\ngh", Toggle("ab«c\nde»f\ngh"));
    }

    [Fact]
    public void Keeps_a_selection_that_starts_at_the_start_of_a_line_over_the_same_text()
    {
        Assert.Equal("- «a\n- b»\nc", Toggle("«a\nb»\nc"));
    }

    [Theory]
    [InlineData("  nap«»", "  - nap«»")]
    [InlineData("\tnap«»", "\t- nap«»")]
    public void Adds_the_marker_after_the_indentation_so_a_nested_line_stays_nested(string marked, string expected)
    {
        Assert.Equal(expected, Toggle(marked));
    }

    [Theory]
    [InlineData("1. on«»e", "- on«»e")]
    [InlineData("  12. on«»e", "  - on«»e")]
    public void Replaces_a_numbered_marker_with_a_bullet(string marked, string expected)
    {
        Assert.Equal(expected, Toggle(marked));
    }

    [Fact]
    public void Turns_every_selected_numbered_item_into_a_bullet_and_keeps_the_selection_over_the_same_text()
    {
        Assert.Equal("- on«e\n- tw»o", Toggle("1. on«e\n2. tw»o"));
    }

    [Theory]
    [InlineData("-a«»")]
    [InlineData("*bold*«»")]
    [InlineData("**bold**«»")]
    public void Treats_a_dash_or_star_without_a_space_after_it_as_text_not_a_marker(string marked)
    {
        var text = marked.Replace("«»", "");

        Assert.Equal($"- {text}«»", Toggle(marked));
    }

    [Theory]
    [InlineData("- a«»", "a«»")]
    [InlineData("* a«»", "a«»")]
    [InlineData("+ a«»", "a«»")]
    [InlineData("  - a«»", "  a«»")]
    public void Removes_the_marker_from_a_line_that_has_one_keeping_its_indentation(string marked, string expected)
    {
        Assert.Equal(expected, Toggle(marked));
    }

    [Fact]
    public void Removes_the_markers_when_every_selected_line_has_one_whatever_its_kind()
    {
        Assert.Equal("a«\n  b\nc»", Toggle("- a«\n  * b\n+ c»"));
    }

    [Fact]
    public void Keeps_the_selection_over_the_same_text_when_it_starts_at_the_start_of_a_marked_line()
    {
        Assert.Equal("«a\nb»", Toggle("«- a\n- b»"));
    }

    [Fact]
    public void Only_changes_the_selected_lines()
    {
        Assert.Equal("- a\nb«»\n- c", Toggle("- a\n- b«»\n- c"));
    }

    [Fact]
    public void Adds_markers_to_a_selection_when_some_selected_line_has_none_and_leaves_the_other_lines_alone()
    {
        Assert.Equal("a\n- b«\n- c»\nd", Toggle("a\nb«\nc»\nd"));
    }

    [Fact]
    public void Puts_the_marker_before_a_cursor_at_the_start_of_a_line()
    {
        Assert.Equal("- «»buy", Toggle("«»buy"));
    }

    [Fact]
    public void Leaves_out_the_line_a_selection_ends_at_the_very_start_of()
    {
        Assert.Equal("- «a\n»b", Toggle("«a\n»b"));
    }

    [Fact]
    public void Leaves_lines_that_are_already_items_as_they_are_when_adding_to_the_others_so_no_line_gets_two_markers()
    {
        Assert.Equal("«- a\n- b\n* c\n- d»", Toggle("«- a\nb\n* c\n1. d»"));
    }

    [Fact]
    public void Gives_a_marker_to_a_blank_line_when_a_selection_inside_that_line_alone_is_made()
    {
        Assert.Equal("a\n  - \nb", Lists.ToggleBullets(Marked.Field("a\n « »\nb")).Text);
    }

    [Fact]
    public void Adds_markers_to_every_selected_line_when_a_numbered_item_is_among_unmarked_lines()
    {
        Assert.Equal("- «a\n- b\n- c»", Toggle("1. «a\nb\nc»"));
    }

    [Fact]
    public void Skips_blank_lines_when_adding()
    {
        Assert.Equal("- «a\n\n  \n- b»", Toggle("«a\n\n  \nb»"));
    }

    [Fact]
    public void Ignores_blank_lines_when_deciding_whether_every_selected_line_has_a_marker_and_leaves_them_as_they_are()
    {
        Assert.Equal("«a\n\n  \nb»", Toggle("«- a\n\n  \n- b»"));
    }

    [Fact]
    public void Gives_a_marker_to_a_blank_line_when_the_cursor_is_on_that_line_alone_so_the_user_can_start_a_list()
    {
        Assert.Equal("a\n- «»\nb", Toggle("a\n«»\nb"));
    }

    [Fact]
    public void Gives_a_marker_to_an_empty_field()
    {
        Assert.Equal("- «»", Toggle("«»"));
    }

    [Fact]
    public void Removes_the_marker_of_a_line_with_only_a_marker_when_the_cursor_is_on_it_alone()
    {
        Assert.Equal("a\n«»\nb", Toggle("a\n- «»\nb"));
    }

    [Fact]
    public void Changes_nothing_when_the_selection_covers_only_blank_lines()
    {
        Assert.Equal("x\n«\n»\ny", Toggle("x\n«\n»\ny"));
    }

    [Fact]
    public void Takes_off_the_markers_it_added_when_run_again_on_the_same_selection()
    {
        const string original = "  ab«c\n\n  de»f\ngh";

        var twice = Lists.ToggleBullets(Lists.ToggleBullets(Marked.Field(original)));

        Assert.Equal(original, Marked.Show(twice));
    }
}
