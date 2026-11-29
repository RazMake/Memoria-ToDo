using System.Text;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>Create sets the static <see cref="ConfigureServices"/>, so every test that calls it runs in this one collection.</summary>
internal static class ConfigureServicesCollection
{
    public const string Name = "ConfigureServices";
}

/// <summary>Configure over fakes: Sync, the file system, and Tasks' rules, with the folders a phone has.</summary>
internal sealed class ConfigureTestServices
{
    public ConfigureTestServices()
    {
        var root = Path.Combine(Path.GetTempPath(), "android-configure-tests");
        ClonesFolder = Path.Combine(root, "clones");
        PhoneFolder = Path.Combine(ClonesFolder, "clone");
        SwipeFile = Path.Combine(root, "device", "swipe");
        Repository = new RecordingSyncedRepository(Sync.SetupControl);
    }

    public static IConfigureScreen Create(RecordingScreenOpener opener, Serilog.ILogger logger) =>
        new ConfigureTestServices().Screen(opener, logger);

    public FakeSharedTaskSettings Shared { get; } = new();
    public FakeFileSystem Files { get; } = new();
    public FakeSyncService Sync { get; } = new();
    public RecordingSyncedRepository Repository { get; }
    public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 3, 4, 5, 6, 7, 89, TimeSpan.Zero));
    public CarryRules Rules { get; } = new();
    public InMemoryLogSink Log { get; } = new();

    /// <summary>The folder every new clone goes in.</summary>
    public string ClonesFolder { get; }

    /// <summary>The folder the phone has selected until a setup replaces it.</summary>
    public string PhoneFolder { get; }

    public string SwipeFile { get; }

    public FakeSyncSetup SetupControl => Sync.SetupControl;

    public IConfigureScreen Screen(RecordingScreenOpener? opener = null, Serilog.ILogger? logger = null)
    {
        logger ??= Log.CreateLogger();
        var setting = new OnOffSettingFile(Files, SwipeFile, false, "Swipe", logger);
        return ConfigureScreen.Create(
            Shared, setting, Sync, Repository, Rules, Files, Time, ClonesFolder, opener ?? new RecordingScreenOpener(), logger);
    }

    /// <summary>
    /// Creates the screen, and starts its setup with a UI thread that runs every action at once. The setup is the
    /// internal class its activity drives; its tests reach it through the settings the screen shares with the activity.
    /// </summary>
    public ConfigureSetup Setup()
    {
        Screen();
        var setup = ConfigureServices.Current.Get().Setup;
        setup.Start(action => action());
        return setup;
    }

    /// <summary>The phone has selected <see cref="PhoneFolder"/>, as before its first setup.</summary>
    public void SelectPhoneFolder() =>
        SetupControl.Publish(SetupControl.Snapshot with { RepositoryFolder = PhoneFolder });

    public void Configured(bool configured) =>
        SetupControl.Publish(SetupControl.Snapshot with { IsConfigured = configured });

    public void Write(string folder, string relativePath, string text) =>
        Files.WriteFile(Path.Combine(folder, relativePath.Replace('/', Path.DirectorySeparatorChar)), Encoding.UTF8.GetBytes(text));

    public string? Read(string folder, string relativePath)
    {
        var path = Path.Combine(folder, relativePath.Replace('/', Path.DirectorySeparatorChar));
        return Files.FileExists(path) ? Encoding.UTF8.GetString(Files.ReadFile(path)) : null;
    }

    /// <summary>Writes a task file in the folder in Tasks' file format, edited at <paramref name="updated"/> (a UTC time such as 2026-01-01T00:00:00.000Z).</summary>
    public void WriteTask(string folder, string id, string title, string updated) =>
        Write(folder, $"tasks/{id}.json", TaskJson.Build(id, title, updated: updated));

    /// <summary>The title in the task's file, or null when the folder has no file for it.</summary>
    public string? TaskTitle(string folder, string id) =>
        Read(folder, $"tasks/{id}.json") is { } text ? System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty("title").GetString() : null;

    public bool Has(string folder, string relativePath) => Read(folder, relativePath) is not null;

    public bool HasAnyFile(string folder) => Files.AllFilesUnder(folder).Count > 0;

    /// <summary>The folder the one clone went into.</summary>
    public string NewClone => SetupControl.Clones.Single().Folder;
}

/// <summary>
/// Tasks' repository layout and task merge, and settings and tag merges that keep what each side holds: the merge of two
/// files is their texts joined with a plus, so a test sees that both sides were given, and with which basis.
/// </summary>
internal sealed class CarryRules : IRepositoryFileRules
{
    private readonly IRepositoryFileRules _layout = TestTaskStore.Create(
        new FakeFileSystem(), new FakeImageEncoder(), new FakeTimeProvider(), Path.Combine(Path.GetTempPath(), "android-carry-rules"))
        .Synchronization.Files;

    public List<(string TaskId, byte[]? Basis)> TaskMerges { get; } = [];
    public List<(byte[]? Basis, byte[]? Local, byte[]? Remote)> SettingsMerges { get; } = [];
    public List<(byte[]? Basis, byte[]? Local, byte[]? Remote)> TagMerges { get; } = [];

    public string TasksFolderName => _layout.TasksFolderName;
    public string ImagesFolderName => _layout.ImagesFolderName;
    public string SettingsFileName => _layout.SettingsFileName;
    public string TagColorsFileName => _layout.TagColorsFileName;
    public RepositoryFileKind Classify(string relativePath) => _layout.Classify(relativePath);
    public string? TaskIdInPath(string relativePath) => _layout.TaskIdInPath(relativePath);

    /// <summary>Tasks' real task merge, so the version edited later wins and a file Tasks can't read fails; the call is recorded.</summary>
    public byte[]? MergeTask(string expectedTaskId, byte[]? basis, byte[]? local, byte[]? remote)
    {
        TaskMerges.Add((expectedTaskId, basis));
        return _layout.MergeTask(expectedTaskId, basis, local, remote);
    }

    public byte[]? MergeSettings(byte[]? basis, byte[]? local, byte[]? remote)
    {
        SettingsMerges.Add((basis, local, remote));
        return Join(local, remote);
    }

    public byte[]? MergeTagColors(byte[]? basis, byte[]? local, byte[]? remote)
    {
        TagMerges.Add((basis, local, remote));
        return Join(local, remote);
    }

    // Merging is repeatable like the real merge: a side whose text the other already holds adds nothing.
    private static byte[]? Join(byte[]? local, byte[]? remote) => (local, remote) switch
    {
        (null, null) => null,
        (null, _) => remote,
        (_, null) => local,
        _ when remote.AsSpan().IndexOf(local) >= 0 => remote,
        _ => [.. local, (byte)'+', .. remote],
    };
}
