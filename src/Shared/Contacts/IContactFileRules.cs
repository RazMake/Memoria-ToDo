namespace Memoria.ToDo.Shared.Contacts;

/// <summary>Sync's rules for the files Contacts owns.</summary>
public interface IContactFileRules
{
    /// <summary>
    /// Whether the path, relative to the clone, is a group file, a data type file, or the templates file.
    /// Throws <see cref="ArgumentException"/> for a rooted path or one with "." or ".." parts.
    /// </summary>
    bool Holds(string relativePath);

    /// <summary>
    /// Whether changing this relative path affects a data type or mention templates file, including its
    /// ancestor folders. Other valid paths return false. Uses <see cref="Holds"/>' path validation and case matching.
    /// The desktop's hand-edit watch asks it.
    /// </summary>
    bool AffectsDataTypesOrTemplates(string relativePath);

    /// <summary>
    /// The folder that holds every contact file, relative to the clone with "/", such as
    /// "autocomplete/contacts". The desktop's example writer checks it for any file.
    /// </summary>
    string FolderName { get; }

    /// <summary>
    /// The merged bytes, or null when the merged file is deleted. Null means the side has no file.
    /// Throws <see cref="InvalidDataException"/> when a present side can't be read or needs a newer app;
    /// <see cref="ArgumentException"/> when not <see cref="Holds"/>. Never changes its inputs.
    /// </summary>
    byte[]? Merge(string relativePath, byte[]? basis, byte[]? local, byte[]? remote);
}
