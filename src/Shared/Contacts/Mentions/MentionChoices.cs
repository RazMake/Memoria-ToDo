using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Contacts;

/// <summary>The "@" list's choices for one field. Not thread-safe; used on the UI thread.</summary>
public sealed class MentionChoices
{
    /// <summary>The most contacts the list shows.</summary>
    public const int MostShown = 7;

    private readonly IContacts _contacts;
    private readonly ILogger _logger;
    private int _template;
    private string? _usedTemplate;

    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    public MentionChoices(IContacts contacts, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(logger);
        _contacts = contacts;
        _logger = logger;
    }

    /// <summary>Starts an opening on the first template, the one used last.</summary>
    public void Open() => _template = 0;

    /// <summary>Up to <see cref="MostShown"/> contacts Contacts' search finds for the query, in its order.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="query"/> is null.</exception>
    public IReadOnlyList<Contact> Find(string query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return [.. _contacts.Search(query).Take(MostShown)];
    }

    /// <summary>Whether there are two or more templates.</summary>
    public bool CanChangeTemplate => _contacts.MentionTemplates.Count > 1;

    /// <summary>Moves to the next template, back to the first after the last.</summary>
    public void NextTemplate() => _template++;

    /// <summary>The contact in the current template, as the header shows it.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="contact"/> is null.</exception>
    public string HeaderOf(Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        return _contacts.TextOf(contact, CurrentTemplate);
    }

    /// <summary>The mention to insert for the contact, in the current template.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="contact"/> is null.</exception>
    public string MentionOf(Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);
        _usedTemplate = CurrentTemplate;
        return _contacts.MentionOf(contact, _usedTemplate);
    }

    /// <summary>
    /// Moves the template of the last <see cref="MentionOf"/> first, so a failed move leaves the mention in. The words to show
    /// when the move fails, or null when it worked, or when no mention was made yet, which writes nothing.
    /// </summary>
    public string? MoveUsedTemplateFirst()
    {
        if (_usedTemplate is not { } template)
        {
            return null;
        }

        string? shown = null;
        StoreFailures.Run(
            () =>
            {
                _contacts.MoveTemplateFirst(template);
                _logger.Debug("Asked Contacts to move the mention template {Template} first", template);
            },
            failure => failure is NoRepositoryFolderException or InvalidDataException or IOException or UnauthorizedAccessException
                ? "The mention format wasn't moved first: " + failure.Message
                : null,
            message => shown = message,
            _logger);
        return shown;
    }

    // Read each time: Contacts may reload between calls.
    private string CurrentTemplate
    {
        get
        {
            var templates = _contacts.MentionTemplates;
            return templates[_template % templates.Count];
        }
    }
}
