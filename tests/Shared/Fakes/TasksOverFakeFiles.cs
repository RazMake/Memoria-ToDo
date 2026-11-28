using System;
using System.IO;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Shared.Fakes;

/// <summary>
/// A real Tasks module over fake files, with the clone and device folders it works in. Shared test setup for the editors' tests, not a fake of a port.
/// </summary>
public class TasksOverFakeFiles
{
    private readonly TestTaskStore.NoticeFailures _notices;

    /// <param name="rootName">The name of the scratch folder, under the temp folder, that holds the clone and device folders. Nothing is written to it; the files are fake.</param>
    public TasksOverFakeFiles(string rootName)
    {
        var root = Path.Combine(Path.GetTempPath(), rootName);
        Clone = Path.Combine(root, "clone");
        Device = Path.Combine(root, "device");
        Tasks = TestTaskStore.Create(Files, Encoder, Time, Device);
        _notices = Tasks.FailNotices();
    }

    public FakeFileSystem Files { get; } = new();

    public FakeImageEncoder Encoder { get; } = new();

    public FakeTimeProvider Time { get; } = new();

    public string Clone { get; }

    public string Device { get; }

    public ITasks Tasks { get; }

    /// <summary>
    /// While true, every change Tasks saves ends with two failed notices, so Tasks throws a <see cref="NoticeFailedException{T}"/> of <see cref="TaskItem"/> after the
    /// change is saved. Its first failure's message is "Changed failed."
    /// </summary>
    public bool NoticesFail
    {
        get => _notices.Active;
        set => _notices.Active = value;
    }

    /// <summary>Gives Tasks its repository folder, as Configure's choice does.</summary>
    public void UseRepository() => Tasks.UseRepositoryFolder(Clone);

    /// <summary>The folder Tasks writes task files to; failing writes under it makes every save fail.</summary>
    public string TaskFolder => Path.Combine(Clone, "tasks");

    /// <summary>The file that holds this device's kept draft.</summary>
    public string DraftFile => Path.Combine(Device, "draft.json");

    /// <summary>Leaves a draft file Tasks can't read.</summary>
    public void KeepUnreadableDraft() => Files.WriteFile(DraftFile, "not a draft"u8);

    /// <summary>Saves <paramref name="count"/> tasks that each have the tag, so it counts as in use. Needs <see cref="UseRepository"/> first.</summary>
    public void UseTag(string tag, int count = 1)
    {
        for (var i = 0; i < count; i++)
        {
            Tasks.Add(Tasks.StartDraft() with { Title = $"Task {Tasks.All.Count + 1}", Tags = [tag] });
        }
    }

    /// <summary>Where this device keeps the draft's image that a description links to, as <c>images/&lt;task-id&gt;/&lt;file&gt;</c>.</summary>
    public string DraftImagePath(string link) => Path.Combine(Device, link.Replace('/', Path.DirectorySeparatorChar));
}
