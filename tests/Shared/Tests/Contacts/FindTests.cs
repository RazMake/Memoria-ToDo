using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>Finding a contact by alias, and the aliases two contacts share.</summary>
[Unit]
public sealed class FindTests
{
    private readonly ContactsFixture f = new();

    [Fact]
    public void Finds_a_contact_by_its_alias()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("anap", "Ana"), ContactFiles.Person("bo", "Bo"));
        f.Load();

        Assert.Equal("anap", f.Contacts.Find("anap")?.Alias);
        Assert.Equal("Bo", f.Contacts.Find("bo")?.FullName);
    }

    [Fact]
    public void Does_not_find_a_contact_by_its_employee_ID()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("anap", "Ana", ("employeeId", "E-101")));
        f.Load();

        Assert.Null(f.Contacts.Find("E-101"));
    }

    [Fact]
    public void Finds_a_contact_in_any_group_including_me()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("ana", "Ana"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("bo", "Bo"));
        f.SeedMe(100, ContactFiles.Person("me", "Me"));
        f.Load();

        Assert.Equal("Bo", f.Contacts.Find("bo")?.FullName);
        Assert.Equal("Me", f.Contacts.Find("me")?.FullName);
    }

    [Fact]
    public void Compares_aliases_ignoring_case()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("AnaP", "Ana"));
        f.Load();

        Assert.Equal("Ana", f.Contacts.Find("anap")?.FullName);
        Assert.Equal("Ana", f.Contacts.Find("ANAP")?.FullName);
    }

    [Fact]
    public void Does_not_find_a_contact_by_its_nickname()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("anap", "Ana", ("firstName", "Cami"), ("nickname", "Cami")), ContactFiles.Person("bo", "Bo"));
        f.Load();

        Assert.Null(f.Contacts.Find("cami"));
    }

    [Fact]
    public void Finds_nobody_for_an_unknown_alias()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("ana", "Ana"));
        f.Load();

        Assert.Null(f.Contacts.Find("nobody"));
        Assert.Null(f.Contacts.Find(""));
    }

    [Fact]
    public void Skips_a_file_that_holds_one_alias_twice_and_loads_none_of_its_contacts()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("dup", "Ana"), ContactFiles.Person("DUP", "Bo"));

        f.Load();

        f.AssertSkipped(ContactsFixture.TeamFile);
        Assert.DoesNotContain(f.Contacts.Groups, group => group.Name == "team");
        Assert.Null(f.Contacts.Find("dup"));
    }

    [Fact]
    public void Keeps_both_contacts_that_share_an_alias_in_two_files_and_finds_neither()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("same", "Ana"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("same", "Bo"));

        f.Load();

        Assert.Equal(["same"], ContactsFixture.Aliases(f.Group("team").Members));
        Assert.Equal(["same"], ContactsFixture.Aliases(f.Group("friends").Members));
        Assert.Null(f.Contacts.Find("same"));
        Assert.DoesNotContain(f.Contacts.SkippedFiles, file => file.RelativePath.EndsWith("team.json") || file.RelativePath.EndsWith("friends.json"));
    }

    [Fact]
    public void Lists_each_shared_alias_once_in_alphabetical_order()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("zed", "Ana"), ContactFiles.Person("amy", "Di"), ContactFiles.Person("flo", "Flo"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("zed", "Bo"), ContactFiles.Person("amy", "Ed"));
        f.SeedGroup("work", 3000, ContactFiles.Person("zed", "Cy"));

        f.Load();

        Assert.Equal(["amy", "zed"], f.Contacts.SharedNames);
    }

    [Fact]
    public void Has_no_shared_aliases_when_every_alias_is_held_once()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("a", "Ana"), ContactFiles.Person("b", "Bo"));

        f.Load();

        Assert.Empty(f.Contacts.SharedNames);
    }

    [Fact]
    public void Does_not_count_contacts_sharing_an_employee_ID_as_sharing_a_name()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("a", "Ana", ("employeeId", "E-1")), ContactFiles.Person("b", "Bo", ("employeeId", "E-1")));

        f.Load();

        Assert.Empty(f.Contacts.SharedNames);
        Assert.Equal("Ana", f.Contacts.Find("a")?.FullName);
        Assert.Equal("Bo", f.Contacts.Find("b")?.FullName);
    }

    [Fact]
    public void Does_not_count_an_employee_ID_equal_to_another_contacts_alias_as_shared()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("a", "Ana", ("employeeId", "b")), ContactFiles.Person("b", "Bo"));

        f.Load();

        Assert.Empty(f.Contacts.SharedNames);
        Assert.Equal("Bo", f.Contacts.Find("b")?.FullName);
    }
}
