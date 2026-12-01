using System.Text.RegularExpressions;
using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Edit;

/// <summary>Edit takes a pasted, dropped, or keyboard-sent image through the same rules as Add, since both are <see cref="EditorFields"/>. These check where the image waits.</summary>
[Unit]
public sealed class EditEditor_receiving_content
{
    private static readonly byte[] Picture = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);

    private static readonly Regex ImageLink = new(@"!\[\]\((?<path>images/[^/)]+/[^/)]+)\)", RegexOptions.CultureInvariant);

    private readonly AddServices _services = new();
    private readonly ITaskStore _store;
    private readonly TaskItem _task;
    private readonly EditEditor _editor;

    public EditEditor_receiving_content()
    {
        _services.UseRepository();
        _store = Assert.IsAssignableFrom<ITaskStore>(_services.Tasks);
        _task = _services.Tasks.Add(_services.Tasks.StartDraft() with { Title = "Call", Description = "ab" });
        _editor = _services.NewEditEditor();
        _editor.Open(new(_task, new(_task.Id, _task.Title, _task.Description, _task.Tags)));
        _editor.FocusedField = EditorField.Description;
        _editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 0));
    }

    [Fact]
    public void keeps_the_image_in_the_edit_images_folder_until_Save_and_inserts_its_markdown()
    {
        _editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);

        var match = ImageLink.Match(_editor.Description.Text);
        Assert.Equal("a" + match.Value + "b", _editor.Description.Text);
        Assert.Single(_services.Files.AllFilesUnder(_store.EditImagesFolder));
        Assert.DoesNotContain(_services.Files.AllFilesUnder(_services.Clone), path => path.Contains("images"));
    }

    [Fact]
    public void removes_the_waiting_image_when_the_edit_is_left_with_no_changes()
    {
        _editor.Receive(EditorField.Description, [ReceivedItem.Image(() => Picture)]);
        _editor.Edit(EditorField.Description, new TextAndSelection("ab", 1, 0));
        Assert.False(_editor.HasChanges);

        Assert.Null(_editor.Leave());

        Assert.Empty(_services.Files.AllFilesUnder(_store.EditImagesFolder));
    }
}
