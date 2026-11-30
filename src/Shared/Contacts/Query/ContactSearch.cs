using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Shared.Contacts;

/// <summary>
/// A search box's text, split into the words Tasks' search matches and the contacts its "@" words name. A word that starts
/// with "@" names a contact when the rest of it finds one through <see cref="IContacts.Find"/>; every other word is a plain word.
/// </summary>
public sealed class ContactSearch
{
    private readonly IReadOnlyList<string> _contactIds;

    private ContactSearch(string words, IReadOnlyList<string> contactIds)
    {
        Words = words;
        _contactIds = contactIds;
    }

    /// <summary>The plain words, joined by single spaces, for Tasks' search; empty when there are none.</summary>
    public string Words { get; }

    /// <summary>Whether the search names any contact.</summary>
    public bool NamesContacts => _contactIds.Count > 0;

    /// <summary>Splits the search at white space.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static ContactSearch Of(IContacts contacts, string search)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(search);
        var plain = new List<string>();
        var contactIds = new List<string>();
        foreach (var word in search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (word.Length > 1 && word[0] == '@' && contacts.Find(word[1..]) is { } contact)
            {
                contactIds.Add(contact.Id);
            }
            else
            {
                plain.Add(word);
            }
        }

        return new ContactSearch(string.Join(' ', plain), contactIds);
    }

    /// <summary>
    /// Whether the title's and the description's Markdown between them mention every named contact, by the ID in each mention's
    /// address, ignoring case. True when the search names none.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public bool MentionsAll(string title, string description)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(description);
        if (!NamesContacts)
        {
            return true;
        }

        var mentioned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var mention in Mentions.In(title, title: true).Concat(Mentions.In(description, title: false)))
        {
            mentioned.Add(ContactAddress.IdOf(mention.Address)!);
        }

        return _contactIds.All(mentioned.Contains);
    }

    /// <summary>The search word for the contact: "@" and its alias, or its ID when it has none.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="contact"/> is null.</exception>
    public static string WordFor(Contact contact) => "@" + MentionRow.Of(contact).Alias;
}
