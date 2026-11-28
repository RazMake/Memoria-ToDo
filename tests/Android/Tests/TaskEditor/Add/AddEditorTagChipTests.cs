using Memoria.ToDo.Testing;
using Xunit;
using RenderedTagColors = Memoria.ToDo.Shared.Rendering.TagColors;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

[Unit]
public sealed class AddEditor_tag_chips : AddEditorTestBase
{
    public AddEditor_tag_chips()
    {
        Services.UseSixTags();
        Editor.Open();
    }

    [Fact]
    public void show_the_five_most_used_tags_unchecked_and_on()
    {
        Assert.Equal(["t1", "t2", "t3", "t4", "t5"], ChipTags);
        Assert.All(Editor.Chips, chip => Assert.False(chip.IsChecked));
        Assert.All(Editor.Chips, chip => Assert.True(chip.IsEnabled));
        Assert.True(Editor.CanAddTag);
    }

    [Fact]
    public void show_no_chips_when_no_tag_is_in_use()
    {
        var empty = new AddServices();
        empty.UseRepository();
        var editor = new AddEditor(empty.Tasks, empty.TagColors, empty.Time, empty.Log.CreateLogger());

        editor.Open();

        Assert.Empty(editor.Chips);
        Assert.True(editor.CanAddTag);
    }

    [Fact]
    public void never_move_when_checked_or_cleared()
    {
        Editor.ToggleChip("t4");
        Editor.ToggleChip("t1");
        Assert.Equal(["t1", "t2", "t3", "t4", "t5"], ChipTags);

        Editor.ToggleChip("t4");
        Assert.Equal(["t1", "t2", "t3", "t4", "t5"], ChipTags);
    }

    [Fact]
    public void can_be_checked_several_at_once_and_the_task_s_tags_follow_the_order_they_were_checked()
    {
        TypeTitle("Buy milk");
        Editor.ToggleChip("t3");
        Editor.ToggleChip("t1");
        Editor.ToggleChip("t5");

        Assert.Equal(["t3", "t1", "t5"], CheckedTags);
        Editor.Save();

        Assert.Equal(["t3", "t1", "t5"], AddedTaskNamed("Buy milk").Tags);
    }

    [Fact]
    public void clear_when_a_checked_chip_is_tapped_again()
    {
        TypeTitle("Buy milk");
        Editor.ToggleChip("t2");
        Editor.ToggleChip("t1");

        Editor.ToggleChip("t2");

        Assert.Equal(["t1"], CheckedTags);
        Editor.Save();
        Assert.Equal(["t1"], AddedTaskNamed("Buy milk").Tags);
    }

    [Fact]
    public void check_again_at_the_end_when_a_cleared_chip_is_tapped_once_more()
    {
        Editor.ToggleChip("t2");
        Editor.ToggleChip("t1");
        Editor.ToggleChip("t2");

        Editor.ToggleChip("t2");

        Assert.Equal(["t1", "t2"], CheckedTags);
    }

    [Fact]
    public void take_the_kept_color_of_their_tag_or_its_default_with_Renderings_text_color()
    {
        Services.TagColors.Seed("t1", "blue-2");

        var kept = Editor.Chips[0].Color;
        var byDefault = Editor.Chips[1].Color;

        Assert.Equal(RenderedTagColors.Find("blue-2"), kept);
        Assert.Equal(RenderedTagColors.DefaultFor("t2"), byDefault);
        Assert.Equal(RenderedTagColors.Find("blue-2")!.Light.Text, kept.Light.Text);
        Assert.Equal(RenderedTagColors.Find("blue-2")!.Dark.Text, kept.Dark.Text);
    }

    [Fact]
    public void the_plus_field_adds_a_tag_that_is_not_among_the_five_as_an_extra_checked_chip_after_them()
    {
        TypeTitle("Buy milk");
        Editor.ToggleChip("t2");

        Editor.AddTag("  My Tag ");

        Assert.Equal(["t1", "t2", "t3", "t4", "t5", "my-tag"], ChipTags);
        Assert.Equal(["t2", "my-tag"], CheckedTags);
        Assert.True(Editor.Chips[^1].IsChecked);
        Assert.Equal(RenderedTagColors.DefaultFor("my-tag"), Editor.Chips[^1].Color);
        Editor.Save();
        Assert.Equal(["t2", "my-tag"], AddedTaskNamed("Buy milk").Tags);
    }

