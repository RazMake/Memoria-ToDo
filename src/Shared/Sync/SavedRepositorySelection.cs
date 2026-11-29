using System.Text;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The selected clone's folder, kept as one full path in a text file on this device.</summary>
public static class SavedRepositorySelection
{
    /// <summary>
    /// Load makes the stores read the saved folder through <paramref name="useRepositoryFolder"/>, or
    /// <paramref name="defaultFolder"/> when the file is missing; only a missing file counts as none saved, and an empty
    /// file selects no folder. Select saves the folder first, and restores the file when the stores can't read the folder.
    /// Throws <see cref="ArgumentNullException"/> when an argument other than <paramref name="defaultFolder"/> is null, and
    /// <see cref="ArgumentException"/> when <paramref name="settingFile"/> or <paramref name="defaultFolder"/> isn't a full path.
    /// </summary>
    public static IRepositorySelection Create(
        IFileSystem files, Action<string?> useRepositoryFolder, string settingFile, string? defaultFolder, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(useRepositoryFolder);
        ArgumentNullException.ThrowIfNull(settingFile);
        ArgumentNullException.ThrowIfNull(logger);
        if (!Path.IsPathFullyQualified(settingFile))
        {
            throw new ArgumentException("The setting file must be a full path.", nameof(settingFile));
        }

        if (defaultFolder is not null && !Path.IsPathFullyQualified(defaultFolder))
        {
            throw new ArgumentException("The default folder must be a full path.", nameof(defaultFolder));
        }

        return new Selection(files, useRepositoryFolder, settingFile, defaultFolder, logger);
    }

    private sealed class Selection(
        IFileSystem files, Action<string?> useRepositoryFolder, string settingFile, string? defaultFolder, ILogger logger)
        : IRepositorySelection
    {
        public void Load()
        {
            if (ReadSetting() is not { } bytes)
            {
                logger.Debug("No repository folder is saved; using {Folder}", defaultFolder);
                useRepositoryFolder(defaultFolder);
                return;
            }

            var saved = Encoding.UTF8.GetString(bytes).Trim();
            if (saved.Length > 0 && !Path.IsPathFullyQualified(saved))
            {
                throw new InvalidDataException($"The saved repository folder '{saved}' is not a full path.");
            }

            useRepositoryFolder(saved.Length == 0 ? null : saved);
        }

        public void Select(string folder)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(folder);
            // Read first: a setting that can't be read is never overwritten.
            var previous = ReadSetting();
            files.WriteFile(settingFile, Encoding.UTF8.GetBytes(folder));
            try
            {
                useRepositoryFolder(folder);
            }
            catch (Exception adoption)
            {
                Restore(previous, adoption);
                throw;
            }

            logger.Information("The repository folder {Folder} was selected", folder);
        }

        // Puts the setting back exactly as it was; a failed restore reports both failures.
        private void Restore(byte[]? previous, Exception adoption)
        {
            try
            {
                if (previous is null)
                {
                    files.DeleteFile(settingFile);
                }
                else
                {
                    files.WriteFile(settingFile, previous);
                }
            }
            catch (Exception restore)
            {
                throw new AggregateException(adoption, restore);
            }
        }

        // The strict read: only a missing file means no saved selection.
        private byte[]? ReadSetting()
        {
            try
            {
                return files.ReadFile(settingFile);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
        }
    }
}
