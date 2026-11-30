using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>A row of the "@" list names something the user can type: the contact's full name and its alias, or its ID when it has none.</summary>
[Unit]
public class MentionRowTests
{
    [Fact]
    public void Holds_the_full_name_and_the_alias()
    {
        var row = MentionRow.Of(new Contact("ana", "Ana Pop", Alias: "anap"));

        Assert.Equal("Ana Pop", row.FullName);
        Assert.Equal("anap", row.Alias);
    }

    [Fact]
    public void Holds_the_ID_in_the_aliass_place_when_the_contact_has_no_alias()
    {
        var row = MentionRow.Of(new Contact("bob", "Bob Stan"));

        Assert.Equal("bob", row.Alias);
    }

    [Fact]
    public void Holds_the_ID_in_the_aliass_place_when_the_alias_is_empty()
    {
        var row = MentionRow.Of(new Contact("bob", "Bob Stan", Alias: ""));

        Assert.Equal("bob", row.Alias);
    }

    [Fact]
    public void Shows_as_the_full_name_then_the_alias_in_parentheses()
    {
        Assert.Equal("Ana Pop (anap)", MentionRow.Of(new Contact("ana", "Ana Pop", Alias: "anap")).Text);
    }

    [Fact]
    public void Shows_the_ID_in_parentheses_when_the_contact_has_no_alias()
    {
        Assert.Equal("Bob Stan (bob)", MentionRow.Of(new Contact("bob", "Bob Stan")).Text);
    }

    [Fact]
    public void Shows_the_names_as_written_with_no_escaping()
    {
        Assert.Equal("Ana *QA* (ana_pop)", MentionRow.Of(new Contact("ana", "Ana *QA*", Alias: "ana_pop")).Text);
    }

    [Fact]
    public void Rejects_a_null_contact()
    {
        Assert.Throws<ArgumentNullException>(() => MentionRow.Of(null!));
    }
}
