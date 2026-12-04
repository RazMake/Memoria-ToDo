using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>The fields a contact card shows: the common ones, or every one but the full name, in the details' order.</summary>
[Unit]
public sealed class ContactDetailsCardFieldsTests
{
    private readonly ContactsFixture f = DetailsContacts.Typical();

    private IReadOnlyList<string> Labels(string group, string alias, bool allDetails) =>
        [.. f.DetailsOf(group, alias).CardFields(allDetails).Select(field => field.Label)];

    private void GiveAnaEveryField() =>
        f.Contacts.Save("team", f.Member("team", "anap") with
        {
            FirstName = "Ana", Nickname = "Annie", LevelId = "L5", WorkingType = "Remote",
            TeamMemberSince = new DateOnly(2023, 6, 1), ExitDate = new DateOnly(2026, 1, 31),
        });

    [Fact]
    public void Gives_the_common_fields_in_the_details_order()
    {
        Assert.Equal(["Alias", "Title", "Pronouns", "Career path", "Reports to"], Labels("team", "anap", false));
    }

    [Fact]
    public void Gives_the_common_fields_as_the_details_hold_them()
    {
        var card = f.DetailsOf("team", "anap").CardFields(false);

        Assert.Equal(
            ["anap", "Engineer", "she", "Software Engineer", "Razvan Popov"],
            card.SelectMany(field => field.Values).Select(value => value.Text));
        Assert.All(card, field => Assert.True(field.IsCommon));
    }

    [Fact]
    public void Leaves_out_a_common_field_with_no_value()
    {
        Assert.Equal(["Alias", "Title", "Reports to"], Labels("team", "bob", false));
    }

    [Fact]
    public void Gives_only_the_alias_for_a_contact_with_none_of_the_other_common_fields()
    {
        Assert.Equal(["Alias"], f.DetailsOf("ex-team", "cris").CardFields(false).Select(field => field.Label));
    }

    [Fact]
    public void Gives_no_other_field_by_default_though_the_contact_has_them()
    {
        GiveAnaEveryField();

        var labels = Labels("team", "anap", false);

        foreach (var other in new[] { "Employee ID", "First name", "Nickname", "Location", "Level", "Day start time", "Level start date", "Direct reports" })
        {
            Assert.DoesNotContain(other, labels);
        }
    }

    [Fact]
    public void Gives_every_field_but_the_full_name_in_the_details_order_when_asked_for_all_details()
    {
        GiveAnaEveryField();

        Assert.Equal(
            [
                "Alias", "Employee ID", "First name", "Nickname", "Title", "Location", "Level", "Working type", "Pronouns", "Career path",
                "Reports to", "Direct reports", "Day start time", "Level start date", "Team member since", "Exit date",
            ],
            Labels("team", "anap", true));
    }

    [Fact]
    public void Gives_no_team_field_for_a_contact_in_another_group_when_asked_for_all_details()
    {
        Assert.Equal(["Alias", "Title"], Labels("friends", "dan", true));
    }

    [Fact]
    public void Gives_the_alias_of_a_contact_with_no_other_detail_when_asked_for_all_details()
    {
        Assert.Equal(["Alias"], Labels("ex-team", "cris", true));
    }

    [Fact]
    public void Gives_the_users_own_contacts_direct_reports_when_asked_for_all_details()
    {
        var card = f.DetailsOf("me", "razvanp").CardFields(true);

        Assert.Equal(["Alias", "Title", "Direct reports"], card.Select(field => field.Label));
        Assert.Equal(["Ana Pop"], card.Single(field => field.Label == "Direct reports").Values.Select(value => value.Text));
    }

    [Fact]
    public void Gives_every_common_field_among_all_details()
    {
        Assert.Subset(Labels("team", "anap", true).ToHashSet(), Labels("team", "anap", false).ToHashSet());
    }
}
