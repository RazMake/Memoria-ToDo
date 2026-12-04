namespace Memoria.ToDo.Shared.Contacts;

/// <summary>The rules every contact follows, whether it's read from a file or saved.</summary>
internal static class ContactRules
{
    /// <summary>The first rule the contact breaks, or null when it follows them all.</summary>
    public static string? Problem(Contact contact)
    {
        if (string.IsNullOrEmpty(contact.Alias))
            return "A contact needs an 'alias'.";
        if (string.IsNullOrEmpty(contact.FullName))
            return "A contact needs a 'fullName'.";
        foreach (var field in ContactFields.All)
            if (field.TextOf(contact) is { } value && value.AsSpan().ContainsAny('\r', '\n'))
                return $"'{field.Name}' must be one line.";
        if (!IsName(contact.Alias))
            return $"The alias '{contact.Alias}' may hold only letters, digits, '-', '_', and '.'.";
        return null;
    }

    private static bool IsName(string text) => text.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.');
}
