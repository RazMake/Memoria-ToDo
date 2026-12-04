using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// Mentions in Add's fields are chips: the cursor never sits inside one, a deletion that touches one removes the whole mention, saving keeps
/// the Markdown, and the chip shows the contact's live text. The ranges are Rendering's rules (<c>Mentions.Outside</c> and
/// <c>Mentions.Widened</c>); these tests check that the editor applies them to what the keyboard does.
/// </summary>
[Unit]
public sealed class AddEditor_mention_chips : AddEditorMentionTestBase
{
    private const string Before = "call ";
    private const string After = " now";
    private const int Start = 5;
    private static readonly int End = Start + AnaMention.Length;
    private static readonly string Text = Before + AnaMention + After;

    public AddEditor_mention_chips()
    {
        UseContacts();
        SetDescription(Text, 0);
    }

    private TextAndSelection Description => Editor.Description;

    [Fact]
    public void a_cursor_strictly_inside_a_mention_near_its_start_moves_to_its_start()
    {
        MoveCursor(Start + 1);

        Assert.Equal(new TextAndSelection(Text, Start, 0), Description);
    }

    [Fact]
    public void a_cursor_strictly_inside_a_mention_near_its_end_moves_to_its_end()
    {
        MoveCursor(End - 1);

        Assert.Equal(new TextAndSelection(Text, End, 0), Description);
    }

    [Fact]
    public void a_cursor_at_either_edge_of_a_mention_stays()
    {
        MoveCursor(Start);
        Assert.Equal(Start, Description.SelectionStart);

        MoveCursor(End);
        Assert.Equal(End, Description.SelectionStart);
    }

    [Fact]
    public void a_selection_that_starts_inside_a_mention_starts_at_its_nearer_edge()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection(Text, Start + 1, End + 3 - (Start + 1)));

        Assert.Equal(new TextAndSelection(Text, Start, End + 3 - Start), Description);
    }

    [Fact]
    public void a_selection_that_ends_inside_a_mention_ends_at_its_nearer_edge()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection(Text, 2, End - 1 - 2));

        Assert.Equal(new TextAndSelection(Text, 2, End - 2), Description);
    }

    [Fact]
    public void a_selection_wholly_inside_a_mention_closes_on_its_nearer_edge()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection(Text, Start + 1, 2));

        Assert.Equal(new TextAndSelection(Text, Start, 0), Description);
    }

    [Fact]
    public void a_cursor_inside_a_mention_in_the_title_moves_to_its_nearer_edge()
    {
        var title = Before + AnaMention;
        Editor.Edit(EditorField.Title, new TextAndSelection(title, 0, 0));

        Editor.Edit(EditorField.Title, new TextAndSelection(title, End - 1, 0));

        Assert.Equal(new TextAndSelection(title, End, 0), Editor.Title);
    }

    [Fact]
    public void the_delete_key_after_a_mention_removes_the_whole_mention()
    {
        MoveCursor(End);

        Editor.Edit(EditorField.Description, new TextAndSelection(Text.Remove(End - 1, 1), End - 1, 0));

        Assert.Equal(new TextAndSelection(Before + After, Start, 0), Description);
    }

    [Fact]
    public void the_forward_delete_key_before_a_mention_removes_the_whole_mention()
    {
        MoveCursor(Start);

        Editor.Edit(EditorField.Description, new TextAndSelection(Text.Remove(Start, 1), Start, 0));

        Assert.Equal(new TextAndSelection(Before + After, Start, 0), Description);
    }

    [Fact]
    public void deleting_a_selection_that_runs_across_a_mention_removes_the_whole_mention_and_the_rest_of_the_selection()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection(Text, 3, End + 1 - 3));

        Editor.Edit(EditorField.Description, new TextAndSelection(Text.Remove(3, End + 1 - 3), 3, 0));

        Assert.Equal(new TextAndSelection("calnow", 3, 0), Description);
    }

    [Fact]
    public void a_deletion_that_only_meets_a_mention_s_edge_leaves_it()
    {
        MoveCursor(Start);

        Editor.Edit(EditorField.Description, new TextAndSelection(Text.Remove(Start - 1, 1), Start - 1, 0));

        Assert.Equal(new TextAndSelection("call" + AnaMention + After, Start - 1, 0), Description);
    }

    [Fact]
    public void a_deletion_away_from_a_mention_leaves_it()
    {
        MoveCursor(Text.Length);

        Editor.Edit(EditorField.Description, new TextAndSelection(Text[..^1], Text.Length - 1, 0));

        Assert.Equal(Before + AnaMention + " no", Description.Text);
    }

    [Fact]
    public void a_deletion_in_the_title_that_touches_a_mention_removes_the_whole_mention()
    {
        var title = Before + AnaMention;
        Editor.Edit(EditorField.Title, new TextAndSelection(title, title.Length, 0));

        Editor.Edit(EditorField.Title, new TextAndSelection(title[..^1], title.Length - 1, 0));

        Assert.Equal(new TextAndSelection(Before, Start, 0), Editor.Title);
    }

    [Fact]
    public void a_mention_across_a_line_break_shows_no_chip_and_the_cursor_may_sit_inside_it()
    {
        var broken = "call [Ana\nPop](contact:anap \"{fullName}\") now";
        SetDescription(broken, 0);

        Assert.Empty(Editor.MentionChipsOf(EditorField.Description));

        MoveCursor(8);
        Assert.Equal(new TextAndSelection(broken, 8, 0), Description);
    }

    [Fact]
    public void a_deletion_that_touches_a_mention_across_a_line_break_removes_only_what_was_deleted()
    {
        var broken = "call [Ana\nPop](contact:anap \"{fullName}\") now";
        SetDescription(broken, 0);
        MoveCursor(8);

        Editor.Edit(EditorField.Description, new TextAndSelection(broken.Remove(7, 1), 7, 0));

        Assert.Equal(new TextAndSelection(broken.Remove(7, 1), 7, 0), Description);
    }


    [Fact]
    public void saving_keeps_each_mention_s_markdown_as_it_was_even_when_the_contact_s_name_changed()
    {
        var stored = "Call [Old Name](contact:anap \"{fullName}\")";
        Editor.Edit(EditorField.Title, new TextAndSelection(stored, stored.Length, 0));

        Assert.True(Editor.Save());

        Assert.Equal(stored, AddedTask.Title);
    }

    [Fact]
    public void saving_keeps_the_description_s_mention_markdown_after_the_cursor_moved_around_it()
    {
        TypeTitle("Call");
        MoveCursor(Start + 2);

        Assert.True(Editor.Save());

        Assert.Equal(Text, AddedTask.Description);
    }
}

