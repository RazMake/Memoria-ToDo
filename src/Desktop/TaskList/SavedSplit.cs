using System.IO;
using System.Text.Json;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Desktop.TaskList;

/// <summary>Task View's saved split: the right side's share of the width, kept in one small file on this device.</summary>
internal sealed class SavedSplit
{
    private const int Version = 1;

    /// <summary>The first-open share, 0.32.</summary>
    public const double DefaultRightShare = 0.32;

    private readonly IFileSystem _files;
    private readonly string _path;
    private readonly ILogger _logger;

    public SavedSplit(IFileSystem files, string path, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(logger);
        _files = files;
        _path = path;
        _logger = logger;
    }

    /// <summary>The saved share; <see cref="DefaultRightShare"/> when the file is missing (no Warning) or unusable (a Warning naming the file).</summary>
    public double Read()
    {
        try
        {
            if (!_files.FileExists(_path))
            {
                _logger.Debug("Task View's split {Path} has no saved share yet, so the right side gets {Share}", _path, DefaultRightShare);
                return DefaultRightShare;
            }

            using var document = JsonFile.Parse(_files.ReadFile(_path));
            var root = document.RootElement;
            JsonFile.RequireVersion(root, Version);
            if (!root.TryGetProperty("rightShare", out var value) || value.ValueKind != JsonValueKind.Number)
            {
                throw new InvalidDataException("'rightShare' is missing or not a number.");
            }

            var share = value.GetDouble();
            if (!(share > 0 && share < 1))
            {
                throw new InvalidDataException("'rightShare' isn't between 0 and 1.");
            }

            _logger.Debug("Task View's split {Path} gives the right side {Share}", _path, share);
            return share;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _logger.Warning(e, "Task View's split {Path} can't be read, so the right side gets {Share}: {Reason}", _path, DefaultRightShare, e.Message);
            return DefaultRightShare;
        }
    }

    /// <summary>Saves the share, replacing the file; a failed write logs a Warning and doesn't throw.</summary>
    public void Write(double rightShare)
    {
        var bytes = JsonFile.Write(writer =>
        {
            writer.WriteStartObject();
            writer.WriteNumber("version", Version);
            writer.WriteNumber("rightShare", rightShare);
            writer.WriteEndObject();
        });

        try
        {
            _files.WriteFile(_path, bytes);
            _logger.Debug("Saved Task View's split {Path}: the right side's share {Share}", _path, rightShare);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _logger.Warning(e, "Task View's split {Path} can't be written, so it keeps what it held", _path);
        }
    }
}
