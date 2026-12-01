using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>The details of the contact a mention's address names, as a contact card shows them.</summary>
[Unit]
public sealed class ContactDetailsOfMentionTests
{
    private readonly ContactsFixture f = DetailsContacts.Typical();

    [Fact]
    public void Gives_the_details_of_the_contact_the_address_names()
    {
        var details = ContactDetails.OfMention(f.Contacts, ContactAddress.Of("bob"));

        Assert.Equal(("Bob Stan", "Team"), (details?.Heading, details?.GroupHeading));
    }

    [Fact]
    public void Gives_the_details_of_the_users_own_contact_under_the_own_groups_heading()
    {
        var details = ContactDetails.OfMention(f.Contacts, ContactAddress.Of("razvanp"));

        Assert.Equal(("Razvan Popov", "Me"), (details?.Heading, details?.GroupHeading));
    }

    [Fact]
    public void Gives_the_same_fields_as_the_details_of_that_contact()
    {
        var expected = f.DetailsOf("team", "ana");

        var details = ContactDetails.OfMention(f.Contacts, ContactAddress.Of("ana"))!;

        Assert.Equal(
            expected.Fields.Select(field => (field.Label, field.IsCommon, string.Join("|", field.Values.Select(value => value.Text)))),
            details.Fields.Select(field => (field.Label, field.IsCommon, string.Join("|", field.Values.Select(value => value.Text)))));
    }

    [Fact]
    public void Finds_the_contact_by_the_ID_ignoring_case()
    {
        Assert.Equal("Bob Stan", ContactDetails.OfMention(f.Contacts, ContactAddress.Of("BOB"))?.Heading);
    }

    [Fact]
    public void Gives_null_for_an_ID_no_contact_holds()
    {
        Assert.Null(ContactDetails.OfMention(f.Contacts, ContactAddress.Of("ghost")));
    }

    [Fact]
    public void Gives_null_for_an_alias()
    {
        Assert.Null(ContactDetails.OfMention(f.Contacts, ContactAddress.Of("anap")));
    }

    [Fact]
    public void Gives_null_for_an_ID_two_contacts_hold()
    {
        f.SeedGroup("ex-team", 2000, ContactFiles.Person("sam", "Sam Alpha"));
        f.SeedGroup("friends", 3000, ContactFiles.Person("sam", "Sam Beta"));
        f.Load();

        Assert.Null(ContactDetails.OfMention(f.Contacts, ContactAddress.Of("sam")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ana")]
    [InlineData("task:ana")]
    [InlineData("https://example.com/ana")]
    public void Gives_null_for_an_address_that_is_not_a_contact_address(string address)
    {
        Assert.Null(ContactDetails.OfMention(f.Contacts, address));
    }

    [Fact]
    public void Gives_null_without_a_clone()
    {
        var empty = new ContactsFixture();

        Assert.Null(ContactDetails.OfMention(empty.Contacts, ContactAddress.Of("ana")));
    }

    [Fact]
    public void Gives_null_for_a_contact_deleted_since()
    {
        f.Contacts.Delete("team", "bob");

        Assert.Null(ContactDetails.OfMention(f.Contacts, ContactAddress.Of("bob")));
    }

    [Fact]
    public void Rejects_a_null_argument()
    {
        Assert.Throws<ArgumentNullException>(() => ContactDetails.OfMention(null!, ContactAddress.Of("ana")));
        Assert.Throws<ArgumentNullException>(() => ContactDetails.OfMention(f.Contacts, null!));
    }
}
