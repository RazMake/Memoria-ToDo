using System.Text.RegularExpressions;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// Android recreates the Add activity on rotation, or after the process ended while the Photo Picker was in front. The activity
/// saves <see cref="EditorFields.Place"/> then and hands it back to the new editor in <c>Open(kept)</c>.
/// </summary>
[Unit]
public sealed class AddEditor_opening_where_the_user_was : AddEditorTestBase
{
    private static readonly byte[] Picture = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);

    private static readonly Regex ImageLink = new(@"!\[\]\(images/[^/)]+/[^/)]+\)", RegexOptions.CultureInvariant);

    /// <summary>The user typed a title and a description, left the cursor in the description, and Add stopped.</summary>
    private AddEditor Recreated(int descriptionStart, int descriptionLength, EditorField focused = EditorField.Description)
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", descriptionStart, descriptionLength));
        Editor.FocusedField = focused;
        var kept = Editor.Place;
        Editor.Stop();

        var next = NewEditor();
        next.Open(kept);
        return next;
    }

    [Fact]
    public void reports_the_focused_field_and_both_selections()
    {
        Editor.Open();
        Editor.Edit(EditorField.Title, new TextAndSelection("Buy milk", 4, 2));
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 1));
        Editor.FocusedField = EditorField.Description;

        Assert.Equal(new EditorPlace(EditorField.Description, 4, 2, 1, 1), Editor.Place);
    }

    [Fact]
    public void focuses_the_field_the_user_was_in()
    {
        var next = Recreated(1, 0);

        Assert.Equal(EditorField.Description, next.FocusedField);
    }

    [Fact]
    public void focuses_the_title_when_the_user_was_in_the_title()
    {
        var next = Recreated(1, 0, EditorField.Title);

        Assert.Equal(EditorField.Title, next.FocusedField);
    }

    [Fact]
    public void restores_the_draft_s_text_with_both_cursors_where_they_were()
    {
        Editor.Open();
        Editor.Edit(EditorField.Title, new TextAndSelection("Buy milk", 3, 0));
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", 0, 1));
        var kept = Editor.Place;
        Editor.Stop();
        var next = NewEditor();

        next.Open(kept);

        Assert.Equal(new TextAndSelection("Buy milk", 3, 0), next.Title);
        Assert.Equal(new TextAndSelection("ab", 0, 1), next.Description);
    }

    [Fact]
    public void inserts_a_picked_picture_at_the_cursor_where_the_user_left_it()
    {
        var next = Recreated(1, 0);

        next.InsertImage(() => Picture);

        var link = ImageLink.Match(next.Description.Text);
        Assert.True(link.Success, next.Description.Text);
        Assert.Equal("a" + link.Value + "b", next.Description.Text);
        Assert.Equal("", next.Message);
    }

    [Fact]
    public void clamps_a_kept_cursor_past_the_end_of_the_restored_text_to_its_end()
    {
        Services.Tasks.KeepDraft(Services.Tasks.StartDraft() with { Title = "Buy milk", Description = "ab" });
        var next = NewEditor();

        next.Open(new EditorPlace(EditorField.Description, 99, 0, 99, 5));

        Assert.Equal(new TextAndSelection("Buy milk", 8, 0), next.Title);
        Assert.Equal(new TextAndSelection("ab", 2, 0), next.Description);
        Assert.Equal(EditorField.Description, next.FocusedField);
    }

    [Fact]
    public void clamps_a_kept_selection_that_runs_past_the_end_of_the_restored_text_to_the_end()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 1));
        Editor.Stop();
        var next = NewEditor();

        next.Open(new EditorPlace(EditorField.Description, 0, 0, 1, 9));

        Assert.Equal(new TextAndSelection("ab", 1, 1), next.Description);
    }

    [Fact]
    public void opens_in_the_title_with_every_cursor_at_the_end_when_no_place_was_kept()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 0));
        Editor.Stop();
        var next = NewEditor();

        next.Open(null);

        Assert.Equal(EditorField.Title, next.FocusedField);
        Assert.Equal(new TextAndSelection("Buy milk", 8, 0), next.Title);
        Assert.Equal(new TextAndSelection("ab", 2, 0), next.Description);
    }

    [Fact]
    public void ignores_a_kept_place_when_the_kept_draft_cannot_be_read_and_opens_empty_in_the_title()
    {
        Services.KeepUnreadableDraft();
        var next = NewEditor();

        next.Open(new EditorPlace(EditorField.Description, 3, 0, 3, 0));

        Assert.Equal(EditorField.Title, next.FocusedField);
        Assert.Equal(new TextAndSelection("", 0, 0), next.Description);
        Assert.Equal(UnreadableMessage, next.Message);
    }
}
