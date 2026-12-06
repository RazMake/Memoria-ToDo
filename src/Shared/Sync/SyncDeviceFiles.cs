using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The names of Sync's device files and the one operation the desktop needs on them.</summary>
public static class SyncDeviceFiles
{
    /// <summary>The hosts the user trusted.</summary>
    public const string KnownHosts = "known-hosts.json";

    /// <summary>The name this device goes by in Sync.</summary>
    public const string DeviceName = "device-name.txt";

    /// <summary>
    /// Writes every host of both trust files into <paramref name="intoFile"/>. For a host and port both list, the target's
    /// entries win. <paramref name="fromFile"/> is unchanged. An unusable file throws and nothing is written.
    /// </summary>
    public static void JoinKnownHosts(IFileSystem files, string fromFile, string intoFile, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fromFile);
        ArgumentNullException.ThrowIfNull(intoFile);
        ArgumentNullException.ThrowIfNull(logger);

        var from = new KnownHostsFile(files, fromFile).Load();
        var target = new KnownHostsFile(files, intoFile);
        var into = target.Load();

        var taken = into.Select(h => (AddressParser.NormalizeHost(h.Host), h.Port)).ToHashSet();
        var added = from.Where(h => !taken.Contains((AddressParser.NormalizeHost(h.Host), h.Port))).ToList();
        target.Save(into.Concat(added));

        logger.Debug("Joined known hosts: {FromCount} from the source file, {IntoCount} from the target file, {AddedCount} of the source's kept",
            from.Count, into.Count, added.Count);
    }
}
