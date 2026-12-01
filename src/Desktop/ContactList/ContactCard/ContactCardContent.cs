using Memoria.ToDo.Shared.Contacts;

namespace Memoria.ToDo.Desktop.ContactList;

/// <summary>
/// What a contact card says: the contact's name and group, and the fields to show. Taken once, when the card opens, from
/// the details the Contact list shows; the fields are those details' fields, so a value reads as it does there. Ctrl switches
/// <see cref="AllDetails"/> from the common fields to every field, without reading the contact again.
/// </summary>
internal sealed class ContactCardContent
{
    private readonly IReadOnlyList<ContactDetailField> _every;
    private readonly IReadOnlyList<ContactDetailField> _common;

    private ContactCardContent(ContactDetails details, bool allDetails)
    {
        Heading = details.Heading;
        GroupHeading = details.GroupHeading;
        _every = details.CardFields(allDetails: true);
        _common = details.CardFields(allDetails: false);
        AllDetails = allDetails;
    }

    /// <summary>The contact's full name.</summary>
    public string Heading { get; }

    /// <summary>The heading of the contact's group.</summary>
    public string GroupHeading { get; }

    /// <summary>The fields to show now, in the details' order.</summary>
    public IReadOnlyList<ContactDetailField> Fields => AllDetails ? _every : _common;

    /// <summary>Whether every field shows, as while Ctrl is held. The fields come from the contact as it was when the card opened.</summary>
    public bool AllDetails { get; set; }

    /// <summary>The content for the contact the address names, or null when Contacts has no details for it.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static ContactCardContent? Of(IContacts contacts, string address, bool allDetails) =>
        ContactDetails.OfMention(contacts, address) is { } details ? new ContactCardContent(details, allDetails) : null;
}