/// <summary>The text a chip shows is the contact's live text, read each time; the field's text stays the stored Markdown.</summary>
[Unit]
public sealed class AddEditor_mention_chip_text : AddEditorMentionTestBase
{
    private const string Old = "[Old Name](contact:anap \"{fullName}\")";

    public AddEditor_mention_chip_text() => UseContacts();

    [Fact]
    public void is_the_contact_s_live_text_and_not_the_stored_text()
    {
        SetDescription("call " + Old + " now", 0);

        var chip = Assert.Single(Editor.MentionChipsOf(EditorField.Description));

        Assert.Equal((5, Old.Length, "Ana Pop"), (chip.Start, chip.Length, chip.Text));
        Assert.Equal("call " + Old + " now", Editor.Description.Text);
    }

    [Fact]
    public void follows_the_contact_when_it_changes()
    {
        SetDescription(Old, 0);

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal("Ana Rus", Assert.Single(Editor.MentionChipsOf(EditorField.Description)).Text);
    }

    [Fact]
    public void is_the_stored_text_when_Contacts_has_no_such_contact()
    {
        SetDescription("[Gone Person](contact:zed \"{fullName}\")", 0);

        Assert.Equal("Gone Person", Assert.Single(Editor.MentionChipsOf(EditorField.Description)).Text);
    }

    [Fact]
    public void has_one_chip_per_mention_in_order_and_none_for_a_field_without_mentions()
    {
        var text = AnaMention + " and [Bob](contact:bob \"{firstName}\")";
        SetDescription(text, 0);

        var chips = Editor.MentionChipsOf(EditorField.Description);

        Assert.Equal(["Ana Pop", "Bob"], chips.Select(chip => chip.Text));
        Assert.Equal(0, chips[0].Start);
        Assert.Equal(text.IndexOf("[Bob]", StringComparison.Ordinal), chips[1].Start);
        Assert.Empty(Editor.MentionChipsOf(EditorField.Title));
    }

    [Fact]
    public void a_mention_in_the_title_is_read_as_a_title_s_inline_markdown()
    {
        Editor.Edit(EditorField.Title, new TextAndSelection(AnaMention, AnaMention.Length, 0));

        Assert.Equal("Ana Pop", Assert.Single(Editor.MentionChipsOf(EditorField.Title)).Text);
    }
}
