using Memoria.ToDo.Desktop.McpBridge;
using Memoria.ToDo.Shared.Platform;
using Serilog;
using System.IO;

namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// Keeps the standalone MCP bridge copy in the device folder current for an installed app, and removes it on uninstall.
/// Windows lets a running program's file be renamed but not replaced or deleted, so a changed copy is renamed aside,
/// the new one is moved in, and each renamed copy is deleted at a later start, once no bridge runs from it. Nothing here throws.
/// </summary>
internal static class McpBridgeCopy
{
    private static readonly string NamePrefix = Path.GetFileNameWithoutExtension(BridgeExecutable.FileName) + ".";

    /// <summary>The bridge the connection lines name: the device folder's copy for an installed app, otherwise the one beside the app.</summary>
    public static string BridgePath(string appFolder, string deviceFolder, bool isInstalled)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(isInstalled ? deviceFolder : appFolder);
        return Path.Combine(isInstalled ? deviceFolder : appFolder, BridgeExecutable.FileName);
    }

    /// <summary>Makes the device folder's copy the same as the shipped bridge, then deletes the renamed copies no bridge runs from any more.</summary>
    public static void Sync(IFileSystem files, IBridgeProcesses processes, string shippedPath, string deviceFolder, ILogger logger)
    {
        var copy = Path.Combine(deviceFolder, BridgeExecutable.FileName);
        string? unrecoveredCopy = null;
        try
        {
            var shipped = files.ReadFile(shippedPath);
            if (!files.FileExists(copy) || !shipped.AsSpan().SequenceEqual(files.ReadFile(copy)))
            {
                Replace(files, shipped, deviceFolder, copy, logger, ref unrecoveredCopy);
                logger.Information("Copied the MCP bridge {Shipped} to {Copy}.", shippedPath, copy);
            }
        }
        catch (Exception failure)
        {
            if (files.FileExists(copy))
            {
                logger.Warning(failure, "Couldn't update the MCP bridge's copy {Copy}; the old copy stays.", copy);
            }
            else
            {
                logger.Error(failure, "Couldn't copy the MCP bridge {Shipped} to {Copy}; AI assistants can't connect.", shippedPath, copy);
            }
        }

        DeleteRenamedCopies(files, processes, deviceFolder, unrecoveredCopy, logger);
    }

    /// <summary>Ends the bridges running from the device folder, then deletes the copy and its renamed and staged copies. Other files stay.</summary>
    public static void Uninstall(IFileSystem files, IBridgeProcesses processes, string deviceFolder, ILogger logger)
    {
        try
        {
            processes.StopRunningFrom(deviceFolder);
        }
        catch (Exception failure)
        {
            logger.Warning(failure, "Couldn't end every MCP bridge running from {DeviceFolder}.", deviceFolder);
        }

        foreach (var path in Listed(files, deviceFolder, logger))
        {
            var name = Path.GetFileName(path);
            if (name.Equals(BridgeExecutable.FileName, StringComparison.OrdinalIgnoreCase) || IsStaged(name, ".old.exe") || IsStaged(name, ".new.exe"))
            {
                try
                {
                    files.DeleteFile(path);
                    logger.Information("Deleted the MCP bridge file {Path}.", path);
                }
                catch (Exception failure)
                {
                    logger.Warning(failure, "Couldn't delete the MCP bridge file {Path}.", path);
                }
            }
        }
    }

    /// <summary>Moves the new bridge in without overwriting a copy that may be running: the old copy is renamed aside first, and put back when the new one can't be moved in.</summary>
    private static void Replace(IFileSystem files, byte[] shipped, string deviceFolder, string copy, ILogger logger, ref string? unrecoveredCopy)
    {
        var id = Guid.NewGuid().ToString("N")[..8];
        var staged = Path.Combine(deviceFolder, $"{NamePrefix}{id}.new.exe");
        var aside = Path.Combine(deviceFolder, $"{NamePrefix}{id}.old.exe");
        var renamed = false;
        try
        {
            files.WriteFile(staged, shipped);
            if (files.FileExists(copy))
            {
                files.MoveFile(copy, aside);
                renamed = true;
            }

            files.MoveFile(staged, copy);
        }
        catch
        {
            if (renamed)
            {
                try
                {
                    files.MoveFile(aside, copy);
                }
                catch (Exception restoreFailure)
                {
                    // The renamed copy is now the last working bridge, so the cleanup must not delete it.
                    unrecoveredCopy = aside;
                    logger.Error(restoreFailure, "Couldn't put the MCP bridge's old copy back to {Copy}; it stays as {Aside}.", copy, aside);
                }
            }

            BestEffort(() => files.DeleteFile(staged));
            throw;
        }
    }

    private static void DeleteRenamedCopies(IFileSystem files, IBridgeProcesses processes, string deviceFolder, string? keptCopy, ILogger logger)
    {
        foreach (var path in Listed(files, deviceFolder, logger))
        {
            if (!IsStaged(Path.GetFileName(path), ".old.exe") || path == keptCopy)
            {
                continue;
            }

            try
            {
                files.DeleteFile(path);
                logger.Information("Deleted the renamed MCP bridge copy {Path}.", path);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                if (processes.IsRunning(path))
                {
                    // A bridge still runs from it; a later start deletes it.
                    logger.Debug(failure, "The renamed MCP bridge copy {Path} is still in use.", path);
                }
                else
                {
                    logger.Warning(failure, "Couldn't delete the renamed MCP bridge copy {Path}, though no bridge runs from it.", path);
                }
            }
            catch (Exception failure)
            {
                logger.Warning(failure, "Couldn't delete the renamed MCP bridge copy {Path}.", path);
            }
        }
    }

    private static IReadOnlyList<string> Listed(IFileSystem files, string deviceFolder, ILogger logger)
    {
        try
        {
            return files.ListFiles(deviceFolder);
        }
        catch (Exception failure)
        {
            logger.Warning(failure, "Couldn't list the MCP bridge's files in {DeviceFolder}.", deviceFolder);
            return [];
        }
    }

    /// <summary>Whether <paramref name="fileName"/> is a renamed copy of the bridge, which a running bridge may still hold.</summary>
    public static bool IsRenamedCopy(string fileName) => IsStaged(fileName, ".old.exe");

    private static bool IsStaged(string fileName, string suffix) =>
        fileName.StartsWith(NamePrefix, StringComparison.OrdinalIgnoreCase) && fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase);

    private static void BestEffort(Action step)
    {
        try
        {
            step();
        }
        catch (Exception)
        {
            // The failure that made this cleanup necessary is the one reported.
        }
    }
}
