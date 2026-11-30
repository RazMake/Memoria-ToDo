using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

[Unit]
public sealed class AddEditor_creating
{
    private readonly AddServices _services = new();

    [Fact]
    public void rejects_null_tasks()
    {
        Assert.Throws<ArgumentNullException>(() => new AddEditor(null!, _services.Contacts, _services.TagColors, _services.Time, _services.Log.CreateLogger()));
    }

    [Fact]
    public void rejects_null_contacts()
    {
        Assert.Throws<ArgumentNullException>(() => new AddEditor(_services.Tasks, null!, _services.TagColors, _services.Time, _services.Log.CreateLogger()));
    }

    [Fact]
    public void rejects_null_tag_colors()
    {
        Assert.Throws<ArgumentNullException>(() => new AddEditor(_services.Tasks, _services.Contacts, null!, _services.Time, _services.Log.CreateLogger()));
    }

    [Fact]
    public void rejects_a_null_time_provider()
    {
        Assert.Throws<ArgumentNullException>(() => new AddEditor(_services.Tasks, _services.Contacts, _services.TagColors, null!, _services.Log.CreateLogger()));
    }

    [Fact]
    public void rejects_a_null_logger()
    {
        Assert.Throws<ArgumentNullException>(() => new AddEditor(_services.Tasks, _services.Contacts, _services.TagColors, _services.Time, null!));
    }
}

[Unit]
public sealed class AddEditor_opening : AddEditorTestBase
{
    [Fact]
    public void starts_empty_with_the_cursor_in_the_title_when_no_draft_was_kept()
    {
        Editor.Open();

        Assert.Equal("", Editor.Title.Text);
        Assert.Equal("", Editor.Description.Text);
        Assert.Empty(CheckedTags);
        Assert.Equal("", Editor.Message);
        Assert.Equal(EditorField.Title, Editor.FocusedField);
    }

    [Fact]
    public void restores_the_kept_draft()
    {
        Services.UseSixTags();
        Services.Tasks.KeepDraft(Services.Tasks.StartDraft() with { Title = "Buy milk", Description = "2 liters", Tags = ["t2", "t1"] });

        Editor.Open();

        Assert.Equal("Buy milk", Editor.Title.Text);
        Assert.Equal("2 liters", Editor.Description.Text);
        Assert.Equal(["t2", "t1"], CheckedTags);
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void restores_the_kept_draft_as_the_task_that_is_added_later()
    {
        var draft = Services.Tasks.StartDraft() with { Title = "Buy milk" };
        Services.Tasks.KeepDraft(draft);
        Editor.Open();

        Editor.Save();

        Assert.Equal(draft.TaskId, AddedTask.Id);
    }

    [Fact]
    public void opens_empty_with_the_desktops_message_when_the_kept_draft_cannot_be_read()
    {
        Services.KeepUnreadableDraft();

        Editor.Open();

        Assert.Equal("", Editor.Title.Text);
        Assert.Equal("", Editor.Description.Text);
        Assert.Equal(UnreadableMessage, Editor.Message);
    }

    [Fact]
    public void opens_again_without_the_message_once_the_unreadable_draft_was_replaced()
    {
        Services.KeepUnreadableDraft();
        Editor.Open();
        TypeTitle("Mine");
        Editor.Stop();

        var next = NewEditor();
        next.Open();

        Assert.Equal("Mine", next.Title.Text);
        Assert.Equal("", next.Message);
    }
}

[Unit]
public sealed class AddEditor_stopping : AddEditorTestBase
{
    [Fact]
    public void keeps_the_title_description_and_tags_as_the_draft_the_next_add_opens_with()
    {
        Services.UseSixTags();
        Editor.Open();
        TypeTitle("Buy milk");
        TypeDescription("2 liters");
        Editor.ToggleChip("t3");
        Editor.ToggleChip("t1");

        Editor.Stop();

        var draft = Assert.IsType<Memoria.ToDo.Shared.Tasks.TaskDraft>(KeptDraft);
        Assert.Equal(("Buy milk", "2 liters"), (draft.Title, draft.Description));
        Assert.Equal(["t3", "t1"], draft.Tags);
        var next = NewEditor();
        next.Open();
        Assert.Equal("Buy milk", next.Title.Text);
        Assert.Equal("2 liters", next.Description.Text);
    }

