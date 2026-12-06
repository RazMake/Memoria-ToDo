using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>How an old contact file joins a new one at its new path: Contacts' merge with no common version, the old file as local and the new as remote.</summary>
internal static class LegacyContactFold
{
    /// <summary>
    /// Folds the old file into the new one, keeping every contact; the new file wins a field both hold.
    /// When a file can't be read, returns false, leaves both as they are, and reports the old path in <paramref name="skipped"/>.
    /// </summary>
    public static bool TryFold(IContactFileRules contacts, LegacyMove move, byte[] oldFile, byte[] newFile, ILogger logger, IDictionary<string, ISkippedRepositoryFile> skipped, out byte[] folded)
    {
        try
        {
            folded = contacts.Merge(move.NewPath, null, oldFile, newFile) ?? newFile;
        }
        catch (InvalidDataException ex)
        {
            skipped[move.OldPath] = SkippedFile.Of(move.OldPath, ex);
            folded = newFile;
            return false;
        }

        logger.Information("Folded {OldPath} into {NewPath}", move.OldPath, move.NewPath);
        logger.Debug("Where {OldPath} and {NewPath} both hold a field, the new file's value was kept", move.OldPath, move.NewPath);
        return true;
    }
}
