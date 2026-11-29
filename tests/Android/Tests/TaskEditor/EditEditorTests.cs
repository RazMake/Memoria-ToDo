using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

[Unit]
public sealed class EditEditorTests
{
    private static EditEditor Open(AddServices services, TaskItem task)
    {
        var editor = new EditEditor(services.Tasks, services.TagColors, services.Time, services.Log.CreateLogger());
        editor.Open(new(task, new(task.Id, task.Title, task.Description, task.Tags)));
        return editor;
    }

    [Fact]
    public void editing_a_task_never_reads_or_replaces_the_add_draft()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original", Tags = ["work", "home"] });
        var draft = services.Tasks.StartDraft() with { Title = "Kept Add" };
        services.Tasks.KeepDraft(draft);
        var editor = Open(services, task);
        Assert.Equal("Original", editor.Title.Text);
        Assert.False(editor.HasChanges);
        editor.Edit(EditorField.Title, new("Changed", 7, 0));
        Assert.True(editor.HasChanges);
        Assert.Equal("Changed", editor.Leave()!.Edited.Title);
        Assert.Equal(draft.TaskId, services.Tasks.LoadDraft()!.TaskId);
        Assert.Equal("Original", services.Tasks.All.Single().Title);
    }

    [Fact]
    public void saving_updates_the_started_task_without_resetting_its_rank_or_resolution()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original" });
        var editor = Open(services, task);
        services.Tasks.Resolve(task.Id);
        editor.Edit(EditorField.Title, new("Edited", 6, 0));
        Assert.True(editor.Save());
        var saved = services.Tasks.All.Single();
        Assert.Equal(task.Id, saved.Id);
        Assert.Equal("Edited", saved.Title);
        Assert.Equal(task.Rank, saved.Rank);
        Assert.NotNull(saved.Resolved);
        Assert.Null(editor.Leave());
    }

    [Fact]
    public void an_unchanged_edit_leaves_without_an_undo_or_a_draft()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Same" });
        var editor = Open(services, task);
        Assert.Null(editor.Leave());
        Assert.Null(services.Tasks.LoadDraft());
    }

    [Fact]
    public void saving_an_unchanged_edit_removes_its_unused_waiting_images()
    {
        var services = new AddServices();
        services.UseRepository();
        var store = Assert.IsAssignableFrom<ITaskStore>(services.Tasks);
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Same" });
        var editor = Open(services, task);
        services.Tasks.SaveImage(task.Id, FakeImageEncoder.Image(ImageFormat.Png, 100, 80), "");
        Assert.NotEmpty(services.Files.AllFilesUnder(store.EditImagesFolder));

        Assert.True(editor.Save());

        Assert.Empty(services.Files.AllFilesUnder(store.EditImagesFolder));
    }

    [Fact]
    public void a_saved_edit_reports_failed_image_cleanup_without_losing_the_save()
    {
        var services = new AddServices();
        services.UseRepository();
        var store = Assert.IsAssignableFrom<ITaskStore>(services.Tasks);
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Same" });
        var editor = Open(services, task);
        services.Tasks.SaveImage(task.Id, FakeImageEncoder.Image(ImageFormat.Png, 100, 80), "");
        services.Files.FailDeletesUnder(store.EditImagesFolder);

        Assert.True(editor.Save());

        Assert.Equal(task, services.Tasks.All.Single());
        Assert.NotEmpty(editor.Message);
        Assert.NotEmpty(services.Files.AllFilesUnder(store.EditImagesFolder));
        Assert.Contains(services.Log.Events, entry => entry.Level == LogEventLevel.Error);
        Assert.Null(editor.Leave());
    }

    [Fact]
    public void reopening_an_unsaved_edit_restores_tags_text_and_clamped_cursors()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original" });
        var editor = new EditEditor(services.Tasks, services.TagColors, services.Time, services.Log.CreateLogger());
        editor.Open(new(task, new(task.Id, "Unsaved", "Description", ["home", "work"])),
            new(EditorField.Description, 999, 100, 3, 2));
        Assert.Equal(new TextAndSelection("Unsaved", 7, 0), editor.Title);
        Assert.Equal(new TextAndSelection("Description", 3, 2), editor.Description);
        Assert.Equal(["home", "work"], editor.Tags);
        Assert.Equal(EditorField.Description, editor.FocusedField);
    }

    [Fact]
    public void blank_titles_and_failed_saves_leave_the_unsaved_edit_open()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original" });
        var editor = Open(services, task);
        editor.Edit(EditorField.Title, new("", 0, 0));
        Assert.False(editor.Save());
        editor.Edit(EditorField.Title, new("Edited", 6, 0));
        services.Files.FailWritesUnder(services.TaskFolder, new IOException("Disk"));
        Assert.False(editor.Save());
        Assert.Contains("Disk", editor.Message);
        Assert.Equal("Edited", editor.Title.Text);
        Assert.NotNull(editor.Leave());
    }

    [Fact]
    public void leaving_an_unchanged_edit_clears_an_old_save_error()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original" });
        var editor = Open(services, task);
        services.Tasks.Delete(task.Id);
        Assert.False(editor.Save());
        Assert.NotEmpty(editor.Message);

        Assert.Null(editor.Leave());

        Assert.Empty(editor.Message);
    }

    [Fact]
    public void a_saved_edit_with_failed_notices_closes_and_reports_the_saved_change()
    {
        var services = new AddServices();
        services.UseRepository();
        var task = services.Tasks.Add(services.Tasks.StartDraft() with { Title = "Original" });
        var editor = Open(services, task);
        editor.Edit(EditorField.Title, new("Saved", 5, 0));
        services.NoticesFail = true;
        Assert.True(editor.Save());
        Assert.Equal("Saved", services.Tasks.All.Single().Title);
        Assert.Contains("Saved", editor.Message);
        Assert.Null(editor.Leave());
        Assert.Contains(services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }
}
