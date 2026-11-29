namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// The example files built into the App, by their path in the repository written with "/". Each embedded resource is named
/// <c>RepositoryExamples/</c> and that path, which the project file sets from the folder of the same name.
/// </summary>
internal static class ExampleBundle
{
    private const string Prefix = "RepositoryExamples/";

    /// <summary>Every example's bytes. Throws <see cref="InvalidOperationException"/> when the App holds none.</summary>
    public static IReadOnlyDictionary<string, byte[]> Read()
    {
        var assembly = typeof(ExampleBundle).Assembly;
        var bundle = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(name => name.StartsWith(Prefix, StringComparison.Ordinal)).Order(StringComparer.Ordinal))
        {
            using var stream = assembly.GetManifestResourceStream(name)
                ?? throw new InvalidOperationException($"The example '{name}' is missing from the app.");
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            bundle[name[Prefix.Length..].Replace('\\', '/')] = bytes;
        }

        return bundle.Count > 0 ? bundle : throw new InvalidOperationException("The app holds no examples.");
    }
}
