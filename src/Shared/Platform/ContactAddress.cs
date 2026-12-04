namespace Memoria.ToDo.Shared.Platform;

/// <summary>The one format of the link address that names a contact: <c>contact:</c> and the alias.</summary>
public static class ContactAddress
{
    private const string Prefix = "contact:";

    /// <summary><c>contact:</c> followed by the alias.</summary>
    /// <exception cref="ArgumentException"><paramref name="alias"/> is empty.</exception>
    public static string Of(string alias)
    {
        ArgumentException.ThrowIfNullOrEmpty(alias);
        return Prefix + alias;
    }

    /// <summary>The alias in a contact address, or null when the address isn't one.</summary>
    public static string? AliasOf(string address)
    {
        ArgumentNullException.ThrowIfNull(address);
        return address.Length > Prefix.Length && address.StartsWith(Prefix, StringComparison.Ordinal)
            ? address[Prefix.Length..]
            : null;
    }
}