    [Fact]
    public void keeps_nothing_when_the_fields_are_blank()
    {
        Editor.Open();

        Editor.Stop();

        Assert.Null(KeptDraft);
    }

    [Fact]
    public void leaves_a_draft_that_cannot_be_read_on_disk_while_nothing_was_typed()
    {
        Services.KeepUnreadableDraft();
        Editor.Open();

        Editor.Stop();

        Assert.Equal("not a draft"u8.ToArray(), Services.Files.ReadFile(Services.DraftFile));
    }

    [Fact]
    public void replaces_a_draft_that_cannot_be_read_once_the_user_typed()
    {
        Services.KeepUnreadableDraft();
        Editor.Open();
        TypeTitle("Mine");

        Editor.Stop();

        Assert.Equal("Mine", KeptDraft?.Title);
    }
}

[Unit]
public sealed class AddEditor_saving : AddEditorTestBase
{
    [Fact]
    public void refuses_a_blank_title_saving_nothing_and_keeping_the_text()
    {
        Editor.Open();
        TypeTitle("   ");
        TypeDescription("Only a description");

        var close = Editor.Save();

        Assert.False(close);
        Assert.Empty(Services.Tasks.All);
        Assert.Equal("Only a description", Editor.Description.Text);
    }

    [Fact]
    public void adds_the_task_and_asks_add_to_close()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        TypeDescription("2 liters");

        var close = Editor.Save();

        Assert.True(close);
        Assert.Equal(("Buy milk", "2 liters"), (AddedTask.Title, AddedTask.Description));
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void starts_a_new_empty_draft_after_the_save()
    {
        Services.UseSixTags();
        Editor.Open();
        TypeTitle("Buy milk");
        TypeDescription("2 liters");
        Editor.ToggleChip("t2");

        Editor.Save();

        Assert.Equal("", Editor.Title.Text);
        Assert.Equal("", Editor.Description.Text);
        Assert.Empty(CheckedTags);
        Assert.Null(KeptDraft);
        var added = Services.Tasks.All.Single(task => task.Title == "Buy milk");
        TypeTitle("Next");
        Editor.Stop();
        Assert.NotEqual(added.Id, KeptDraft?.TaskId);
    }

    [Fact]
    public void adds_the_tags_in_the_order_they_were_checked()
    {
        Services.UseSixTags();
        Editor.Open();
        TypeTitle("Buy milk");
        Editor.ToggleChip("t4");
        Editor.ToggleChip("t2");

        Editor.Save();

        Assert.Equal(["t4", "t2"], Services.Tasks.All.Single(task => task.Title == "Buy milk").Tags);
    }

    [Fact]
    public void counts_a_task_saved_before_a_notice_failed_as_saved_and_shows_the_notice_message()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Services.NoticesFail = true;

        var close = Editor.Save();

        Assert.True(close);
        Assert.Equal("Buy milk", AddedTask.Title);
        Assert.Null(KeptDraft);
        Assert.Equal("", Editor.Title.Text);
        Assert.Contains("Changed failed.", Editor.Message);
    }

    [Fact]
    public void shows_the_message_and_keeps_the_text_when_the_save_fails()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        TypeDescription("2 liters");
        Services.Files.FailWritesUnder(Services.TaskFolder);

        var close = Editor.Save();

        Assert.False(close);
        Assert.Empty(Services.Tasks.All);
        Assert.Equal("Buy milk", Editor.Title.Text);
        Assert.Equal("2 liters", Editor.Description.Text);
        Assert.NotEqual("", Editor.Message);
    }

    [Fact]
    public void saves_again_after_a_failed_save_was_fixed_and_clears_the_message()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Services.Files.FailWritesUnder(Services.TaskFolder);
        Editor.Save();
        Services.Files.StopFailing();

        var close = Editor.Save();

        Assert.True(close);
        Assert.Equal("Buy milk", AddedTask.Title);
        Assert.Equal("", Editor.Message);
    }
}

[Unit]
public sealed class AddEditor_saving_without_a_repository_folder : AddEditorTestBase
{
    public AddEditor_saving_without_a_repository_folder() : base(useRepository: false)
    {
    }

