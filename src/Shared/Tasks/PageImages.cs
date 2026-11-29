using System.IO;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Tasks;

/// <summary>What the clone's address answers to one request: an HTTP status, and for an image its content type and bytes.</summary>
public readonly record struct PageImage(int Status, string? ContentType, byte[]? Content);

/// <summary>
/// Serves permitted repository images from the allowed folders in their supplied order, read-only.
/// Anything else is "404 Not Found", and a failed read "500 Internal Server Error".
/// </summary>
public sealed class PageImages
{
    /// <param name="files">Reads the images.</param>
    /// <param name="rules">Tasks' file rules, which say which paths are images.</param>
    /// <param name="folders">Fully qualified image folders, searched in order.</param>
    /// <param name="logger">Gets a Warning for each failed read.</param>
    public PageImages(IFileSystem files, IRepositoryFileRules rules, IReadOnlyList<string> folders, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(folders);
        if (folders.Count == 0 || folders.Any(folder => string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder)))
        {
            throw new ArgumentException("At least one fully qualified image folder is required.", nameof(folders));
        }
        ArgumentNullException.ThrowIfNull(logger);
        _files = files;
        _rules = rules;
        _logger = logger;
        _folders = [.. folders];
    }

    private static readonly PageImage NotFound = new(404, null, null);
    private static readonly PageImage ServerError = new(500, null, null);

    private readonly IFileSystem _files;
    private readonly IRepositoryFileRules _rules;
    private readonly ILogger _logger;
    private readonly string[] _folders;

    /// <summary>The answer to a request with this method for this path, such as <c>/images/&lt;task-id&gt;/&lt;file&gt;.png</c>, as the request's address spells it.</summary>
    public PageImage Find(string method, string path)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(path);
        if (method != "GET" || !path.StartsWith('/') || ContentTypeOfImage(path[1..]) is not { } contentType)
        {
            return NotFound;
        }

        var relative = path[1..].Replace('/', Path.DirectorySeparatorChar);
        foreach (var folder in _folders)
        {
            try
            {
                var fullPath = Path.Combine(folder, relative);
                if (!_files.IsSameOrDescendantDirectory(Path.GetDirectoryName(fullPath)!, folder))
                {
                    _logger.Warning("Image request {Path} resolved outside allowed folder {Folder}", path, folder);
                    return NotFound;
                }

                return new PageImage(200, contentType, _files.ReadFile(fullPath));
            }
            catch (FileNotFoundException)
            {
                // Not in this folder: the next one, then not found.
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                // The link is images/<task id>/<file>, as the image rules checked.
                var parts = path[1..].Split('/');
                _logger.Warning(failure, "Reading the image {File} of task {TaskId} from {Folder} failed", parts[^1], parts[^2], folder);
                return ServerError;
            }
        }

        return NotFound;
    }

    // The content type when the link is a task's image: one Tasks' rules classify as an image, whose file name holds
    // only ASCII letters, digits, and hyphens, and ends in .png or .jpg. The name rule leaves out every character that
    // could climb out of a folder, or be read as another file once the system takes the path. Null for any other link.
    private string? ContentTypeOfImage(string link)
    {
        try
        {
            if (_rules.Classify(link) != RepositoryFileKind.Image)
            {
                return null;
            }
        }
        catch (ArgumentException)
        {
            // The rules reject a rooted path and a '.' or '..' segment.
            return null;
        }

        var file = link.AsSpan(link.LastIndexOf('/') + 1);
        var dot = file.LastIndexOf('.');
        if (dot <= 0 || file[..dot].ContainsAnyExcept(NameCharacters))
        {
            return null;
        }

        return ContentTypes.GetValueOrDefault(file[dot..].ToString());
    }

    private static readonly System.Buffers.SearchValues<char> NameCharacters =
        System.Buffers.SearchValues.Create("abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-");

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.Ordinal)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
    };
}
