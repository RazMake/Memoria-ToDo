using System.Windows.Input;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// The key that opens the snippet list, Ctrl with the "/" position's key or the number pad's "/", and what it does beside the
/// other lists and typed text: it types nothing, and a typed "/" is plain text that opens nothing. Tested over the real Title and
/// Description fields. What the list shows and does once open is in <see cref="SnippetPickingTests"/> and
/// <see cref="TitleSnippetListTests"/>; Save winning the key, and the key doing nothing outside the two fields, are in
/// <see cref="SnippetListSaveKeyTests"/>.
/// </summary>
[Unit]
public class SnippetListKeyTests : IDisposable
{
    private const ModifierKeys Ctrl = ModifierKeys.Control;
    private const ModifierKeys CtrlShift = ModifierKeys.Control | ModifierKeys.Shift;

    private readonly EditorServices _services = new();
    private readonly FieldSet _fields;

    public SnippetListKeyTests() => _fields = new FieldSet(_services);

    public void Dispose() => _fields.Dispose();

    private FieldSet.TestField Field(bool isTitle) => isTitle ? _fields.Title : _fields.Description;

    private void UseContact() => _services.UseContacts(["{fullName}"], ContactFiles.Person("anap", "Ana Pop"));

    [WpfTheory]
    [InlineData(true, Key.Oem2)]
    [InlineData(false, Key.Oem2)]
    [InlineData(true, Key.Divide)]
    [InlineData(false, Key.Divide)]
    public void Ctrl_with_the_slash_key_or_the_number_pad_slash_opens_the_snippet_list(bool isTitle, Key key)
    {
        var field = Field(isTitle).Set("a ", 2);

        Assert.True(field.Press(Ctrl, key));

        Assert.True(_fields.SnippetListIsOpen);
    }

    [WpfTheory]
    [InlineData(true, ModifierKeys.None)]
    [InlineData(true, ModifierKeys.Shift)]
    [InlineData(true, CtrlShift)]
    [InlineData(false, ModifierKeys.None)]
    [InlineData(false, ModifierKeys.Shift)]
    [InlineData(false, CtrlShift)]
    [InlineData(false, ModifierKeys.Control | ModifierKeys.Alt)]
    public void The_slash_key_with_other_modifiers_does_nothing(bool isTitle, ModifierKeys modifiers)
    {
        var field = Field(isTitle).Set("ab", 1);

        Assert.False(field.Press(modifiers, Key.Oem2));
        Assert.False(field.Press(modifiers, Key.Divide));

        Assert.False(_fields.SnippetListIsOpen);
        Assert.Equal("ab", field.Text);
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ctrl_slash_types_nothing_and_keeps_the_text_the_cursor_and_the_selection(bool isTitle)
    {
        var field = Field(isTitle).Set("abcdef", 1, 3);

        Assert.True(field.CtrlSlash());

        Assert.Equal("abcdef", field.Text);
        Assert.Equal((1, 3), field.Selection);
        Assert.True(_fields.SnippetListIsOpen);
    }

    [WpfTheory]
    [InlineData(true, "a / b")]
    [InlineData(true, " /path")]
    [InlineData(true, "/")]
    [InlineData(true, "/ti")]
    [InlineData(false, "a / b")]
    [InlineData(false, " /path")]
    [InlineData(false, "/")]
    [InlineData(false, "/ti")]
    public void A_typed_slash_is_plain_text_and_opens_no_list(bool isTitle, string typed)
    {
        var field = Field(isTitle);

        field.Type(typed);

        Assert.False(_fields.SnippetListIsOpen);
        Assert.False(_fields.Lists.Popups.IsOpen);
        Assert.Equal(typed, field.Text);
    }

    [WpfFact]
    public void A_typed_slash_in_the_open_contact_list_is_filter_text_and_opens_no_snippet_list()
    {
        _services.UseContacts(["{fullName}"], ContactFiles.Person("ap", "Ana /Pop"));
        _fields.Description.Type("@Ana ");
        Assert.True(_fields.Lists.Popups.IsOpen);

        _fields.Description.Type("/");

        Assert.False(_fields.SnippetListIsOpen);
        Assert.True(_fields.Lists.Popups.IsOpen);
    }

    [WpfFact]
    public void Ctrl_slash_with_the_color_list_open_closes_it_and_opens_the_snippet_list_at_the_cursor() =>
        AssertCtrlSlashReplacesTheOpenList(field =>
        {
            field.Set("see ", 0, 3);
            field.Press(CtrlShift, Key.C);
        });

    [WpfFact]
    public void Ctrl_slash_with_the_task_list_open_closes_it_and_opens_the_snippet_list_at_the_cursor() =>
        AssertCtrlSlashReplacesTheOpenList(field => field.Press(CtrlShift, Key.R));

    [WpfFact]
    public void Ctrl_slash_with_the_mention_list_open_closes_it_and_opens_the_snippet_list_at_the_cursor() =>
        AssertCtrlSlashReplacesTheOpenList(field => field.Type("@"));

    private void AssertCtrlSlashReplacesTheOpenList(Action<FieldSet.TestField> openAnotherList)
    {
        _services.AddTaskTitled("Buy milk");
        UseContact();
        var field = _fields.Description.Set("see ", 4);
        openAnotherList(field);

        Assert.True(_fields.Lists.Popups.IsOpen);
        Assert.False(_fields.SnippetListIsOpen);

        Assert.True(field.CtrlSlash());

        Assert.True(_fields.SnippetListIsOpen);
        Assert.Equal(11, _fields.ShownSnippets.Count);
    }

    [WpfFact]
    public void Ctrl_slash_with_the_snippet_list_open_closes_it_and_keeps_the_typed_text()
    {
        var field = _fields.Description.Set("a ", 2);
        field.CtrlSlash();
        field.Type("ti");

        field.CtrlSlash();

        Assert.False(_fields.SnippetListIsOpen);
        Assert.False(_fields.Lists.Popups.IsOpen);
        Assert.Equal("a ti", field.Text);
    }

    [WpfTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_typed_at_sign_while_the_snippet_list_is_open_is_filter_text_and_opens_no_contact_list(bool isTitle)
    {
        UseContact();
        var field = Field(isTitle);
        field.CtrlSlash();

        field.Type("@");

        Assert.False(_fields.Lists.Popups.IsOpen);
        Assert.Equal("@", field.Text);
    }
}
