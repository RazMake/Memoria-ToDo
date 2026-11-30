using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.AliasList;

/// <summary>
/// A plain text field's text and cursor, standing for the <c>EditText</c> <c>ContactAliasList.Attach</c> watches. Typing and erasing go
/// to the list as the field's text watcher would pass them; a change the list makes itself is not passed back.
/// </summary>
internal sealed class FakeAliasField : IAliasField
{
    public AliasListState List { get; set; } = null!;

    public TextAndSelection Current { get; set; } = new("", 0, 0);

    /// <summary>The user types each character at the cursor, replacing any selection, one change at a time.</summary>
    public void Type(string typed)
    {
        foreach (var key in typed)
        {
            var before = Current;
            var text = string.Concat(before.Text.AsSpan(0, before.SelectionStart), key.ToString(), before.Text.AsSpan(before.SelectionStart + before.SelectionLength));
            Current = new TextAndSelection(text, before.SelectionStart + 1, 0);
            List.Edited(before);
        }
    }

    /// <summary>The user erased the character before the cursor.</summary>
    public void Erase()
    {
        var before = Current;
        Current = new TextAndSelection(before.Text.Remove(before.SelectionStart - 1, 1), before.SelectionStart - 1, 0);
        List.Edited(before);
    }

    /// <summary>The user moved the cursor without changing the text.</summary>
    public void MoveCursor(int position)
    {
        var before = Current;
        Current = new TextAndSelection(before.Text, position, 0);
        List.Edited(before);
    }
}

/// <summary>
/// The "@" list of a plain text field, as Task View's search box has it: the same rows as the editor's list, no template button, and a tap
/// leaves Contacts' search word for the contact instead of a mention. Where an "@" opens the list is Editing's rule and which contacts match
/// is Contacts'; these tests check that the list uses them. Over the real Contacts seeded from literal JSON and a fake field.
/// </summary>
[Unit]
public sealed class AliasListState_the_alias_list
{
    private readonly AddServices _services = new();
    private readonly FakeAliasField _field = new();

    public AliasListState_the_alias_list()
    {
        _services.UseContacts(["{fullName}", "{firstName}"],
            ContactFiles.Person("ana", "Ana Pop", ("alias", "anap")),
            ContactFiles.Person("bob", "Bob Stan"),
            ContactFiles.Person("cris", "Cris Ilie", ("alias", "ci")),
            ContactFiles.Person("dan", "Dan Rus"),
            ContactFiles.Person("eva", "Eva Mic"),
            ContactFiles.Person("fay", "Fay Nan"),
            ContactFiles.Person("gus", "Gus Oro"),
            ContactFiles.Person("hal", "Hal Pax"),
            ContactFiles.Person("ira", "Ira Qui"));
        _field.List = new AliasListState(_field, _services.Contacts, _services.Log.CreateLogger());
    }

    private AliasListState List => _field.List;

    private IEnumerable<string> RowTexts => List.Rows?.Select(row => row.Text) ?? [];

    [Fact]
    public void is_closed_until_an_at_sign_is_typed()
    {
        _field.Type("ab");

        Assert.Null(List.Rows);
    }

    [Fact]
    public void opens_for_a_typed_at_sign_with_the_first_seven_contacts_as_full_name_and_alias_or_id()
    {
        _field.Type("@");

        Assert.Equal(
            ["Ana Pop (anap)", "Bob Stan (bob)", "Cris Ilie (ci)", "Dan Rus (dan)", "Eva Mic (eva)", "Fay Nan (fay)", "Gus Oro (gus)"],
            RowTexts);
        Assert.Equal("@", _field.Current.Text);
    }

    [Fact]
    public void does_not_open_for_an_at_sign_inside_a_word()
    {
        _field.Type("ab@");

        Assert.Null(List.Rows);
    }

    [Fact]
    public void narrows_as_the_user_types()
    {
        _field.Type("@ana p");

        Assert.Equal(["Ana Pop (anap)"], RowTexts);
    }

    [Fact]
    public void closes_when_no_contact_matches_and_opens_again_when_erasing_brings_a_match_back()
    {
        _field.Type("@anz");
        Assert.Null(List.Rows);

        _field.Erase();

        Assert.Contains("Ana Pop (anap)", RowTexts);
    }

    [Fact]
    public void closes_when_the_cursor_leaves_the_query()
    {
        _field.Type("see @an");
        Assert.NotNull(List.Rows);

        _field.MoveCursor(0);

        Assert.Null(List.Rows);
    }

    [Fact]
    public void opens_again_when_an_erase_leaves_the_cursor_after_a_partial_mention()
    {
        _field.Type("see @ana");
        List.Back();
        Assert.Null(List.Rows);

        _field.Erase();

        Assert.Contains("Ana Pop (anap)", RowTexts);
    }

    [Fact]
    public void closes_when_the_field_loses_the_focus_and_keeps_the_text()
    {
        _field.Type("@an");

        List.FocusLost();

        Assert.Null(List.Rows);
        Assert.Equal("@an", _field.Current.Text);
    }

    [Fact]
    public void Back_closes_the_open_list_first_and_keeps_the_text()
    {
        _field.Type("@an");

        var closed = List.Back();

        Assert.True(closed);
        Assert.Null(List.Rows);
        Assert.Equal("@an", _field.Current.Text);
    }

    [Fact]
    public void Back_with_no_list_open_is_left_for_the_screen()
    {
        _field.Type("ab");

        Assert.False(List.Back());
    }

    [Fact]
    public void a_tap_replaces_the_at_sign_and_what_was_typed_with_the_contact_s_search_word_and_puts_the_cursor_right_after_it()
    {
        _field.Type("find @ana");

        List.Choose(0);

        Assert.Equal(new TextAndSelection("find @anap", 10, 0), _field.Current);
        Assert.Null(List.Rows);
    }

    [Fact]
    public void a_tap_on_a_contact_with_no_alias_leaves_its_id()
    {
        _field.Type("@");

        List.Choose(1);

        Assert.Equal(new TextAndSelection("@bob", 4, 0), _field.Current);
    }

    [Fact]
    public void a_tap_adds_no_space_so_typing_goes_on_in_the_same_word()
    {
        _field.Type("@ana");
        List.Choose(0);

        _field.Type("x");

        Assert.Equal("@anapx", _field.Current.Text);
    }

    [Fact]
    public void a_tap_moves_no_template_and_writes_nothing_at_information_or_above()
    {
        _field.Type("@");

        List.Choose(2);

        var templates = ContactFiles.TemplatesIn(_services.Files.ReadFile(_services.TemplatesPath));
        Assert.Equal(["{fullName}", "{firstName}"], templates);
        Assert.Equal(["{fullName}", "{firstName}"], _services.Contacts.MentionTemplates);
        _services.Log.Events.AssertNothingAtInformationOrAbove();
    }

    [Fact]
    public void a_tap_with_no_list_open_throws()
    {
        _field.Type("ab");

        Assert.Throws<InvalidOperationException>(() => List.Choose(0));
    }

    [Fact]
    public void rejects_null_arguments()
    {
        Assert.Throws<ArgumentNullException>(() => new AliasListState(null!, _services.Contacts, _services.Log.CreateLogger()));
        Assert.Throws<ArgumentNullException>(() => new AliasListState(_field, null!, _services.Log.CreateLogger()));
        Assert.Throws<ArgumentNullException>(() => new AliasListState(_field, _services.Contacts, null!));
    }
}
