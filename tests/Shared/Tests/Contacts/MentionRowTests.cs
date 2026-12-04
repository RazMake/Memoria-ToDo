using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>A row of the "@" list names something the user can type: the contact's full name and its alias.</summary>
[Unit]
public class MentionRowTests
{
    [Fact]
    public void Holds_the_full_name_and_the_alias()
    {
        var row = MentionRow.Of(new Contact("anap", "Ana Pop", EmployeeId: "E-1"));

        Assert.Equal("Ana Pop", row.FullName);
        Assert.Equal("anap", row.Alias);
    }

    [Fact]
    public void Shows_as_the_full_name_then_the_alias_in_parentheses()
    {
        Assert.Equal("Ana Pop (anap)", MentionRow.Of(new Contact("anap", "Ana Pop")).Text);
    }

    [Fact]
    public void Shows_the_names_as_written_with_no_escaping()
    {
        Assert.Equal("Ana *QA* (ana_pop)", MentionRow.Of(new Contact("ana_pop", "Ana *QA*")).Text);
    }

    [Fact]
    public void Rejects_a_null_contact()
    {
        Assert.Throws<ArgumentNullException>(() => MentionRow.Of(null!));
    }
}
