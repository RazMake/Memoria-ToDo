using System.Text;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// What the repository example writer's tests share: an in-memory disk with a new clone's folder on it, a log, and the writer over the
/// real Tasks and Contacts file rules. The bundle is a small made-up one unless a test passes the real one.
/// </summary>
internal sealed class ExamplesRig
{
    public const string Folder = @"C:\Clones\new";

    public ExamplesRig(IReadOnlyDictionary<string, byte[]>? bundle = null)
    {
        Files = new HookedFileSystem(Disk);
        Bundle = bundle ?? SmallBundle();
        var rulesOnly = new FakeFileSystem();
        TaskRules = TestTaskStore.Create(rulesOnly, new FakeImageEncoder(), new FakeTimeProvider(), @"C:\Device").Synchronization.Files;
        ContactRules = TestContactStore.Create(rulesOnly).Files;
        Writer = new RepositoryExamples(Files, TaskRules, ContactRules, Bundle, Logs.CreateLogger());
    }

    public FakeFileSystem Disk { get; } = new();
    public HookedFileSystem Files { get; }
    public InMemoryLogSink Logs { get; } = new();
    public IReadOnlyDictionary<string, byte[]> Bundle { get; }
    public IRepositoryFileRules TaskRules { get; }
    public IContactFileRules ContactRules { get; }
    public RepositoryExamples Writer { get; }

    /// <summary>Four made-up files of different kinds, so the writer has several to place; their content is never read.</summary>
    public static IReadOnlyDictionary<string, byte[]> SmallBundle() => new Dictionary<string, byte[]>
    {
        ["tags.json"] = Encoding.UTF8.GetBytes("""{"version":2,"tags":[]}"""),
        ["autocomplete/contacts/team.json"] = Encoding.UTF8.GetBytes("""{"version":1,"group":"team"}"""),
        ["autocomplete/contacts/me.json"] = Encoding.UTF8.GetBytes("""{"version":1,"group":"me"}"""),
        ["autocomplete/contacts/dataTypes/pronouns.json"] = Encoding.UTF8.GetBytes("""{"version":1,"type":"pronouns"}"""),
    };

    /// <summary>The full path of a clone-relative path, written with "/", in the new clone.</summary>
    public static string PathOf(string relative) => TestContactStore.PathOf(Folder, relative);

    /// <summary>Puts a file in the new clone, as a clone, a person, or another writer would.</summary>
    public void Put(string relative, string text = "existing") => Disk.WriteFile(PathOf(relative), Encoding.UTF8.GetBytes(text));

    /// <summary>Every file in the new clone, by clone-relative path with "/", with its content.</summary>
    public SortedDictionary<string, string> State() => new(
        Disk.AllFilesUnder(Folder).ToDictionary(
            full => Path.GetRelativePath(Folder, full).Replace('\\', '/'),
            full => Convert.ToBase64String(Disk.ReadFile(full))),
        StringComparer.Ordinal);

    public Task<bool> AddAsync(CancellationToken cancellationToken = default) => Writer.AddIfEmptyAsync(Folder, cancellationToken);
}
