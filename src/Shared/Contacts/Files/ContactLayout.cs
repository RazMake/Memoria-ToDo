namespace Memoria.ToDo.Shared.Contacts;

/// <summary>Where Contacts keeps its files, relative to the clone with "/" and from a folder on disk.</summary>
internal static class ContactLayout
{
    /// <summary>The shared folder that holds every contact file, which other apps' files share.</summary>
    public const string FolderName = ".autocomplete";
    public const string GroupsFolderName = FolderName + "/contacts";
    public const string DataTypesFolderName = FolderName + "/dataTypes";
    public const string TemplatesFileName = "mentionTemplates.json";
    public const string TemplatesRelativePath = DataTypesFolderName + "/" + TemplatesFileName;
    public const string GroupExtension = ".json";

    /// <summary>The folder the contact files lived in before the shared folder, and its data type folder.</summary>
    private const string LegacyGroupsFolderName = "autocomplete/contacts";
    private const string LegacyDataTypesFolderName = LegacyGroupsFolderName + "/dataTypes";

    public static string Folder(string clone) => File(clone, GroupsFolderName);

    public static string GroupFile(string clone, string group) => Path.Combine(Folder(clone), group + GroupExtension);

    public static string GroupRelativePath(string group) => $"{GroupsFolderName}/{group}{GroupExtension}";

    /// <summary>The group's name for a group file name, or null when the name isn't one.</summary>
    public static string? GroupNameOf(string fileName) =>
        fileName.EndsWith(GroupExtension, StringComparison.Ordinal) && fileName.Length > GroupExtension.Length
            ? fileName[..^GroupExtension.Length]
            : null;

    /// <summary>
    /// Where an old-layout group, data type, or templates file belongs now, for a validated "/" path;
    /// null for any other path.
    /// </summary>
    public static string? CurrentPathOfLegacy(string relativePath)
    {
        if (relativePath.StartsWith(LegacyDataTypesFolderName + "/", StringComparison.Ordinal))
        {
            var fileName = relativePath[(LegacyDataTypesFolderName.Length + 1)..];
            return fileName == TemplatesFileName || KeyFields.ForFile(fileName) is not null ? $"{DataTypesFolderName}/{fileName}" : null;
        }

        if (!relativePath.StartsWith(LegacyGroupsFolderName + "/", StringComparison.Ordinal))
            return null;

        var group = relativePath[(LegacyGroupsFolderName.Length + 1)..];
        return GroupNameOf(group) is not null && !group.Contains('/') ? $"{GroupsFolderName}/{group}" : null;
    }

    public static string File(string clone, string relativePath) => Path.Combine(clone, relativePath.Replace('/', Path.DirectorySeparatorChar));
}
