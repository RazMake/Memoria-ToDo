using System.Globalization;
using System.Windows.Documents;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// Typing "/" in the Title opens the snippet list too, over the real Title field and the lists it shares with its editor, so the
/// events come in the order AvalonEdit raises them. The Title offers only the snippets Editing marks as working in a Title, in
/// the catalog's order; a filter that matches only other snippets closes the list and keeps the typed text. Whether a "/" opens
/// the list, and which snippets match, are Editing's rules, and the Description's list is tested in <see cref="SnippetPickingTests"/>.
/// </summary>
[Unit]
public class TitleSnippetListTests
{
    private static readonly string[] TitleSnippets = ["Date stamp", "Date and time stamp", "Link", "Task reference"];

    private readonly EditorServices _services = new();
    private readonly PickerLists _lists;
    private readonly StyledTextEditor _title;

    public TitleSnippetListTests()
    {
        _services.UseRepository();
        _lists = new PickerLists(_services.Tasks, _services.Contacts, Palette.Colors, _services.Theme, Serilog.Core.Logger.None);
        var snippets = new SnippetInserter(_services.Time, _services.Clipboard, _lists.TaskReferences.Open,
            (_, _, _) => throw new NotSupportedException("A Title holds no images."));
        _title = new TitleField(_services.Theme, _lists, snippets, new KeyRouter(), _services.Pointer, _services.Mode, _ => { },
            Serilog.Core.Logger.None).Editor;
    }

    private void Type(string text)
    {
        foreach (var character in text)
        {
            _title.TextArea.PerformTextInput(character.ToString());
        }
    }

    [WpfFact]
    public void Typing_a_slash_lists_only_the_snippets_that_work_in_a_Title_in_order()
    {
        Type("/");

        Assert.Equal(TitleSnippets, _lists.SnippetChoices.Items);
    }

    [WpfFact]
    public void A_slash_after_a_space_opens_the_list_too()
    {
        Type("Call /");

        Assert.True(_lists.SnippetChoices.IsOpen);
    }

    [WpfFact]
    public void A_slash_after_a_letter_opens_no_list_and_Editing_decides_that()
    {
        Type("a/");

        Assert.False(_lists.SnippetChoices.IsOpen);
        Assert.Equal("a/", _title.Text);
    }

    [WpfTheory]
    [InlineData("/da", new[] { "Date stamp", "Date and time stamp" })]
    [InlineData("/LINK", new[] { "Link" })]
    [InlineData("/ta", new[] { "Task reference" })]
    public void The_list_narrows_to_the_matching_snippets_that_work_in_a_Title(string typed, string[] expected)
    {
        Type(typed);

        Assert.Equal(expected, _lists.SnippetChoices.Items);
    }

    [WpfTheory]
    [InlineData("/code")]
    [InlineData("/note")]
    [InlineData("/image")]
    [InlineData("/horizontal")]
    [InlineData("/zzz")]
    public void A_filter_that_matches_only_other_snippets_closes_the_list_and_keeps_the_typed_text(string typed)
    {
        Type("Call " + typed);

        Assert.False(_lists.SnippetChoices.IsOpen);
        Assert.Equal("Call " + typed, _title.Text);
    }

    [WpfFact]
    public void The_list_closes_when_the_slash_is_erased()
    {
        Type("/d");

        EditingCommands.Backspace.Execute(null, _title.TextArea);
        EditingCommands.Backspace.Execute(null, _title.TextArea);

        Assert.False(_lists.SnippetChoices.IsOpen);
        Assert.Equal("", _title.Text);
    }

    [WpfFact]
    public void Choosing_a_stamp_replaces_the_slash_and_the_typed_text_and_closes_the_list()
    {
        Type("on /da");

        _lists.SnippetChoices.Choose(0);

        Assert.Equal("on " + _services.Time.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), _title.Text);
        Assert.False(_lists.SnippetChoices.IsOpen);
    }

    [WpfFact]
    public void Choosing_Task_reference_opens_the_task_list_and_choosing_a_task_replaces_the_slash_and_the_typed_text()
    {
        var milk = _services.AddTaskTitled("Buy milk");
        _services.AddTaskTitled("Call mom");
        Type("see /task");

        _lists.SnippetChoices.Choose(0);

        Assert.False(_lists.SnippetChoices.IsOpen);
        Assert.True(_lists.Popups.IsOpen);
        Assert.Equal("see /task", _title.Text);

        _lists.Popups.MoveDown();
        _lists.Popups.MoveDown();
        Assert.True(_lists.Popups.ChooseMovedOrClose());

        Assert.Equal($"see [Buy milk](task:{milk.Id})", _title.Text);
        Assert.False(_lists.Popups.IsOpen);
    }
}
