using System.Text.RegularExpressions;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

[Unit]
public sealed class AddEditor_toolbar : AddEditorTestBase
{
    public AddEditor_toolbar() => Editor.Open();

    private static TextAndSelection Selected(string text, int start, int length) => new(text, start, length);

    [Fact]
    public void turns_List_Image_and_the_slash_picker_off_in_the_title()
    {
        Editor.FocusedField = EditorField.Title;

        Assert.False(Editor.IsEnabled(ToolbarButton.List));
        Assert.False(Editor.IsEnabled(ToolbarButton.Image));
        Assert.False(Editor.IsEnabled(ToolbarButton.Snippets));
        Assert.True(Editor.IsEnabled(ToolbarButton.Bold));
        Assert.True(Editor.IsEnabled(ToolbarButton.Italic));
        Assert.True(Editor.IsEnabled(ToolbarButton.Color));
    }

    [Fact]
    public void turns_every_button_on_in_the_description()
    {
        Editor.FocusedField = EditorField.Description;

        foreach (var button in Enum.GetValues<ToolbarButton>())
        {
            Assert.True(Editor.IsEnabled(button), button.ToString());
        }
    }

    [Fact]
    public void Bold_wraps_the_selection_of_the_focused_description()
    {
        Editor.FocusedField = EditorField.Description;
        Editor.Edit(EditorField.Description, Selected("a word here", 2, 4));

        Editor.Bold();

        Assert.Equal("a **word** here", Editor.Description.Text);
        Assert.Equal("", Editor.Title.Text);
    }

    [Fact]
    public void Bold_works_in_the_focused_title_and_leaves_the_description_alone()
    {
        Editor.Edit(EditorField.Description, AtEnd("keep"));
        Editor.FocusedField = EditorField.Title;
        Editor.Edit(EditorField.Title, Selected("buy milk", 4, 4));

        Editor.Bold();

        Assert.Equal("buy **milk**", Editor.Title.Text);
        Assert.Equal("keep", Editor.Description.Text);
    }

    [Fact]
    public void Italic_wraps_the_selection_of_the_focused_field()
    {
        Editor.FocusedField = EditorField.Title;
        Editor.Edit(EditorField.Title, Selected("buy milk", 0, 3));

        Editor.Italic();

        Assert.Equal("*buy* milk", Editor.Title.Text);
    }

    [Fact]
    public void Color_wraps_the_selection_in_the_chosen_palette_color()
    {
        Editor.FocusedField = EditorField.Description;
        Editor.Edit(EditorField.Description, Selected("a word", 2, 4));

        Editor.Color("red");

        Assert.Equal("a :red[word]", Editor.Description.Text);
    }

    [Fact]
    public void Color_rejects_a_color_that_is_not_in_the_palette()
    {
        Editor.FocusedField = EditorField.Description;
        Editor.Edit(EditorField.Description, Selected("a word", 2, 4));

        Assert.Throws<ArgumentException>(() => Editor.Color("chartreuse"));
        Assert.Equal("a word", Editor.Description.Text);
    }

    [Fact]
    public void List_toggles_bullets_on_the_selected_lines_of_the_description()
    {
        Editor.FocusedField = EditorField.Description;
        Editor.Edit(EditorField.Description, Selected("one\ntwo", 0, 7));

        Editor.ToggleBullets();

        Assert.Equal("- one\n- two", Editor.Description.Text);

        Editor.ToggleBullets();

        Assert.Equal("one\ntwo", Editor.Description.Text);
    }

    [Fact]
    public void a_command_edits_the_field_like_typing_does_and_clears_the_message()
    {
        Editor.Edit(EditorField.Title, Selected("Buy milk", 0, 3));
        Services.Files.FailWritesUnder(Services.TaskFolder);
        Editor.Save();
        Assert.NotEqual("", Editor.Message);
        Editor.FocusedField = EditorField.Title;

        Editor.Bold();

        Assert.Equal("", Editor.Message);
    }
}

