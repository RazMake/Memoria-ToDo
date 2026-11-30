using ICSharpCode.AvalonEdit.Document;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// Which mentions of a field show as chips, and so show a contact card while the pointer rests on them. Which mentions are chips (none that
/// spans a line break) is Rendering's rule, <c>Mentions.Chips</c>; these tests check the desktop wrapper over a document. What counts as a mention
/// is Rendering's too; the tests give the text literally.
/// </summary>
[Unit]
public class MentionsInTextTests
{
    private const string Ana = "[Ana Pop](contact:ana \"{fullName}\")";

    [Theory]
    [InlineData(MarkdownField.Title)]
    [InlineData(MarkdownField.Description)]
    public void A_mention_on_one_line_is_a_chip(MarkdownField field)
    {
        var chips = new MentionsInText(new TextDocument($"a {Ana} b"), field).Chips;

        var chip = Assert.Single(chips);
        Assert.Equal("contact:ana", chip.Address);
        Assert.Equal(2, chip.Start);
    }

    [Fact]
    public void The_chips_follow_the_text_after_it_changes()
    {
        var document = new TextDocument("none");
        var mentions = new MentionsInText(document, MarkdownField.Description);
        Assert.Empty(mentions.Chips);

        document.Text = Ana;

        Assert.Single(mentions.Chips);
    }
}