    [Fact]
    public void the_plus_field_adds_each_new_tag_at_the_end_of_the_order()
    {
        Editor.AddTag("zeta");
        Editor.ToggleChip("t1");
        Editor.AddTag("alpha");

        Assert.Equal(["zeta", "t1", "alpha"], CheckedTags);
        Assert.Equal(["t1", "t2", "t3", "t4", "t5", "zeta", "alpha"], ChipTags);
    }

    [Fact]
    public void the_plus_field_checks_the_chip_when_the_tag_is_one_of_the_five_by_its_normalized_name()
    {
        Editor.AddTag(" T4 ");

        Assert.Equal(["t1", "t2", "t3", "t4", "t5"], ChipTags);
        Assert.Equal(["t4"], CheckedTags);
    }

    [Fact]
    public void the_plus_field_leaves_a_tag_that_is_already_checked_where_it_is()
    {
        Editor.ToggleChip("t2");
        Editor.ToggleChip("t1");

        Editor.AddTag("t2");

        Assert.Equal(["t2", "t1"], CheckedTags);
    }

    [Fact]
    public void an_extra_chip_goes_when_it_is_tapped_cleared()
    {
        Editor.AddTag("my tag");

        Editor.ToggleChip("my-tag");

        Assert.Equal(["t1", "t2", "t3", "t4", "t5"], ChipTags);
        Assert.Empty(CheckedTags);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void the_plus_field_adds_no_tag_and_shows_no_message_for_text_that_normalizes_to_nothing(string typed)
    {
        Editor.AddTag(typed);

        Assert.Equal(["t1", "t2", "t3", "t4", "t5"], ChipTags);
        Assert.Empty(CheckedTags);
        Assert.Equal("", Editor.Message);
    }

    [Fact]
    public void show_a_restored_draft_s_tag_outside_the_five_as_an_extra_checked_chip_in_the_draft_s_order()
    {
        Services.Tasks.KeepDraft(Services.Tasks.StartDraft() with { Title = "Buy milk", Tags = ["zeta", "t2"] });
        var editor = NewEditor();

        editor.Open();

        Assert.Equal(["t1", "t2", "t3", "t4", "t5", "zeta"], editor.Chips.Select(chip => chip.Tag));
        Assert.Equal(["zeta", "t2"], editor.Tags);
        Assert.Equal(["t2", "zeta"], editor.Chips.Where(chip => chip.IsChecked).Select(chip => chip.Tag));
    }

    [Fact]
    public void turn_unchecked_chips_and_the_plus_field_off_at_15_tags_and_keep_checked_chips_on()
    {
        foreach (var tag in new[] { "t1", "t2", "t3", "t4", "t5" })
        {
            Editor.ToggleChip(tag);
        }

        for (var i = 1; i <= 9; i++)
        {
            Editor.AddTag($"x{i}");
        }

        Assert.True(Editor.CanAddTag);
        Editor.AddTag("x10");

        Assert.Equal(15, CheckedTags.Count);
        Assert.False(Editor.CanAddTag);
        Assert.All(Editor.Chips, chip => Assert.True(chip.IsEnabled));
    }

    [Fact]
    public void turn_unchecked_chips_off_at_15_tags_with_the_five_chips_partly_unchecked()
    {
        Editor.ToggleChip("t1");
        for (var i = 1; i <= 14; i++)
        {
            Editor.AddTag($"x{i}");
        }

        Assert.Equal(15, CheckedTags.Count);
        Assert.False(Editor.CanAddTag);
        Assert.All(Editor.Chips.Where(chip => !chip.IsChecked), chip => Assert.False(chip.IsEnabled));
        Assert.All(Editor.Chips.Where(chip => chip.IsChecked), chip => Assert.True(chip.IsEnabled));
        Assert.Contains(Editor.Chips, chip => !chip.IsChecked);
    }

    [Fact]
    public void turn_back_on_when_a_checked_chip_is_cleared_from_15_tags()
    {
        Editor.ToggleChip("t1");
        for (var i = 1; i <= 14; i++)
        {
            Editor.AddTag($"x{i}");
        }

        Editor.ToggleChip("t1");

        Assert.True(Editor.CanAddTag);
        Assert.All(Editor.Chips, chip => Assert.True(chip.IsEnabled));
    }

    private Memoria.ToDo.Shared.Tasks.TaskItem AddedTaskNamed(string title) => Services.Tasks.All.Single(task => task.Title == title);
}
