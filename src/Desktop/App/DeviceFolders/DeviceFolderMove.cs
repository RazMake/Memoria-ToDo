using System.IO;
using System.Text;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// The start-up move of this device's identity files (key, trusted hosts, device name) from the app's own folder to the
/// folder both apps share. An old file is deleted only after the shared one is written. See docs/architecture/desktop/README.md.
/// </summary>
internal static class DeviceFolderMove
{
    private sealed record Both(string OldPath, string SharedPath, byte[] OldBytes, byte[] SharedBytes);

    private delegate void WhenTheyDiffer(IFileSystem files, string oldFolder, Both both, ILogger logger);

    // What to do with each file when both folders have it and the bytes differ.
    private static readonly (string Name, WhenTheyDiffer WhenTheyDiffer)[] Identity =
    [
        (WindowsDeviceKeyStore.FileName, KeepSharedKey),
        (SyncDeviceFiles.KnownHosts, JoinKnownHosts),
        (SyncDeviceFiles.DeviceName, KeepSharedName),
    ];

    /// <summary>
    /// Moves each identity file. A file that can't be read, or a trust file Sync rejects, stays as it is with a Warning.
    /// A failed move or write throws and the old file stays; a failed delete after a write only logs a Warning.
    /// </summary>
    public static void Run(IFileSystem files, string oldFolder, string sharedFolder, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrWhiteSpace(oldFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(sharedFolder);
        ArgumentNullException.ThrowIfNull(logger);

        foreach (var (name, whenTheyDiffer) in Identity)
        {
            MoveOne(files, oldFolder, sharedFolder, name, whenTheyDiffer, logger);
        }
    }

    private static void MoveOne(IFileSystem files, string oldFolder, string sharedFolder, string name, WhenTheyDiffer whenTheyDiffer, ILogger logger)
    {
        var oldPath = Path.Combine(oldFolder, name);
        var sharedPath = Path.Combine(sharedFolder, name);
        if (!files.FileExists(oldPath))
        {
            logger.Debug("Nothing to move for {File}: {OldPath} doesn't exist", name, oldPath);
            return;
        }

        if (!files.FileExists(sharedPath))
        {
            files.MoveFile(oldPath, sharedPath);
            logger.Information("Moved {File} from {OldPath} to {SharedPath}", name, oldPath, sharedPath);
            return;
        }

        if (!TryRead(files, oldPath, logger, out var oldBytes) || !TryRead(files, sharedPath, logger, out var sharedBytes))
        {
            return;
        }

        var both = new Both(oldPath, sharedPath, oldBytes, sharedBytes);
        if (oldBytes.AsSpan().SequenceEqual(sharedBytes))
        {
            DeleteOld(files, both, logger);
            return;
        }

        try
        {
            whenTheyDiffer(files, oldFolder, both, logger);
        }
        catch (InvalidDataException error)
        {
            logger.Warning(error, "Left {OldPath} and {SharedPath} unchanged because {File} can't be used", oldPath, sharedPath, name);
        }
    }

    private static void KeepSharedKey(IFileSystem files, string oldFolder, Both both, ILogger logger)
    {
        var unused = FirstFreeUnusedName(files, oldFolder);
        files.MoveFile(both.OldPath, unused);
        logger.Warning(
            "This device has two different keys, {OldPath} and {SharedPath}. Keeping the shared one; the old one is now {UnusedPath}",
            both.OldPath, both.SharedPath, unused);
    }

    private static void JoinKnownHosts(IFileSystem files, string oldFolder, Both both, ILogger logger)
    {
        SyncDeviceFiles.JoinKnownHosts(files, both.OldPath, both.SharedPath, logger);
        logger.Information("Joined the known hosts of {OldPath} into {SharedPath}", both.OldPath, both.SharedPath);
        DeleteOld(files, both, logger);
    }

    private static void KeepSharedName(IFileSystem files, string oldFolder, Both both, ILogger logger)
    {
        logger.Warning(
            "This device has two different names. Keeping {SharedName} from {SharedPath} and dropping {OldName} from {OldPath}",
            Encoding.UTF8.GetString(both.SharedBytes), both.SharedPath, Encoding.UTF8.GetString(both.OldBytes), both.OldPath);
        DeleteOld(files, both, logger);
    }

    private static string FirstFreeUnusedName(IFileSystem files, string oldFolder)
    {
        var stem = Path.GetFileNameWithoutExtension(WindowsDeviceKeyStore.FileName);
        var extension = Path.GetExtension(WindowsDeviceKeyStore.FileName);
        var path = Path.Combine(oldFolder, $"{stem}.unused{extension}");
        for (var number = 2; files.FileExists(path); number++)
        {
            path = Path.Combine(oldFolder, $"{stem}.unused-{number}{extension}");
        }

        return path;
    }

    private static void DeleteOld(IFileSystem files, Both both, ILogger logger)
    {
        try
        {
            files.DeleteFile(both.OldPath);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Warning(error, "Couldn't delete {OldPath}; the next start tries again", both.OldPath);
            return;
        }

        logger.Information("Deleted {OldPath}; {SharedPath} has its content", both.OldPath, both.SharedPath);
    }

    private static bool TryRead(IFileSystem files, string path, ILogger logger, out byte[] bytes)
    {
        try
        {
            bytes = files.ReadFile(path);
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.Warning(error, "Left {Path} unchanged because it can't be read", path);
            bytes = [];
            return false;
        }
    }
}
