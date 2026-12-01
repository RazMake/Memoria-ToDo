using System.Text.RegularExpressions;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// What an image pasted, dropped, or sent by a keyboard does in Add. Android hands the editor the received content as items;
/// <see cref="ReceivedItem"/> says which are images and reads one's bytes. <c>Receive</c> returns true when the editor dealt with
/// the content, and false when Android's usual paste should run.
/// </summary>
[Unit]
public sealed class AddEditor_receiving_content : AddEditorTestBase
{
    private static readonly byte[] Picture = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);

    private static readonly Regex ImageLink = new(@"!\[\]\((?<path>images/[^/)]+/[^/)]+)\)", RegexOptions.CultureInvariant);

    public AddEditor_receiving_content()
    {
        Editor.Open();
        Editor.FocusedField = EditorField.Description;
        Editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 0));
    }

    [Fact]
    public void inserts_an_image_in_the_description_as_the_Image_button_does_at_the_cursor_with_empty_alt_text()
    {
        var handled = Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);

        var match = ImageLink.Match(Editor.Description.Text);
        Assert.True(handled);
        Assert.True(match.Success, Editor.Description.Text);
        Assert.Equal("a" + match.Value + "b", Editor.Description.Text);
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void replaces_the_selection_with_the_image()
    {
        Editor.Edit(EditorField.Description, new TextAndSelection("abcd", 1, 2));

        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);

        var match = ImageLink.Match(Editor.Description.Text);
        Assert.Equal("a" + match.Value + "d", Editor.Description.Text);
    }

    [Fact]
    public void keeps_the_image_beside_the_draft()
    {
        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);

        var link = ImageLink.Match(Editor.Description.Text).Groups["path"].Value;
        Assert.True(Services.Files.FileExists(Services.DraftImagePath(link)));
    }

    [Fact]
    public void keeps_the_image_shrunk_to_1_MB()
    {
        Services.Encoder.OutputSize = (_, _, _, _) => 900_000;

        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => FakeImageEncoder.Image(ImageFormat.Png, 100, 80, 3_000_000))]);

        var link = ImageLink.Match(Editor.Description.Text).Groups["path"].Value;
        Assert.Equal(900_000, Services.Files.ReadFile(Services.DraftImagePath(link)).Length);
    }

    [Fact]
    public void inserts_only_the_first_image_and_ignores_the_other_items_text_included()
    {
        var read = new List<string>();
        byte[] Read(string name)
        {
            read.Add(name);
            return Picture;
        }

        var handled = Editor.Receive(EditorField.Description,
        [
            ReceivedItem.NotAnImage,
            ReceivedItem.Image(() => Read("first")),
            ReceivedItem.NotAnImage,
            ReceivedItem.Image(() => Read("second")),
        ]);

        Assert.True(handled);
        Assert.Single(ImageLink.Matches(Editor.Description.Text));
        Assert.Equal(["first"], read);
        Assert.Single(Services.Files.AllFilesUnder(Services.Device), path => path.Contains("images"));
    }

    [Fact]
    public void leaves_content_with_no_image_to_Android_so_text_pastes_as_usual()
    {
        var handled = Editor.Receive(EditorField.Description, [ReceivedItem.NotAnImage, ReceivedItem.NotAnImage]);

        Assert.False(handled);
        Assert.Equal("ab", Editor.Description.Text);
        Assert.DoesNotContain(Services.Files.AllFilesUnder(Services.Device), path => path.Contains("images"));
    }

    [Fact]
    public void leaves_empty_content_to_Android()
    {
        Assert.False(Editor.Receive(EditorField.Description, []));
    }

    [Fact]
    public void ignores_an_image_in_the_title_but_lets_text_paste_there_as_usual()
    {
        Editor.FocusedField = EditorField.Title;
        Editor.Edit(EditorField.Title, new TextAndSelection("Buy", 3, 0));
        var read = false;

        var imageHandled = Editor.Receive(EditorField.Title, [ReceivedItem.Image(() =>
        {
            read = true;
            return Picture;
        })]);
        var textHandled = Editor.Receive(EditorField.Title, [ReceivedItem.NotAnImage]);

        Assert.True(imageHandled);
        Assert.False(textHandled);
        Assert.False(read);
        Assert.Equal("Buy", Editor.Title.Text);
        Assert.Equal("ab", Editor.Description.Text);
        Assert.Equal("", Editor.Message);
        Assert.DoesNotContain(Services.Files.AllFilesUnder(Services.Device), path => path.Contains("images"));
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_image_cannot_be_read()
    {
        var handled = Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => throw new IOException("The image is gone."))]);

        Assert.True(handled);
        AssertNothingInserted();
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_image_cannot_be_decoded()
    {
        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => [1, 2, 3])]);

        AssertNothingInserted();
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_image_cannot_be_shrunk_to_1_MB()
    {
        Services.Encoder.OutputSize = (_, _, _, _) => 5_000_000;

        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => FakeImageEncoder.Image(ImageFormat.Png, 100, 80, 2_000_000))]);

        AssertNothingInserted();
    }

    [Fact]
    public void inserts_nothing_and_shows_why_when_the_image_cannot_be_kept()
    {
        Services.Files.FailWritesUnder(Services.Device);

        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);

        AssertNothingInserted();
    }

    [Fact]
    public void keeps_the_cursor_and_the_focus_when_the_image_cannot_be_inserted()
    {
        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => [1, 2, 3])]);

        Assert.Equal(EditorField.Description, Editor.FocusedField);
        Assert.Equal(1, Editor.Description.SelectionStart);
        Assert.Equal(0, Editor.Description.SelectionLength);
    }

    [Fact]
    public void clears_the_message_when_the_next_image_is_added()
    {
        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => [1, 2, 3])]);
        Assert.NotEqual("", Editor.Message);

        Editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);

        Assert.Equal("", Editor.Message);
        Assert.Matches(ImageLink, Editor.Description.Text);
    }

    private void AssertNothingInserted()
    {
        Assert.Equal("ab", Editor.Description.Text);
        Assert.NotEqual("", Editor.Message);
        Assert.Single(Services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }
}
