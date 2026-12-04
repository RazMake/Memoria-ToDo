using System.Globalization;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>What both apps show for a selected contact: the heading, which fields, in what order, in what words, and which values name a contact.</summary>
[Unit]
public sealed class ContactDetailsTests
{
    private readonly ContactsFixture f = DetailsContacts.Typical();

    private static IReadOnlyList<string> Texts(ContactDetails details) =>
        [.. details.Fields.SelectMany(field => field.Values).Select(value => value.Text)];

    private static IReadOnlyList<string> Labels(ContactDetails details) => [.. details.Fields.Select(field => field.Label)];

    private static ContactDetailField Field(ContactDetails details, string label) => details.Fields.Single(field => field.Label == label);

    private void GiveAnaEveryField() =>
        f.Contacts.Save("team", f.Member("team", "anap") with
        {
            FirstName = "Ana", Nickname = "Annie", LevelId = "L5", WorkingType = "Remote",
            TeamMemberSince = new DateOnly(2023, 6, 1), ExitDate = new DateOnly(2026, 1, 31),
        });

    // Heading and fields

    [Fact]
    public void The_heading_is_the_full_name_with_the_groups_heading_under_it()
    {
        var details = f.DetailsOf("team", "bob");

        Assert.Equal(("Bob Stan", "Team"), (details.Heading, details.GroupHeading));
    }

    [Fact]
    public void The_users_own_contact_has_its_name_under_the_own_groups_heading()
    {
        var details = f.DetailsOf("me", "razvanp");

        Assert.Equal(("Razvan Popov", "Me"), (details.Heading, details.GroupHeading));
        Assert.Contains("Director", Texts(details));
    }

    [Fact]
    public void Shows_the_full_name_under_its_plain_label()
    {
        Assert.Equal("Bob Stan", Assert.Single(Field(f.DetailsOf("team", "bob"), "Full name").Values).Text);
    }

    [Fact]
    public void Leaves_out_the_fields_with_no_value()
    {
        Assert.Equal(["Alias", "Full name", "Title", "Reports to"], Labels(f.DetailsOf("team", "bob")));
    }

    [Fact]
    public void Lists_every_field_in_the_field_tables_order_with_Direct_reports_after_Reports_to()
    {
        GiveAnaEveryField();

        Assert.Equal(
            [
                "Alias", "Employee ID", "Full name", "First name", "Nickname", "Title", "Location", "Level", "Working type", "Pronouns", "Career path",
                "Reports to", "Direct reports", "Day start time", "Level start date", "Team member since", "Exit date",
            ],
            Labels(f.DetailsOf("team", "anap")));
    }

    [Fact]
    public void Shows_the_stored_nickname_and_none_for_a_contact_with_only_a_first_name()
    {
        f.Contacts.Save("team", f.Member("team", "anap") with { FirstName = "Ana" });

        var details = f.DetailsOf("team", "anap");

        Assert.DoesNotContain("Nickname", Labels(details));
        Assert.Equal("Ana", Assert.Single(Field(details, "First name").Values).Text);
    }

    [Fact]
    public void Shows_the_stored_nickname_of_a_contact_in_another_group()
    {
        f.Contacts.Save("friends", f.Member("friends", "dan") with { Nickname = "Danny" });

        Assert.Equal("Danny", Assert.Single(Field(f.DetailsOf("friends", "dan"), "Nickname").Values).Text);
    }

    // Team fields

    [Fact]
    public void Shows_team_fields_of_a_contact_in_a_team_group()
    {
        Assert.Contains("Cluj", Texts(f.DetailsOf("team", "anap")));
    }

    [Fact]
    public void Hides_team_fields_of_a_contact_in_another_group_though_the_file_holds_them()
    {
        var texts = Texts(f.DetailsOf("friends", "dan"));

        Assert.DoesNotContain("Oradea", texts);
        Assert.Contains("Neighbor", texts);
    }

    // Direct reports

    [Fact]
    public void Direct_reports_come_right_after_Reports_to_and_are_not_common()
    {
        var labels = Labels(f.DetailsOf("team", "anap")).ToList();

        Assert.Equal(labels.IndexOf("Reports to") + 1, labels.IndexOf("Direct reports"));
        Assert.False(Field(f.DetailsOf("team", "anap"), "Direct reports").IsCommon);
    }

    [Fact]
    public void Direct_reports_come_after_the_last_field_before_them_for_a_contact_with_no_manager()
    {
        var details = f.DetailsOf("me", "razvanp");

        Assert.Equal(["Alias", "Full name", "Title", "Direct reports"], Labels(details));
    }

    [Fact]
    public void Direct_reports_name_each_contact_by_its_full_name_ordered_by_full_name()
    {
        f.Contacts.Save("friends", f.Member("friends", "dan") with { ReportsTo = "anap" });

        var values = Field(f.DetailsOf("team", "anap"), "Direct reports").Values;

        Assert.Equal(["Bob Stan", "Dan Rus"], values.Select(value => value.Text));
        Assert.Same(f.Member("team", "bob"), values[0].Contact);
        Assert.Same(f.Member("friends", "dan"), values[1].Contact);
    }

