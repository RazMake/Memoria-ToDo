using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Desktop.TaskList;

/// <summary>
/// The words searched for, and the tasks they leave. It says when they change, or when contacts change, since a word
/// that starts with "@" may then name another contact. Such a word, when the rest of it finds one contact, leaves the tasks
/// whose title or description mention that contact; every other word is Tasks' search. Every word must match.
/// </summary>
internal sealed class ListFilter : IDisposable
{
    private readonly IContacts _contacts;
    private string _searchText = "";

    public ListFilter(IContacts contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        _contacts = contacts;
        contacts.Changed += OnContactsChanged;
    }

    /// <summary>Raised when the search text changes, or when contacts change, on the thread that made the change.</summary>
    public event EventHandler? Changed;

    /// <summary>The words searched for. Setting a different text raises <see cref="Changed"/>.</summary>
    public string SearchText
    {
        get => _searchText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (_searchText != value)
            {
                _searchText = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public void ClearSearch() => SearchText = "";

    /// <summary>Stops following contacts.</summary>
    public void Dispose() => _contacts.Changed -= OnContactsChanged;

    /// <summary>The tasks that match the search.</summary>
    public IReadOnlyList<TaskItem> Matching(ITasks tasks)
    {
        var search = ContactSearch.Of(_contacts, _searchText);
        var found = tasks.Search(search.Words);
        return search.NamesContacts ? [.. found.Where(task => search.MentionsAll(task.Title, task.Description))] : found;
    }

    private void OnContactsChanged(object? sender, EventArgs e) => Changed?.Invoke(this, EventArgs.Empty);
}
