using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Shared.Contacts;

/// <summary>A mention's text as the apps show it: Contacts' live text, or the stored text when Contacts has none.</summary>
public static class LiveMentions
{
    /// <summary>Contacts' live text for the mention, or its stored text when Contacts has none.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static string TextOf(IContacts contacts, Mention mention)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(mention);
        return contacts.TextOf(mention.Address, mention.Template) ?? mention.StoredText;
    }

    /// <summary>The Markdown with each mention's text swapped for <see cref="TextOf"/>'s, through Rendering's <see cref="Mentions.WithTexts"/>.</summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public static string Of(IContacts contacts, string markdown, bool title)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        return Mentions.WithTexts(markdown, title, mention => contacts.TextOf(mention.Address, mention.Template));
    }
}
