namespace Memoria.ToDo.Shared.Contacts;

/// <summary>A row of the "@" list: the contact's full name, and its alias, or its ID when it has none, so every row names something the user can type.</summary>
public sealed record MentionRow(string FullName, string Alias)
{
    /// <summary>The row as plain text: "Full Name (alias)".</summary>
    public string Text => $"{FullName} ({Alias})";

    /// <exception cref="ArgumentNullException"><paramref name="contact"/> is null.</exception>
    public static MentionRow Of(Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return new(contact.FullName, contact.Alias is { Length: > 0 } alias ? alias : contact.Id);
    }
}
