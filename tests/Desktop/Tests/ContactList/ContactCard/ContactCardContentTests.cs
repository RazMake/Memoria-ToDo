using System.Globalization;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.ContactList.Tests.ContactCard;

/// <summary>
/// What a contact card says for a mention's address: which fields show by default and while Ctrl is held, for each kind of contact,
/// how each value reads, the heading, and what the card keeps from the moment it opened. The card's content is
/// <see cref="ContactCardContent"/>, which <see cref="ContactList.ContactCard"/> shows; the details' fields are the same <see cref="ContactDetailField"/>s.
/// </summary>
[Unit]
public class ContactCardContentTests
{
    private static readonly string[] CommonOfAna = ["Alias", "Title", "Pronouns", "Career path", "Reports to"];

    private readonly ContactServices _services = ContactServices.Typical();

    private ContactCardContent? Card(string id, bool ctrl = false) => ContactCardContent.Of(_services.Contacts, ContactAddress.Of(id), ctrl);

    private ContactCardContent Open(string id, bool ctrl = false) => Card(id, ctrl) ?? throw new InvalidOperationException($"No card for {id}.");

    private static IReadOnlyList<string> Labels(ContactCardContent card) => [.. card.Fields.Select(field => field.Label)];

    private static ContactDetailField Field(ContactCardContent card, string label) => card.Fields.Single(field => field.Label == label);

    private void GiveAnaEveryField() =>
        _services.Contacts.Save("team", _services.Member("team", "ana") with
        {
            FirstName = "Ana", Nickname = "Annie", LevelId = "L5", WorkingType = "Remote",
            TeamMemberSince = new DateOnly(2023, 6, 1), ExitDate = new DateOnly(2026, 1, 31),
        });

    // The heading

    // The default fields

    // Every field while Ctrl is held

    // How a value reads

    // Which contact

    // Ctrl pressed and released while the card shows

    [Fact]
    public void Ctrl_held_at_open_shows_every_field_at_once()
    {
        var card = Open("ana", ctrl: true);

        Assert.Contains("Location", Labels(card));
        Assert.Contains("Direct reports", Labels(card));
    }

    [Fact]
    public void Pressing_Ctrl_switches_the_card_to_every_field()
    {
        var card = Open("ana");

        card.AllDetails = true;

        Assert.Contains("Location", Labels(card));
    }

    [Fact]
    public void Releasing_Ctrl_switches_the_card_back_to_the_common_fields()
    {
        var card = Open("ana", ctrl: true);

        card.AllDetails = false;

        Assert.Equal(CommonOfAna, Labels(card));
    }

    [Fact]
    public void Pressing_and_releasing_Ctrl_again_and_again_gives_the_same_fields_each_time()
    {
        var card = Open("ana");
        var common = Labels(card);
        card.AllDetails = true;
        var all = Labels(card);

        card.AllDetails = false;
        Assert.Equal(common, Labels(card));
        card.AllDetails = true;
        Assert.Equal(all, Labels(card));
    }

    [Fact]
    public void The_heading_stays_while_Ctrl_switches_the_fields()
    {
        var card = Open("ana");

        card.AllDetails = true;

        Assert.Equal(("Ana Pop", "Team"), (card.Heading, card.GroupHeading));
    }

    // The card keeps the contact as it was when it opened

    [Fact]
    public void A_change_to_the_contact_after_the_card_opened_doesnt_reach_the_card()
    {
        var card = Open("ana");

        _services.Contacts.Save("team", _services.Member("team", "ana") with { Title = "Architect", FullName = "Ana Popescu" });

        Assert.Equal("Engineer", Field(card, "Title").Values.Single().Text);
        Assert.Equal("Ana Pop", card.Heading);
    }

    [Fact]
    public void A_change_made_while_the_card_shows_doesnt_reach_the_fields_Ctrl_adds()
    {
        var card = Open("ana");

        _services.Contacts.Save("team", _services.Member("team", "ana") with { Location = "Iasi" });
        card.AllDetails = true;

        Assert.Equal("Cluj", Field(card, "Location").Values.Single().Text);
    }

    [Fact]
    public void A_deleted_manager_after_the_card_opened_still_shows_by_name_on_that_card()
    {
        var card = Open("bob");

        _services.Contacts.Delete("team", "ana");

        Assert.Equal("Ana Pop", Field(card, "Reports to").Values.Single().Text);
    }

    [Fact]
    public void The_next_card_shows_the_contact_as_it_is_then()
    {
        _ = Open("ana");

        _services.Contacts.Save("team", _services.Member("team", "ana") with { Title = "Architect" });

        Assert.Equal("Architect", Field(Open("ana"), "Title").Values.Single().Text);
    }

}
