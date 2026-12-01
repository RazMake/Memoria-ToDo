namespace Memoria.ToDo.Android.Configure;

/// <summary>The repository line and its button in Sync settings.</summary>
internal static class RepositorySummary
{
    /// <summary>The address, or "No repository setup yet" when there is none.</summary>
    public static string Line(string? address) => string.IsNullOrEmpty(address) ? "No repository setup yet" : address;

    /// <summary>"Set up" while there is no address, "Change" once there is one.</summary>
    public static string ButtonLabel(string? address) => string.IsNullOrEmpty(address) ? "Set up" : "Change";
}
