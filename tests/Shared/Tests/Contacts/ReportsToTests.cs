using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>A contact's manager and direct reports, through reportsTo.</summary>
[Unit]
public sealed class ReportsToTests
{
    private readonly ContactsFixture f = new();

    private Contact Ana => f.Member("team", "1");

    [Fact]
    public void Finds_the_manager_by_alias()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana", ("reportsTo", "boss")), ContactFiles.Person("boss", "Big Boss"));
        f.Load();

        Assert.Equal("boss", f.Contacts.ManagerOf(Ana)?.Alias);
    }

    [Fact]
    public void Finds_no_manager_by_employee_ID()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana", ("reportsTo", "E-9")), ContactFiles.Person("9", "Big Boss", ("employeeId", "E-9")));
        f.Load();

        Assert.Null(f.Contacts.ManagerOf(Ana));
    }

    [Fact]
    public void Finds_a_manager_in_another_group_ignoring_case()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana", ("reportsTo", "BOSS")));
        f.SeedGroup("friends", 2000, ContactFiles.Person("boss", "Big Boss"));
        f.Load();

        Assert.Equal("boss", f.Contacts.ManagerOf(Ana)?.Alias);
    }

    [Fact]
    public void Finds_no_manager_for_an_unknown_name()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana", ("reportsTo", "ghost")));
        f.Load();

        Assert.Null(f.Contacts.ManagerOf(Ana));
    }

    [Fact]
    public void Finds_no_manager_for_a_shared_name()
    {
        f.SeedGroup("team", 1000,
            ContactFiles.Person("1", "Ana", ("reportsTo", "dup")),
            ContactFiles.Person("dup", "Eight"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("DUP", "Nine"));
        f.Load();

        Assert.Null(f.Contacts.ManagerOf(Ana));
    }

    [Fact]
    public void Finds_no_manager_when_reportsTo_is_missing()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana"));
        f.Load();

        Assert.Null(f.Contacts.ManagerOf(Ana));
    }

    [Fact]
    public void Lists_the_direct_reports_that_name_the_contact_by_alias_sorted_by_full_name_then_alias()
    {
        f.SeedGroup("team", 1000,
            ContactFiles.Person("boss", "Big Boss", ("employeeId", "E-9")),
            ContactFiles.Person("5", "Zoe", ("reportsTo", "boss")),
            ContactFiles.Person("4", "Ana", ("reportsTo", "E-9")),
            ContactFiles.Person("3", "ana", ("reportsTo", "BOSS")),
            ContactFiles.Person("2", "Mia", ("reportsTo", "someone")),
            ContactFiles.Person("1", "Lone"));
        f.Load();

        var reports = f.Contacts.DirectReportsOf(f.Member("team", "boss"));

        Assert.Equal(["3", "5"], ContactsFixture.Aliases(reports));
    }

    [Fact]
    public void Lists_no_direct_reports_for_a_contact_nobody_reports_to()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana"), ContactFiles.Person("2", "Bo", ("reportsTo", "1")));
        f.Load();

        Assert.Empty(f.Contacts.DirectReportsOf(f.Member("team", "2")));
    }

    [Fact]
    public void Lists_the_direct_reports_for_a_manager_whose_alias_is_shared_even_when_another_contact_shares_its_alias()
    {
        f.SeedGroup("team", 1000,
            ContactFiles.Person("boss", "Ana One"),
            ContactFiles.Person("3", "Cy", ("reportsTo", "boss")));
        f.SeedGroup("friends", 2000, ContactFiles.Person("boss", "Ana Two"));
        f.Load();

        Assert.Empty(f.Contacts.DirectReportsOf(f.Member("team", "boss")));
        Assert.Empty(f.Contacts.DirectReportsOf(f.Member("friends", "boss")));
    }

    [Fact]
    public void Lists_no_direct_reports_for_a_contact_whose_name_is_shared()
    {
        f.SeedGroup("team", 1000,
            ContactFiles.Person("dup", "Ana"),
            ContactFiles.Person("3", "Cy", ("reportsTo", "dup")));
        f.SeedGroup("friends", 2000, ContactFiles.Person("DUP", "Bo"));
        f.Load();

        Assert.Empty(f.Contacts.DirectReportsOf(f.Member("team", "dup")));
    }
}
