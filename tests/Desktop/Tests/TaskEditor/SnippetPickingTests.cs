using System.Text.RegularExpressions;
using System.Windows.Input;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// Ctrl+/ in the Description opens the snippet list at the cursor, which narrows as the user types after it, and choosing a snippet
/// replaces what was typed since. Tested over the real Description field and the lists it shares with its editor. Which snippets
/// match is Editing's rule; the Title's list is tested in <see cref="TitleSnippetListTests"/>, the key itself and its conflicts in
/// <see cref="SnippetListKeyTests"/>.
/// </summary>
[Unit]
public class SnippetPickingTests : IDisposable
{
    private static readonly string[] AllNames =
    [
        "Date stamp", "Date and time stamp", "Note", "Tip", "Warning", "Link", "Image", "Code block", "Task reference", "Table",
        "Horizontal line",
    ];

    private static readonly Regex ImageAfterA = new(@"^a !\[image\]\(", RegexOptions.None, TimeSpan.FromSeconds(5));

    private readonly EditorServices _services = new();
    private readonly FieldSet _fields;
    private readonly FieldSet.TestField _field;

    public SnippetPickingTests()
    {
        _fields = new FieldSet(_services);
        _field = _fields.Description;
    }

    public void Dispose() => _fields.Dispose();

    [WpfFact]
    public void Ctrl_slash_lists_every_snippet_in_order()
    {
        _field.CtrlSlash();

        Assert.Equal(AllNames, _fields.ShownSnippets);
    }

    [WpfFact]
    public void Ctrl_slash_right_after_a_letter_opens_the_list_too()
    {
        _field.Set("ab", 2);

        _field.CtrlSlash();

        Assert.True(_fields.SnippetListIsOpen);
        Assert.Equal("ab", _field.Text);
    }

    [WpfTheory]
    [InlineData("ta", new[] { "Task reference", "Table" })]
    [InlineData("TIP", new[] { "Tip" })]
    [InlineData("lin", new[] { "Link", "Horizontal line" })]
    [InlineData("da", new[] { "Date stamp", "Date and time stamp" })]
    public void The_list_narrows_to_the_snippets_matching_what_is_typed_after_Ctrl_slash_ignoring_case(string typed, string[] expected)
    {
        _field.CtrlSlash();

        _field.Type(typed);

        Assert.Equal(expected, _fields.ShownSnippets);
        Assert.Equal(typed, _field.Text);
    }

    [WpfFact]
    public void The_list_closes_when_no_snippet_matches_and_the_typed_text_stays()
    {
        _field.CtrlSlash();

        _field.Type("zzz");

        Assert.False(_fields.SnippetListIsOpen);
        Assert.Equal("zzz", _field.Text);
    }

    [WpfFact]
    public void Erasing_back_to_where_Ctrl_slash_opened_shows_every_snippet_again()
    {
        _field.Set("a ", 2);
        _field.CtrlSlash();
        _field.Type("ti");
        Assert.Equal(["Date and time stamp", "Tip"], _fields.ShownSnippets);

        _field.Backspace();
        _field.Backspace();

        Assert.Equal(AllNames, _fields.ShownSnippets);
        Assert.Equal("a ", _field.Text);
    }

    [WpfFact]
    public void The_list_closes_when_the_cursor_moves_before_where_Ctrl_slash_opened()
    {
        _field.Set("ab ", 3);
        _field.CtrlSlash();
        _field.Type("t");

        _field.Cursor(2);

        Assert.False(_fields.SnippetListIsOpen);
        Assert.Equal("ab t", _field.Text);
    }

    [WpfFact]
    public void The_list_closes_when_Backspace_erases_past_where_Ctrl_slash_opened()
    {
        _field.Set("ab ", 3);
        _field.CtrlSlash();

        _field.Backspace();

        Assert.False(_fields.SnippetListIsOpen);
        Assert.Equal("ab", _field.Text);
    }

    [WpfFact]
    public void The_list_shows_every_snippet_when_the_cursor_moves_back_to_where_Ctrl_slash_opened()
    {
        _field.Set("ab ", 3);
        _field.CtrlSlash();
        _field.Type("t");

        _field.Cursor(3);

        Assert.Equal(AllNames, _fields.ShownSnippets);
    }

    [WpfFact]
    public void The_list_closes_when_the_field_loses_the_keyboard_focus()
    {
        _field.CtrlSlash();
        _field.Type("t");

        _field.LoseFocus();

        Assert.False(_fields.SnippetListIsOpen);
        Assert.Equal("t", _field.Text);
    }

    [WpfFact]
    public void Ctrl_slash_again_after_the_list_closed_opens_it_again_at_the_new_cursor()
    {
        _field.CtrlSlash();
        _field.Type("zzz");
        Assert.False(_fields.SnippetListIsOpen);

        _field.CtrlSlash();

        Assert.Equal(AllNames, _fields.ShownSnippets);
    }

    [WpfFact]
    public void Text_typed_without_Ctrl_slash_opens_no_list()
    {
        _field.Type("tip");

        Assert.False(_fields.SnippetListIsOpen);
    }

