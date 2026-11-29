using System.IO;
using Memoria.ToDo.Desktop.Configure;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Adds the bundled examples to a new clone that has none of the app's data, as <see cref="IRepositoryExamples"/> promises.</summary>
internal sealed class RepositoryExamples(
    IFileSystem files,
    IRepositoryFileRules taskRules,
    IContactFileRules contactRules,
    IReadOnlyDictionary<string, byte[]> bundle,
    ILogger logger) : IRepositoryExamples
{
    private readonly AppDataTrees trees = new(files, taskRules, contactRules);
    private readonly ExampleWriter writer = new(files, logger);

    public Task<bool> AddIfEmptyAsync(string folder, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        if (!Path.IsPathFullyQualified(folder))
            throw new ArgumentException($"'{folder}' isn't a full path.", nameof(folder));

        var examples = bundle.Select(file => new ExampleFile(ClonePath.Of(folder, file.Key), file.Value)).ToList();
        cancellationToken.ThrowIfCancellationRequested();
        if (trees.FirstFileIn(folder) is { } existing)
        {
            logger.Debug("No examples added to {Folder}: {File} is already in the app's data.", folder, existing);
            return Task.FromResult(false);
        }

        writer.Write(examples, cancellationToken);
        logger.Information("Added {Count} example files to the new clone {Folder}.", examples.Count, folder);
        return Task.FromResult(true);
    }
}
