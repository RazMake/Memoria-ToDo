namespace Memoria.ToDo.Desktop.Configure;

/// <summary>Adds the bundled examples to a new clone; a desktop-only App component implements it.</summary>
public interface IRepositoryExamples
{
    /// <summary>
    /// Adds every example file to the new clone at folder, which Sync hasn't selected yet, when it counts as empty,
    /// and returns true. Returns false and writes nothing otherwise. Never replaces a file: one that exists where an
    /// example goes fails the call. Validates the bundle and destination before writing. On a write failure or
    /// cancellation, removes only this attempt's new and temporary files, then throws. Cleanup failures are thrown
    /// together with the original failure and identify the remaining paths. Never selects or deletes the clone.
    /// </summary>
    Task<bool> AddIfEmptyAsync(string folder, CancellationToken cancellationToken);
}