[Unit]
public sealed class AddEditor_adding_an_image : AddEditorTestBase
{
    private static readonly byte[] Picture = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);

    private static readonly Regex ImageLink = new(@"!\[\]\((?<path>images/[^/)]+/[^/)]+)\)", RegexOptions.CultureInvariant);

    public AddEditor_adding_an_image()
    {
        Editor.Open();
        Editor.FocusedField = EditorField.Description;
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 0));
    }

    [Fact]
    public void saves_the_picture_beside_the_draft_and_inserts_its_markdown_with_empty_alt_text_at_the_cursor()
    {
        Editor.InsertImage(() => Picture);

        var match = ImageLink.Match(Editor.Description.Text);
        Assert.True(match.Success, Editor.Description.Text);
        Assert.Equal("a" + match.Value + "b", Editor.Description.Text);
        Assert.True(Services.Files.FileExists(Services.DraftImagePath(match.Groups["path"].Value)));
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void puts_the_picture_in_the_folder_of_the_task_the_draft_becomes()
    {
        Editor.InsertImage(() => Picture);
        TypeTitle("With picture");
        var folder = ImageLink.Match(Editor.Description.Text).Groups["path"].Value.Split('/')[1];

        Editor.Save();

        Assert.Equal(folder, AddedTask.Id);
    }

    [Fact]
    public void inserts_nothing_and_shows_no_message_when_the_picker_was_left_without_a_picture()
    {
        Editor.InsertImage(null);

        Assert.Equal("ab", Editor.Description.Text);
        Assert.Equal("", Editor.Message);
        Services.Log.Events.AssertNothingAtInformationOrAbove();
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_bytes_are_not_a_picture_Android_can_decode()
    {
        Editor.InsertImage(() => [1, 2, 3]);

        Assert.Equal("ab", Editor.Description.Text);
        Assert.NotEqual("", Editor.Message);
        Assert.Single(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_picture_cannot_be_shrunk_to_1_MB()
    {
        Services.Encoder.OutputSize = (_, _, _, _) => 5_000_000;

        Editor.InsertImage(() => FakeImageEncoder.Image(ImageFormat.Png, 100, 80, 2_000_000));

        Assert.Equal("ab", Editor.Description.Text);
        Assert.NotEqual("", Editor.Message);
        Assert.Single(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_picture_cannot_be_saved()
    {
        Services.Files.FailWritesUnder(Services.Device);

        Editor.InsertImage(() => Picture);

        Assert.Equal("ab", Editor.Description.Text);
        Assert.NotEqual("", Editor.Message);
        Assert.Single(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_picture_cannot_be_read()
    {
        Editor.InsertImage(() => throw new IOException("The picture is gone."));

        Assert.Equal("ab", Editor.Description.Text);
        Assert.NotEqual("", Editor.Message);
        Assert.Single(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void clears_the_message_when_a_later_picture_is_inserted()
    {
        Editor.InsertImage(() => [1, 2, 3]);
        Assert.NotEqual("", Editor.Message);

        Editor.InsertImage(() => Picture);

        Assert.Equal("", Editor.Message);
        Assert.Matches(ImageLink, Editor.Description.Text);
    }
}

[Unit]
public sealed class AddEditor_the_snippet_picker : AddEditorTestBase
{
    public AddEditor_the_snippet_picker()
    {
        Editor.Open();
        Editor.FocusedField = EditorField.Description;
    }

    [Fact]
    public void offers_every_snippet_but_the_task_reference()
    {
        Assert.Equal(Snippets.All.Where(snippet => snippet != Snippets.TaskReference), Editor.SnippetChoices);
        Assert.DoesNotContain(Snippets.TaskReference, Editor.SnippetChoices);
    }

    [Fact]
    public void the_link_snippet_takes_the_clipboard_text_as_the_address()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection("see ", 4, 0));
        Editor.TypeSlash();

        Editor.ChooseSnippet(Snippets.Link, "https://example.com/a");

        Assert.Equal("see [](https://example.com/a)", Editor.Description.Text);
    }

    [Fact]
    public void the_link_snippet_leaves_an_empty_address_when_the_clipboard_holds_no_web_address()
    {
        Editor.TypeSlash();

        Editor.ChooseSnippet(Snippets.Link, "just words");

        Assert.Equal("[]()", Editor.Description.Text);
    }

    [Fact]
    public void the_link_snippet_works_with_no_clipboard_text()
    {
        Editor.TypeSlash();

        Editor.ChooseSnippet(Snippets.Link, null);

        Assert.Equal("[]()", Editor.Description.Text);
    }

    [Fact]
    public void the_date_stamp_snippet_uses_the_time_provider()
    {
        Services.Time.Advance(TimeSpan.FromDays(40));
        Editor.Edit(EditorField.Description, new TextAndSelection("Due ", 4, 0));
        Editor.TypeSlash();

        Editor.ChooseSnippet(Snippets.DateStamp, null);

        Assert.Equal("Due 2026-02-10", Editor.Description.Text);
    }

    [Fact]
    public void a_block_snippet_goes_in_at_the_cursor()
    {
        Editor.TypeSlash();

        Editor.ChooseSnippet(Snippets.Note, null);

        Assert.StartsWith("> [!NOTE]", Editor.Description.Text);
        Assert.DoesNotContain("/", Editor.Description.Text);
    }
}

[Unit]
public sealed class AddEditor_styling : AddEditorTestBase
{
    private const string Markdown = "# Heading **bold** and [a link](https://example.com) `code`";

    public AddEditor_styling() => Editor.Open();

    [Fact]
    public void gives_the_title_Renderings_spans_of_the_whole_title()
    {
        Editor.Edit(EditorField.Title, AtEnd(Markdown));

        Assert.Equal(StyledSpans.Of(Markdown, MarkdownField.Title), Editor.SpansOf(EditorField.Title));
    }

    [Fact]
    public void gives_the_description_Renderings_spans_of_the_whole_description()
    {
        Editor.Edit(EditorField.Description, AtEnd(Markdown));

        Assert.Equal(StyledSpans.Of(Markdown, MarkdownField.Description), Editor.SpansOf(EditorField.Description));
    }

    [Fact]
    public void follows_each_change_to_the_text()
    {
        Editor.Edit(EditorField.Description, AtEnd("plain"));
        var before = Editor.SpansOf(EditorField.Description);

        Editor.Edit(EditorField.Description, AtEnd("**plain**"));

        Assert.NotEqual(before, Editor.SpansOf(EditorField.Description));
        Assert.Equal(StyledSpans.Of("**plain**", MarkdownField.Description), Editor.SpansOf(EditorField.Description));
    }
}
