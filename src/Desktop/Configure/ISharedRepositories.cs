using System.IO;

namespace Memoria.ToDo.Desktop.Configure;

/// <summary>The list of repositories the Memoria apps on this PC share; a desktop-only App component implements it.</summary>
public interface ISharedRepositories
{
    /// <summary>
    /// The repositories other Memoria apps on this PC use and this app isn't set up with, in the list's order.
    /// Reading never changes the list.
    /// </summary>
    /// <exception cref="InvalidDataException">The list's content is unusable.</exception>
    /// <exception cref="IOException">The list can't be read.</exception>
    IReadOnlyList<SharedRepository> ReadUnlinked();
}

/// <summary>A repository other Memoria apps use.</summary>
/// <param name="Address">The repository's remote address, as written in the list.</param>
/// <param name="Apps">The display names of the apps that use it, in the list's order.</param>
public sealed record SharedRepository(string Address, IReadOnlyList<string> Apps);
