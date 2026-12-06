using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Contacts;

/// <summary>Sync's rules for contact files, dispatched to the kind of file the path names.</summary>
internal sealed class ContactFileRules(IReadOnlyList<IContactFileKind> kinds) : IContactFileRules
{
    /// <summary>The rules for every kind of contact file there is; the kinds that log their merge choices log to <paramref name="logger"/>.</summary>
    public static ContactFileRules Create(ILogger logger) => new([new GroupFileKind(), new DataTypeFileKind(), new TemplatesFileKind(logger)]);

    /// <summary>The data type files, the templates file, and every folder above them, as "/" paths.</summary>
    private static readonly HashSet<string> DataTypeOrTemplatePaths = DataTypeOrTemplatePathsWithAncestors();

    public string FolderName => ContactLayout.FolderName;

    public bool Holds(string relativePath) => KindOf(RepositoryPath.Split(relativePath)) is not null;

    public string? CurrentPathOf(string relativePath)
    {
        RepositoryPath.Split(relativePath);
        return ContactLayout.CurrentPathOfLegacy(relativePath);
    }

    public bool AffectsDataTypesOrTemplates(string relativePath)
    {
        RepositoryPath.Split(relativePath);
        return DataTypeOrTemplatePaths.Contains(relativePath);
    }

    public byte[]? Merge(string relativePath, byte[]? basis, byte[]? local, byte[]? remote)
    {
        var parts = RepositoryPath.Split(relativePath);
        var kind = KindOf(parts) ?? throw new ArgumentException($"'{relativePath}' isn't a contact file.", nameof(relativePath));
        return kind.Merge(parts, basis, local, remote);
    }

    private static HashSet<string> DataTypeOrTemplatePathsWithAncestors()
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in KeyFields.All.Select(field => field.RelativePath).Append(ContactLayout.TemplatesRelativePath))
            for (var slash = file.IndexOf('/'); ; slash = file.IndexOf('/', slash + 1))
            {
                paths.Add(slash < 0 ? file : file[..slash]);
                if (slash < 0)
                    break;
            }

        return paths;
    }

    private IContactFileKind? KindOf(IReadOnlyList<string> parts) => kinds.FirstOrDefault(kind => kind.Holds(parts));
}
