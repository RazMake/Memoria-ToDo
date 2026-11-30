using System.Reflection;
using System.Runtime.ExceptionServices;
using Memoria.ToDo.Shared.Contacts;
using IContacts = Memoria.ToDo.Shared.Contacts.IContacts;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

/// <summary>
/// A <see cref="IContacts"/> that counts the handlers on its Changed event, so a test can see that a screen let go of Contacts.
/// Every member goes to the real Contacts it wraps, handlers included. Shared test setup.
/// </summary>
public class ContactsWithSubscriberCount : DispatchProxy
{
    private IContacts _inner = null!;

    /// <summary>How many handlers are on Changed now.</summary>
    public int ChangedHandlers { get; private set; }

    public static (IContacts Contacts, ContactsWithSubscriberCount Counting) Over(IContacts inner)
    {
        var contacts = Create<IContacts, ContactsWithSubscriberCount>();
        var counting = (ContactsWithSubscriberCount)(object)contacts;
        counting._inner = inner;
        return (contacts, counting);
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        ArgumentNullException.ThrowIfNull(targetMethod);
        if (targetMethod.Name == "add_" + nameof(IContacts.Changed))
        {
            ChangedHandlers++;
        }
        else if (targetMethod.Name == "remove_" + nameof(IContacts.Changed))
        {
            ChangedHandlers--;
        }

        try
        {
            return targetMethod.Invoke(_inner, args);
        }
        catch (TargetInvocationException failure)
        {
            ExceptionDispatchInfo.Capture(failure.InnerException!).Throw();
            throw;
        }
    }
}
