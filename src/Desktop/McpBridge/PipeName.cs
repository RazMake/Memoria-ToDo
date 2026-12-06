using System.Diagnostics;
using System.Security.Principal;

namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>The name of the MCP server's pipe, shared by the desktop app and its bridge, so two sign-ins never share a pipe.</summary>
public static class PipeName
{
    /// <summary>The app's name, the user's security ID, and the Windows session's number, joined.</summary>
    public static string For(string appName, string userSid, int sessionId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appName);
        ArgumentException.ThrowIfNullOrWhiteSpace(userSid);
        return $"{appName}.Mcp.{userSid}.{sessionId}";
    }

    /// <summary>The pipe name for the signed-in user's current session.</summary>
    public static string ForCurrentUser()
    {
        using var process = Process.GetCurrentProcess();
        return For(BridgeAppName.Value, WindowsIdentity.GetCurrent().User!.Value, process.SessionId);
    }
}