    [Fact]
    public void Leaves_out_Direct_reports_for_a_contact_nobody_reports_to()
    {
        Assert.DoesNotContain("Direct reports", Labels(f.DetailsOf("team", "bob")));
    }

    // Values

    [Fact]
    public void Reports_to_shows_the_managers_full_name_and_names_the_manager_as_its_contact()
    {
        var value = Assert.Single(Field(f.DetailsOf("team", "bob"), "Reports to").Values);

        Assert.Equal("Ana Pop", value.Text);
        Assert.Same(f.Member("team", "anap"), value.Contact);
    }

    [Fact]
    public void Reports_to_finds_a_manager_in_another_group_by_alias()
    {
        var value = Assert.Single(Field(f.DetailsOf("team", "anap"), "Reports to").Values);

        Assert.Equal("Razvan Popov", value.Text);
        Assert.Same(f.Member("me", "razvanp"), value.Contact);
    }

    [Fact]
    public void Reports_to_shows_the_name_as_written_with_no_contact_when_nobody_matches()
    {
        f.Contacts.Save("friends", f.Member("friends", "dan") with { ReportsTo = "ghost" });

        var value = Assert.Single(Field(f.DetailsOf("friends", "dan"), "Reports to").Values);

        Assert.Equal("ghost", value.Text);
        Assert.Null(value.Contact);
    }

    [Fact]
    public void A_deleted_manager_leaves_the_name_as_written_for_those_who_reported_to_it()
    {
        f.Contacts.Delete("team", "anap");

        var value = Assert.Single(Field(f.DetailsOf("team", "bob"), "Reports to").Values);

        Assert.Equal("anap", value.Text);
        Assert.Null(value.Contact);
    }

    [Fact]
    public void A_key_field_shows_its_entrys_name_or_its_key_when_the_entry_has_no_name()
    {
        var details = f.DetailsOf("team", "anap");

        Assert.Equal("Software Engineer", Assert.Single(Field(details, "Career path").Values).Text);
        Assert.Equal("she", Assert.Single(Field(details, "Pronouns").Values).Text);
    }

    [Fact]
    public void A_key_the_data_type_doesnt_list_shows_as_written()
    {
        var other = new ContactsFixture();
        other.SeedGroup("team", 1000, ContactFiles.Person("bob", "Bob Stan", ("careerPathKey", "zz")));
        other.SeedDataTypes();
        other.Load();

        Assert.Equal("zz", Assert.Single(Field(other.DetailsOf("team", "bob"), "Career path").Values).Text);
    }

    [Fact]
    public void A_key_whose_data_type_file_is_missing_shows_as_written()
    {
        var other = new ContactsFixture();
        other.SeedGroup("team", 1000, ContactFiles.Person("bob", "Bob Stan", ("careerPathKey", "se")));
        other.Load();

        Assert.Equal("se", Assert.Single(Field(other.DetailsOf("team", "bob"), "Career path").Values).Text);
    }

    [Fact]
    public void A_date_shows_in_the_current_cultures_short_format()
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("en-US");
            Assert.Equal("3/14/2024", Assert.Single(Field(f.DetailsOf("team", "anap"), "Level start date").Values).Text);

            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            Assert.Equal("14.03.2024", Assert.Single(Field(f.DetailsOf("team", "anap"), "Level start date").Values).Text);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public void Shows_every_other_field_as_the_file_writes_it()
    {
        var details = f.DetailsOf("team", "anap");

        Assert.Equal("09:30", Assert.Single(Field(details, "Day start time").Values).Text);
        Assert.Equal("anap", Assert.Single(Field(details, "Alias").Values).Text);
        Assert.Equal("E-17", Assert.Single(Field(details, "Employee ID").Values).Text);
    }

    [Fact]
    public void Gives_no_contact_for_a_value_that_names_none()
    {
        var details = f.DetailsOf("team", "anap");

        Assert.All(details.Fields.Where(field => field.Label is not ("Reports to" or "Direct reports")).SelectMany(field => field.Values),
            value => Assert.Null(value.Contact));
    }

    [Fact]
    public void Marks_a_field_common_as_its_field_does()
    {
        var common = f.DetailsOf("team", "anap").Fields.Where(field => field.IsCommon).Select(field => field.Label);

        Assert.Equal(["Alias", "Title", "Pronouns", "Career path", "Reports to"], common);
    }

    // Arguments

    [Fact]
    public void Of_rejects_a_null_argument()
    {
        var group = f.Group("team");
        var contact = f.Member("team", "anap");

        Assert.Throws<ArgumentNullException>(() => ContactDetails.Of(null!, group, contact));
        Assert.Throws<ArgumentNullException>(() => ContactDetails.Of(f.Contacts, null!, contact));
        Assert.Throws<ArgumentNullException>(() => ContactDetails.Of(f.Contacts, group, null!));
    }
}
