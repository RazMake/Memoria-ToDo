namespace Memoria.ToDo.Desktop.App;

/// <summary>The command-line argument that tells a start at sign-in from a start by hand.</summary>
internal static class StartArguments
{
    /// <summary>The argument the <c>Run</c> key's entry adds.</summary>
    public const string AtSignIn = "--at-sign-in";

    /// <summary>The legacy argument older assistant configs passed to the app's executable.</summary>
    public const string LegacyMcpBridge = "--mcp";

    public static bool IsStartAtSignIn(string[] args) => Contains(args, AtSignIn);

    public static bool IsMcpBridge(string[] args) => Contains(args, LegacyMcpBridge);

    private static bool Contains(string[] args, string argument)
    {
        ArgumentNullException.ThrowIfNull(args);
        return Array.Exists(args, candidate => candidate == argument);
    }
}
