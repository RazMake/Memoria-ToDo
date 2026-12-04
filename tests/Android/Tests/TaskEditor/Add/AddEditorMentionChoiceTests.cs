using System.Text;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// Choosing from Add's "@" list: the template button, the mention a tap inserts, the template the next opening starts on, and a failed
/// move. The words of a failed move and the order the templates move in are Contacts' rules; these tests check that the editor uses them.
/// </summary>
[Unit]
public sealed class AddEditor_the_mention_template_button : AddEditorMentionTestBase
{
    public AddEditor_the_mention_template_button() => UseContacts();

    [Fact]
    public void shows_the_first_contact_in_the_first_template_when_there_are_two_or_more()
    {
        Keys("@");

        Assert.Equal("Ana Pop", Editor.MentionTemplate);
    }

    [Fact]
    public void shows_nothing_with_one_template()
    {
        UseContacts(FullName);

        Keys("@");

        Assert.NotNull(Editor.MentionRows);
        Assert.Null(Editor.MentionTemplate);
    }

    [Fact]
    public void shows_nothing_while_the_list_is_closed()
    {
        Keys("ab");

        Assert.Null(Editor.MentionTemplate);
    }

    [Fact]
    public void a_tap_moves_to_the_next_template_and_back_to_the_first_after_the_last()
    {
        Keys("@");

        Editor.NextMentionTemplate();
        Assert.Equal("Ana", Editor.MentionTemplate);
        Editor.NextMentionTemplate();
        Assert.Equal("Ana Pop (Engineer)", Editor.MentionTemplate);
        Editor.NextMentionTemplate();
        Assert.Equal("Ana Pop", Editor.MentionTemplate);
    }

    [Fact]
    public void keeps_the_rows_when_it_moves_to_the_next_template()
    {
        Keys("@");
        var rows = RowTexts.ToList();

        Editor.NextMentionTemplate();

        Assert.Equal(rows, RowTexts);
    }

    [Fact]
    public void moves_no_template_in_the_file_until_a_contact_is_chosen()
    {
        Keys("@");
        Editor.NextMentionTemplate();
        Editor.NextMentionTemplate();
        Editor.CloseMentionList();

        Assert.Equal([FullName, FirstName, WithTitle], TemplatesInFile);
        Assert.Equal([FullName, FirstName, WithTitle], Services.Contacts.MentionTemplates);
    }
}

[Unit]
public sealed class AddEditor_choosing_a_contact_from_the_mention_list : AddEditorMentionTestBase
{
    public AddEditor_choosing_a_contact_from_the_mention_list() => UseContacts();

    [Fact]
    public void replaces_the_at_sign_and_what_was_typed_with_the_mention_in_the_first_template_and_closes_the_list()
    {
        Keys("see @ana");

        Editor.ChooseMention(0);

        Assert.Equal($"see {AnaMention}", Editor.Description.Text);
        Assert.Equal(new TextAndSelection($"see {AnaMention}", 4 + AnaMention.Length, 0), Editor.Description);
        Assert.Null(Editor.MentionRows);
    }

    [Fact]
    public void inserts_the_chosen_row_s_contact_in_the_template_the_button_moved_to()
    {
        Keys("@");
        Editor.NextMentionTemplate();

        Editor.ChooseMention(1);

        Assert.Equal("[Bob](contact:bob \"{firstName}\")", Editor.Description.Text);
    }

    [Fact]
    public void inserts_in_the_title_when_the_list_was_opened_there()
    {
        Editor.FocusedField = EditorField.Title;
        Keys("@ana", EditorField.Title);

        Editor.ChooseMention(0);

        Assert.Equal(AnaMention, Editor.Title.Text);
        Assert.Equal("", Editor.Description.Text);
    }

    [Fact]
    public void moves_the_chosen_template_first_and_keeps_the_others_in_order()
    {
        Keys("@");
        Editor.NextMentionTemplate();

        Editor.ChooseMention(0);

        Assert.Equal([FirstName, FullName, WithTitle], TemplatesInFile);
        Assert.Equal([FirstName, FullName, WithTitle], Services.Contacts.MentionTemplates);
    }

    [Fact]
    public void starts_the_next_opening_on_the_template_used_last()
    {
        Keys("@");
        Editor.NextMentionTemplate();
        Editor.ChooseMention(0);

        Keys(" @");

        Assert.Equal("Ana", Editor.MentionTemplate);
    }

    [Fact]
    public void leaves_the_templates_in_order_when_the_first_template_was_used()
    {
        Keys("@");

        Editor.ChooseMention(0);

        Assert.Equal([FullName, FirstName, WithTitle], TemplatesInFile);
        Assert.DoesNotContain(Services.Log.Events, entry => entry.Level >= LogEventLevel.Warning);
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void saves_the_mention_as_the_markdown_that_was_inserted()
    {
        TypeTitle("Call");
        Keys("@ana");
        Editor.ChooseMention(0);

        Assert.True(Editor.Save());

        Assert.Equal(AnaMention, AddedTask.Description);
    }

    [Fact]
    public void throws_when_no_list_is_open()
    {
        Keys("ab");

        Assert.Throws<InvalidOperationException>(() => Editor.ChooseMention(0));
    }

    [Fact]
    public void keeps_the_mention_and_shows_why_on_the_message_line_when_the_templates_file_cannot_be_read_now()
    {
        Keys("see @ana");
        Editor.NextMentionTemplate();
        Services.Files.WriteFile(Services.TemplatesPath, Encoding.UTF8.GetBytes("{ not json"));

        Editor.ChooseMention(0);

        Assert.Equal("see [Ana](contact:anap \"{firstName}\")", Editor.Description.Text);
        Assert.StartsWith("The mention format wasn't moved first: ", Editor.Message);
        Assert.Contains(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
        Assert.Equal([FullName, FirstName, WithTitle], Services.Contacts.MentionTemplates);
    }

    [Fact]
    public void keeps_the_mention_and_shows_why_on_the_message_line_when_the_templates_file_cannot_be_written()
    {
        Keys("@");
        Editor.NextMentionTemplate();
        Services.Files.FailWritesUnder(Services.Clone);

        Editor.ChooseMention(0);

        Assert.Equal("[Ana](contact:anap \"{firstName}\")", Editor.Description.Text);
        Assert.StartsWith("The mention format wasn't moved first: ", Editor.Message);
        Assert.Contains(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
        Assert.Equal([FullName, FirstName, WithTitle], Services.Contacts.MentionTemplates);
    }

    [Fact]
    public void keeps_the_mention_and_says_so_when_the_move_was_saved_but_its_notice_failed()
    {
        Keys("@");
        Editor.NextMentionTemplate();
        Services.Contacts.Changed += (_, _) => throw new IOException("Changed failed.");

        Editor.ChooseMention(0);

        Assert.Equal("[Ana](contact:anap \"{firstName}\")", Editor.Description.Text);
        Assert.Equal("Saved, but the app couldn't finish updating: Changed failed.", Editor.Message);
        Assert.Equal([FirstName, FullName, WithTitle], TemplatesInFile);
        Assert.Single(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void clears_the_message_line_with_the_next_change_to_the_text()
    {
        Keys("@");
        Services.Files.FailWritesUnder(Services.Clone);
        Editor.NextMentionTemplate();
        Editor.ChooseMention(0);
        Assert.NotEqual("", Editor.Message);

        Keys("x");

        Assert.Equal("", Editor.Message);
    }
}
