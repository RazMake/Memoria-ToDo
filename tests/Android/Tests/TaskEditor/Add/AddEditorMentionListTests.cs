using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// Where the "@" list of Add opens and closes, and what it shows. Where an "@" opens the list is Editing's rule and which contacts match
/// is Contacts' search; these tests check that the editor uses them as the desktop does. Over the real Contacts seeded from literal JSON.
/// </summary>
[Unit]
public sealed class AddEditor_the_mention_list : AddEditorMentionTestBase
{
    public AddEditor_the_mention_list() => UseContacts();

    [Fact]
    public void is_closed_until_an_at_sign_is_typed()
    {
        Keys("ab");

        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void opens_for_a_typed_at_sign_with_the_first_seven_contacts_as_full_name_and_alias_or_id()
    {
        Keys("@");

        Assert.Equal(
            ["Ana Pop (anap)", "Bob Stan (bob)", "Cris Ilie (ci)", "Dan Rus (dan)", "Eva Mic (eva)", "Fay Nan (fay)", "Gus Oro (gus)"],
            RowTexts);
        Assert.Equal("@", Editor.Description.Text);
    }

    [Fact]
    public void opens_in_the_title_too()
    {
        Editor.FocusedField = EditorField.Title;

        Keys("@", EditorField.Title);

        Assert.Equal(7, Editor.MentionRows?.Count);
    }

    [Fact]
    public void opens_after_a_character_that_is_not_a_letter_or_a_digit()
    {
        Keys("see (@");

        Assert.NotNull(Editor.MentionRows);
    }

    [Fact]
    public void does_not_open_for_an_at_sign_inside_a_word()
    {
        Keys("ab@");

        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void does_not_open_for_pasted_text_that_contains_an_at_sign()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection("a @an", 5, 0));

        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void narrows_as_the_user_types_by_Contacts_search()
    {
        Keys("@");

        Keys("ana p");

        Assert.Equal(["Ana Pop (anap)"], RowTexts);
    }

    [Fact]
    public void widens_again_when_typed_text_is_erased_without_leaving_the_query()
    {
        Keys("@bo");
        Assert.Equal(["Bob Stan (bob)"], RowTexts);

        Erase();
        Erase();

        Assert.Equal("@", Editor.Description.Text);
        Assert.Equal(7, Editor.MentionRows?.Count);
    }

    [Fact]
    public void closes_when_no_contact_matches_and_keeps_the_text()
    {
        Keys("@zzz");

        Assert.Null(Editor.MentionRows);
        Assert.Equal("@zzz", Editor.Description.Text);
    }

    [Fact]
    public void opens_again_when_erasing_brings_a_match_back_after_it_closed_for_no_match()
    {
        Keys("@anz");
        Assert.Null(Editor.MentionRows);

        Erase();

        Assert.Contains("Ana Pop (anap)", RowTexts);
    }

    [Fact]
    public void closes_when_the_cursor_leaves_the_query()
    {
        Keys("see @an");
        Assert.NotNull(Editor.MentionRows);

        MoveCursor(0);

        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void closes_when_a_line_break_ends_the_query()
    {
        Keys("@an");

        Keys("\n");

        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void opens_again_when_an_erase_leaves_the_cursor_after_a_partial_mention()
    {
        Keys("see @ana");
        Editor.CloseMentionList();
        Assert.Null(Editor.MentionRows);

        Erase();

        Assert.Equal("see @an", Editor.Description.Text);
        Assert.Contains("Ana Pop (anap)", RowTexts);
    }

    [Fact]
    public void stays_closed_when_the_cursor_only_moves_into_a_partial_mention()
    {
        Keys("see @an");
        Editor.CloseMentionList();

        MoveCursor(5);
        MoveCursor(7);

        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void closes_when_its_field_loses_the_focus_and_keeps_the_text()
    {
        Keys("@an");
        Assert.NotNull(Editor.MentionRows);

        Editor.FocusLost(EditorField.Description);

        Assert.Null(Editor.MentionRows);
        Assert.Equal("@an", Editor.Description.Text);
    }

    [Fact]
    public void stays_open_when_the_other_field_loses_the_focus()
    {
        Keys("@an");

        Editor.FocusLost(EditorField.Title);

        Assert.NotNull(Editor.MentionRows);
    }

    [Fact]
    public void Back_closes_the_open_list_and_keeps_the_text()
    {
        Keys("@an");

        var closed = Editor.CloseMentionList();

        Assert.True(closed);
        Assert.Null(Editor.MentionRows);
        Assert.Equal("@an", Editor.Description.Text);
    }

    [Fact]
    public void Back_with_no_list_open_is_left_for_the_screen()
    {
        Keys("ab");

        Assert.False(Editor.CloseMentionList());
    }

    [Fact]
    public void a_new_draft_loaded_closes_the_list()
    {
        Keys("@an");

        Editor.Clear();

        Assert.Null(Editor.MentionRows);
    }
}
