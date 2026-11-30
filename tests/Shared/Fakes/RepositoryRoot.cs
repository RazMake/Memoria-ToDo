namespace Memoria.ToDo.Shared.Fakes;

/// <summary>Where this repository's files are, for the integration tests that read them.</summary>
public static class RepositoryRoot
{
    /// <summary>The repository's folder: the nearest one above the test application that holds <c>Memoria.ToDo.slnx</c>.</summary>
    public static string Path { get; } = Find();

    private static string Find()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(folder.FullName, "Memoria.ToDo.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("Memoria.ToDo.slnx wasn't found above " + AppContext.BaseDirectory);
    }
}
