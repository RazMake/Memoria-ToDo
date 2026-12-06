using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// Which repository files Sync manages: those Tasks' rules classify, those Contacts' rules hold, and the old paths Contacts
/// maps to a current one, so a commit records their deletion.
/// </summary>
internal sealed class ManagedFiles(IRepositoryFileRules rules, IContactFileRules contacts)
{
    public bool IsManaged(string path) =>
        rules.Classify(path) != RepositoryFileKind.Unmanaged || contacts.Holds(path) || contacts.CurrentPathOf(path) is not null;
}
