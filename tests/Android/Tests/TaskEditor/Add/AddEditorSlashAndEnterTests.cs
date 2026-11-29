using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// What the activity sees from the keyboard: each typed character reaches <see cref="EditorFields.Edit"/> as the field's new text and
/// selection, so these tests type one character at a time, as a soft keyboard does.
/// </summary>
public abstract class AddEditorTypingTestBase : AddEditorTestBase
{
    private protected AddEditorTypingTestBase()
    {
        Editor.Open();
        Editor.FocusedField = EditorField.Description;
    }

    /// <summary>Types each character at the cursor of the field, replacing any selection, one change at a time.</summary>
    private protected void Keys(string typed, EditorField field = EditorField.Description)
    {
        foreach (var key in typed)
        {
            var before = field == EditorField.Title ? Editor.Title : Editor.Description;
            var text = string.Concat(before.Text.AsSpan(0, before.SelectionStart), key.ToString(), before.Text.AsSpan(before.SelectionStart + before.SelectionLength));
            Editor.Edit(field, new TextAndSelection(text, before.SelectionStart + 1, 0));
        }
    }

    /// <summary>The user moved the cursor in the Description without changing its text.</summary>
    private protected void MoveCursor(int position) =>
        Editor.Edit(EditorField.Description, new TextAndSelection(Editor.Description.Text, position, 0));

    private protected static readonly IReadOnlyList<ISnippet> AllButTaskReference = [.. Snippets.All.Where(snippet => snippet != Snippets.TaskReference)];
}