    [WpfFact]
    public void Choosing_a_snippet_replaces_the_text_typed_since_Ctrl_slash_and_closes_the_list()
    {
        _field.Set("a ", 2);
        _field.CtrlSlash();
        _field.Type("tip");

        _fields.Lists.SnippetChoices.Choose(0);

        Assert.Equal("a \n> [!TIP]\n> ", _field.Text);
        Assert.False(_fields.SnippetListIsOpen);
    }

    [WpfFact]
    public void Down_then_Enter_chooses_the_first_snippet()
    {
        _field.CtrlSlash();
        _field.Type("not");
        _fields.Lists.Popups.MoveDown();

        _fields.Lists.Popups.ChooseMovedOrClose();

        Assert.StartsWith("> [!NOTE]", _field.Text);
    }

    [WpfFact]
    public void One_undo_brings_back_the_text_typed_since_Ctrl_slash()
    {
        _field.Set("a ", 2);
        _field.CtrlSlash();
        _field.Type("ti");
        _fields.Lists.SnippetChoices.Choose(0);

        _field.Undo();

        Assert.Equal("a ti", _field.Text);
    }

    [WpfFact]
    public void With_nothing_typed_and_a_selection_Link_makes_the_selected_text_the_link_text()
    {
        _services.Clipboard.Content = "https://example.com/docs";
        _field.Set("see docs now", 4, 4);

        _field.CtrlSlash();
        Assert.Equal(AllNames, _fields.ShownSnippets);
        _fields.Lists.SnippetChoices.Choose(5);

        Assert.Equal("see [docs](https://example.com/docs) now", _field.Text);
    }

    [WpfFact]
    public void Choosing_Image_does_what_Ctrl_Shift_I_does_in_place_of_the_typed_text()
    {
        _services.Clipboard.Image = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);
        _field.Set("a ", 2);
        _field.CtrlSlash();
        _field.Type("im");

        _fields.Lists.SnippetChoices.Choose(0);

        Assert.Matches(ImageAfterA, _field.Text);
        Assert.Equal(0, _services.ImageFiles.Opened);
    }

    [WpfFact]
    public void Choosing_Image_and_cancelling_the_file_dialog_keeps_the_typed_text()
    {
        _services.ImageFiles.Path = null;
        _field.Set("a ", 2);
        _field.CtrlSlash();
        _field.Type("im");

        _fields.Lists.SnippetChoices.Choose(0);

        Assert.Equal(1, _services.ImageFiles.Opened);
        Assert.Equal("a im", _field.Text);
    }

    [WpfFact]
    public void Choosing_Task_reference_opens_the_task_list_where_Ctrl_slash_opened_even_after_typed_filter_text()
    {
        _services.AddTaskTitled("Buy milk");
        _field.Set("see ", 4);
        _field.CtrlSlash();
        _field.Type("ta");

        _fields.Lists.SnippetChoices.Choose(0);

        Assert.False(_fields.SnippetListIsOpen);
        Assert.True(_fields.Lists.Popups.IsOpen);
        Assert.Equal(4, _fields.Lists.TaskReferences.Anchor?.Offset);
        Assert.Equal("see ta", _field.Text);
    }

    [WpfFact]
    public void Ctrl_slash_with_a_selection_opens_the_list_at_the_selection_start_not_at_the_cursor()
    {
        // The picking is built here because the Description's own is private to its field; the anchor is only readable from the picking.
        var field = new FakeTextField("see docs now", 4, 4);
        var choices = new ChoiceList();
        var picking = new SnippetPicking(field, choices, new PopupLists(choices), new SnippetInserter(_services.Time, _services.Clipboard, (_, _, _) => { }, (_, _, _) => { }));
        var keys = new KeyMap();
        picking.AddKeysTo(keys);
        Assert.Equal(8, field.CaretOffset);

        Assert.True(keys.TryRun(ModifierKeys.Control, Key.Oem2));

        Assert.Equal(4, picking.Anchor?.Offset);
    }

    [WpfFact]
    public void Choosing_Task_reference_with_a_selection_and_nothing_typed_opens_the_task_list_at_the_cursor()
    {
        _services.AddTaskTitled("Buy milk");
        _field.Set("see docs now", 4, 4);
        _field.CtrlSlash();

        _fields.Lists.SnippetChoices.Choose(Array.IndexOf(AllNames, "Task reference"));

        Assert.True(_fields.Lists.Popups.IsOpen);
        Assert.Equal(8, _fields.Lists.TaskReferences.Anchor?.Offset);
    }

    [WpfFact]
    public void Choosing_a_task_after_Task_reference_replaces_the_typed_text_with_a_link()
    {
        var milk = _services.AddTaskTitled("Buy milk");
        _field.Set("see ", 4);
        _field.CtrlSlash();
        _field.Type("task");
        _fields.Lists.SnippetChoices.Choose(0);

        _fields.Lists.Popups.MoveDown();
        Assert.True(_fields.Lists.Popups.ChooseMovedOrClose());

        Assert.Equal($"see [Buy milk](task:{milk.Id})", _field.Text);
    }
}