    [Fact]
    public void fails_fast_because_the_phone_always_has_its_folder_so_the_failure_is_not_one_Add_shows()
    {
        Editor.Open();
        TypeTitle("Buy milk");

        Assert.Throws<NoRepositoryFolderException>(() => Editor.Save());

        Assert.Equal("Buy milk", Editor.Title.Text);
        Assert.Equal("", Editor.Message);
    }
}

[Unit]
public sealed class AddEditor_clearing : AddEditorTestBase
{
    [Fact]
    public void empties_the_fields_and_the_chips_and_deletes_the_draft()
    {
        Services.UseSixTags();
        Editor.Open();
        TypeTitle("Mine");
        TypeDescription("More");
        Editor.ToggleChip("t1");
        Editor.Stop();
        Assert.NotNull(KeptDraft);

        Editor.Clear();

        Assert.Equal("", Editor.Title.Text);
        Assert.Equal("", Editor.Description.Text);
        Assert.Empty(CheckedTags);
        Assert.Null(KeptDraft);
    }

    [Fact]
    public void deletes_a_draft_that_cannot_be_read()
    {
        Services.KeepUnreadableDraft();
        Editor.Open();

        Editor.Clear();

        Assert.False(Services.Files.FileExists(Services.DraftFile));
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void leaves_the_cursor_in_the_title()
    {
        Editor.Open();
        Editor.FocusedField = EditorField.Description;
        TypeDescription("More");

        Editor.Clear();

        Assert.Equal(EditorField.Title, Editor.FocusedField);
    }

    [Fact]
    public void starts_a_new_draft_with_a_new_task_id()
    {
        var old = Services.Tasks.StartDraft();
        Services.Tasks.KeepDraft(old with { Title = "Mine" });
        Editor.Open();

        Editor.Clear();
        TypeTitle("Next");
        Editor.Save();

        Assert.NotEqual(old.TaskId, AddedTask.Id);
    }
}

[Unit]
public sealed class AddEditor_the_message_line : AddEditorTestBase
{
    private void FailASave()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Services.Files.FailWritesUnder(Services.TaskFolder);
        Editor.Save();
        Assert.NotEqual("", Editor.Message);
    }

    [Fact]
    public void stays_when_the_screen_stops()
    {
        FailASave();
        var message = Editor.Message;

        Editor.Stop();

        Assert.Equal(message, Editor.Message);
    }

    [Fact]
    public void goes_when_the_user_edits_a_field()
    {
        FailASave();

        TypeTitle("Buy milk now");

        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void goes_on_clear()
    {
        FailASave();

        Editor.Clear();

        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void is_replaced_by_the_next_failed_save_s_message()
    {
        FailASave();
        Services.Files.StopFailing();
        Services.NoticesFail = true;

        Editor.Save();

        Assert.Contains("Changed failed.", Editor.Message);
    }
}

[Unit]
public sealed class AddEditor_logging : AddEditorTestBase
{
    [Fact]
    public void writes_nothing_at_information_or_above_for_a_save_a_clear_and_a_stop()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Editor.Stop();
        Editor.Save();
        TypeTitle("Again");
        Editor.Clear();

        Services.Log.Events.AssertNothingAtInformationOrAbove();
    }

    [Fact]
    public void logs_a_draft_that_cannot_be_read_once_at_error_with_the_exception()
    {
        Services.KeepUnreadableDraft();

        Editor.Open();

        var entry = Assert.Single(Services.Log.Events, e => e.Level == LogEventLevel.Error);
        Assert.IsType<InvalidDataException>(entry.Exception);
    }

    [Fact]
    public void logs_a_failed_save_once_at_error_with_the_exception()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Services.Files.FailWritesUnder(Services.TaskFolder);

        Editor.Save();

        var entry = Assert.Single(Services.Log.Events, e => e.Level == LogEventLevel.Error);
        Assert.IsAssignableFrom<IOException>(entry.Exception);
    }

    [Fact]
    public void logs_a_task_saved_before_a_notice_failed_once_at_error()
    {
        Editor.Open();
        TypeTitle("Buy milk");
        Services.NoticesFail = true;

        Editor.Save();

        Assert.Single(Services.Log.Events, e => e.Level == LogEventLevel.Error);
    }

    [Fact]
    public void writes_nothing_at_information_or_above_for_a_save_refused_for_a_blank_title()
    {
        Editor.Open();

        Editor.Save();

        Services.Log.Events.AssertNothingAtInformationOrAbove();
    }
}
