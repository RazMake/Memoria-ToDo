using System.Globalization;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// Ctrl+/ in the Title opens the snippet list too, over the real Title field and the lists it shares with its editor, so the
/// events come in the order AvalonEdit raises them. The Title offers only the snippets Editing marks as working in a Title, in
/// the catalog's order; a filter that matches only other snippets closes the list and keeps the typed text. Which snippets
/// match is Editing's rule, and the Description's list is tested in <see cref="SnippetPickingTests"/>.
/// </summary>
[Unit]
public class TitleSnippetListTests : IDisposable
{
    private static readonly string[] TitleSnippets = ["Date stamp", "Date and time stamp", "Link", "Task reference"];

    private readonly EditorServices _services = new();
    private readonly FieldSet _fields;
    private readonly FieldSet.TestField _title;

    public TitleSnippetListTests()
    {
        _fields = new FieldSet(_services);
        _title = _fields.Title;
    }

    public void Dispose() => _fields.Dispose();

    [WpfFact]
    public void Ctrl_slash_lists_only_the_snippets_that_work_in_a_Title_in_order()
    {
        _title.CtrlSlash();

        Assert.Equal(TitleSnippets, _fields.ShownSnippets);
    }

    [WpfFact]
    public void Ctrl_slash_after_a_space_opens_the_list()
    {
        _title.Set("Call ", 5);

        _title.CtrlSlash();

        Assert.True(_fields.SnippetListIsOpen);
    }

    [WpfFact]
    public void Ctrl_slash_right_after_a_letter_opens_the_list_and_types_nothing()
    {
        _title.Set("Call", 4);

        _title.CtrlSlash();

        Assert.Equal(TitleSnippets, _fields.ShownSnippets);
        Assert.Equal("Call", _title.Text);
    }

    [WpfTheory]
    [InlineData("da", new[] { "Date stamp", "Date and time stamp" })]
    [InlineData("LINK", new[] { "Link" })]
    [InlineData("ta", new[] { "Task reference" })]
    public void The_list_narrows_to_the_matching_snippets_that_work_in_a_Title(string typed, string[] expected)
    {
        _title.CtrlSlash();

        _title.Type(typed);

        Assert.Equal(expected, _fields.ShownSnippets);
    }

    [WpfTheory]
    [InlineData("code")]
    [InlineData("note")]
    [InlineData("image")]
    [InlineData("horizontal")]
    [InlineData("zzz")]
    public void A_filter_that_matches_only_other_snippets_closes_the_list_and_keeps_the_typed_text(string typed)
    {
        _title.Set("Call ", 5);
        _title.CtrlSlash();

        _title.Type(typed);

        Assert.False(_fields.SnippetListIsOpen);
        Assert.Equal("Call " + typed, _title.Text);
    }

    [WpfFact]
    public void Erasing_back_to_where_Ctrl_slash_opened_shows_the_Title_snippets_again()
    {
        _title.CtrlSlash();
        _title.Type("d");
        Assert.Equal(["Date stamp", "Date and time stamp"], _fields.ShownSnippets);

        _title.Backspace();

        Assert.Equal(TitleSnippets, _fields.ShownSnippets);
        Assert.Equal("", _title.Text);
    }

    [WpfFact]
    public void Choosing_a_stamp_replaces_the_text_typed_since_Ctrl_slash_and_closes_the_list()
    {
        _title.Set("on ", 3);
        _title.CtrlSlash();
        _title.Type("da");

        _fields.Lists.SnippetChoices.Choose(0);

        Assert.Equal("on " + _services.Time.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), _title.Text);
        Assert.False(_fields.SnippetListIsOpen);
    }

    [WpfFact]
    public void Choosing_Task_reference_opens_the_task_list_and_choosing_a_task_replaces_the_text_typed_since_Ctrl_slash()
    {
        var milk = _services.AddTaskTitled("Buy milk");
        _services.AddTaskTitled("Call mom");
        _title.Set("see ", 4);
        _title.CtrlSlash();
        _title.Type("task");

        _fields.Lists.SnippetChoices.Choose(0);

        Assert.False(_fields.SnippetListIsOpen);
        Assert.True(_fields.Lists.Popups.IsOpen);
        Assert.Equal("see task", _title.Text);

        _fields.Lists.Popups.MoveDown();
        _fields.Lists.Popups.MoveDown();
        Assert.True(_fields.Lists.Popups.ChooseMovedOrClose());

        Assert.Equal($"see [Buy milk](task:{milk.Id})", _title.Text);
        Assert.False(_fields.Lists.Popups.IsOpen);
    }
}