[Unit]
public sealed class AddEditor_the_slash_list : AddEditorTypingTestBase
{
    [Fact]
    public void is_closed_until_a_slash_is_typed()
    {
        Keys("ab");

        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void opens_for_a_slash_at_the_start_of_the_description_with_every_snippet_but_the_task_reference()
    {
        Keys("/");

        Assert.Equal(AllButTaskReference, Editor.SlashList);
    }

    [Fact]
    public void opens_for_a_slash_after_a_space()
    {
        Keys("ab /");

        Assert.Equal(AllButTaskReference, Editor.SlashList);
    }

    [Fact]
    public void opens_for_a_slash_at_the_start_of_a_line()
    {
        Keys("ab\n/");

        Assert.Equal(AllButTaskReference, Editor.SlashList);
    }

    [Fact]
    public void does_not_open_for_a_slash_in_the_middle_of_a_word()
    {
        Keys("ab/");

        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void does_not_open_for_a_slash_in_the_title()
    {
        Editor.FocusedField = EditorField.Title;

        Keys("/", EditorField.Title);

        Assert.Null(Editor.SlashList);
        Assert.Equal("/", Editor.Title.Text);
    }

    [Fact]
    public void does_not_open_for_text_pasted_that_contains_a_slash()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection("a /b", 4, 0));

        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void narrows_as_the_user_types()
    {
        Keys("/");
        Keys("da");

        Assert.Equal([Snippets.DateStamp, Snippets.DateAndTimeStamp], Editor.SlashList);

        Keys("te a");

        Assert.Equal([Snippets.DateAndTimeStamp], Editor.SlashList);
    }

    [Fact]
    public void widens_again_when_typed_text_is_deleted()
    {
        Keys("/no");
        Assert.Equal([Snippets.Note], Editor.SlashList);

        Editor.Edit(EditorField.Description, new TextAndSelection("/", 1, 0));

        Assert.Equal(AllButTaskReference, Editor.SlashList);
    }

    [Fact]
    public void never_offers_the_task_reference_even_when_it_is_typed()
    {
        Keys("/task");

        Assert.Null(Editor.SlashList);
        Assert.Equal("/task", Editor.Description.Text);
    }

    [Fact]
    public void closes_and_keeps_the_text_when_nothing_matches()
    {
        Keys("/zzz");

        Assert.Null(Editor.SlashList);
        Assert.Equal("/zzz", Editor.Description.Text);
    }

    [Fact]
    public void closes_and_keeps_the_text_on_back()
    {
        Keys("buy /no");

        Editor.CloseSlashList();

        Assert.Null(Editor.SlashList);
        Assert.Equal("buy /no", Editor.Description.Text);
    }

    [Fact]
    public void closes_when_the_cursor_moves_before_the_slash()
    {
        Keys("buy /no");

        MoveCursor(1);

        Assert.Null(Editor.SlashList);
        Assert.Equal("buy /no", Editor.Description.Text);
    }

    [Fact]
    public void closes_when_the_cursor_moves_to_the_slash()
    {
        Keys("buy /no");

        MoveCursor(4);

        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void stays_open_when_the_cursor_moves_within_the_typed_text()
    {
        Keys("buy /note");

        MoveCursor(6);

        Assert.Equal([Snippets.Note], Editor.SlashList);
    }

    [Fact]
    public void closes_when_a_character_is_typed_directly_before_the_slash()
    {
        Keys("buy /no");

        Editor.Edit(EditorField.Description, new TextAndSelection("buyx/no", 5, 0));

        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void inserts_the_chosen_snippet_in_place_of_the_slash_and_the_typed_text_and_closes()
    {
        Keys("due /da");

        var pickPicture = Editor.ChooseSnippet(Snippets.DateStamp, clipboardText: null);

        Assert.False(pickPicture);
        Assert.Matches(@"^due \d{4}-\d{2}-\d{2}$", Editor.Description.Text);
        Assert.Equal(Editor.Description.Text.Length, Editor.Description.SelectionStart);
        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void keeps_the_text_after_the_cursor_when_a_snippet_is_chosen()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection("due  soon", 4, 0));
        Keys("/da");

        Editor.ChooseSnippet(Snippets.DateStamp, clipboardText: null);

        Assert.Matches(@"^due \d{4}-\d{2}-\d{2} soon$", Editor.Description.Text);
    }

    [Fact]
    public void inserts_a_block_snippet_without_the_typed_text()
    {
        Keys("/no");

        Editor.ChooseSnippet(Snippets.Note, clipboardText: null);

        Assert.StartsWith("> [!NOTE]", Editor.Description.Text);
        Assert.DoesNotContain("/no", Editor.Description.Text);
        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void gives_the_link_snippet_the_clipboard_text()
    {
        Keys("/link");

        Editor.ChooseSnippet(Snippets.Link, clipboardText: "https://example.com/a");

        Assert.Contains("https://example.com/a", Editor.Description.Text);
        Assert.DoesNotContain("/link", Editor.Description.Text);
    }
}

[Unit]
public sealed class AddEditor_the_slash_button : AddEditorTypingTestBase
{
    [Fact]
    public void types_a_slash_at_the_cursor_and_opens_the_list_in_an_empty_description()
    {
        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("/", 1, 0), Editor.Description);
        Assert.Equal(AllButTaskReference, Editor.SlashList);
    }

    [Fact]
    public void types_a_slash_after_a_space_without_adding_another()
    {
        Keys("ab ");

        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("ab /", 4, 0), Editor.Description);
        Assert.Equal(AllButTaskReference, Editor.SlashList);
    }

    [Fact]
    public void types_a_slash_at_a_line_start_without_a_space()
    {
        Keys("ab\n");

        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("ab\n/", 4, 0), Editor.Description);
        Assert.NotNull(Editor.SlashList);
    }

    [Fact]
    public void types_a_space_and_a_slash_right_after_a_character_that_is_not_a_space_so_the_list_opens()
    {
        Keys("ab");

        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("ab /", 4, 0), Editor.Description);
        Assert.NotNull(Editor.SlashList);
    }

    [Fact]
    public void types_at_the_cursor_in_the_middle_of_the_text()
    {
        Keys("abcd");
        MoveCursor(2);

        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("ab /cd", 4, 0), Editor.Description);
        Assert.NotNull(Editor.SlashList);
    }

    [Fact]
    public void replaces_a_selection_as_typing_would()
    {
        Keys("abc");
        Editor.Edit(EditorField.Description, new TextAndSelection("abc", 1, 1));

        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("a /c", 3, 0), Editor.Description);
        Assert.NotNull(Editor.SlashList);
    }

    [Fact]
    public void replaces_a_selection_that_starts_the_text_without_a_space()
    {
        Keys("abc");
        Editor.Edit(EditorField.Description, new TextAndSelection("abc", 0, 2));

        Editor.TypeSlash();

        Assert.Equal(new TextAndSelection("/c", 1, 0), Editor.Description);
        Assert.NotNull(Editor.SlashList);
    }

    [Fact]
    public void lets_the_typed_text_after_it_narrow_the_same_list()
    {
        Editor.TypeSlash();

        Keys("no");

        Assert.Equal([Snippets.Note], Editor.SlashList);
    }

    [Fact]
    public void is_off_in_the_title()
    {
        Editor.FocusedField = EditorField.Title;

        Assert.False(Editor.IsEnabled(ToolbarButton.Snippets));
    }
}

