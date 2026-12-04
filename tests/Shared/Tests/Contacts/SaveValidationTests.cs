using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>Save checks the contact first and writes nothing invalid.</summary>
[Unit]
public sealed class SaveValidationTests
{
    private readonly ContactsFixture f = new();

    public SaveValidationTests()
    {
        f.SeedDataTypes();
        f.SeedGroup("team", 1000, ContactFiles.Person("anap", "Ana", ("employeeId", "E-1")), ContactFiles.Person("bo", "Bo"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("cyc", "Cy", ("employeeId", "E-3")));
        f.SeedMe(100, ContactFiles.Person("me", "Me"));
        f.Load();
        f.ForgetWrites();
    }

    private void AssertRejected(string group, Contact contact)
    {
        var before = f.Snapshot();
        var notices = f.Notices.Count;

        Assert.Throws<ArgumentException>(() => f.Contacts.Save(group, contact));

        f.AssertNothingWritten();
        Assert.Equal(before, f.Snapshot());
        Assert.Equal(notices, f.Notices.Count);
    }

    [Fact]
    public void Rejects_a_contact_without_an_alias() => AssertRejected("team", new Contact("", "Ana"));

    [Fact]
    public void Rejects_a_contact_without_a_full_name() => AssertRejected("team", new Contact("anap", ""));

    [Fact]
    public void Rejects_a_contact_whose_only_identity_is_an_employee_ID() => AssertRejected("team", new Contact("", "Ana", EmployeeId: "E-1"));

    [Theory]
    [InlineData("a b")]
    [InlineData("a@b")]
    [InlineData("é")]
    [InlineData("a/b")]
    public void Rejects_an_alias_with_a_character_other_than_letters_digits_dash_underscore_and_dot(string alias) =>
        AssertRejected("team", new Contact(alias, "New"));

    [Fact]
    public void Rejects_a_full_name_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana\nPopa"));

    [Fact]
    public void Rejects_a_first_name_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana", FirstName: "A\r\nna"));

    [Fact]
    public void Rejects_a_nickname_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana", Nickname: "Ni\na"));

    [Fact]
    public void Rejects_a_title_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana", Title: "Lead\nDev"));

    [Fact]
    public void Rejects_an_employee_ID_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana", EmployeeId: "E\n1"));

    [Fact]
    public void Rejects_a_location_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana", Location: "Oslo\nNorway"));

    [Fact]
    public void Rejects_a_reportsTo_that_spans_more_than_one_line() => AssertRejected("team", new Contact("anap", "Ana", ReportsTo: "a\nb"));

    [Fact]
    public void Rejects_a_new_contact_whose_alias_another_contact_holds_in_another_group() => AssertRejected("team", new Contact("cyc", "Copy"));

    [Fact]
    public void Rejects_a_new_contact_whose_alias_another_contact_holds_ignoring_case() => AssertRejected("team", new Contact("CYC", "Copy"));

    [Fact]
    public void Accepts_a_new_contact_whose_employee_ID_another_contact_holds_and_it_makes_no_shared_name()
    {
        f.Contacts.Save("team", new Contact("dee", "Dee", EmployeeId: "E-1"));
        f.Contacts.Save("team", new Contact("eli", "Eli", EmployeeId: "anap"));

        Assert.Equal("E-1", f.Member("team", "dee").EmployeeId);
        Assert.Empty(f.Contacts.SharedNames);
        Assert.Equal("Ana", f.Contacts.Find("anap")?.FullName);
    }

    [Fact]
    public void Accepts_a_changed_employee_ID_for_a_contact_and_keeps_its_alias()
    {
        f.Contacts.Save("team", f.Member("team", "anap") with { EmployeeId = "E-9" });

        var ana = f.Member("team", "anap");
        Assert.Equal(("anap", "E-9"), (ana.Alias, ana.EmployeeId));
    }

    [Fact]
    public void Accepts_removing_a_contacts_employee_ID()
    {
        f.Contacts.Save("team", f.Member("team", "anap") with { EmployeeId = null });

        Assert.Null(f.Member("team", "anap").EmployeeId);
    }

    [Fact]
    public void Rejects_a_pronouns_key_the_data_type_does_not_list() => AssertRejected("team", new Contact("anap", "Ana", PronounsKey: "xe"));

    [Fact]
    public void Rejects_a_career_path_key_the_data_type_does_not_list() => AssertRejected("team", new Contact("anap", "Ana", CareerPathKey: "ceo"));

    [Fact]
    public void Rejects_a_key_when_its_data_type_file_did_not_load()
    {
        f.Repository.Update(f.Clone, () => f.Seed(ContactsFixture.PronounsFile, "{ not json"));

        AssertRejected("team", new Contact("anap", "Ana", PronounsKey: "he"));
    }

    [Fact]
    public void Rejects_a_key_when_its_data_type_file_is_missing()
    {
        f.Repository.Update(f.Clone, () => f.Disk.DeleteFile(f.PathOf(ContactsFixture.CareerPathsFile)));

        AssertRejected("team", new Contact("anap", "Ana", CareerPathKey: "em"));
    }

    [Fact]
    public void Rejects_an_unknown_group() => AssertRejected("nobody", new Contact("anap", "Ana"));

    [Fact]
    public void Rejects_a_new_contact_in_the_user_s_own_group() => AssertRejected("me", new Contact("other", "Other"));

    [Fact]
    public void Rejects_a_new_alias_for_the_user_s_own_contact() => AssertRejected("me", new Contact("me2", "Me"));

    [Fact]
    public void Accepts_a_nickname_with_spaces_one_that_two_contacts_share_and_one_equal_to_another_alias()
    {
        f.Contacts.Save("team", new Contact("anap", "Ana", Nickname: "Big Boss"));
        f.Contacts.Save("team", new Contact("bo", "Bo", Nickname: "BIG BOSS"));
        f.Contacts.Save("friends", new Contact("cyc", "Cy", Nickname: "anap"));
        f.Contacts.Save("team", new Contact("bo", "Bo", Nickname: "cyc"));

        Assert.Equal("Big Boss", f.Member("team", "anap").Nickname);
        Assert.Equal("cyc", f.Member("team", "bo").Nickname);
        Assert.Equal("anap", f.Member("friends", "cyc").Nickname);
        Assert.Empty(f.Contacts.SharedNames);
    }

    [Fact]
    public void Accepts_keys_the_data_types_list()
    {
        f.Contacts.Save("team", new Contact("anap", "Ana", PronounsKey: "she", CareerPathKey: "se"));

        Assert.Equal("she", f.Member("team", "anap").PronounsKey);
        Assert.Equal("se", f.Member("team", "anap").CareerPathKey);
    }

    [Fact]
    public void Saves_a_contact_written_with_its_alias_in_another_case_as_that_same_contact()
    {
        f.Contacts.Save("team", new Contact("ANAP", "Ana Renamed"));

        Assert.Equal(["Ana Renamed", "Bo"], f.Group("team").Members.Select(member => member.FullName));
    }

    [Fact]
    public void Still_allows_a_name_the_contact_already_shared()
    {
        f.SeedGroup("dups", 3000, ContactFiles.Person("dup", "Dup One"));
        f.SeedGroup("others", 4000, ContactFiles.Person("DUP", "Dup Two"));
        f.Load();
        f.ForgetWrites();

        f.Contacts.Save("dups", new Contact("dup", "Dup One Renamed"));

        Assert.Equal("Dup One Renamed", f.Member("dups", "dup").FullName);
        Assert.Equal(["dup"], f.Contacts.SharedNames);
    }

    [Fact]
    public void Still_allows_a_key_the_contact_already_held_though_the_data_type_does_not_list_it()
    {
        f.Seed(ContactsFixture.TeamFile, ContactFiles.Group(1000, ContactFiles.Person("anap", "Ana", ("pronounsKey", "xe"))));
        f.Load();
        f.ForgetWrites();

        f.Contacts.Save("team", new Contact("anap", "Ana Popa", PronounsKey: "xe"));

        Assert.Equal("xe", f.Parsed(ContactsFixture.TeamFile).WithAlias("anap")["pronounsKey"]);
    }

    [Fact]
    public void Still_rejects_changing_an_unlisted_key_to_another_unlisted_key()
    {
        f.Seed(ContactsFixture.TeamFile, ContactFiles.Group(1000, ContactFiles.Person("anap", "Ana", ("pronounsKey", "xe"))));
        f.Load();
        f.ForgetWrites();

        AssertRejected("team", new Contact("anap", "Ana", PronounsKey: "ze"));
    }
}
