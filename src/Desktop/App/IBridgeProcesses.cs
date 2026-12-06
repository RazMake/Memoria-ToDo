namespace Memoria.ToDo.Desktop.App;

/// <summary>Stops any running MCP bridge processes launched from the device folder, for uninstall.</summary>
internal interface IBridgeProcesses
{
    /// <summary>Ends every running bridge process started from <paramref name="deviceFolder"/>.</summary>
    void StopRunningFrom(string deviceFolder);

    /// <summary>Whether a process other than this one runs from the file at <paramref name="filePath"/>.</summary>
    bool IsRunning(string filePath);
}