[Unit]
public sealed class AddEditor_choosing_the_image_in_the_slash_list : AddEditorTypingTestBase
{
    private static readonly byte[] Picture = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);

    [Fact]
    public void removes_the_slash_and_the_typed_text_and_asks_for_the_photo_picker()
    {
        Keys("ab /im");

        var pickPicture = Editor.ChooseSnippet(Snippets.Image, clipboardText: null);

        Assert.True(pickPicture);
        Assert.Equal(new TextAndSelection("ab ", 3, 0), Editor.Description);
        Assert.Null(Editor.SlashList);
    }

    [Fact]
    public void lands_the_picked_picture_where_the_slash_was()
    {
        Keys("ab /im");
        Editor.ChooseSnippet(Snippets.Image, clipboardText: null);

        Editor.InsertImage(() => Picture);

        Assert.Matches(@"^ab !\[\]\(images/[^/)]+/[^/)]+\)$", Editor.Description.Text);
    }

    [Fact]
    public void leaves_the_text_without_the_slash_when_the_picker_is_left_without_a_picture()
    {
        Keys("ab /im");
        Editor.ChooseSnippet(Snippets.Image, clipboardText: null);

        Editor.InsertImage(null);

        Assert.Equal("ab ", Editor.Description.Text);
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void asks_for_no_picker_when_another_snippet_is_chosen()
    {
        Keys("/ta");

        Assert.False(Editor.ChooseSnippet(Snippets.Table, clipboardText: null));
    }
}

[Unit]
public sealed class AddEditor_enter_in_the_description : AddEditorTypingTestBase
{
    [Fact]
    public void continues_a_bulleted_list_with_a_new_item()
    {
        Keys("- a");

        Keys("\n");

        Assert.Equal(new TextAndSelection("- a\n- ", 6, 0), Editor.Description);
    }

    [Fact]
    public void continues_a_numbered_list_with_the_next_number()
    {
        Keys("1. a");

        Keys("\n");

        Assert.Equal(new TextAndSelection("1. a\n2. ", 8, 0), Editor.Description);
    }

    [Fact]
    public void splits_the_item_at_the_cursor_and_continues_the_list()
    {
        Keys("- ab");
        MoveCursor(3);

        Keys("\n");

        Assert.Equal(new TextAndSelection("- a\n- b", 6, 0), Editor.Description);
    }

    [Fact]
    public void ends_the_list_on_an_empty_item()
    {
        Keys("- a\n");

        Keys("\n");

        Assert.Equal(new TextAndSelection("- a\n", 4, 0), Editor.Description);
    }

    [Fact]
    public void is_a_plain_line_break_outside_a_list()
    {
        Keys("ab");

        Keys("\n");

        Assert.Equal(new TextAndSelection("ab\n", 3, 0), Editor.Description);
    }

    [Fact]
    public void is_a_plain_line_break_in_the_middle_of_a_paragraph()
    {
        Keys("abcd");
        MoveCursor(2);

        Keys("\n");

        Assert.Equal(new TextAndSelection("ab\ncd", 3, 0), Editor.Description);
    }

    [Fact]
    public void leaves_pasted_text_that_has_line_breaks_as_pasted()
    {
        Keys("- a");

        Editor.Edit(EditorField.Description, new TextAndSelection("- ax\ny", 6, 0));

        Assert.Equal(new TextAndSelection("- ax\ny", 6, 0), Editor.Description);
    }

    [Fact]
    public void leaves_a_line_break_in_the_title_as_typed()
    {
        Editor.FocusedField = EditorField.Title;
        Keys("- a", EditorField.Title);

        Keys("\n", EditorField.Title);

        Assert.Equal(new TextAndSelection("- a\n", 4, 0), Editor.Title);
    }

    [Fact]
    public void continues_the_list_in_the_text_the_task_is_saved_with()
    {
        Editor.FocusedField = EditorField.Title;
        TypeTitle("Shopping");
        Editor.FocusedField = EditorField.Description;
        Keys("- milk");
        Keys("\n");
        Keys("eggs");

        Editor.Save();

        Assert.Equal("- milk\n- eggs", AddedTask.Description);
    }
}
