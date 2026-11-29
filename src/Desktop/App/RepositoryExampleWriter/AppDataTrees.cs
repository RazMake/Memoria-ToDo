using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// Finds the app's data in a clone: any file in the task, image, or contact folder or below it, or tags.json. Empty folders don't count,
/// and neither do files elsewhere, such as README.md or settings.json.
/// </summary>
internal sealed class AppDataTrees(IFileSystem files, IRepositoryFileRules taskRules, IContactFileRules contactRules)
{
    /// <summary>The full path of the first file of the app's data in the clone, or null when there's none.</summary>
    public string? FirstFileIn(string cloneFolder)
    {
        var tagColors = ClonePath.Of(cloneFolder, taskRules.TagColorsFileName);
        if (files.FileExists(tagColors))
            return tagColors;

        foreach (var tree in new[] { taskRules.TasksFolderName, taskRules.ImagesFolderName, contactRules.FolderName })
            if (FirstFileUnder(ClonePath.Of(cloneFolder, tree)) is { } file)
                return file;

        return null;
    }

    private string? FirstFileUnder(string folder)
    {
        var pending = new Stack<string>();
        pending.Push(folder);
        while (pending.TryPop(out var current))
        {
            if (files.ListFiles(current) is [var first, ..])
                return first;
            foreach (var child in files.ListFolders(current))
                pending.Push(child);
        }

        return null;
    }
}
