using System.Globalization;
using System.Text;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>The time of the last update check, kept in a file so a new process doesn't check again within the day.</summary>
internal sealed class LastCheckFile(IFileSystem files, string path, Serilog.ILogger logger)
{
    /// <summary>The last check's time, or null when there was none, or when the file can't be read or holds no time, which logs a Warning.</summary>
    public DateTimeOffset? Read()
    {
        try
        {
            if (!files.FileExists(path)) return null;
            var text = Encoding.UTF8.GetString(files.ReadFile(path));
            if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)) return time;
            logger.Warning("The update check's time file {Path} holds no time, so the check runs now", path);
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            logger.Warning(failure, "The update check's time file {Path} can't be read, so the check runs now", path);
        }

        return null;
    }

    /// <summary>Keeps <paramref name="time"/>. A failure logs a Warning, and the next screen start checks again.</summary>
    public void Write(DateTimeOffset time)
    {
        try
        {
            files.WriteFile(path, Encoding.UTF8.GetBytes(time.ToString("O", CultureInfo.InvariantCulture)));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
        {
            logger.Warning(failure, "The time of the update check can't be saved to {Path}, so the next screen start checks again", path);
        }
    }
}
