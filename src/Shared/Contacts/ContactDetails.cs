using System.Globalization;

namespace Memoria.ToDo.Shared.Contacts;

/// <summary>One value of a detail field. <see cref="Contact"/> is the contact a "Reports to" or "Direct reports" value names, so a screen can select it; null for every other value.</summary>
public sealed record ContactDetailValue(string Text, Contact? Contact);

/// <summary>One field of a contact's details: its label, whether a card shows it by default, and its values (one, except "Direct reports").</summary>
public sealed record ContactDetailField(string Label, bool IsCommon, IReadOnlyList<ContactDetailValue> Values);

/// <summary>
/// What both apps show for a contact: its full name, its group's heading, and the fields it has, in the field table's order with
/// Direct reports after Reports to, team fields only for a contact in a team group. Pure: it reads only what it's given and logs nothing.
/// </summary>
public sealed record ContactDetails(string Heading, string GroupHeading, IReadOnlyList<ContactDetailField> Fields)
{
    private const string DirectReportsLabel = "Direct reports";

    private static readonly string FullNameLabel = ContactFields.Named("fullName")!.Label;

    /// <summary>The details of the contact in the group.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static ContactDetails Of(IContacts contacts, ContactGroup group, Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(contact);
        List<ContactDetailField> fields = [];
        foreach (var field in ContactFields.All)
        {
            if (field.IsTeamField && !group.IsTeam)
            {
                continue;
            }

            if (field.TextOf(contact) is { Length: > 0 } stored)
            {
                fields.Add(new ContactDetailField(field.Label, field.IsCommon, [ValueOf(contacts, field, stored, contact)]));
            }

            // Direct reports follow Reports to, though a contact may have them without a manager of its own.
            if (field.Name == "reportsTo" && contacts.DirectReportsOf(contact) is { Count: > 0 } reports)
            {
                fields.Add(new ContactDetailField(DirectReportsLabel, false, [.. reports.Select(report => new ContactDetailValue(report.FullName, ContactIn(contacts, report)))]));
            }
        }

        return new ContactDetails(contact.FullName, group.Heading, fields);
    }

    /// <summary>The details of the contact the mention's address names, in the group that holds it, or null when <see cref="IContacts.ContactOf"/> finds nobody or no group holds it.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static ContactDetails? OfMention(IContacts contacts, string address)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(address);
        return contacts.ContactOf(address) is { } contact && contacts.Groups.FirstOrDefault(group => group.Members.Contains(contact)) is { } owner
            ? Of(contacts, owner, contact)
            : null;
    }

    /// <summary>The fields a contact card shows, in the details' order: the common ones, or with allDetails every field but the full name, which the heading shows.</summary>
    public IReadOnlyList<ContactDetailField> CardFields(bool allDetails) =>
        [.. Fields.Where(field => allDetails ? field.Label != FullNameLabel : field.IsCommon)];

    private static ContactDetailValue ValueOf(IContacts contacts, ContactField field, string stored, Contact contact) => field.Kind switch
    {
        ContactFieldKind.Key => new ContactDetailValue(KeyText(contacts, field.Name, stored), null),
        ContactFieldKind.Date => new ContactDetailValue(
            DateOnly.Parse(stored, CultureInfo.InvariantCulture).ToString("d", CultureInfo.CurrentCulture), null),
        _ when field.Name == "reportsTo" => contacts.ManagerOf(contact) is { } manager
            ? new ContactDetailValue(manager.FullName, ContactIn(contacts, manager))
            : new ContactDetailValue(stored, null),
        _ => new ContactDetailValue(stored, null),
    };

    private static string KeyText(IContacts contacts, string keyField, string key) =>
        contacts.DataTypes.FirstOrDefault(type => type.KeyField == keyField)?.Entries
            .FirstOrDefault(entry => string.Equals(entry.Id, key, StringComparison.OrdinalIgnoreCase))?.Shown ?? key;

    // The contact only when a group holds it, so a screen can always find where it is.
    private static Contact? ContactIn(IContacts contacts, Contact contact) =>
        contacts.Groups.Any(group => group.Members.Contains(contact)) ? contact : null;
}
