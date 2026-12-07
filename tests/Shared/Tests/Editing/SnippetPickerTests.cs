using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Editing.Tests;

[Unit]
public class SnippetPickerTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 5, 14, 7, 9, TimeSpan.Zero);

    /// <summary>The snippets matching a field written as <c>text/typed«»</c>, with the "/" at <paramref name="slashIndex"/>.</summary>
    private static IReadOnlyList<ISnippet> Match(string marked, int slashIndex) =>
        SnippetPicker.Matching(Marked.Field(marked), slashIndex);

    // Opening

    [Theory]
    [InlineData("/", 0, true)]
    [InlineData("a /", 2, true)]
    [InlineData("a\n/", 2, true)]
    [InlineData("a/", 1, false)]
    [InlineData("a//", 2, false)]
    [InlineData("a/b", 1, false)]
    [InlineData("a b", 1, false)]
    [InlineData("a\t/", 2, false)]
    [InlineData("a b", 0, false)]
    public void Opens_for_a_slash_at_a_line_start_or_after_a_space_and_not_otherwise(string text, int slashIndex, bool opens)
    {
        Assert.Equal(opens, SnippetPicker.OpensAt(text, slashIndex));
    }

    // Matching

    [Fact]
    public void Matches_every_snippet_in_the_catalogs_order_when_nothing_is_typed_after_the_slash()
    {
        Assert.Equal(Snippets.All, Match("/«»", 0));
    }

    [Fact]
    public void Matches_a_snippet_whose_name_starts_with_the_typed_text()
    {
        Assert.Equal([Snippets.Note], Match("/no«»", 0));
    }

    [Fact]
    public void Matches_ignoring_case()
    {
        Assert.Equal([Snippets.Note], Match("/NoT«»", 0));
    }

    [Fact]
    public void Matches_a_snippet_when_any_word_of_its_name_starts_with_the_typed_text()
    {
        Assert.Equal([Snippets.HorizontalLine], Match("/line«»", 0));
        Assert.Equal([Snippets.DateStamp, Snippets.DateAndTimeStamp], Match("/stamp«»", 0));
    }

    [Fact]
    public void Does_not_match_text_from_the_middle_of_a_word()
    {
        Assert.Empty(Match("/ote«»", 0));
    }

    [Fact]
    public void Matches_several_snippets_in_the_catalogs_order()
    {
        Assert.Equal([Snippets.DateStamp, Snippets.DateAndTimeStamp], Match("/da«»", 0));
    }

    [Fact]
    public void Matches_by_the_text_between_the_slash_and_the_cursor_only()
    {
        Assert.Equal([Snippets.Note], Match("buy /no«»thing else", 4));
    }

    [Theory]
    [InlineData("/no«»", 1)]
    [InlineData("/no«»", -1)]
    [InlineData("/no«»", 5)]
    [InlineData("/no«»", 100)]
    public void Matching_rejects_an_index_that_is_not_a_slash(string marked, int slashIndex)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Match(marked, slashIndex));
    }

    [Fact]
    public void Matching_rejects_a_slash_that_is_after_the_cursor()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Match("ab«»/no", 2));
    }

    // What the list shows

    private static readonly IReadOnlyList<ISnippet> WithoutTaskReference = [.. Snippets.All.Where(snippet => snippet != Snippets.TaskReference)];

    private static IReadOnlyList<ISnippet>? Shown(string marked, int slashIndex, IReadOnlyList<ISnippet>? offered = null) =>
        SnippetPicker.ShownAt(Marked.Field(marked), slashIndex, offered ?? WithoutTaskReference);

    [Fact]
    public void Shows_every_offered_snippet_in_the_offered_order_when_nothing_is_typed_after_the_slash()
    {
        Assert.Equal(WithoutTaskReference, Shown("/«»", 0));
    }

    [Fact]
    public void Shows_the_offered_snippets_in_the_offered_order_not_the_catalogs()
    {
        var offered = new[] { Snippets.DateAndTimeStamp, Snippets.DateStamp, Snippets.Note };

        Assert.Equal([Snippets.DateAndTimeStamp, Snippets.DateStamp], Shown("/da«»", 0, offered));
    }

    [Fact]
    public void Narrows_as_text_is_typed()
    {
        Assert.Equal([Snippets.DateStamp, Snippets.DateAndTimeStamp], Shown("/da«»", 0));
        Assert.Equal([Snippets.DateAndTimeStamp], Shown("/date and«»", 0));
    }

    [Fact]
    public void Shows_only_offered_snippets_that_match()
    {
        Assert.Equal([Snippets.Note], Shown("/no«»", 0, [Snippets.Note, Snippets.Tip]));
    }

    [Fact]
    public void Closes_when_the_cursor_is_at_the_slash()
    {
        Assert.Null(Shown("«»/no", 0));
    }

    [Fact]
    public void Closes_when_the_cursor_is_before_the_slash()
    {
        Assert.Null(Shown("«»ab /no", 3));
    }

    [Fact]
    public void Closes_when_the_slash_no_longer_opens_the_picker()
    {
        Assert.Null(Shown("a/no«»", 1));
    }

    [Fact]
    public void Closes_when_nothing_offered_matches()
    {
        Assert.Null(Shown("/zzz«»", 0));
    }

    [Fact]
    public void Closes_when_only_a_snippet_that_is_not_offered_matches_and_shows_it_when_it_is_offered()
    {
        Assert.Null(Shown("/task«»", 0));
        Assert.Equal([Snippets.TaskReference], Shown("/task«»", 0, Snippets.All));
    }

    [Fact]
    public void Shows_the_list_for_a_slash_after_a_space_or_a_line_break()
    {
        Assert.Equal([Snippets.Note], Shown("a /no«»", 2));
        Assert.Equal([Snippets.Note], Shown("a\n/no«»", 2));
    }

    [Fact]
    public void Shows_what_is_typed_between_the_slash_and_the_cursor_only()
    {
        Assert.Equal([Snippets.Note], Shown("buy /no«»thing else", 4));
    }

    [Fact]
    public void Showing_rejects_a_null_argument()
    {
        Assert.Throws<ArgumentNullException>(() => SnippetPicker.ShownAt(null!, 0, Snippets.All));
        Assert.Throws<ArgumentNullException>(() => SnippetPicker.ShownAt(Marked.Field("/«»"), 0, null!));
    }

    // What a list opened by a key shows

    private static IReadOnlyList<ISnippet>? ShownFromIndex(string marked, int from, IReadOnlyList<ISnippet>? offered = null) =>
        SnippetPicker.ShownFrom(Marked.Field(marked), from, offered ?? Snippets.All);

    [Fact]
    public void Shows_every_offered_snippet_in_the_offered_order_when_the_cursor_is_at_the_start_of_the_list()
    {
        var offered = new[] { Snippets.Tip, Snippets.DateStamp, Snippets.Note };

        Assert.Equal(offered, ShownFromIndex("ab «»cd", 3, offered));
        Assert.Equal(Snippets.All, ShownFromIndex("«»", 0));
    }

    [Fact]
    public void Shows_every_offered_snippet_when_the_selection_starts_at_the_start_of_the_list()
    {
        Assert.Equal(Snippets.All, ShownFromIndex("ab «cd»", 3));
    }

    [Fact]
    public void Shows_the_offered_snippets_matching_the_typed_text_ignoring_case_in_the_offered_order()
    {
        var offered = new[] { Snippets.DateAndTimeStamp, Snippets.Tip, Snippets.DateStamp };

        Assert.Equal([Snippets.DateAndTimeStamp, Snippets.DateStamp], ShownFromIndex("buy da«»", 4, offered));
        Assert.Equal([Snippets.Tip], ShownFromIndex("TIP«»", 0, offered));
    }

    [Fact]
    public void Shows_a_snippet_when_any_word_of_its_name_starts_with_the_typed_text()
    {
        Assert.Equal([Snippets.CodeBlock], ShownFromIndex("bl«»", 0));
    }

    [Fact]
    public void Shows_what_is_typed_between_the_start_of_the_list_and_the_cursor_only()
    {
        Assert.Equal([Snippets.Note], ShownFromIndex("buy no«»thing else", 4));
    }

    [Fact]
    public void Shows_only_offered_snippets_so_a_match_that_is_not_offered_closes_the_list()
    {
        Assert.Null(ShownFromIndex("code«»", 0, [Snippets.Note, Snippets.Tip]));
        Assert.Equal([Snippets.CodeBlock], ShownFromIndex("code«»", 0, [Snippets.Note, Snippets.CodeBlock]));
    }

    [Fact]
    public void Shows_nothing_and_closes_when_no_offered_snippet_matches()
    {
        Assert.Null(ShownFromIndex("zzz«»", 0));
    }

    [Fact]
    public void Closes_when_the_typed_text_has_a_line_break()
    {
        Assert.Null(ShownFromIndex("no\nte«»", 0));
    }

    [Fact]
    public void Closes_when_the_cursor_is_before_the_start_of_the_list()
    {
        Assert.Null(ShownFromIndex("«»ab no", 3));
    }

    [Fact]
    public void Shows_a_list_that_starts_right_after_a_letter()
    {
        Assert.Equal(Snippets.All, ShownFromIndex("abc«»", 3));
        Assert.Equal([Snippets.Note], ShownFromIndex("abcno«»", 3));
    }

    [Fact]
    public void Showing_from_an_index_rejects_a_null_argument()
    {
        Assert.Throws<ArgumentNullException>(() => SnippetPicker.ShownFrom(null!, 0, Snippets.All));
        Assert.Throws<ArgumentNullException>(() => SnippetPicker.ShownFrom(Marked.Field("«»"), 0, null!));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(4)]
    public void Showing_from_an_index_rejects_one_outside_the_text(int from)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ShownFromIndex("abc«»", from));
    }

    // Inserting

    [Fact]
    public void Inserting_replaces_the_slash_and_the_text_typed_after_it()
    {
        var field = Marked.Field("due /da«» soon");

        var result = SnippetPicker.Insert(field, 4, Snippets.DateStamp, new SnippetInput { Now = Now });

        Assert.Equal("due 2026-03-05«» soon", Marked.Show(result));
    }

    [Fact]
    public void Inserting_with_only_the_slash_typed_replaces_just_the_slash()
    {
        var result = SnippetPicker.Insert(Marked.Field("/«»"), 0, Snippets.DateStamp, new SnippetInput { Now = Now });

        Assert.Equal("2026-03-05«»", Marked.Show(result));
    }

    [Fact]
    public void Inserting_a_link_gives_it_an_empty_label_and_the_clipboards_address()
    {
        var field = Marked.Field("see /li«» now");

        var result = SnippetPicker.Insert(field, 4, Snippets.Link, new SnippetInput { ClipboardText = "https://example.com/a" });

        Assert.Equal("see [](https://example.com/a) now", result.Text);
    }

    [Fact]
    public void Inserting_a_link_without_a_web_address_on_the_clipboard_leaves_the_label_and_address_empty()
    {
        var result = SnippetPicker.Insert(Marked.Field("/li«»"), 0, Snippets.Link, new SnippetInput { ClipboardText = "just words" });

        Assert.Equal("[]()", result.Text);
    }

    [Fact]
    public void Inserting_a_block_removes_the_typed_text_and_adds_the_block()
    {
        var result = SnippetPicker.Insert(Marked.Field("/no«»"), 0, Snippets.Note, new SnippetInput());

        Assert.StartsWith("> [!NOTE]", result.Text);
        Assert.DoesNotContain("/no", result.Text);
    }

    [Fact]
    public void Inserting_rejects_an_index_that_is_not_a_slash()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SnippetPicker.Insert(Marked.Field("/da«»"), 1, Snippets.DateStamp, new SnippetInput { Now = Now }));
    }

    [Fact]
    public void Inserting_rejects_a_slash_that_is_after_the_cursor()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            SnippetPicker.Insert(Marked.Field("ab«»/da"), 2, Snippets.DateStamp, new SnippetInput { Now = Now }));
    }

    [Fact]
    public void Inserting_rejects_missing_input_the_snippet_needs()
    {
        Assert.ThrowsAny<ArgumentException>(() =>
            SnippetPicker.Insert(Marked.Field("/da«»"), 0, Snippets.DateStamp, new SnippetInput()));
    }
}
