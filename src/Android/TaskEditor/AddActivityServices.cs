using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>What Add's activity needs to build its editor. Create sets it and the activity reads it.</summary>
internal static class AddActivityServices
{
    public static ScreenServices<AddDependencies> Current { get; } = new();
}

/// <summary>The parts one <see cref="AddEditor"/> is made of.</summary>
internal sealed record AddDependencies(ITasks Tasks, IContacts Contacts, ITagColors TagColors, TimeProvider Time, ILogger Logger)
{
    public AddEditor NewEditor() => new(Tasks, Contacts, TagColors, Time, Logger);
}
