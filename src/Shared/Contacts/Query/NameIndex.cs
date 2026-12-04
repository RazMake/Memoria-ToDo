namespace Memoria.ToDo.Shared.Contacts;

/// <summary>Which contacts hold each alias, compared ignoring case.</summary>
internal sealed class NameIndex
{
    private readonly Dictionary<string, List<Contact>> holders = new(StringComparer.OrdinalIgnoreCase);

    public NameIndex(IEnumerable<Contact> contacts)
    {
        foreach (var contact in contacts)
        {
            if (!holders.TryGetValue(contact.Alias, out var list))
                holders[contact.Alias] = list = [];
            list.Add(contact);
        }
    }

    /// <summary>The one contact holding the name; null when none or several do.</summary>
    public Contact? Find(string name) =>
        holders.TryGetValue(name, out var list) && list.Count == 1 ? list[0] : null;

    /// <summary>Whether a contact other than this one (the same object) holds the name.</summary>
    public bool IsHeldByAnother(string name, Contact? contact) =>
        holders.TryGetValue(name, out var list) && list.Any(holder => !ReferenceEquals(holder, contact));

    /// <summary>The names two or more contacts hold, in alphabetical order.</summary>
    public IReadOnlyList<string> Shared() =>
        [.. holders.Where(pair => pair.Value.Count > 1).Select(pair => pair.Key).Order(StringComparer.OrdinalIgnoreCase)];
}
